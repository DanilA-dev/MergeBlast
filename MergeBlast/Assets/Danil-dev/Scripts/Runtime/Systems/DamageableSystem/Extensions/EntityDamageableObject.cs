using D_Dev.DamageableSystem;
using D_Dev.PolymorphicValueSystem;
using Sirenix.OdinInspector;
using UnityEngine;

namespace D_Dev.Scripts.DamageableSystem.Extensions
{
    public class EntityDamageableObject : BaseDamageableObject
    {
        #region Fields

        [Title("Entity Settings")] 
        [SerializeReference] private PolymorphicValue<float> _currentHealthValue = new FloatConstantValue();
        [SerializeReference] private PolymorphicValue<float> _maxHealthValue = new FloatConstantValue();
            
        #endregion

        #region Properties

        public override float MaxHealth { get; protected set; }

        #endregion

        #region Monobehaviour

        private void OnEnable() => _maxHealthValue.OnValueChanged += OnMaxHealthChanged;
        private void OnDisable() => _maxHealthValue.OnValueChanged -= OnMaxHealthChanged;

        #endregion

        #region Overrides

        protected override void ResetHealth()
        {
            MaxHealth = _maxHealthValue.Value;
            base.ResetHealth();
        }

        protected override void OnHealthChanged() => _currentHealthValue.Value = CurrentHealth;

        #endregion

        #region Listeners

        private void OnMaxHealthChanged(float maxHealth)
        {
            var delta = maxHealth - MaxHealth;
            MaxHealth = maxHealth;

            if (IsDead)
                return;

            CurrentHealth = Mathf.Clamp(CurrentHealth + Mathf.Max(delta, 0f), 0f, MaxHealth);
        }

        #endregion
    }
}