#if UNITY_EDITOR && D_DEV_YANDEX_MOBILE_ADS
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace D_Dev.PluginYandexMobileAds.Editor
{
    public static class PluginYandexMobileAdsProjectSetup
    {
        #region Fields

        private const string LOG_PREFIX = "[PluginYandexMobileAds]";

        #endregion

        #region Public

        [MenuItem("Tools/D_Dev/SDK/Yandex Mobile Ads/Setup Services In Open Scenes")]
        public static void SetupServices()
        {
            foreach (var service in Object.FindObjectsByType<AdsService.AdsService>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                EnsureFirstModule<YandexMobileAdsModule>(service, "_adsModules");
        }

        #endregion

        #region Private

        private static void EnsureFirstModule<T>(Object target, string propertyName) where T : new()
        {
            var serializedObject = new SerializedObject(target);
            var list = serializedObject.FindProperty(propertyName);
            if (list == null || !list.isArray)
                return;

            for (var i = 0; i < list.arraySize; i++)
            {
                if (list.GetArrayElementAtIndex(i).managedReferenceValue is T)
                    return;
            }

            list.InsertArrayElementAtIndex(0);
            list.GetArrayElementAtIndex(0).managedReferenceValue = new T();
            serializedObject.ApplyModifiedProperties();

            if (target is Component component)
                EditorSceneManager.MarkSceneDirty(component.gameObject.scene);

            Debug.Log($"{LOG_PREFIX} {target.GetType().Name} on {target.name}: added {typeof(T).Name}", target);
        }

        #endregion
    }
}
#endif
