using System;
using System.Collections;
using System.Collections.Generic;
using D_Dev.Singleton;
using UnityEngine;

namespace D_Dev.TimeScaleManager
{
    public class TimeScaleManager : BaseSingleton<TimeScaleManager>
    {
        #region Fields

        [SerializeField] private bool _scalePhysics = true;

        private static readonly HashSet<object> _pauseOwners = new();
        private static float _requestedTimeScale = 1f;

        private float _previousTimeScale = 1f;
        private float _defaultFixedDeltaTime;
        private Coroutine _temporaryRoutine;
        private Action _onTemporaryComplete;
        public event Action<float> OnTimeScaleChanged;

        #endregion

        #region Monobehaviour

        protected override void Awake()
        {
            base.Awake();
            _defaultFixedDeltaTime = Time.fixedDeltaTime;

            if (_instance == this && _pauseOwners.Count == 0)
                _requestedTimeScale = Time.timeScale;
        }

        private void OnDisable()
        {
            if (_instance != this)
                return;

            if (_temporaryRoutine != null)
            {
                StopCoroutine(_temporaryRoutine);
                _temporaryRoutine = null;
                _onTemporaryComplete = null;
                SetTimeScale(_previousTimeScale);
            }

            Time.fixedDeltaTime = _defaultFixedDeltaTime;
        }

        #endregion

        #region Public

        public static void AddPause(object owner)
        {
            if (owner == null)
                return;

            if (_pauseOwners.Count == 0 && _instance == null)
                _requestedTimeScale = Time.timeScale;

            if (_pauseOwners.Add(owner))
                ApplyTimeScale();
        }

        public static void RemovePause(object owner)
        {
            if (owner != null && _pauseOwners.Remove(owner))
                ApplyTimeScale();
        }

        public void SetTimeScale(float value)
        {
            _requestedTimeScale = value;
            ApplyTimeScale();
        }

        public void SetTimeScale(float value, float duration, Action onComplete = null)
        {
            SetTimeScale(value, duration, 0f, 0f, onComplete);
        }

        public void SetTimeScale(float value, float duration, float fadeIn, float fadeOut, Action onComplete = null)
        {
            if (_temporaryRoutine != null)
            {
                StopCoroutine(_temporaryRoutine);
                var interrupted = _onTemporaryComplete;
                _onTemporaryComplete = null;
                interrupted?.Invoke();
            }
            else
                _previousTimeScale = _requestedTimeScale;

            _onTemporaryComplete = onComplete;
            _temporaryRoutine = StartCoroutine(TemporaryRoutine(value, duration, fadeIn, fadeOut));
        }

        public void RestorePrevious()
        {
            SetTimeScale(Instance._previousTimeScale);
        }

        public void Pause()
        {
            Instance._previousTimeScale = _requestedTimeScale;
            SetTimeScale(0f);
        }

        #endregion

        #region Private

        private static void ApplyTimeScale()
        {
            var value = _pauseOwners.Count > 0 ? 0f : _requestedTimeScale;
            if (Mathf.Approximately(Time.timeScale, value))
                return;

            Time.timeScale = value;

            if (_instance != null)
                _instance.OnTimeScaleApplied(value);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _pauseOwners.Clear();
            _requestedTimeScale = 1f;
        }

        private void OnTimeScaleApplied(float value)
        {
            if (_scalePhysics && value > 0f)
                Time.fixedDeltaTime = _defaultFixedDeltaTime * value;

            OnTimeScaleChanged?.Invoke(value);
        }

        private IEnumerator TemporaryRoutine(float value, float duration, float fadeIn, float fadeOut)
        {
            yield return Fade(_requestedTimeScale, value, fadeIn);
            yield return new WaitForSecondsRealtime(duration);
            yield return Fade(value, _previousTimeScale, fadeOut);

            _temporaryRoutine = null;
            var onComplete = _onTemporaryComplete;
            _onTemporaryComplete = null;
            onComplete?.Invoke();
        }

        private IEnumerator Fade(float from, float to, float time)
        {
            var elapsed = 0f;
            while (elapsed < time)
            {
                elapsed += Time.unscaledDeltaTime;
                SetTimeScale(Mathf.Lerp(from, to, Mathf.SmoothStep(0f, 1f, elapsed / time)));
                yield return null;
            }

            SetTimeScale(to);
        }

        #endregion
    }
}
