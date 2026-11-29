using System;
using UnityEngine;

namespace D_Dev.ShopSystem.Requirements
{
    [Serializable]
    public class ShopItemPurchasedRequirement : BaseShopRequirement
    {
        #region Fields

        [SerializeField] private ShopItemInfo _item;

        #endregion

        #region Properties

        public ShopItemInfo Item => _item;
        public override bool IsMet => _item != null && _item.IsOwned;

        #endregion

        #region Protected

        protected override void SubscribeToSource()
        {
            if (_item != null)
                _item.OnChanged += RaiseChanged;
        }

        protected override void UnsubscribeFromSource()
        {
            if (_item != null)
                _item.OnChanged -= RaiseChanged;
        }

        #endregion
    }
}
