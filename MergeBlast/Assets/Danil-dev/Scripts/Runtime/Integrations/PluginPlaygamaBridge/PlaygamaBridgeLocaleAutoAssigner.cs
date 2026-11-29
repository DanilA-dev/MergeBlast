#if D_DEV_PLAYGAMA_BRIDGE && UNITY_WEBGL
using System;
using D_Dev.LocalizationSystem;
using Playgama;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;

namespace D_Dev.PluginPlaygamaBridge
{
    [Serializable]
    public class PlaygamaBridgeLocaleAutoAssigner : ILocaleAutoAssigner
    {
        public Locale GetLocale()
        {
            string languageCode = Bridge.platform.language;
            if (string.IsNullOrEmpty(languageCode))
                return null;

            foreach (Locale availableLocale in LocalizationSettings.AvailableLocales.Locales)
            {
                string localeCode = availableLocale.Identifier.Code;

                if (localeCode.Equals(languageCode, StringComparison.OrdinalIgnoreCase) ||
                    localeCode.Split('-')[0].Equals(languageCode, StringComparison.OrdinalIgnoreCase))
                {
                    return availableLocale;
                }
            }

            return null;
        }
    }
}
#endif
