using System;
using D_Dev.InventorySystem;
using D_Dev.InventorySystem.Extensions;
using D_Dev.PolymorphicValueSystem;
using D_Dev.ShopSystem.Rewards;
using Sirenix.OdinInspector;
using UnityEngine;

namespace D_Dev.ShopSystem.Extensions
{
    [Serializable]
    public class InventoryItemReward : IShopReward
    {
        #region Fields

        [SerializeReference] private PolymorphicValue<Inventory> _inventory = new InventoryScriptableVariableValue();
        [SerializeField, Required] private InventoryItemEntityInfo _item;
        [SerializeField, Min(1)] private int _amount = 1;

        #endregion

        #region Public

        public void Grant()
        {
            var inventory = _inventory?.Value;
            if (inventory == null || _item == null)
            {
                Debug.LogError("[InventoryItemReward] Inventory or item is not assigned");
                return;
            }

            inventory.AddItem(_item, _amount);
        }

        #endregion
    }
}
