using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace D_Dev.BuildSizeOptimizer
{
    public enum TextureTypeFilter
    {
        Any,
        Default,
        Sprite,
        NormalMap
    }

    public enum AudioSampleRate
    {
        Preserve = 0,
        Hz22050 = 22050,
        Hz32000 = 32000,
        Hz44100 = 44100
    }

    [Serializable]
    public abstract class BuildSizeRule
    {
        #region Fields

        public string Name;
        public List<string> Folders = new();

        #endregion

        #region Public

        public bool MatchesPath(string path)
        {
            if (Folders == null || Folders.Count == 0)
                return true;

            foreach (var folder in Folders)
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

    [Serializable]
    public class TextureRule : BuildSizeRule
    {
        #region Fields

        public TextureTypeFilter TypeFilter = TextureTypeFilter.Any;
        public int MaxSize = 1024;
        public TextureImporterCompression Compression = TextureImporterCompression.Compressed;
        public bool UseCrunch = true;
        [Range(0, 100)] public int CrunchQuality = 50;
        public bool ScaleNonPowerOfTwo = true;

        #endregion

        #region Public

        public bool MatchesType(TextureImporterType type) => TypeFilter switch
        {
            TextureTypeFilter.Default => type == TextureImporterType.Default,
            TextureTypeFilter.Sprite => type == TextureImporterType.Sprite,
            TextureTypeFilter.NormalMap => type == TextureImporterType.NormalMap,
            _ => true
        };

        #endregion
    }

    [Serializable]
    public class AudioRule : BuildSizeRule
    {
        #region Fields

        public bool ForceMono = true;
        [Range(0.01f, 1f)] public float Quality = 0.35f;
        public AudioSampleRate SampleRate = AudioSampleRate.Hz32000;

        #endregion
    }

    [Serializable]
    public class ModelRule : BuildSizeRule
    {
        #region Fields

        public ModelImporterMeshCompression MeshCompression = ModelImporterMeshCompression.Medium;
        public ModelImporterAnimationCompression AnimationCompression = ModelImporterAnimationCompression.Optimal;

        #endregion
    }

    [Serializable]
    public class SpriteAtlasRule : BuildSizeRule
    {
        #region Fields

        public string OutputPath = "Assets/Atlases/UI.spriteatlasv2";
        public int MaxSpriteSide = 1024;
        public int AtlasMaxSize = 2048;
        public int Padding = 4;
        public bool UseCrunch = true;
        [Range(0, 100)] public int CrunchQuality = 80;

        #endregion
    }
}
