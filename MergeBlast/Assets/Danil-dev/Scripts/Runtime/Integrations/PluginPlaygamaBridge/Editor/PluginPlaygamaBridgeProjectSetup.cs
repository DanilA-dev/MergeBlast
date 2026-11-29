#if UNITY_EDITOR && D_DEV_PLAYGAMA_BRIDGE && UNITY_WEBGL
using System.IO;
using D_Dev.SaveSystem.Services;
using D_Dev.CustomEventManager;
using D_Dev.SdkIntegration.Editor;
using UnityEditor;
using UnityEngine;
using UnityEngine.Localization.Settings;

namespace D_Dev.PluginPlaygamaBridge.Editor
{
    [InitializeOnLoad]
    public static class PluginPlaygamaBridgeProjectSetup
    {
        #region Fields

        private const string LOCALIZATION_SETTINGS_CONFIG = "com.unity.localization.settings";
        private const string WEBGL_TEMPLATE = "PROJECT:Bridge";
        private const string WEBGL_TEMPLATE_PATH = "Assets/WebGLTemplates/Bridge";
        private const string LOG_PREFIX = "[PluginPlaygamaBridge]";

        #endregion

        #region Constructors

        static PluginPlaygamaBridgeProjectSetup() => EditorApplication.delayCall += SetupLocalization;

        #endregion

        #region Public

        [MenuItem("Tools/D_Dev/SDK/Playgama Bridge/Setup Localization")]
        public static void SetupLocalization()
        {
            if (!EditorBuildSettings.TryGetConfigObject(LOCALIZATION_SETTINGS_CONFIG, out LocalizationSettings settings) || settings == null)
                return;

            var selectors = settings.GetStartupLocaleSelectors();
            if (selectors.Count > 0 && selectors[0] is PlaygamaBridgeStartupLocaleSelector)
                return;

            selectors.RemoveAll(s => s is PlaygamaBridgeStartupLocaleSelector);
            selectors.Insert(0, new PlaygamaBridgeStartupLocaleSelector());

            EditorUtility.SetDirty(settings);
            AssetDatabase.SaveAssetIfDirty(settings);
            Debug.Log($"{LOG_PREFIX} Added {nameof(PlaygamaBridgeStartupLocaleSelector)} as the first startup locale selector");
        }

        [MenuItem("Tools/D_Dev/SDK/Playgama Bridge/Setup Services In Open Scenes")]
        public static void SetupServices()
        {
            foreach (var service in SdkProjectSetupUtility.FindInOpenScenes<AdsService.AdsService>())
                SdkProjectSetupUtility.EnsureFirstModule<PlaygamaBridgeAdsModule>(service, "_adsModules", LOG_PREFIX);

            foreach (var service in SdkProjectSetupUtility.FindInOpenScenes<IAPService.IAPService>())
                SdkProjectSetupUtility.EnsureFirstModule<PlaygamaBridgeIAPModule>(service, "_modules", LOG_PREFIX);

            foreach (var service in SdkProjectSetupUtility.FindInOpenScenes<GlobalSaveService>())
                SdkProjectSetupUtility.EnsureReference<PlaygamaBridgeSaveConfig>(service, "_saveConfig", LOG_PREFIX);
        }

        [MenuItem("Tools/D_Dev/SDK/Playgama Bridge/Setup Handler In Active Scene")]
        public static void SetupHandler()
        {
            var handler = SdkProjectSetupUtility.EnsureSceneObject<PlaygamaBridgeHandler>(LOG_PREFIX);
            if (handler == null)
                return;

            SdkProjectSetupUtility.EnsureComponent<PlaygamaBridgeSoundsHandler>(handler.gameObject, LOG_PREFIX);
            SdkProjectSetupUtility.EnsureEventCalls(handler, LOG_PREFIX,
                (EventNameConstants.GameplayStart, nameof(PlaygamaBridgeHandler.GameplayStart)),
                (EventNameConstants.GameplayPause, nameof(PlaygamaBridgeHandler.GameplayStop)),
                (EventNameConstants.GameplayUnpause, nameof(PlaygamaBridgeHandler.GameplayResume)));
        }

        [MenuItem("Tools/D_Dev/SDK/Playgama Bridge/Setup All")]
        public static void SetupAll()
        {
            SetupLocalization();
            SetupServices();
            SetupHandler();
            SetupBuildSettings();
        }

        [MenuItem("Tools/D_Dev/SDK/Playgama Bridge/Setup Build Settings")]
        public static void SetupBuildSettings()
        {
            SetupWebGLTemplate();
            PluginPlaygamaBridgeTemplatePatcher.Patch();
        }

        #endregion

        #region Private

        private static void SetupWebGLTemplate()
        {
            if (!Directory.Exists(WEBGL_TEMPLATE_PATH))
            {
                Debug.LogWarning($"{LOG_PREFIX} WebGL template not found: {WEBGL_TEMPLATE_PATH}. Use Playgama/Install Template Files first");
                return;
            }

            if (PlayerSettings.WebGL.template == WEBGL_TEMPLATE)
                return;

            PlayerSettings.WebGL.template = WEBGL_TEMPLATE;
            Debug.Log($"{LOG_PREFIX} WebGL template set to {WEBGL_TEMPLATE}");
        }

        #endregion
    }
}
#endif
