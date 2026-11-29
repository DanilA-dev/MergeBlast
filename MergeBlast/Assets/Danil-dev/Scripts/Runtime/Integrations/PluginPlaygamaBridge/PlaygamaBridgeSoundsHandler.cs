#if D_DEV_PLAYGAMA_BRIDGE && UNITY_WEBGL
using Playgama;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.Events;

namespace D_Dev.PluginPlaygamaBridge
{
    public class PlaygamaBridgeSoundsHandler : MonoBehaviour
    {
        #region Fields

        [Title("Settings")]
        [SerializeField] private bool _pauseAudioListener = true;

        [FoldoutGroup("Events")]
        [SerializeField] private UnityEvent<bool> _onMuteChanged;

        #endregion

        #region Monobehaviour

        private void OnEnable() => Bridge.platform.audioStateChanged += OnAudioStateChanged;

        private void OnDisable()
        {
            if (Bridge.instance != null)
                Bridge.platform.audioStateChanged -= OnAudioStateChanged;
        }

        private void Start() => OnAudioStateChanged(Bridge.platform.isAudioEnabled);

        #endregion

        #region Listeners

        private void OnAudioStateChanged(bool isEnabled)
        {
            if (_pauseAudioListener)
                AudioListener.pause = !isEnabled;

            _onMuteChanged?.Invoke(!isEnabled);
        }

        #endregion
    }
}
#endif
