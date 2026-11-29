#if D_DEV_GAMEPUSH
using System;
using D_Dev.LocalizationSystem;

namespace D_Dev.PluginGamePush
{
    [Serializable]
    public class GamePushStartupLocaleSelector : AutoAssignerStartupLocaleSelector<GamePushLocaleAutoAssigner> { }
}
#endif
