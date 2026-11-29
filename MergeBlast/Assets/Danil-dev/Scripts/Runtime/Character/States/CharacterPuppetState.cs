using D_Dev.PolymorphicValueSystem;
using D_Dev.Puppet;
using Sirenix.OdinInspector;
using UnityEngine;

namespace D_Dev.Character.States
{
    public class CharacterPuppetState : CharacterState
    {
        #region Fields

        [Space]
        [SerializeField, Required] private PuppetBalance _puppetBalance;
        [SerializeReference] private PolymorphicValue<bool> _isPuppetActive = new BoolConstantValue();
        [SerializeReference] private PolymorphicValue<bool> _isReadyToGetUp = new BoolConstantValue();
        [SerializeField] private PuppetProfile _profile;

        #endregion

        #region Monobehaviour

        private void OnEnable()
        {
            if (_puppetBalance != null)
                _puppetBalance.OnLoseBalance.AddListener(OnLoseBalance);
        }

        private void OnDisable()
        {
            if (_puppetBalance != null)
                _puppetBalance.OnLoseBalance.RemoveListener(OnLoseBalance);
        }

        #endregion

        #region State

        public override void OnEnter()
        {
            base.OnEnter();
            _isPuppetActive.Value = true;
            _isReadyToGetUp.Value = false;

            if (_puppetBalance == null)
                return;

            _puppetBalance.Puppet.Mode = RagdollPuppet.PuppetMode.Active;
            _puppetBalance.LoseBalance();
            _puppetBalance.Puppet.ApplyProfile(_profile);
        }

        public override void OnUpdate()
        {
            base.OnUpdate();

            if (_puppetBalance == null)
                return;

            bool isReady = _puppetBalance.IsReadyToGetUp;
            if (_isReadyToGetUp.Value != isReady)
                _isReadyToGetUp.Value = isReady;
        }

        public override void OnExit()
        {
            base.OnExit();
            _isPuppetActive.Value = false;
            _isReadyToGetUp.Value = false;

            if (_puppetBalance != null && _profile != null)
                _puppetBalance.Puppet.ResetProfile(_profile.BlendTime);
        }

        #endregion

        #region Private

        private void OnLoseBalance() => _isPuppetActive.Value = true;

        #endregion
    }
}
