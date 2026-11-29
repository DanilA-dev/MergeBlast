using System.Collections.Generic;
using D_Dev.AnimatorView.Extensions;
using UnityEngine;

namespace D_Dev.WeaponSystem
{
    public abstract class BaseWeaponAnimationSet : ScriptableObject
    {
        #region Public

        public abstract bool HasState(string stateName);

        public abstract bool ContainsClip(string stateName, AnimationClip clip);

        public abstract void ApplyOverrides(BaseAnimationStatePlayer player);

        public abstract void RemoveOverrides(BaseAnimationStatePlayer player, BaseWeaponAnimationSet keepStatesOf = null);

        public abstract void CollectAttackFrames(List<(AnimationClip Clip, float NormalizedTime)> frames);

        #endregion

        #region Internal

        internal virtual BaseWeaponAnimationSet CreateWithAttackSpeed(string stateName, float attackSpeed) => null;

        #endregion
    }
}
