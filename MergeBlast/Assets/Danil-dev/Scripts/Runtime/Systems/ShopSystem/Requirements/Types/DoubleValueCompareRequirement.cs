using System;
using D_Dev.PolymorphicValueSystem;

namespace D_Dev.ShopSystem.Requirements
{
    [Serializable]
    public class DoubleValueCompareRequirement : ComparableValueRequirement<double>
    {
        #region Constructors

        public DoubleValueCompareRequirement()
        {
            _value = new DoubleConstantValue();
            _target = new DoubleConstantValue();
        }

        #endregion
    }
}
