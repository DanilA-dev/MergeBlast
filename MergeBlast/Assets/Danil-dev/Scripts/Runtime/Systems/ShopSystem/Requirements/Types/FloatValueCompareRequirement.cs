using System;
using D_Dev.PolymorphicValueSystem;

namespace D_Dev.ShopSystem.Requirements
{
    [Serializable]
    public class FloatValueCompareRequirement : ComparableValueRequirement<float>
    {
        #region Constructors

        public FloatValueCompareRequirement()
        {
            _value = new FloatConstantValue();
            _target = new FloatConstantValue();
        }

        #endregion
    }
}
