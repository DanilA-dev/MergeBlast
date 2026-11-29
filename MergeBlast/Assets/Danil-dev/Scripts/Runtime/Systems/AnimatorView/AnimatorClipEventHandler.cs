using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Playables;

namespace D_Dev.AnimatorView
{
    public class AnimatorClipEventHandler : BaseClipEventHandler
    {
        #region Classes

        private class StateTrack
        {
            public float LastTime;
            public int LastFrame;
            public int Counter;
            public int FinishedCounter = -1;
        }

        #endregion

        #region Fields

        private const int NextStateSalt = 0x5bd1e995;

        [SerializeField] private AnimatorView _animatorView;

        private readonly List<AnimatorClipInfo> _clipInfos = new();
        private readonly Dictionary<int, StateTrack> _stateTracks = new();

        #endregion

        #region Properties

        public AnimatorView AnimatorView
        {
            get => _animatorView;
            set
            {
                if (_animatorView == value)
                    return;

                _animatorView = value;
                _stateTracks.Clear();
                ResetTracking();
            }
        }

        protected override bool CanProcess
        {
            get
            {
                if (_animatorView == null)
                    return false;

                if (_animatorView.RuntimeAnimatorType == RuntimeAnimatorType.RegularAnimator)
                    return _animatorView.Animator != null && _animatorView.Animator.isInitialized;

                return _animatorView.AnimationMixer != null && _animatorView.AnimationMixer.AnimatorPlayable.IsValid();
            }
        }

        private bool IsRegularAnimator => _animatorView.RuntimeAnimatorType == RuntimeAnimatorType.RegularAnimator;

        #endregion

        #region Overrides

        protected override void ProcessActiveClips()
        {
            int layerCount = IsRegularAnimator
                ? _animatorView.Animator.layerCount
                : _animatorView.AnimationMixer.AnimatorPlayable.GetLayerCount();

            for (int layer = 0; layer < layerCount; layer++)
            {
                ProcessState(GetCurrentStateInfo(layer), layer, false);

                if (IsInTransition(layer))
                    ProcessState(GetNextStateInfo(layer), layer, true);
            }
        }

        #endregion

        #region Private

        private void ProcessState(AnimatorStateInfo stateInfo, int layer, bool isNext)
        {
            if (stateInfo.fullPathHash == 0)
                return;

            var track = GetTrack(stateInfo, isNext);
            int instanceKey = stateInfo.fullPathHash ^ (track.Counter * 397) ^ (isNext ? NextStateSalt : 0);
            float time = stateInfo.normalizedTime;
            float normalizedTime = stateInfo.loop ? time - Mathf.Floor(time) : Mathf.Clamp01(time);

            FillClipInfos(layer, isNext);

            foreach (var clipInfo in _clipInfos)
                if (clipInfo.clip != null && clipInfo.weight > 0f)
                    ProcessClip(clipInfo.clip, instanceKey, normalizedTime);

            if (isNext || stateInfo.loop || time < 1f || track.FinishedCounter == track.Counter)
                return;

            track.FinishedCounter = track.Counter;

            foreach (var clipInfo in _clipInfos)
                if (clipInfo.clip != null && clipInfo.weight > 0f)
                    RaiseClipFinished(clipInfo.clip);
        }

        private StateTrack GetTrack(AnimatorStateInfo stateInfo, bool isNext)
        {
            int hash = isNext ? stateInfo.fullPathHash ^ NextStateSalt : stateInfo.fullPathHash;
            float time = stateInfo.normalizedTime;
            int frame = Time.frameCount;

            if (!_stateTracks.TryGetValue(hash, out var track))
            {
                track = new StateTrack { LastTime = time, LastFrame = frame };
                _stateTracks.Add(hash, track);
            }
            else if (track.LastFrame != frame)
            {
                if (track.LastFrame < frame - 1 || time < track.LastTime)
                    track.Counter++;

                track.LastTime = time;
                track.LastFrame = frame;
            }

            return track;
        }

        private AnimatorStateInfo GetCurrentStateInfo(int layer) => IsRegularAnimator
            ? _animatorView.Animator.GetCurrentAnimatorStateInfo(layer)
            : _animatorView.AnimationMixer.AnimatorPlayable.GetCurrentAnimatorStateInfo(layer);

        private AnimatorStateInfo GetNextStateInfo(int layer) => IsRegularAnimator
            ? _animatorView.Animator.GetNextAnimatorStateInfo(layer)
            : _animatorView.AnimationMixer.AnimatorPlayable.GetNextAnimatorStateInfo(layer);

        private bool IsInTransition(int layer) => IsRegularAnimator
            ? _animatorView.Animator.IsInTransition(layer)
            : _animatorView.AnimationMixer.AnimatorPlayable.IsInTransition(layer);

        private void FillClipInfos(int layer, bool isNext)
        {
            _clipInfos.Clear();

            if (IsRegularAnimator)
            {
                if (isNext)
                    _animatorView.Animator.GetNextAnimatorClipInfo(layer, _clipInfos);
                else
                    _animatorView.Animator.GetCurrentAnimatorClipInfo(layer, _clipInfos);
                return;
            }

            if (isNext)
                _animatorView.AnimationMixer.AnimatorPlayable.GetNextAnimatorClipInfo(layer, _clipInfos);
            else
                _animatorView.AnimationMixer.AnimatorPlayable.GetCurrentAnimatorClipInfo(layer, _clipInfos);
        }

        #endregion
    }
}
