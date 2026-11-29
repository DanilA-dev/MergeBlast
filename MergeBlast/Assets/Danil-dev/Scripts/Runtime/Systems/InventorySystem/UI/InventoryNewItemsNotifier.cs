using D_Dev.InventorySystem.Extensions;
using D_Dev.InventorySystem.UI.Filters;
using D_Dev.PolymorphicValueSystem;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.Events;

namespace D_Dev.InventorySystem.UI
{
    public class InventoryNewItemsNotifier : MonoBehaviour
    {
        #region Fields

        [Title("Inventory")]
        [SerializeReference] private PolymorphicValue<Inventory> _inventory = new InventoryScriptableVariableValue();
        [Title("Filter")]
        [SerializeReference] private InventorySlotFilter _filter;

        [PropertyOrder(100)]
        [FoldoutGroup("Events")]
        public UnityEvent OnHasNewItems;
        [PropertyOrder(100)]
        [FoldoutGroup("Events")]
        public UnityEvent OnNoNewItems;

        private Inventory _boundInventory;
        private bool? _hasNewItems;

        #endregion

        #region Properties

        public bool HasNewItems => _hasNewItems ?? false;

        #endregion

        #region Monobehaviour

        private void OnEnable()
        {
            if (_inventory != null)
                _inventory.OnValueChanged += OnInventoryChanged;

            _hasNewItems = null;
            Bind(_inventory?.Value);
        }

        private void OnDisable()
        {
            if (_inventory != null)
                _inventory.OnValueChanged -= OnInventoryChanged;

            Bind(null);
        }

        #endregion

        #region Public

        public void Check()
        {
            var hasNewItems = CheckNewItems();
            if (_hasNewItems == hasNewItems)
                return;

            _hasNewItems = hasNewItems;

            if (hasNewItems)
                OnHasNewItems?.Invoke();
            else
                OnNoNewItems?.Invoke();
        }

        #endregion

        #region Private

        private void Bind(Inventory inventory)
        {
            if (_boundInventory != null)
                _boundInventory.OnNewItemsChanged -= Check;

            _boundInventory = inventory;

            if (_boundInventory != null)
                _boundInventory.OnNewItemsChanged += Check;

            if (isActiveAndEnabled)
                Check();
        }

        private bool CheckNewItems()
        {
            if (_boundInventory == null || !_boundInventory.HasNewItems)
                return false;

            if (_filter == null)
                return true;

            foreach (var item in _boundInventory.NewItems)
            {
                if (_filter.IsValid(item))
                    return true;
            }

            return false;
        }

        #endregion

        #region Listeners

        private void OnInventoryChanged(Inventory inventory) => Bind(inventory);

        #endregion
    }
}
