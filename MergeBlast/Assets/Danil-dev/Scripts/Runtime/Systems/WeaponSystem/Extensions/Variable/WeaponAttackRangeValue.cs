using D_Dev.PolymorphicValueSystem;
using UnityEngine;

namespace D_Dev.WeaponSystem.Extensions
{
    [System.Serializable]
    public sealed class WeaponAttackRangeValue : FloatValue
    {
        #region Fields

        [SerializeField] private WeaponHolder _weaponHolder;

        #endregion

        #region Properties

        public override float Value
        {
            get
            {
                if (_weaponHolder == null)
                    return 0f;

                var weapon = _weaponHolder.CurrentWeapon;
                return weapon != null ? weapon.AttackRange : 0f;
            }
            set {}
        }

        #endregion

        #region Cloning

        public override PolymorphicValue<float> Clone()
        {
            return new WeaponAttackRangeValue { _weaponHolder = _weaponHolder };
        }

        #endregion
    }
}
