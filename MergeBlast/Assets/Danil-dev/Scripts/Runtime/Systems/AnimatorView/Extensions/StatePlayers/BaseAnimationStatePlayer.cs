using System.Collections.Generic;
using D_Dev.PolymorphicValueSystem;
using UnityEngine;

namespace D_Dev.AnimatorView.Extensions
{
    public abstract class BaseAnimationStatePlayer : MonoBehaviour
    {
        #region Properties

        public string LastPlayedStateName { get; protected set; }

        #endregion

        #region Public

        public abstract void PlayAnimation(string stateName);

        public void PlayAnimation(PolymorphicValue<string> stateName)
        {
            if (stateName == null)
                return;

            PlayAnimation(stateName.Value);
        }

        #endregion
    }

    public abstract class BaseAnimationStatePlayer<TConfig, TPlayer> : BaseAnimationStatePlayer, IAnimationOverridable<TConfig>
        where TConfig : class
    {
        #region Classes

        [System.Serializable]
        public class StateConfig
        {
            [SerializeReference] public PolymorphicValue<string> StateName;
            public TConfig AnimationConfig;
        }

        #endregion

        #region Fields

        [SerializeField] protected TPlayer _player;
        [SerializeField] protected StateConfig[] _configs;

        private readonly Dictionary<string, List<TConfig>> _overrides = new();
        private readonly List<TConfig> _variantsBuffer = new();

        #endregion

        #region Properties

        public TConfig LastPlayedConfig { get; private set; }

        #endregion

        #region Public

        public override void PlayAnimation(string stateName)
        {
            if (!TryGetConfig(stateName, out var config))
                return;

            Play(stateName, config);
        }

        public void SetOverride(string stateName, TConfig config)
        {
            if (config == null)
                return;

            _variantsBuffer.Clear();
            _variantsBuffer.Add(config);
            SetOverride(stateName, _variantsBuffer);
        }

        public void SetOverride(string stateName, IReadOnlyList<TConfig> variants)
        {
            if (string.IsNullOrEmpty(stateName) || variants == null)
                return;

            if (!_overrides.TryGetValue(stateName, out var stored))
            {
                stored = new List<TConfig>();
                _overrides[stateName] = stored;
            }
            else if (IsSameVariants(stored, variants))
            {
                return;
            }

            stored.Clear();
            foreach (var variant in variants)
                if (variant != null)
                    stored.Add(variant);

            if (stored.Count == 0)
                _overrides.Remove(stateName);

            ReplayIfCurrent(stateName);
        }

        public void RemoveOverride(string stateName, IReadOnlyList<TConfig> variants = null)
        {
            if (string.IsNullOrEmpty(stateName) || !_overrides.TryGetValue(stateName, out var stored))
                return;

            if (variants != null && !ContainsAny(stored, variants))
                return;

            _overrides.Remove(stateName);
            ReplayIfCurrent(stateName);
        }

        public bool HasOverride(string stateName) =>
            !string.IsNullOrEmpty(stateName) && _overrides.ContainsKey(stateName);

        #endregion

        #region Protected

        protected virtual bool TryGetConfig(string stateName, out TConfig config)
        {
            config = null;

            if (string.IsNullOrEmpty(stateName))
                return false;

            if (_overrides.TryGetValue(stateName, out var variants) && variants.Count > 0)
            {
                config = variants[UnityEngine.Random.Range(0, variants.Count)];
                return config != null;
            }

            _variantsBuffer.Clear();

            if (_configs != null)
                foreach (var stateConfig in _configs)
                    if (stateConfig?.StateName != null && stateConfig.AnimationConfig != null &&
                        stateConfig.StateName.Value == stateName)
                        _variantsBuffer.Add(stateConfig.AnimationConfig);

            if (_variantsBuffer.Count == 0)
                return false;

            config = _variantsBuffer[UnityEngine.Random.Range(0, _variantsBuffer.Count)];
            return true;
        }

        protected bool IsOwnConfig(TConfig config)
        {
            if (config == null)
                return false;

            if (_configs != null)
                foreach (var stateConfig in _configs)
                    if (stateConfig.AnimationConfig == config)
                        return true;

            foreach (var variants in _overrides.Values)
                if (variants.Contains(config))
                    return true;

            return false;
        }

        protected virtual void OnOverrideReplaced(string stateName, TConfig previous, TConfig next) {}

        protected abstract void OnPlay(TConfig config);

        #endregion

        #region Private

        private void Play(string stateName, TConfig config)
        {
            LastPlayedStateName = stateName;
            LastPlayedConfig = config;
            OnPlay(config);
        }

        private void ReplayIfCurrent(string stateName)
        {
            if (LastPlayedStateName != stateName)
                return;

            var previous = LastPlayedConfig;
            if (!TryGetConfig(stateName, out var next))
                return;

            if (previous != null && previous != next)
                OnOverrideReplaced(stateName, previous, next);

            Play(stateName, next);
        }

        private static bool IsSameVariants(List<TConfig> stored, IReadOnlyList<TConfig> variants)
        {
            if (stored.Count != variants.Count)
                return false;

            for (int i = 0; i < stored.Count; i++)
                if (stored[i] != variants[i])
                    return false;

            return true;
        }

        private static bool ContainsAny(List<TConfig> stored, IReadOnlyList<TConfig> variants)
        {
            foreach (var variant in variants)
                if (variant != null && stored.Contains(variant))
                    return true;

            return false;
        }

        #endregion
    }
}
