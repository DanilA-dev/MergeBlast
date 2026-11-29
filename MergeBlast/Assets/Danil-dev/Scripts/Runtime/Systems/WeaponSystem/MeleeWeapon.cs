using D_Dev.DamageableSystem;
using D_Dev.Extensions;
using D_Dev.PolymorphicValueSystem;
using Sirenix.OdinInspector;
using UnityEngine;

namespace D_Dev.WeaponSystem
{
    public class MeleeWeapon : BaseWeapon
    {
        #region Fields

        [Title("Melee")]
        [SerializeReference] private PolymorphicValue<DamageData> _damageData = new DamageDataConstantValue();
        [SerializeField] private bool _checkRangeOnHit = true;
        [ShowIf(nameof(_checkRangeOnHit))]
        [SerializeField, Min(0f)] private float _hitRangeTolerance = 0.5f;

        #endregion

        #region Overrides

        protected override bool PerformAttack(Transform target)
        {
            var damageable = target.GetComponentInParent<IDamageable>();
            if (damageable == null || !damageable.IsDamageable)
                return false;

            var origin = Owner.transform.position;
            var direction = target.position - origin;
            direction.y = 0f;

            if (_checkRangeOnHit && direction.magnitude > AttackRange + _hitRangeTolerance)
                return false;

            var damageData = _damageData.Value;
            damageData.DamageSource = Owner;
            damageData.HitPoint = transform.position;
            damageData = ProcessDamage(damageData, target.gameObject);

            damageable.TakeDamage(damageData);
            ApplyDamageEffects(damageData, target.gameObject);
            return true;
        }

        #endregion
    }
}
