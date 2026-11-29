using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.PackageManager;
using PackageInfo = UnityEditor.PackageManager.PackageInfo;

namespace D_Dev.PluginPlaygamaBridge.Editor
{
    [InitializeOnLoad]
    public static class PluginPlaygamaBridgeDefineManager
    {
        #region Fields

        public const string DEFINE = "D_DEV_PLAYGAMA_BRIDGE";

        private const string PACKAGE_NAME = "com.playgama.bridge";

        private static readonly NamedBuildTarget[] _targets =
        {
            NamedBuildTarget.WebGL
        };

        #endregion

        #region Constructors

        static PluginPlaygamaBridgeDefineManager()
        {
            EditorApplication.delayCall += Refresh;
            Events.registeredPackages += OnRegisteredPackages;
        }

        #endregion

        #region Public

        [MenuItem("Tools/D_Dev/SDK/Playgama Bridge/Refresh Define")]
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
                UnityEngine.Debug.Log($"[PluginPlaygamaBridge] {(isInstalled ? "Added" : "Removed")} {DEFINE} for {target.TargetName}");
            }
        }

        #endregion

        #region Private

        private static bool IsPluginInstalled() => PackageInfo.FindForAssetPath($"Packages/{PACKAGE_NAME}") != null;

        #endregion

        #region Listeners

        private static void OnRegisteredPackages(PackageRegistrationEventArgs args)
        {
            if (args.added.Concat(args.removed).Concat(args.changedTo).Any(p => p.name == PACKAGE_NAME))
                Refresh();
        }

        #endregion
    }
}
