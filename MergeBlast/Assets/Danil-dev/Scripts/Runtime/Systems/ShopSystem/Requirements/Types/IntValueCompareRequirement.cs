using System;
using D_Dev.PolymorphicValueSystem;

namespace D_Dev.ShopSystem.Requirements
{
    [Serializable]
    public class IntValueCompareRequirement : ComparableValueRequirement<int>
    {
        #region Constructors

        public IntValueCompareRequirement()
        {
            _value = new IntConstantValue();
            _target = new IntConstantValue();
        }

        #endregion
    }
}
