using System;
using D_Dev.PolymorphicValueSystem;
using UnityEngine;

namespace D_Dev.ShopSystem.Requirements
{
    [Serializable]
    public class BoolValueCompareRequirement : BaseShopRequirement
    {
        #region Fields

        [SerializeReference] private PolymorphicValue<bool> _value = new BoolConstantValue();
        [SerializeField] private bool _expected = true;

        #endregion

        #region Properties

        public override bool IsMet => _value != null && _value.Value == _expected;

        #endregion

        #region Protected

        protected override void SubscribeToSource()
        {
            if (_value != null)
                _value.OnValueChanged += OnValueChanged;
        }

        protected override void UnsubscribeFromSource()
        {
            if (_value != null)
                _value.OnValueChanged -= OnValueChanged;
        }

        #endregion

        #region Listeners

        private void OnValueChanged(bool value) => RaiseChanged();

        #endregion
    }
}
