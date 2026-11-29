using UnityEngine;
using UnityEngine.Playables;

namespace D_Dev.AnimatorView.AnimationPlayableHandler
{
    public class AnimationPlayableEventHandler : BaseClipEventHandler
    {
        #region Fields

        [SerializeField] private AnimationClipPlayableMixer _mixer;

        #endregion

        #region Properties

        public AnimationClipPlayableMixer Mixer
        {
            get => _mixer;
            set
            {
                if (_mixer == value)
                    return;

                UnsubscribeFromMixer();
                _mixer = value;
                ResetTracking();

                if (isActiveAndEnabled)
                    SubscribeToMixer();
            }
        }

        protected override bool CanProcess => _mixer != null;

        #endregion

        #region Monobehaviour

        private void OnEnable() => SubscribeToMixer();

        private void OnDisable() => UnsubscribeFromMixer();

        #endregion

        #region Overrides

        protected override void ProcessActiveClips()
        {
            foreach (var kvp in _mixer.GetActivePlayables())
            {
                var pair = kvp.Value;

                if (!pair.Playable.IsValid())
                    continue;

                var clip = pair.Playable.GetAnimationClip();
                if (clip == null)
                    continue;

                float clipLength = clip.length;
                if (clipLength <= 0)
                    continue;

                float currentTime = (float)pair.Playable.GetTime();
                bool isLooping = pair.ClipConfig != null ? pair.ClipConfig.IsLooping : clip.isLooping;
                float normalizedTime = isLooping
                    ? (currentTime % clipLength) / clipLength
                    : Mathf.Clamp01(currentTime / clipLength);

                ProcessClip(clip, pair.Playable.GetHandle().GetHashCode(), normalizedTime);
            }
        }

        #endregion

        #region Private

        private void SubscribeToMixer()
        {
            if (_mixer != null)
                _mixer.OnAnimationFinished += OnMixerAnimationFinished;
        }

        private void UnsubscribeFromMixer()
        {
            if (_mixer != null)
                _mixer.OnAnimationFinished -= OnMixerAnimationFinished;
        }

        private void OnMixerAnimationFinished(AnimationPlayableClipConfig config, AnimationClip clip) => RaiseClipFinished(clip);

        #endregion
    }
}
