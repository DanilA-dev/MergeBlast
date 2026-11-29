using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace D_Dev.AnimatorView
{
    public abstract class BaseClipEventHandler : MonoBehaviour
    {
        #region Classes

        [System.Serializable]
        public class ClipTimeEvent
        {
            [Range(0f, 1f)]
            public float NormalizedTime = 0.5f;
            public UnityEvent OnTrigger = new();
        }

        [System.Serializable]
        public class ClipEvent
        {
            public AnimationClip Clip;
            public List<ClipTimeEvent> TimeEvents = new();
        }

        private struct TrackedEvent
        {
            public AnimationClip Clip;
            public ClipTimeEvent TimeEvent;
            public float NormalizedTime;
            public float PreviousNormalizedTime;
            public int InstanceKey;
            public bool HasInstance;
            public bool WasProcessedThisFrame;
        }

        #endregion

        #region Fields

        [SerializeField] protected List<ClipEvent> _animationEvents;

        private readonly List<TrackedEvent> _trackedEvents = new();

        #endregion

        #region Events

        public event System.Action<AnimationClip> OnClipFinished;

        #endregion

        #region Properties

        protected abstract bool CanProcess { get; }

        #endregion

        #region Monobehaviour

        protected virtual void Awake()
        {
            InitializeTrackedEvents();
        }

        private void LateUpdate()
        {
            if (!CanProcess)
                return;

            BeginFrame();
            ProcessActiveClips();
            EndFrame();
        }

        protected virtual void OnValidate()
        {
            InitializeTrackedEvents();
        }

        #endregion

        #region Public

        public ClipTimeEvent AddEvent(AnimationClip clip, float normalizedTime, UnityAction action)
        {
            if (clip == null)
                return null;

            var clipEvent = _animationEvents?.Find(ce => ce.Clip == clip);

            if (clipEvent == null)
            {
                clipEvent = new ClipEvent
                {
                    Clip = clip,
                    TimeEvents = new List<ClipTimeEvent>()
                };
                _animationEvents ??= new List<ClipEvent>();
                _animationEvents.Add(clipEvent);
            }

            var timeEvent = new ClipTimeEvent
            {
                NormalizedTime = normalizedTime
            };
            timeEvent.OnTrigger.AddListener(action);
            clipEvent.TimeEvents.Add(timeEvent);

            InitializeTrackedEvents();
            return timeEvent;
        }

        public void RemoveEvent(AnimationClip clip, ClipTimeEvent timeEvent)
        {
            if (clip == null || timeEvent == null || _animationEvents == null)
                return;

            var clipEvent = _animationEvents.Find(ce => ce.Clip == clip);
            if (clipEvent?.TimeEvents == null || !clipEvent.TimeEvents.Remove(timeEvent))
                return;

            timeEvent.OnTrigger?.RemoveAllListeners();

            if (clipEvent.TimeEvents.Count == 0)
                _animationEvents.Remove(clipEvent);

            InitializeTrackedEvents();
        }

        public void ClearEvents()
        {
            _animationEvents?.Clear();
            InitializeTrackedEvents();
        }

        #endregion

        #region Protected

        protected abstract void ProcessActiveClips();

        protected void ResetTracking() => InitializeTrackedEvents();

        protected void RaiseClipFinished(AnimationClip clip)
        {
            if (clip != null)
                OnClipFinished?.Invoke(clip);
        }

        protected void ProcessClip(AnimationClip clip, int instanceKey, float normalizedTime)
        {
            for (int i = 0; i < _trackedEvents.Count; i++)
            {
                var trackedEvent = _trackedEvents[i];

                if (trackedEvent.Clip != clip || trackedEvent.WasProcessedThisFrame)
                    continue;

                if (!trackedEvent.HasInstance || trackedEvent.InstanceKey != instanceKey)
                {
                    trackedEvent.InstanceKey = instanceKey;
                    trackedEvent.HasInstance = true;
                    trackedEvent.PreviousNormalizedTime = -1f;
                }

                float eventTime = trackedEvent.NormalizedTime;
                float prevTime = trackedEvent.PreviousNormalizedTime;

                bool shouldTrigger = false;
                if (prevTime >= 0f)
                {
                    shouldTrigger = normalizedTime >= prevTime
                        ? prevTime < eventTime && eventTime <= normalizedTime
                        : eventTime > prevTime || eventTime <= normalizedTime;
                }

                if (shouldTrigger)
                    trackedEvent.TimeEvent?.OnTrigger?.Invoke();

                trackedEvent.PreviousNormalizedTime = normalizedTime;
                trackedEvent.WasProcessedThisFrame = true;
                _trackedEvents[i] = trackedEvent;
            }
        }

        #endregion

        #region Private

        private void InitializeTrackedEvents()
        {
            _trackedEvents.Clear();

            if (_animationEvents == null)
                return;

            foreach (var clipEvent in _animationEvents)
            {
                if (clipEvent?.Clip == null || clipEvent.TimeEvents == null)
                    continue;

                foreach (var timeEvent in clipEvent.TimeEvents)
                {
                    if (timeEvent == null)
                        continue;

                    _trackedEvents.Add(new TrackedEvent
                    {
                        Clip = clipEvent.Clip,
                        TimeEvent = timeEvent,
                        NormalizedTime = Mathf.Clamp01(timeEvent.NormalizedTime),
                        PreviousNormalizedTime = -1f
                    });
                }
            }
        }

        private void BeginFrame()
        {
            for (int i = 0; i < _trackedEvents.Count; i++)
            {
                var trackedEvent = _trackedEvents[i];
                trackedEvent.WasProcessedThisFrame = false;
                _trackedEvents[i] = trackedEvent;
            }
        }

        private void EndFrame()
        {
            for (int i = 0; i < _trackedEvents.Count; i++)
            {
                var trackedEvent = _trackedEvents[i];
                if (trackedEvent.WasProcessedThisFrame)
                    continue;

                trackedEvent.PreviousNormalizedTime = -1f;
                trackedEvent.HasInstance = false;
                _trackedEvents[i] = trackedEvent;
            }
        }

        #endregion
    }
}
