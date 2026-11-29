using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;

namespace D_Dev.PluginYandexMobileAds.Editor
{
    [InitializeOnLoad]
    public static class PluginYandexMobileAdsDefineManager
    {
        #region Fields

        public const string DEFINE = "D_DEV_YANDEX_MOBILE_ADS";

        private const string PLUGIN_FOLDER = "/YandexMobileAds/";
        private const string MARKER_SCRIPT_NAME = "YandexAds";

        private static readonly NamedBuildTarget[] _targets =
        {
            NamedBuildTarget.Standalone,
            NamedBuildTarget.WebGL,
            NamedBuildTarget.Android,
            NamedBuildTarget.iOS
        };

        #endregion

        #region Constructors

        static PluginYandexMobileAdsDefineManager() => EditorApplication.delayCall += Refresh;

        #endregion

        #region Public

        [MenuItem("Tools/D_Dev/SDK/Yandex Mobile Ads/Refresh Define")]
        public static void Refresh()
        {
            var isInstalled = IsPluginInstalled();

            foreach (var target in _targets)
            {
                var defines = PlayerSettings.GetScriptingDefineSymbols(target)
                    .Split(';')
                    .Where(d => !string.IsNullOrWhiteSpace(d))
                    .ToList();

                var hasDefine = defines.Contains(DEFINE);
                if (hasDefine == isInstalled)
                    continue;

                if (isInstalled)
                    defines.Add(DEFINE);
                else
                    defines.Remove(DEFINE);

                PlayerSettings.SetScriptingDefineSymbols(target, string.Join(";", defines));
                UnityEngine.Debug.Log($"[PluginYandexMobileAds] {(isInstalled ? "Added" : "Removed")} {DEFINE} for {target.TargetName}");
            }
        }

        #endregion

        #region Private

        private static bool IsPluginInstalled()
        {
            foreach (var guid in AssetDatabase.FindAssets($"{MARKER_SCRIPT_NAME} t:MonoScript"))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid).Replace('\\', '/');
                if (Path.GetFileNameWithoutExtension(path) == MARKER_SCRIPT_NAME && path.Contains(PLUGIN_FOLDER))
                    return true;
            }

            return false;
        }

        private static bool IsPluginPath(IEnumerable<string> paths)
            => paths.Any(p => p.Replace('\\', '/').Contains(PLUGIN_FOLDER));

        #endregion

        #region Classes

        private class Postprocessor : AssetPostprocessor
        {
            private static void OnPostprocessAllAssets(string[] importedAssets, string[] deletedAssets,
                string[] movedAssets, string[] movedFromAssetPaths)
            {
                if (IsPluginPath(importedAssets) || IsPluginPath(deletedAssets) ||
                    IsPluginPath(movedAssets) || IsPluginPath(movedFromAssetPaths))
                    Refresh();
            }
        }

        #endregion
    }
}
