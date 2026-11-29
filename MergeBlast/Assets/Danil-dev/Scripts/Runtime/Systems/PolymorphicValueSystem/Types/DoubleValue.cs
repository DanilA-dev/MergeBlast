using D_Dev.ScriptableVariables;
using UnityEngine;

namespace D_Dev.PolymorphicValueSystem
{
    [System.Serializable]
    public abstract class DoubleValue : PolymorphicValue<double> { }

    [System.Serializable]
    public sealed class DoubleConstantValue : ConstantValue<double>
    {
        #region Cloning

        public override PolymorphicValue<double> Clone()
        {
            return new DoubleConstantValue { _value = _value };
        }

        #endregion
    }

    [System.Serializable]
    public sealed class DoubleScriptableVariableValue : ScriptableVariableValue<DoubleScriptableVariable,double>
    {
        #region Cloning

        public override PolymorphicValue<double> Clone()
        {
            return new DoubleScriptableVariableValue { _variable = _variable };
        }

        #endregion
    }

    [System.Serializable]
    public sealed class DoubleAddedValue : PolymorphicValue<double>
    {
        #region Fields

        [SerializeReference] private PolymorphicValue<double> _value = new DoubleConstantValue();
        [SerializeReference] private PolymorphicValue<double> _amount = new DoubleConstantValue();

        #endregion

        #region Properties

        public override double Value
        {
            get
            {
                if (_value == null)
                    return default;

                return _amount != null ? _value.Value + _amount.Value : _value.Value;
            }
            set
            {
                if (_value != null)
                    _value.Value = value;
            }
        }

        #endregion

        #region Overrides

        protected override void SubscribeToSource()
        {
            if (_value != null)
                _value.OnValueChanged += OnSourceChanged;

            if (_amount != null)
                _amount.OnValueChanged += OnSourceChanged;
        }

        protected override void UnsubscribeFromSource()
        {
            if (_value != null)
                _value.OnValueChanged -= OnSourceChanged;

            if (_amount != null)
                _amount.OnValueChanged -= OnSourceChanged;
        }

        #endregion

        #region Cloning

        public override PolymorphicValue<double> Clone()
        {
            return new DoubleAddedValue
            {
                _value = _value?.Clone(),
                _amount = _amount?.Clone()
            };
        }

        #endregion

        #region Listeners

        private void OnSourceChanged(double _) => RaiseValueChanged(Value);

        #endregion
    }

    [System.Serializable]
    public sealed class DoubleSubtractedValue : PolymorphicValue<double>
    {
        #region Fields

        [SerializeReference] private PolymorphicValue<double> _value = new DoubleConstantValue();
        [SerializeReference] private PolymorphicValue<double> _amount = new DoubleConstantValue();

        #endregion

        #region Properties

        public override double Value
        {
            get
            {
                if (_value == null)
                    return default;

                return _amount != null ? _value.Value - _amount.Value : _value.Value;
            }
            set
            {
                if (_value != null)
                    _value.Value = value;
            }
        }

        #endregion

        #region Overrides

        protected override void SubscribeToSource()
        {
            if (_value != null)
                _value.OnValueChanged += OnSourceChanged;

            if (_amount != null)
                _amount.OnValueChanged += OnSourceChanged;
        }

        protected override void UnsubscribeFromSource()
        {
            if (_value != null)
                _value.OnValueChanged -= OnSourceChanged;

            if (_amount != null)
                _amount.OnValueChanged -= OnSourceChanged;
        }

        #endregion

        #region Cloning

        public override PolymorphicValue<double> Clone()
        {
            return new DoubleSubtractedValue
            {
                _value = _value?.Clone(),
                _amount = _amount?.Clone()
            };
        }

        #endregion

        #region Listeners

        private void OnSourceChanged(double _) => RaiseValueChanged(Value);

        #endregion
    }

    [System.Serializable]
    public sealed class DoubleFromIntValue : PolymorphicValue<double>
    {
        #region Fields

        [SerializeReference] private PolymorphicValue<int> _value = new IntConstantValue();

        #endregion

        #region Properties

        public override double Value
        {
            get => _value != null ? _value.Value : default;
            set
            {
                if (_value == null)
                    return;

                double floored = System.Math.Floor(value);
                if (floored >= int.MaxValue)
                    _value.Value = int.MaxValue;
                else if (floored <= int.MinValue)
                    _value.Value = int.MinValue;
                else
                    _value.Value = (int)floored;
            }
        }

        #endregion

        #region Overrides

        protected override void SubscribeToSource()
        {
            if (_value != null)
                _value.OnValueChanged += OnSourceChanged;
        }

        protected override void UnsubscribeFromSource()
        {
            if (_value != null)
                _value.OnValueChanged -= OnSourceChanged;
        }

        #endregion

        #region Cloning

        public override PolymorphicValue<double> Clone()
        {
            return new DoubleFromIntValue { _value = _value?.Clone() };
        }

        #endregion

        #region Listeners

        private void OnSourceChanged(int _) => RaiseValueChanged(Value);

        #endregion
    }

    [System.Serializable]
    public sealed class DoubleFromFloatValue : PolymorphicValue<double>
    {
        #region Fields

        [SerializeReference] private PolymorphicValue<float> _value = new FloatConstantValue();

        #endregion

        #region Properties

        public override double Value
        {
            get => _value != null ? _value.Value : default;
            set
            {
                if (_value == null)
                    return;

                _value.Value = (float)value;
            }
        }

        #endregion

        #region Overrides

        protected override void SubscribeToSource()
        {
            if (_value != null)
                _value.OnValueChanged += OnSourceChanged;
        }

        protected override void UnsubscribeFromSource()
        {
            if (_value != null)
                _value.OnValueChanged -= OnSourceChanged;
        }

        #endregion

        #region Cloning

        public override PolymorphicValue<double> Clone()
        {
            return new DoubleFromFloatValue { _value = _value?.Clone() };
        }

        #endregion

        #region Listeners

        private void OnSourceChanged(float _) => RaiseValueChanged(Value);

        #endregion
    }
}
