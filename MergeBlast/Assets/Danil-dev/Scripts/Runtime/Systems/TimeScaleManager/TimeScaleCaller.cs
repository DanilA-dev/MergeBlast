using System;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.Events;

namespace D_Dev.TimeScaleManager
{
    public class TimeScaleCaller : MonoBehaviour
    {
        #region Fields

        [SerializeField, Min(0f)] private float _timeScale = 0.2f;
        [SerializeField, Min(0f)] private float _duration = 2f;
        [SerializeField, Min(0f)] private float _fadeIn = 0.1f;
        [SerializeField, Min(0f)] private float _fadeOut = 0.4f;
        [FoldoutGroup("Events")]
        [SerializeField] private UnityEvent _onStarted;
        [FoldoutGroup("Events")]
        [SerializeField] private UnityEvent _onFinished;

        #endregion

        #region Public

        public void Call() => Call(null);

        public void Call(Action onComplete)
        {
            var manager = TimeScaleManager.Instance;
            if (manager == null)
            {
                onComplete?.Invoke();
                return;
            }

            _onStarted?.Invoke();
            manager.SetTimeScale(_timeScale, _duration, _fadeIn, _fadeOut, () =>
            {
                _onFinished?.Invoke();
                onComplete?.Invoke();
            });
        }

        #endregion
    }
}
