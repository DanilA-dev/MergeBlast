using System;
using System.Collections.Generic;
using System.Linq;
using Sirenix.OdinInspector.Editor;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.U2D;
using UnityEngine;

namespace D_Dev.BuildSizeOptimizer
{
    public enum ChangeCategory
    {
        ProjectSettings,
        SpriteAtlases,
        Textures,
        Audio,
        Models
    }

    public class PlannedChange
    {
        public ChangeCategory Category;
        public string Path;
        public string Description;
        public Action Apply;
    }

    public static class BuildSizePlanner
    {
        #region Fields

        private const string DEFAULT_PLATFORM = "DefaultTexturePlatform";

        #endregion

        #region Public

        public static List<PlannedChange> Plan(BuildSizeOptimizerConfig config, out int dependencyCount)
        {
            var changes = new List<PlannedChange>();
            var dependencies = BuildDependencyCollector.Collect(config);
            dependencyCount = dependencies.Count;
            var atlasSprites = PlanSpriteAtlases(config, dependencies, changes);

            PlanProjectSettings(config, atlasSprites.Count > 0, changes);

            foreach (var path in dependencies)
            {
                switch (AssetImporter.GetAtPath(path))
                {
                    case TextureImporter texture when !atlasSprites.Contains(path):
                        PlanTexture(config, path, texture, changes);
                        break;
                    case AudioImporter audio:
                        PlanAudio(config, path, audio, changes);
                        break;
                    case ModelImporter model:
                        PlanModel(config, path, model, changes);
                        break;
                }
            }

            return changes.OrderBy(c => c.Category).ThenBy(c => c.Path).ToList();
        }

        public static void Apply(IEnumerable<PlannedChange> changes)
        {
            var list = changes.ToList();
            var immediate = list.Where(c => c.Category is ChangeCategory.ProjectSettings or ChangeCategory.SpriteAtlases).ToList();
            var importers = list.Except(immediate).ToList();

            foreach (var change in immediate)
                change.Apply();

            try
            {
                AssetDatabase.StartAssetEditing();
                for (int i = 0; i < importers.Count; i++)
                {
                    if (EditorUtility.DisplayCancelableProgressBar("Build Size Optimizer", importers[i].Path, (float)i / importers.Count))
                        break;

                    importers[i].Apply();
                }
            }
            finally
            {
                AssetDatabase.StopAssetEditing();
                EditorUtility.ClearProgressBar();
                AssetDatabase.SaveAssets();
            }
        }

        #endregion

        #region Project Settings

        private static void PlanProjectSettings(BuildSizeOptimizerConfig config, bool hasAtlases, List<PlannedChange> changes)
        {
            if (config.EnableMipStripping && !PlayerSettings.mipStripping)
                changes.Add(new PlannedChange
                {
                    Category = ChangeCategory.ProjectSettings,
                    Path = "Player Settings",
                    Description = "Texture Mipmap Stripping: off → on",
                    Apply = () => PlayerSettings.mipStripping = true
                });

            if (config.EnableOptimizeMeshData && !PlayerSettings.stripUnusedMeshComponents)
                changes.Add(new PlannedChange
                {
                    Category = ChangeCategory.ProjectSettings,
                    Path = "Player Settings",
                    Description = "Optimize Mesh Data: off → on",
                    Apply = () => PlayerSettings.stripUnusedMeshComponents = true
                });

            PlanManagedStripping(config, changes);
            PlanOdinEditorOnlyMode(config, changes);

            if (hasAtlases && !EditorSettings.spritePackerMode.ToString().StartsWith(nameof(SpritePackerMode.SpriteAtlasV2)))
                changes.Add(new PlannedChange
                {
                    Category = ChangeCategory.ProjectSettings,
                    Path = "Editor Settings",
                    Description = $"Sprite Packer Mode: {EditorSettings.spritePackerMode} → SpriteAtlasV2",
                    Apply = () => EditorSettings.spritePackerMode = SpritePackerMode.SpriteAtlasV2
                });
        }

        private static void PlanManagedStripping(BuildSizeOptimizerConfig config, List<PlannedChange> changes)
        {
            if (!Enum.TryParse(config.Platform, out BuildTargetGroup targetGroup))
                return;

            var target = NamedBuildTarget.FromBuildTargetGroup(targetGroup);
            var current = PlayerSettings.GetManagedStrippingLevel(target);
            var level = config.ManagedStrippingLevel;
            if (current == level)
                return;

            changes.Add(new PlannedChange
            {
                Category = ChangeCategory.ProjectSettings,
                Path = "Player Settings",
                Description = $"Managed Stripping Level: {current} → {level}",
                Apply = () => PlayerSettings.SetManagedStrippingLevel(target, level)
            });
        }

        private static void PlanOdinEditorOnlyMode(BuildSizeOptimizerConfig config, List<PlannedChange> changes)
        {
            if (!config.EnableOdinEditorOnlyMode)
                return;

            var odinConfig = EditorOnlyModeConfig.Instance;
            if (odinConfig.IsEditorOnlyModeEnabled())
                return;

            changes.Add(new PlannedChange
            {
                Category = ChangeCategory.ProjectSettings,
                Path = "Odin Inspector",
                Description = "Odin Serialization Editor Only Mode: off → on",
                Apply = () => odinConfig.EnableEditorOnlyMode(false)
            });
        }

        #endregion

        #region Sprite Atlases

        private static HashSet<string> PlanSpriteAtlases(BuildSizeOptimizerConfig config, List<string> dependencies, List<PlannedChange> changes)
        {
            var claimed = new HashSet<string>();

            foreach (var rule in config.SpriteAtlasRules)
            {
                if (rule == null || string.IsNullOrEmpty(rule.OutputPath))
                    continue;

                var sprites = new List<string>();
                foreach (var path in dependencies)
                {
                    if (claimed.Contains(path) || !rule.MatchesPath(path))
                        continue;

                    if (AssetImporter.GetAtPath(path) is not TextureImporter importer || importer.textureType != TextureImporterType.Sprite)
                        continue;

                    importer.GetSourceTextureWidthAndHeight(out int width, out int height);
                    if (Mathf.Max(width, height) > rule.MaxSpriteSide)
                        continue;

                    sprites.Add(path);
                }

                if (sprites.Count == 0)
                    continue;

                claimed.UnionWith(sprites);
                var captured = sprites.ToArray();

                changes.Add(new PlannedChange
                {
                    Category = ChangeCategory.SpriteAtlases,
                    Path = rule.OutputPath,
                    Description = $"{rule.Name}: {captured.Length} sprites, max {rule.AtlasMaxSize}, crunch {(rule.UseCrunch ? rule.CrunchQuality.ToString() : "off")}",
                    Apply = () => CreateSpriteAtlas(rule, captured)
                });
            }

            return claimed;
        }

        private static void CreateSpriteAtlas(SpriteAtlasRule rule, string[] spritePaths)
        {
            var directory = System.IO.Path.GetDirectoryName(rule.OutputPath);
            if (!string.IsNullOrEmpty(directory) && !System.IO.Directory.Exists(directory))
                System.IO.Directory.CreateDirectory(directory);

            var atlas = new SpriteAtlasAsset();
            atlas.Add(spritePaths.Select(AssetDatabase.LoadAssetAtPath<Texture2D>).Where(t => t != null).Cast<UnityEngine.Object>().ToArray());
            SpriteAtlasAsset.Save(atlas, rule.OutputPath);
            AssetDatabase.ImportAsset(rule.OutputPath, ImportAssetOptions.ForceUpdate);

            if (AssetImporter.GetAtPath(rule.OutputPath) is not SpriteAtlasImporter importer)
                return;

            importer.includeInBuild = true;
            importer.packingSettings = new SpriteAtlasPackingSettings
            {
                blockOffset = 1,
                padding = rule.Padding,
                enableRotation = false,
                enableTightPacking = false,
                enableAlphaDilation = true
            };
            importer.textureSettings = new SpriteAtlasTextureSettings
            {
                readable = false,
                generateMipMaps = false,
                sRGB = true,
                filterMode = FilterMode.Bilinear,
                anisoLevel = 0
            };

            var platform = new TextureImporterPlatformSettings
            {
                name = DEFAULT_PLATFORM,
                overridden = false,
                maxTextureSize = rule.AtlasMaxSize,
                format = TextureImporterFormat.Automatic,
                textureCompression = TextureImporterCompression.Compressed,
                crunchedCompression = rule.UseCrunch,
                compressionQuality = rule.CrunchQuality
            };
            importer.SetPlatformSettings(platform);
            importer.SaveAndReimport();
        }

        #endregion

        #region Textures

        private static void PlanTexture(BuildSizeOptimizerConfig config, string path, TextureImporter importer, List<PlannedChange> changes)
        {
            if (importer.textureShape != TextureImporterShape.Texture2D)
                return;

            var rule = config.TextureRules.FirstOrDefault(r => r != null && r.MatchesType(importer.textureType) && r.MatchesPath(path));
            if (rule == null)
                return;

            var platformName = config.Platform;
            var current = importer.GetPlatformTextureSettings(platformName);
            var effective = current.overridden ? current : importer.GetDefaultPlatformTextureSettings();
            bool isExplicitFormat = current.overridden && current.format != TextureImporterFormat.Automatic;

            int targetMax = Mathf.Min(rule.MaxSize, effective.maxTextureSize);
            var targetCompression = isExplicitFormat ? effective.textureCompression : rule.Compression;
            bool targetCrunch = isExplicitFormat ? effective.crunchedCompression : rule.UseCrunch && rule.Compression != TextureImporterCompression.Uncompressed;
            int targetQuality = targetCrunch && !isExplicitFormat ? rule.CrunchQuality : effective.compressionQuality;

            importer.GetSourceTextureWidthAndHeight(out int width, out int height);
            bool scaleNpot = rule.ScaleNonPowerOfTwo
                && importer.textureType is TextureImporterType.Default or TextureImporterType.NormalMap
                && importer.npotScale == TextureImporterNPOTScale.None
                && (!Mathf.IsPowerOfTwo(width) || !Mathf.IsPowerOfTwo(height));

            var notes = new List<string>();
            if (!current.overridden)
                notes.Add($"{platformName} override on");
            if (targetMax != effective.maxTextureSize)
                notes.Add($"max {effective.maxTextureSize} → {targetMax}");
            if (targetCompression != effective.textureCompression)
                notes.Add($"compression {effective.textureCompression} → {targetCompression}");
            if (targetCrunch != effective.crunchedCompression)
                notes.Add($"crunch {(effective.crunchedCompression ? "on" : "off")} → {(targetCrunch ? $"on ({targetQuality})" : "off")}");
            else if (targetCrunch && targetQuality != effective.compressionQuality)
                notes.Add($"crunch quality {effective.compressionQuality} → {targetQuality}");
            if (scaleNpot)
                notes.Add($"NPOT {width}x{height} → nearest POT");

            if (notes.Count == 0 || (notes.Count == 1 && !current.overridden))
                return;

            changes.Add(new PlannedChange
            {
                Category = ChangeCategory.Textures,
                Path = path,
                Description = $"[{rule.Name}] " + string.Join(", ", notes),
                Apply = () =>
                {
                    var target = new TextureImporterPlatformSettings();
                    effective.CopyTo(target);
                    target.name = platformName;
                    target.overridden = true;
                    target.maxTextureSize = targetMax;

                    if (!isExplicitFormat)
                    {
                        target.format = TextureImporterFormat.Automatic;
                        target.textureCompression = targetCompression;
                        target.crunchedCompression = targetCrunch;
                        target.compressionQuality = targetQuality;
                    }

                    importer.SetPlatformTextureSettings(target);

                    if (scaleNpot)
                        importer.npotScale = TextureImporterNPOTScale.ToNearest;

                    importer.SaveAndReimport();
                }
            });
        }

        #endregion

        #region Audio

        private static void PlanAudio(BuildSizeOptimizerConfig config, string path, AudioImporter importer, List<PlannedChange> changes)
        {
            var rule = config.AudioRules.FirstOrDefault(r => r != null && r.MatchesPath(path));
            if (rule == null)
                return;

            var platformName = config.Platform;
            bool hasOverride = importer.ContainsSampleSettingsOverride(platformName);
            var current = hasOverride ? importer.GetOverrideSampleSettings(platformName) : importer.defaultSampleSettings;
            var target = current;
            var notes = new List<string>();

            if (current.compressionFormat != AudioCompressionFormat.Vorbis)
            {
                target.compressionFormat = AudioCompressionFormat.Vorbis;
                target.quality = rule.Quality;
                notes.Add($"{current.compressionFormat} → Vorbis ({rule.Quality:0.00})");
            }
            else if (current.quality > rule.Quality + 0.001f)
            {
                target.quality = rule.Quality;
                notes.Add($"quality {current.quality:0.00} → {rule.Quality:0.00}");
            }

            if (rule.SampleRate != AudioSampleRate.Preserve)
            {
                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
                uint currentRate = current.sampleRateSetting == AudioSampleRateSetting.OverrideSampleRate
                    ? current.sampleRateOverride
                    : clip != null ? (uint)clip.frequency : 0;
                uint targetRate = (uint)rule.SampleRate;

                if (currentRate > targetRate)
                {
                    target.sampleRateSetting = AudioSampleRateSetting.OverrideSampleRate;
                    target.sampleRateOverride = targetRate;
                    notes.Add($"sample rate {currentRate} → {targetRate}");
                }
            }

            bool setMono = rule.ForceMono && !importer.forceToMono;
            if (setMono)
                notes.Add("force mono");

            if (notes.Count == 0)
                return;

            changes.Add(new PlannedChange
            {
                Category = ChangeCategory.Audio,
                Path = path,
                Description = $"[{rule.Name}] " + string.Join(", ", notes),
                Apply = () =>
                {
                    if (!importer.SetOverrideSampleSettings(platformName, target))
                        importer.defaultSampleSettings = target;

                    if (setMono)
                        importer.forceToMono = true;

                    importer.SaveAndReimport();
                }
            });
        }

        #endregion

        #region Models

        private static void PlanModel(BuildSizeOptimizerConfig config, string path, ModelImporter importer, List<PlannedChange> changes)
        {
            var rule = config.ModelRules.FirstOrDefault(r => r != null && r.MatchesPath(path));
            if (rule == null)
                return;

            var notes = new List<string>();
            bool setMesh = importer.meshCompression < rule.MeshCompression;
            bool setAnimation = importer.importAnimation && importer.animationCompression < rule.AnimationCompression;

            if (setMesh)
                notes.Add($"mesh {importer.meshCompression} → {rule.MeshCompression}");
            if (setAnimation)
                notes.Add($"animation {importer.animationCompression} → {rule.AnimationCompression}");

            if (notes.Count == 0)
                return;

            changes.Add(new PlannedChange
            {
                Category = ChangeCategory.Models,
                Path = path,
                Description = $"[{rule.Name}] " + string.Join(", ", notes),
                Apply = () =>
                {
                    if (setMesh)
                        importer.meshCompression = rule.MeshCompression;
                    if (setAnimation)
                        importer.animationCompression = rule.AnimationCompression;

                    importer.SaveAndReimport();
                }
            });
        }

        #endregion
    }
}
