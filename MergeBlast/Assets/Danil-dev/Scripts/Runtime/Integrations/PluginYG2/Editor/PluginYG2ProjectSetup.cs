#if UNITY_EDITOR && D_DEV_YG2
using D_Dev.CustomEventManager;
using D_Dev.SdkIntegration.Editor;
using UnityEditor;
using UnityEngine;
#if EnvirData_yg
using UnityEngine.Localization.Settings;
#endif
#if Storage_yg
using D_Dev.SaveSystem.Services;
#endif

namespace D_Dev.PluginYG2.Editor
{
    [InitializeOnLoad]
    public static class PluginYG2ProjectSetup
    {
        #region Fields

        private const string LOCALIZATION_SETTINGS_CONFIG = "com.unity.localization.settings";
        private const string LOG_PREFIX = "[PluginYG2]";

        #endregion

        #region Constructors

        static PluginYG2ProjectSetup() => EditorApplication.delayCall += SetupLocalization;

        #endregion

        #region Public

        [MenuItem("Tools/D_Dev/SDK/YG/Setup Localization")]
        public static void SetupLocalization()
        {
#if EnvirData_yg
            if (!EditorBuildSettings.TryGetConfigObject(LOCALIZATION_SETTINGS_CONFIG, out LocalizationSettings settings) || settings == null)
                return;

            var selectors = settings.GetStartupLocaleSelectors();
            if (selectors.Count > 0 && selectors[0] is YG2StartupLocaleSelector)
                return;

            selectors.RemoveAll(s => s is YG2StartupLocaleSelector);
            selectors.Insert(0, new YG2StartupLocaleSelector());

            EditorUtility.SetDirty(settings);
            AssetDatabase.SaveAssetIfDirty(settings);
            Debug.Log($"{LOG_PREFIX} Added {nameof(YG2StartupLocaleSelector)} as the first startup locale selector");
#endif
        }

        [MenuItem("Tools/D_Dev/SDK/YG/Setup Services In Open Scenes")]
        public static void SetupServices()
        {
#if RewardedAdv_yg
            foreach (var service in SdkProjectSetupUtility.FindInOpenScenes<AdsService.AdsService>())
                SdkProjectSetupUtility.EnsureFirstModule<YG2AdsModule>(service, "_adsModules", LOG_PREFIX);
#endif
#if Payments_yg
            foreach (var service in SdkProjectSetupUtility.FindInOpenScenes<IAPService.IAPService>())
                SdkProjectSetupUtility.EnsureFirstModule<YG2IAPModule>(service, "_modules", LOG_PREFIX);
#endif
#if Leaderboards_yg
            foreach (var service in SdkProjectSetupUtility.FindInOpenScenes<LeaderboardService.LeaderboardService>())
                SdkProjectSetupUtility.EnsureFirstModule<YG2LeaderboardModule>(service, "_modules", LOG_PREFIX);
#endif
#if Storage_yg
            foreach (var service in SdkProjectSetupUtility.FindInOpenScenes<GlobalSaveService>())
                SdkProjectSetupUtility.EnsureReference<YG2SaveConfig>(service, "_saveConfig", LOG_PREFIX);
#endif
        }

        [MenuItem("Tools/D_Dev/SDK/YG/Setup Handler In Active Scene")]
        public static void SetupHandler()
        {
            var handler = SdkProjectSetupUtility.EnsureSceneObject<YG2Handler>(LOG_PREFIX);
            if (handler == null)
                return;

            SdkProjectSetupUtility.EnsureEventCalls(handler, LOG_PREFIX,
                (EventNameConstants.GameplayStart, nameof(YG2Handler.GameplayStart)),
                (EventNameConstants.GameplayPause, nameof(YG2Handler.GameplayStop)),
                (EventNameConstants.GameplayUnpause, nameof(YG2Handler.GameplayResume)));
        }

        [MenuItem("Tools/D_Dev/SDK/YG/Setup All")]
        public static void SetupAll()
        {
            SetupLocalization();
            SetupServices();
            SetupHandler();
        }

        #endregion
    }
}
#endif
