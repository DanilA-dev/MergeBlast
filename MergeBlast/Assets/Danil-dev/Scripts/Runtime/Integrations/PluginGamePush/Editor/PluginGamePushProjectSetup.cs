#if UNITY_EDITOR && D_DEV_GAMEPUSH
using System.Collections.Generic;
using System.IO;
using D_Dev.SaveSystem.Services;
using D_Dev.CustomEventManager;
using D_Dev.SdkIntegration.Editor;
using UnityEditor;
using UnityEngine;
using UnityEngine.Localization.Settings;

namespace D_Dev.PluginGamePush.Editor
{
    [InitializeOnLoad]
    public static class PluginGamePushProjectSetup
    {
        #region Fields

        private const string LOCALIZATION_SETTINGS_CONFIG = "com.unity.localization.settings";
        private const string INIT_SCENE_PATH = "Assets/Plugins/GamePush/InitScene/AwaitInit.unity";
        private const string WEBGL_TEMPLATE = "PROJECT:GamePush";
        private const string WEBGL_TEMPLATE_PATH = "Assets/WebGLTemplates/GamePush";
        private const string LOG_PREFIX = "[PluginGamePush]";

        #endregion

        #region Constructors

        static PluginGamePushProjectSetup() => EditorApplication.delayCall += SetupLocalization;

        #endregion

        #region Public

        [MenuItem("Tools/D_Dev/SDK/GamePush/Setup Localization")]
        public static void SetupLocalization()
        {
            if (!EditorBuildSettings.TryGetConfigObject(LOCALIZATION_SETTINGS_CONFIG, out LocalizationSettings settings) || settings == null)
                return;

            var selectors = settings.GetStartupLocaleSelectors();
            if (selectors.Count > 0 && selectors[0] is GamePushStartupLocaleSelector)
                return;

            selectors.RemoveAll(s => s is GamePushStartupLocaleSelector);
            selectors.Insert(0, new GamePushStartupLocaleSelector());

            EditorUtility.SetDirty(settings);
            AssetDatabase.SaveAssetIfDirty(settings);
            Debug.Log($"{LOG_PREFIX} Added {nameof(GamePushStartupLocaleSelector)} as the first startup locale selector");
        }

        [MenuItem("Tools/D_Dev/SDK/GamePush/Setup Services In Open Scenes")]
        public static void SetupServices()
        {
            foreach (var service in SdkProjectSetupUtility.FindInOpenScenes<AdsService.AdsService>())
                SdkProjectSetupUtility.EnsureFirstModule<GamePushAdsModule>(service, "_adsModules", LOG_PREFIX);

            foreach (var service in SdkProjectSetupUtility.FindInOpenScenes<IAPService.IAPService>())
                SdkProjectSetupUtility.EnsureFirstModule<GamePushIAPModule>(service, "_modules", LOG_PREFIX);

            foreach (var service in SdkProjectSetupUtility.FindInOpenScenes<GlobalSaveService>())
                SdkProjectSetupUtility.EnsureReference<GamePushSaveConfig>(service, "_saveConfig", LOG_PREFIX);
        }

        [MenuItem("Tools/D_Dev/SDK/GamePush/Setup Handler In Active Scene")]
        public static void SetupHandler()
        {
            var handler = SdkProjectSetupUtility.EnsureSceneObject<GamePushHandler>(LOG_PREFIX);
            if (handler == null)
                return;

            SdkProjectSetupUtility.EnsureComponent<GamePushSoundsHandler>(handler.gameObject, LOG_PREFIX);
            SdkProjectSetupUtility.EnsureEventCalls(handler, LOG_PREFIX,
                (EventNameConstants.GameplayStart, nameof(GamePushHandler.GameplayStart)),
                (EventNameConstants.GameplayPause, nameof(GamePushHandler.GameplayStop)),
                (EventNameConstants.GameplayUnpause, nameof(GamePushHandler.GameplayResume)));
        }

        [MenuItem("Tools/D_Dev/SDK/GamePush/Setup All")]
        public static void SetupAll()
        {
            SetupLocalization();
            SetupServices();
            SetupHandler();
            SetupBuildSettings();
        }

        [MenuItem("Tools/D_Dev/SDK/GamePush/Setup Build Settings")]
        public static void SetupBuildSettings()
        {
            SetupWebGLTemplate();
            PluginGamePushTemplatePatcher.Patch();
            SetupInitScene();
        }

        #endregion

        #region Private

        private static void SetupWebGLTemplate()
        {
            if (!Directory.Exists(WEBGL_TEMPLATE_PATH))
            {
                Debug.LogWarning($"{LOG_PREFIX} WebGL template not found: {WEBGL_TEMPLATE_PATH}");
                return;
            }

            if (PlayerSettings.WebGL.template == WEBGL_TEMPLATE)
                return;

            PlayerSettings.WebGL.template = WEBGL_TEMPLATE;
            Debug.Log($"{LOG_PREFIX} WebGL template set to {WEBGL_TEMPLATE}");
        }

        private static void SetupInitScene()
        {
            if (!File.Exists(INIT_SCENE_PATH))
            {
                Debug.LogWarning($"{LOG_PREFIX} Init scene not found: {INIT_SCENE_PATH}");
                return;
            }

            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            var index = scenes.FindIndex(s => s.path == INIT_SCENE_PATH);
            if (index == 0 && scenes[0].enabled)
                return;

            if (index >= 0)
                scenes.RemoveAt(index);

            scenes.Insert(0, new EditorBuildSettingsScene(INIT_SCENE_PATH, true));
            EditorBuildSettings.scenes = scenes.ToArray();
            Debug.Log($"{LOG_PREFIX} Init scene set as build index 0");
        }

        #endregion
    }
}
#endif
