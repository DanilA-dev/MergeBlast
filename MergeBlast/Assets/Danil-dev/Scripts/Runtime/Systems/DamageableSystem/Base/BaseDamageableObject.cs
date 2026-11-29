using System;
using D_Dev.PolymorphicValueSystem;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.Events;

namespace D_Dev.DamageableSystem
{
    public abstract class BaseDamageableObject : MonoBehaviour, IDamageable
    {
        #region Fields

        [Title("Damageable Settings")] 
        [SerializeReference] private PolymorphicValue<bool> _isDamageable = new BoolConstantValue();
        [SerializeReference] private PolymorphicValue<float> _lastTakenDamage = new FloatConstantValue();
        [SerializeField] private bool _applyForceOnDamage;
        [ShowIf(nameof(_applyForceOnDamage))]
        [Title("Force On Damage Settings")]
        [SerializeReference] private PolymorphicValue<float> _lastTakenForce = new FloatConstantValue();
        [ShowIf(nameof(_applyForceOnDamage))]
        [SerializeReference] private PolymorphicValue<Vector3> _lastTakenDirection = new Vector3ConstantValue();
        [ShowIf(nameof(_applyForceOnDamage))]
        [SerializeField] private Rigidbody _rigidbody;
        [PropertyOrder(100)]
        [FoldoutGroup("Events")]
        public UnityEvent<DamageData> OnDamage;
        [PropertyOrder(100)]
        [FoldoutGroup("Events")]
        public UnityEvent<float> OnDamageTaken;
        [FoldoutGroup("Events")]
        [PropertyOrder(100)]
        public UnityEvent OnDeath;
        [FoldoutGroup("Events")]
        [PropertyOrder(100)]
        public UnityEvent OnRestore;
        public event Action<IDamageable> OnDeathCallback;

        private float _currentHealth;
        
        #endregion

        #region Properties

        public bool IsDamageable => _isDamageable.Value;
        public abstract float MaxHealth { get; protected set; }
        public float CurrentHealth
        {
            get => _currentHealth;
            protected set
            {
                _currentHealth = value;
                OnHealthChanged();
            }
        }

        public bool IsDead { get; private set; }

        #endregion

        #region Monobehaviour

        private void Start() => Init();

        #endregion
        
        #region IDamageable

        public virtual void TakeDamage(DamageData damageData)
        {
            if(damageData.Damage <= 0)
                return;
            
            if(!_isDamageable.Value)
                return;

            if (IsDead)
                return;
            
            _lastTakenDamage.Value = damageData.Damage;
            CurrentHealth -= damageData.Damage;
            if (_applyForceOnDamage && damageData.Force > 0)
                ApplyForce(damageData);
            
            OnDamage?.Invoke(damageData);
            OnDamageTaken?.Invoke(damageData.Damage);
            if(CurrentHealth <= 0)
                OnDie();
        }

        public void Kill() => OnDie();
        public virtual void Restore()
        {
            ResetHealth();
            OnRestore?.Invoke();
        }

        public void Restore(float healthPercent)
        {
            ResetHealth();
            CurrentHealth = MaxHealth * Mathf.Clamp01(healthPercent);
            OnRestore?.Invoke();
        }

        #endregion

        #region Virtual
        public virtual void Init()
        {
            ResetHealth();
            OnRestore?.Invoke();
        }

        protected virtual void ResetHealth()
        {
            IsDead = false;
            CurrentHealth = MaxHealth;
        }

        protected virtual void OnHealthChanged() {}

        #endregion
        
        #region Private

        private void ApplyForce(DamageData damageData)
        {
            var direction = damageData.GetForceDirection(transform.position);
            _lastTakenDirection.Value = direction;
            _lastTakenForce.Value = damageData.Force;

            if (_rigidbody == null || _rigidbody.isKinematic || direction == Vector3.zero)
                return;

            var point = damageData.HitPoint != Vector3.zero ? damageData.HitPoint : _rigidbody.worldCenterOfMass;
            _rigidbody.AddForceAtPosition(direction * damageData.Force, point, damageData.ForceMode);
        }

        private void OnDie()
        {
            if (IsDead)
                return;

            IsDead = true;
            CurrentHealth = 0;
            OnDeathCallback?.Invoke(this);
            OnDeath?.Invoke();
        }

        #endregion
    }
}