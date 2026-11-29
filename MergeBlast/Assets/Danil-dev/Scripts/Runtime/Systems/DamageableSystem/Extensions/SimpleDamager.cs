using D_Dev.ColliderEvents;
using D_Dev.Extensions;
using D_Dev.PolymorphicValueSystem;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.Events;

namespace D_Dev.DamageableSystem
{
    public class SimpleDamager : MonoBehaviour
    {
        #region Fields

        [Title("Components")]
        [SerializeField] private TriggerColliderObservable _trigger;

        [Title("Damage Settings")]
        [SerializeField] private bool _killInstantly;
        [HideIf(nameof(_killInstantly))]
        [SerializeReference] private PolymorphicValue<DamageData> _damageData = new DamageDataConstantValue();

        [FoldoutGroup("Events")]
        [SerializeField] private UnityEvent<Collider> _onDamage;

        #endregion

        #region Monobehaviour

        private void Awake()
        {
            if (_trigger != null)
                _trigger.OnEnter.AddListener(OnTriggerHit);
        }

        private void OnDestroy()
        {
            if (_trigger != null)
                _trigger.OnEnter.RemoveListener(OnTriggerHit);
        }

        #endregion

        #region Private

        private void OnTriggerHit(Collider other)
        {
            var damageable = other.GetComponentInParent<IDamageable>();
            if (damageable == null || !damageable.IsDamageable)
                return;

            if (_killInstantly)
                damageable.Kill();
            else
                ApplyDamage(damageable, other);

            _onDamage?.Invoke(other);
        }

        private void ApplyDamage(IDamageable damageable, Collider other)
        {
            var damageData = _damageData.Value;
            damageData.DamageSource = gameObject;
            damageData.HitPoint = other.ClosestPoint(transform.position);
            damageable.TakeDamage(damageData);
        }

        #endregion
    }
}
