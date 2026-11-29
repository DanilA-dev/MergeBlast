using D_Dev.AnimatorView.Extensions;
using D_Dev.PolymorphicValueSystem;
using D_Dev.Puppet;
using Sirenix.OdinInspector;
using UnityEngine;

namespace D_Dev.Character.States
{
    public class CharacterGetUpState : CharacterState
    {
        #region Fields

        [Space]
        [SerializeField, Required] private PuppetBalance _puppetBalance;
        [SerializeReference] private PolymorphicValue<bool> _isGettingUp = new BoolConstantValue();
        [SerializeField] private bool _setPuppetModeOnRegain = true;
        [ShowIf(nameof(_setPuppetModeOnRegain))]
        [SerializeField] private RagdollPuppet.PuppetMode _regainPuppetMode = RagdollPuppet.PuppetMode.Kinematic;

        [Title("Animation")]
        [SerializeField] private BaseAnimationStatePlayer _statePlayer;
        [ShowIf("@_statePlayer != null")]
        [SerializeReference] private PolymorphicValue<string> _fromBackState = new StringConstantValue { Value = "GetUpBack" };
        [ShowIf("@_statePlayer != null")]
        [SerializeReference] private PolymorphicValue<string> _fromFrontState = new StringConstantValue { Value = "GetUpFront" };

        #endregion

        #region State

        public override void OnEnter()
        {
            base.OnEnter();

            if (_puppetBalance == null)
                return;

            var fromBack = _puppetBalance.IsLyingOnBack;
            _puppetBalance.OnRegainBalance.AddListener(OnRegainBalance);
            _puppetBalance.GetUp();
            _isGettingUp.Value = _puppetBalance.State == PuppetBalance.BalanceState.GettingUp;

            if (_isGettingUp.Value && _statePlayer != null)
                _statePlayer.PlayAnimation(fromBack ? _fromBackState : _fromFrontState);
        }

        public override void OnExit()
        {
            base.OnExit();
            _isGettingUp.Value = false;

            if (_puppetBalance != null)
                _puppetBalance.OnRegainBalance.RemoveListener(OnRegainBalance);
        }

        #endregion

        #region Private

        private void OnRegainBalance()
        {
            _isGettingUp.Value = false;

            if (_setPuppetModeOnRegain && _puppetBalance != null)
                _puppetBalance.Puppet.Mode = _regainPuppetMode;
        }

        #endregion
    }
}
