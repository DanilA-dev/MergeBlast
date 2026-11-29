using System;
using System.Collections.Generic;
using D_Dev.PolymorphicValueSystem;
using UnityEngine;

namespace D_Dev.WeaponSystem
{
    [System.Serializable]
    public class WeaponAnimationOverride<TConfig> where TConfig : class
    {
        #region Fields

        [SerializeReference] private PolymorphicValue<string> _stateName = new StringConstantValue();
        [SerializeField] private TConfig _config;
        [SerializeField] private WeaponAttackFrame[] _attackFrames = Array.Empty<WeaponAttackFrame>();

        #endregion

        #region Properties

        public string StateName => _stateName?.Value;
        public TConfig Config => _config;
        public IReadOnlyList<WeaponAttackFrame> AttackFrames => _attackFrames;

        #endregion
    }
}
