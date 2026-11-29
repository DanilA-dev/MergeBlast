using System.Collections.Generic;
using D_Dev.AnimatorView;
using UnityEngine;

namespace D_Dev.WeaponSystem
{
    [CreateAssetMenu(menuName = "D-Dev/Weapon/AnimatorWeaponAnimationSet")]
    public class AnimatorWeaponAnimationSet : WeaponAnimationSet<AnimationClipConfig>
    {
        #region Overrides

        protected override float GetAnimationSpeed(AnimationClipConfig config) => config.AnimationSpeed;

        protected override void SetAnimationSpeed(AnimationClipConfig config, float speed) => config.AnimationSpeed = speed;

        protected override void CollectClips(AnimationClipConfig config, List<AnimationClip> clips)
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
