using D_Dev.AnimatorView;
using D_Dev.Character.States;
using D_Dev.PolymorphicValueSystem;
using D_Dev.StateMachineBehaviour;
using D_Dev.WeaponSystem;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.Events;

namespace D_Dev.Character.Combat
{
    public class CharacterAttackState : CharacterState, ICompletableState
    {
        #region Fields

        [Title("Attack")]
        [SerializeField] private WeaponHolder _weaponHolder;
        [SerializeReference] private PolymorphicValue<Transform> _target = new TransformConstantValue();
        [SerializeReference] private PolymorphicValue<int> _minAttacks = new IntConstantValue { Value = 2 };
        [SerializeReference] private PolymorphicValue<int> _maxAttacks = new IntConstantValue { Value = 3 };
        [SerializeField] private bool _completeOnAnimationEnd = true;

        [FoldoutGroup("Events")]
        public UnityEvent OnAttackPerformed;
        [FoldoutGroup("Events")]
        public UnityEvent OnAttacksCompleted;

        private BaseWeapon _subscribedWeapon;
        private BaseClipEventHandler _subscribedClipHandler;
        private int _attacksAmount;
        private int _attacksPerformed;
        private bool _isCompleted;
        private bool _isActive;

        #endregion

        #region Properties

        public bool IsCompleted => _isCompleted;
        public int AttacksAmount => _attacksAmount;
        public int AttacksPerformed => _attacksPerformed;

        private bool CanTrackAnimationEnd => _subscribedClipHandler != null;

        #endregion

        #region Monobehaviour

        private void OnDisable()
        {
            SubscribeToWeapon(null);
            SubscribeToClipHandler(null);
        }

        #endregion

        #region State

        public override void OnEnter()
        {
            base.OnEnter();

            _isActive = true;
            _attacksPerformed = 0;

            var min = Mathf.Max(0, _minAttacks.Value);
            var max = Mathf.Max(min, _maxAttacks.Value);
            _attacksAmount = Random.Range(min, max + 1);
            _isCompleted = _attacksAmount <= 0;

            if (_weaponHolder == null)
                return;

            _weaponHolder.OnCurrentWeaponChanged += SubscribeToWeapon;
            SubscribeToWeapon(_weaponHolder.CurrentWeapon);
            SubscribeToClipHandler(_weaponHolder.AnimationEventHandler);
        }

        public override void OnExit()
        {
            base.OnExit();

            _isActive = false;

            if (_weaponHolder != null)
                _weaponHolder.OnCurrentWeaponChanged -= SubscribeToWeapon;

            SubscribeToWeapon(null);
            SubscribeToClipHandler(null);
        }

        #endregion

        #region Public

        public void OnAttackCallback()
        {
            if (!_isActive || _isCompleted)
                return;

            var target = _target.Value;
            if (target != null && _subscribedWeapon != null)
                _subscribedWeapon.TryAttack(target);

            _attacksPerformed++;
            OnAttackPerformed?.Invoke();

            if (_attacksPerformed >= _attacksAmount && (!_completeOnAnimationEnd || !CanTrackAnimationEnd))
                Complete();
        }

        #endregion

        #region Private

        private void OnClipFinished(AnimationClip clip)
        {
            if (!_isActive || _isCompleted || !IsAttackClip(clip))
                return;

            if (_attacksPerformed >= _attacksAmount)
            {
                Complete();
                return;
            }

            var statePlayer = _weaponHolder != null ? _weaponHolder.StatePlayer : null;
            if (statePlayer != null)
                statePlayer.PlayAnimation(StateName);
        }

        private bool IsAttackClip(AnimationClip clip)
        {
            var animationSet = _subscribedWeapon != null ? _subscribedWeapon.AnimationSet : null;
            return animationSet == null || animationSet.ContainsClip(StateName, clip);
        }

        private void Complete()
        {
            _isCompleted = true;
            OnAttacksCompleted?.Invoke();
        }

        private void SubscribeToWeapon(BaseWeapon weapon)
        {
            if (_subscribedWeapon == weapon)
                return;

            if (_subscribedWeapon != null)
                _subscribedWeapon.OnAttackFrame -= OnWeaponAttackFrame;

            _subscribedWeapon = weapon;

            if (_subscribedWeapon != null)
                _subscribedWeapon.OnAttackFrame += OnWeaponAttackFrame;
        }

        private void SubscribeToClipHandler(BaseClipEventHandler clipHandler)
        {
            if (_subscribedClipHandler == clipHandler)
                return;

            if (_subscribedClipHandler != null)
                _subscribedClipHandler.OnClipFinished -= OnClipFinished;

            _subscribedClipHandler = clipHandler;

            if (_subscribedClipHandler != null)
                _subscribedClipHandler.OnClipFinished += OnClipFinished;
        }

        private void OnWeaponAttackFrame(BaseWeapon weapon) => OnAttackCallback();

        #endregion
    }
}
