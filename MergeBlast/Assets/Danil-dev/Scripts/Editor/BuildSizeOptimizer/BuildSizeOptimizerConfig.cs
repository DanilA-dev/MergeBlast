using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace D_Dev.BuildSizeOptimizer
{
    [CreateAssetMenu(menuName = "D-Dev/Build Size Optimizer Config", fileName = "BuildSizeOptimizerConfig")]
    public class BuildSizeOptimizerConfig : ScriptableObject
    {
        #region Fields

        [SerializeField] private string _platform = "WebGL";
        [SerializeField] private bool _includeResources = true;
        [SerializeField] private bool _includeAddressables = true;
        [SerializeField] private List<string> _excludedFolders = new();
        [SerializeField] private bool _enableMipStripping = true;
        [SerializeField] private bool _enableOptimizeMeshData = true;
        [SerializeField] private bool _enableOdinEditorOnlyMode = true;
        [SerializeField] private ManagedStrippingLevel _managedStrippingLevel = ManagedStrippingLevel.High;

        [SerializeField] private List<SpriteAtlasRule> _spriteAtlasRules = new();

        [SerializeField] private List<TextureRule> _textureRules = new()
        {
            new TextureRule { Name = "Normal Maps", TypeFilter = TextureTypeFilter.NormalMap, MaxSize = 512, CrunchQuality = 50 },
            new TextureRule { Name = "Sprites", TypeFilter = TextureTypeFilter.Sprite, MaxSize = 2048, CrunchQuality = 80 },
            new TextureRule { Name = "Default", TypeFilter = TextureTypeFilter.Any, MaxSize = 1024, CrunchQuality = 50 }
        };

        [SerializeField] private List<AudioRule> _audioRules = new()
        {
            new AudioRule { Name = "All Audio" }
        };

        [SerializeField] private List<ModelRule> _modelRules = new()
        {
            new ModelRule { Name = "All Models" }
        };

        #endregion

        #region Properties

        public string Platform => _platform;
        public bool IncludeResources => _includeResources;
        public bool IncludeAddressables => _includeAddressables;
        public IReadOnlyList<string> ExcludedFolders => _excludedFolders;
        public bool EnableMipStripping => _enableMipStripping;
        public bool EnableOptimizeMeshData => _enableOptimizeMeshData;
        public bool EnableOdinEditorOnlyMode => _enableOdinEditorOnlyMode;
        public ManagedStrippingLevel ManagedStrippingLevel => _managedStrippingLevel;
        public IReadOnlyList<SpriteAtlasRule> SpriteAtlasRules => _spriteAtlasRules;
        public IReadOnlyList<TextureRule> TextureRules => _textureRules;
        public IReadOnlyList<AudioRule> AudioRules => _audioRules;
        public IReadOnlyList<ModelRule> ModelRules => _modelRules;

        #endregion
    }
}
