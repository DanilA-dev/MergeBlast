using System;
using D_Dev.PolymorphicValueSystem;
using UnityEngine;
using Random = UnityEngine.Random;

namespace D_Dev.DamageableSystem
{
    [Serializable]
    public class SpreadDamageModifier : IDamageModifier
    {
        #region Fields

        [SerializeReference] private PolymorphicValue<float> _spread = new FloatConstantValue();

        #endregion

        #region Public

        public void Modify(ref DamageData damageData, DamageContext context)
        {
            var spread = Mathf.Clamp01(_spread.Value);
            if (spread <= 0f)
                return;

            damageData.Damage *= Random.Range(1f - spread, 1f + spread);
        }

        #endregion
    }
}
