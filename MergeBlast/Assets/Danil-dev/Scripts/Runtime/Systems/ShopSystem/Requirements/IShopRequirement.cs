using System;
using D_Dev.PolymorphicValueSystem;

namespace D_Dev.ShopSystem.Requirements
{
    public interface IShopRequirement
    {
        public bool IsMet { get; }
        public PolymorphicValue<string> LockedText { get; }

        public string GetLockedText();
        public void Subscribe(Action onChanged);
        public void Unsubscribe(Action onChanged);
    }
}
