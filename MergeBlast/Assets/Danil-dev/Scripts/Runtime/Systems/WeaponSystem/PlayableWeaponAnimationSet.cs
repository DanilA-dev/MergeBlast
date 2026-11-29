using System.Collections.Generic;
using D_Dev.AnimatorView.AnimationPlayableHandler;
using UnityEngine;

namespace D_Dev.WeaponSystem
{
    [CreateAssetMenu(menuName = "D-Dev/Weapon/PlayableWeaponAnimationSet")]
    public class PlayableWeaponAnimationSet : WeaponAnimationSet<AnimationPlayableClipConfig>
    {
        #region Overrides

        protected override float GetAnimationSpeed(AnimationPlayableClipConfig config) => config.AnimationSpeed;

        protected override void SetAnimationSpeed(AnimationPlayableClipConfig config, float speed) => config.AnimationSpeed = speed;

        protected override void CollectClips(AnimationPlayableClipConfig config, List<AnimationClip> clips)
        {
            if (config.IsRandomizeClip && config.AnimationClips != null)
            {
                clips.AddRange(config.AnimationClips);
                return;
            }

            if (config.AnimationClip != null)
                clips.Add(config.AnimationClip);
        }

        #endregion
    }
}
