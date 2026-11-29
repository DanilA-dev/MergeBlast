#if D_DEV_PLAYGAMA_BRIDGE && UNITY_WEBGL
using Playgama;
using Playgama.Modules.Platform;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.Events;

namespace D_Dev.PluginPlaygamaBridge
{
    public class PlaygamaBridgeHandler : MonoBehaviour
    {
        #region Fields

        [Title("Settings")]
        [SerializeField] private bool _callGameReadyOnStart = true;
        [SerializeField] private bool _pauseTimeOnPlatformPause = true;

        [FoldoutGroup("Events")]
        [SerializeField] private UnityEvent _onPaused;
        [FoldoutGroup("Events")]
        [SerializeField] private UnityEvent _onResumed;

        private bool _isGameReadySent;
        private bool _isGameplayStarted;
        private bool _isGameplayActive;

        #endregion

        #region Monobehaviour

        private void OnEnable() => Bridge.platform.pauseStateChanged += OnPauseStateChanged;

        private void OnDisable()
        {
            if (Bridge.instance != null)
                Bridge.platform.pauseStateChanged -= OnPauseStateChanged;

            TimeScaleManager.TimeScaleManager.RemovePause(this);
        }

        private void Start()
        {
            if (_callGameReadyOnStart)
                CallGameReady();
        }

        #endregion

        #region Public

        public void CallGameReady()
        {
            if (_isGameReadySent)
                return;

            _isGameReadySent = true;
            Bridge.platform.SendMessage(PlatformMessage.GameReady);
        }

        public void GameplayStart()
        {
            _isGameplayStarted = true;
            SetGameplayActive(true, PlatformMessage.LevelStarted);
        }

        public void GameplayResume()
        {
            if (_isGameplayStarted)
                SetGameplayActive(true, PlatformMessage.LevelResumed);
        }

        public void GameplayStop() => SetGameplayActive(false, PlatformMessage.LevelPaused);

        #endregion

        #region Private

        private void SetGameplayActive(bool isActive, PlatformMessage message)
        {
            if (_isGameplayActive == isActive)
                return;

            _isGameplayActive = isActive;
            Bridge.platform.SendMessage(message);
        }

        #endregion

        #region Listeners

        private void OnPauseStateChanged(bool isPaused)
        {
            if (isPaused)
            {
                if (_pauseTimeOnPlatformPause)
                    TimeScaleManager.TimeScaleManager.AddPause(this);

                _onPaused?.Invoke();
                return;
            }

            TimeScaleManager.TimeScaleManager.RemovePause(this);
            _onResumed?.Invoke();
        }

        #endregion
    }
}
#endif
