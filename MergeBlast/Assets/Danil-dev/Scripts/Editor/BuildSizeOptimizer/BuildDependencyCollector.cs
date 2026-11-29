using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace D_Dev.BuildSizeOptimizer
{
    public static class BuildDependencyCollector
    {
        #region Fields

        private const string RESOURCES_FOLDER = "/Resources/";
        private const string EDITOR_FOLDER = "/Editor/";
        private static readonly Regex GUID_REGEX = new(@"m_GUID: ([0-9a-f]{32})", RegexOptions.Compiled);

        #endregion

        #region Public

        public static List<string> Collect(BuildSizeOptimizerConfig config)
        {
            var roots = new HashSet<string>();

            foreach (var scene in EditorBuildSettings.scenes)
            {
                if (scene.enabled && !string.IsNullOrEmpty(scene.path))
                    roots.Add(scene.path);
            }

            if (config.IncludeResources)
            {
                foreach (var path in AssetDatabase.GetAllAssetPaths())
                {
                    if (path.StartsWith("Assets/") && path.Contains(RESOURCES_FOLDER) && !path.Contains(EDITOR_FOLDER) && !AssetDatabase.IsValidFolder(path))
                        roots.Add(path);
                }
            }

            if (config.IncludeAddressables)
                CollectAddressables(roots);

            AddPipeline(roots, GraphicsSettings.defaultRenderPipeline);
            for (int i = 0; i < QualitySettings.names.Length; i++)
                AddPipeline(roots, QualitySettings.GetRenderPipelineAssetAt(i));

            return AssetDatabase.GetDependencies(roots.ToArray(), true)
                .Where(p => p.StartsWith("Assets/") && !p.Contains(EDITOR_FOLDER) && !IsExcluded(p, config.ExcludedFolders))
                .Distinct()
                .OrderBy(p => p)
                .ToList();
        }

        #endregion

        #region Private

        private static void CollectAddressables(HashSet<string> roots)
        {
            foreach (var guid in AssetDatabase.FindAssets("t:AddressableAssetGroup"))
            {
                var groupPath = AssetDatabase.GUIDToAssetPath(guid);
                if (string.IsNullOrEmpty(groupPath) || !File.Exists(groupPath))
                    continue;

                foreach (Match match in GUID_REGEX.Matches(File.ReadAllText(groupPath)))
                {
                    var entryPath = AssetDatabase.GUIDToAssetPath(match.Groups[1].Value);
                    if (!string.IsNullOrEmpty(entryPath) && !AssetDatabase.IsValidFolder(entryPath))
                        roots.Add(entryPath);
                }
            }
        }

        private static void AddPipeline(HashSet<string> roots, RenderPipelineAsset pipeline)
        {
            if (pipeline == null)
                return;

            var path = AssetDatabase.GetAssetPath(pipeline);
            if (!string.IsNullOrEmpty(path))
                roots.Add(path);
        }

        private static bool IsExcluded(string path, IReadOnlyList<string> excludedFolders)
        {
            foreach (var folder in excludedFolders)
            {
                if (string.IsNullOrEmpty(folder))
                    continue;

                var normalized = folder.Replace('\\', '/').TrimEnd('/') + "/";
                if (path.StartsWith(normalized, StringComparison.OrdinalIgnoreCase))
                    return true;
            }

            return false;
        }

        #endregion
    }
}
