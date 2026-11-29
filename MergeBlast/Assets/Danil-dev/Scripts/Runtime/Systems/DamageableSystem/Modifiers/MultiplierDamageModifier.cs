using System;
using D_Dev.PolymorphicValueSystem;
using UnityEngine;

namespace D_Dev.DamageableSystem
{
    [Serializable]
    public class MultiplierDamageModifier : IDamageModifier
    {
        #region Fields

        [SerializeReference] private PolymorphicValue<float> _multiplier = new FloatConstantValue { Value = 1f };

        #endregion

        #region Public

        public void Modify(ref DamageData damageData, DamageContext context) => damageData.Damage *= _multiplier?.Value ?? 1f;

        #endregion
    }
}
