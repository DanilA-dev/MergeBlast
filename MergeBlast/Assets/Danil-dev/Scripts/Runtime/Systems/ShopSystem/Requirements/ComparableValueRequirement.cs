using System;
using D_Dev.Conditions;
using D_Dev.PolymorphicValueSystem;
using UnityEngine;

namespace D_Dev.ShopSystem.Requirements
{
    [Serializable]
    public abstract class ComparableValueRequirement<T> : BaseShopRequirement where T : IComparable<T>
    {
        #region Fields

        [SerializeReference] protected PolymorphicValue<T> _value;
        [SerializeField] private ValueCompareType _compareType = ValueCompareType.EqualOrBigger;
        [SerializeReference] protected PolymorphicValue<T> _target;

        #endregion

        #region Properties

        public PolymorphicValue<T> Value => _value;
        public PolymorphicValue<T> Target => _target;

        public override bool IsMet
        {
            get
            {
                if (_value == null || _target == null)
                    return false;

                var result = _value.Value.CompareTo(_target.Value);
                return _compareType switch
                {
                    ValueCompareType.Less => result < 0,
                    ValueCompareType.Equal => result == 0,
                    ValueCompareType.Bigger => result > 0,
                    ValueCompareType.EqualOrLess => result <= 0,
                    ValueCompareType.EqualOrBigger => result >= 0,
                    _ => false
                };
            }
        }

        #endregion

        #region Public

        public override string GetLockedText()
        {
            var format = base.GetLockedText();
            return _target != null && format.Contains("{0") ? string.Format(format, _target.Value) : format;
        }

        #endregion

        #region Protected

        protected override void SubscribeToSource()
        {
            if (_value != null)
                _value.OnValueChanged += OnValueChanged;

            if (_target != null)
                _target.OnValueChanged += OnValueChanged;
        }

        protected override void UnsubscribeFromSource()
        {
            if (_value != null)
                _value.OnValueChanged -= OnValueChanged;

            if (_target != null)
                _target.OnValueChanged -= OnValueChanged;
        }

        #endregion

        #region Listeners

        private void OnValueChanged(T value) => RaiseChanged();

        #endregion
    }
}
