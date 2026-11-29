using System;
using D_Dev.PolymorphicValueSystem;
using UnityEngine;

namespace D_Dev.ShopSystem.Requirements
{
    [Serializable]
    public abstract class BaseShopRequirement : IShopRequirement
    {
        #region Fields

        [SerializeReference] private PolymorphicValue<string> _lockedText = new StringConstantValue();

        [NonSerialized] private Action _onChanged;
        [NonSerialized] private bool _isSubscribed;

        #endregion

        #region Properties

        public abstract bool IsMet { get; }
        public PolymorphicValue<string> LockedText => _lockedText;

        #endregion

        #region Public

        public virtual string GetLockedText() => _lockedText?.Value ?? string.Empty;

        public void Subscribe(Action onChanged)
        {
            _onChanged -= onChanged;
            _onChanged += onChanged;

            if (_isSubscribed)
                return;

            _isSubscribed = true;
            SubscribeToSource();
        }

        public void Unsubscribe(Action onChanged)
        {
            _onChanged -= onChanged;

            if (_onChanged != null || !_isSubscribed)
                return;

            _isSubscribed = false;
            UnsubscribeFromSource();
        }

        #endregion

        #region Protected

        protected abstract void SubscribeToSource();
        protected abstract void UnsubscribeFromSource();

        protected void RaiseChanged() => _onChanged?.Invoke();

        #endregion
    }
}
