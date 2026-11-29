using System.Collections.Generic;
using D_Dev.AnimatorView.AnimationPlayableHandler;

namespace D_Dev.AnimatorView.Extensions
{
    public class AnimationPlayableMixerStatePlayer : BaseAnimationStatePlayer<AnimationPlayableClipConfig, AnimationClipPlayableMixer>
    {
        #region Fields

        private readonly List<AnimationPlayableClipConfig> _toFadeOut = new();

        #endregion

        #region Overrides

        protected override void OnPlay(AnimationPlayableClipConfig config)
        {
            FadeOutHigherStateLayers(config);
            _player.Play(config);
        }

        protected override void OnOverrideReplaced(string stateName, AnimationPlayableClipConfig previous,
            AnimationPlayableClipConfig next)
        {
            if (_player != null)
                _player.FadeOut(previous, next != null ? next.CrossFadeTime : previous.CrossFadeTime);
        }

        #endregion

        #region Private

        private void FadeOutHigherStateLayers(AnimationPlayableClipConfig config)
        {
            _toFadeOut.Clear();

            foreach (var pair in _player.GetActivePlayables())
            {
                var active = pair.Value.ClipConfig;
                if (active != null && active != config && active.Layer > config.Layer && IsOwnConfig(active))
                    _toFadeOut.Add(active);
            }

            foreach (var active in _toFadeOut)
                _player.FadeOut(active, config.CrossFadeTime);
        }

        #endregion
    }
}
