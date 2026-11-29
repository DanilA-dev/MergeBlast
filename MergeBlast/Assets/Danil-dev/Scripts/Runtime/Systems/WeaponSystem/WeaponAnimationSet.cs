using System;
using System.Collections.Generic;
using D_Dev.AnimatorView.Extensions;
using UnityEngine;

namespace D_Dev.WeaponSystem
{
    public abstract class WeaponAnimationSet<TConfig> : BaseWeaponAnimationSet where TConfig : class
    {
        #region Fields

        [SerializeField] private WeaponAnimationOverride<TConfig>[] _overrides = Array.Empty<WeaponAnimationOverride<TConfig>>();

        private readonly List<AnimationClip> _clipsBuffer = new();
        private Dictionary<string, List<TConfig>> _stateVariants;

        #endregion

        #region Properties

        public IReadOnlyList<WeaponAnimationOverride<TConfig>> Overrides => _overrides;

        #endregion

        #region Overrides

        public override bool HasState(string stateName)
        {
            if (string.IsNullOrEmpty(stateName))
                return false;

            foreach (var animationOverride in _overrides)
                if (animationOverride != null && animationOverride.StateName == stateName)
                    return true;

            return false;
        }

        public override bool ContainsClip(string stateName, AnimationClip clip)
        {
            if (clip == null || string.IsNullOrEmpty(stateName))
                return false;

            foreach (var animationOverride in _overrides)
            {
                if (!IsValid(animationOverride) || animationOverride.StateName != stateName)
                    continue;

                _clipsBuffer.Clear();
                CollectClips(animationOverride.Config, _clipsBuffer);

                if (_clipsBuffer.Contains(clip))
                    return true;
            }

            return false;
        }

        public override void ApplyOverrides(BaseAnimationStatePlayer player)
        {
            if (player is not IAnimationOverridable<TConfig> target)
            {
                LogPlayerMismatch(player);
                return;
            }

            foreach (var stateVariants in GetStateVariants())
                target.SetOverride(stateVariants.Key, stateVariants.Value);
        }

        public override void RemoveOverrides(BaseAnimationStatePlayer player, BaseWeaponAnimationSet keepStatesOf = null)
        {
            if (player is not IAnimationOverridable<TConfig> target)
                return;

            foreach (var stateVariants in GetStateVariants())
            {
                if (keepStatesOf != null && keepStatesOf.HasState(stateVariants.Key))
                    continue;

                target.RemoveOverride(stateVariants.Key, stateVariants.Value);
            }
        }

        public override void CollectAttackFrames(List<(AnimationClip Clip, float NormalizedTime)> frames)
        {
            foreach (var animationOverride in _overrides)
            {
                if (!IsValid(animationOverride) || animationOverride.AttackFrames == null)
                    continue;

                foreach (var frame in animationOverride.AttackFrames)
                {
                    if (frame == null)
                        continue;

                    if (frame.Clip != null)
                    {
                        frames.Add((frame.Clip, frame.NormalizedTime));
                        continue;
                    }

                    _clipsBuffer.Clear();
                    CollectClips(animationOverride.Config, _clipsBuffer);

                    foreach (var clip in _clipsBuffer)
                        if (clip != null)
                            frames.Add((clip, frame.NormalizedTime));
                }
            }
        }

        #endregion

        #region Internal

        internal override BaseWeaponAnimationSet CreateWithAttackSpeed(string stateName, float attackSpeed)
        {
            if (string.IsNullOrEmpty(stateName) || !(attackSpeed > 0f) || float.IsInfinity(attackSpeed))
                return null;

            float referenceSpeed = 0f;
            foreach (var animationOverride in _overrides)
                if (IsValid(animationOverride) && animationOverride.StateName == stateName)
                    referenceSpeed = Mathf.Max(referenceSpeed, GetAnimationSpeed(animationOverride.Config));

            if (!(referenceSpeed > 0f) || float.IsInfinity(referenceSpeed) || Mathf.Approximately(attackSpeed, referenceSpeed))
                return null;

            var animationSet = Instantiate(this);
            float multiplier = attackSpeed / referenceSpeed;
            foreach (var animationOverride in animationSet._overrides)
                if (IsValid(animationOverride) && animationOverride.StateName == stateName)
                    SetAnimationSpeed(animationOverride.Config, GetAnimationSpeed(animationOverride.Config) * multiplier);

            return animationSet;
        }

        #endregion

        #region Protected

        protected abstract void CollectClips(TConfig config, List<AnimationClip> clips);

        protected virtual float GetAnimationSpeed(TConfig config) => 0f;

        protected virtual void SetAnimationSpeed(TConfig config, float speed) {}

        #endregion

        #region Private

        private Dictionary<string, List<TConfig>> GetStateVariants()
        {
            _stateVariants ??= new Dictionary<string, List<TConfig>>();

            foreach (var variants in _stateVariants.Values)
                variants.Clear();

            foreach (var animationOverride in _overrides)
            {
                if (!IsValid(animationOverride))
                    continue;

                if (!_stateVariants.TryGetValue(animationOverride.StateName, out var variants))
                {
                    variants = new List<TConfig>();
                    _stateVariants.Add(animationOverride.StateName, variants);
                }

                variants.Add(animationOverride.Config);
            }

            return _stateVariants;
        }

        private static bool IsValid(WeaponAnimationOverride<TConfig> animationOverride) =>
            animationOverride != null && animationOverride.Config != null && !string.IsNullOrEmpty(animationOverride.StateName);

        private void LogPlayerMismatch(BaseAnimationStatePlayer player)
        {
            if (player != null)
                Debug.LogError($"[{GetType().Name}] '{name}' can't override animations of {player.GetType().Name}", this);
        }

        #endregion
    }
}
