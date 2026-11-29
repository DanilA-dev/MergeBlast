using System;
using D_Dev.DamageableSystem;
using D_Dev.PolymorphicValueSystem;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.Events;

namespace D_Dev.WeaponSystem
{
    public abstract class BaseWeapon : MonoBehaviour
    {
        #region Fields

        [Title("Weapon")]
        [SerializeReference] protected PolymorphicValue<float> _attackRange = new FloatConstantValue { Value = 1.5f };
        [SerializeField] private DamageProcessor _damageProcessor;

        [Title("Attack Animation")]
        [SerializeReference] private PolymorphicValue<float> _attackSpeed;
        [SerializeReference] private PolymorphicValue<string> _attackAnimationState = new StringConstantValue { Value = "Attack" };

        [Title("Models")]
        [SerializeField] private Transform _offHandModel;

        [Title("Animations")]
        [SerializeField] protected BaseWeaponAnimationSet _animationSet;

        [FoldoutGroup("Events")]
        public UnityEvent OnEquipped;
        [FoldoutGroup("Events")]
        public UnityEvent OnUnequipped;
        [FoldoutGroup("Events")]
        public UnityEvent OnUsed;
        [FoldoutGroup("Events")]
        public UnityEvent OnAttacked;

        private DamageProcessor _ownerDamageProcessor;
        private Transform _offHandModelParent;
        private bool _offHandModelAttached;

        #endregion

        #region Events

        public event Action<BaseWeapon> OnAttackFrame;

        #endregion

        #region Properties

        public GameObject Owner { get; private set; }
        public bool IsEquipped => Owner != null;
        public float AttackRange => _attackRange?.Value ?? 0f;
        public BaseWeaponAnimationSet AnimationSet => _animationSet;
        internal Transform OffHandModel => _offHandModel;
        internal float AttackSpeed => _attackSpeed?.Value ?? 0f;
        internal string AttackAnimationState => _attackAnimationState?.Value;

        #endregion

        #region Monobehaviour

        protected virtual void OnDestroy()
        {
            if (_offHandModelAttached && _offHandModel != null)
                Destroy(_offHandModel.gameObject);
        }

        #endregion

        #region Public

        public void Equip(GameObject owner)
        {
            Owner = owner;
            _ownerDamageProcessor = DamageProcessor.Find(owner);
            OnEquip();
            OnEquipped?.Invoke();
        }

        public void Unequip()
        {
            OnUnequip();
            RestoreOffHandModel();
            Owner = null;
            _ownerDamageProcessor = null;
            OnUnequipped?.Invoke();
        }

        public void RaiseAttackFrame() => OnAttackFrame?.Invoke(this);

        public bool TryAttack(Transform target)
        {
            OnUsed?.Invoke();

            if (!CanAttack(target))
                return false;

            if (!PerformAttack(target))
                return false;

            OnAttacked?.Invoke();
            return true;
        }

        public virtual bool CanAttack(Transform target) => IsEquipped && target != null;

        #endregion

        #region Internal

        internal void AttachOffHandModel(Transform holder)
        {
            _offHandModelParent = _offHandModel.parent;
            _offHandModel.SetParent(holder, false);
            _offHandModelAttached = true;
        }

        #endregion

        #region Protected

        protected abstract bool PerformAttack(Transform target);

        protected DamageData ProcessDamage(DamageData damageData, GameObject target)
        {
            var context = CreateContext(target);
            damageData = DamageProcessor.Process(_damageProcessor, damageData, context);
            return DamageProcessor.Process(_ownerDamageProcessor, damageData, context);
        }

        protected void ApplyDamageEffects(DamageData damageData, GameObject target)
        {
            var context = CreateContext(target);
            DamageProcessor.ApplyEffects(_damageProcessor, damageData, context);
            DamageProcessor.ApplyEffects(_ownerDamageProcessor, damageData, context);
        }

        private DamageContext CreateContext(GameObject target) => new() { Source = Owner, Instrument = gameObject, Target = target };

        protected virtual void OnEquip() {}

        protected virtual void OnUnequip() {}

        #endregion

        #region Private

        private void RestoreOffHandModel()
        {
            if (!_offHandModelAttached)
                return;

            if (_offHandModel != null)
            {
                if (_offHandModelParent != null)
                    _offHandModel.SetParent(_offHandModelParent, false);
                else
                    Destroy(_offHandModel.gameObject);
            }

            _offHandModelParent = null;
            _offHandModelAttached = false;
        }

        #endregion
    }
}
