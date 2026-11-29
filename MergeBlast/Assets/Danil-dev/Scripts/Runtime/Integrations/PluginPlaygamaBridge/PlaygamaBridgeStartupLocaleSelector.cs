#if D_DEV_PLAYGAMA_BRIDGE && UNITY_WEBGL
using System;
using D_Dev.LocalizationSystem;

namespace D_Dev.PluginPlaygamaBridge
{
    [Serializable]
    public class PlaygamaBridgeStartupLocaleSelector : AutoAssignerStartupLocaleSelector<PlaygamaBridgeLocaleAutoAssigner> { }
}
#endif
