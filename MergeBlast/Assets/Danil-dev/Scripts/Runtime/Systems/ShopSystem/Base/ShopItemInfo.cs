using System;
using System.Collections.Generic;
using D_Dev.PolymorphicValueSystem;
using D_Dev.ShopSystem.Prices;
using D_Dev.ShopSystem.Requirements;
using D_Dev.ShopSystem.Rewards;
using Sirenix.OdinInspector;
using UnityEngine;

namespace D_Dev.ShopSystem
{
    public abstract class ShopItemInfo : ScriptableObject
    {
        #region Fields

        [Title("Info")]
        [SerializeReference] private PolymorphicValue<string> _displayName = new StringConstantValue();
        [SerializeReference] private PolymorphicValue<string> _description = new StringConstantValue();
        [PreviewField(75, ObjectFieldAlignment.Right)]
        [SerializeField] private Sprite _icon;
        [Title("Prices")]
        [SerializeReference] private List<BaseShopItemPrice> _prices = new();
        [Title("Requirements")]
        [ValidateInput(nameof(IsRequirementsValid), "Purchased requirement must be a non-consumable item other than this one")]
        [SerializeReference] private List<IShopRequirement> _requirements = new();
        [Title("Rewards")]
        [SerializeReference] private List<IShopReward> _rewards = new();
        [Title("Debug")]
        [SerializeField] private bool _showDebugInfo;

        [NonSerialized] private bool _isPurchasing;
        [NonSerialized] private bool _isPricesSubscribed;

        private event Action _onChanged;
        public event Action OnPurchased;
        public event Action<BaseShopItemPrice> OnPaymentFailed;

        #endregion

        #region Properties

        public PolymorphicValue<string> DisplayName => _displayName;
        public PolymorphicValue<string> Description => _description;
        public Sprite Icon => _icon;
        public IReadOnlyList<BaseShopItemPrice> Prices => _prices;
        public IReadOnlyList<IShopRequirement> Requirements => _requirements;
        public bool IsPurchasing => _isPurchasing;

        public abstract bool IsConsumable { get; }
        public virtual bool IsOwned => false;
        public virtual bool IsAvailable => AreRequirementsMet();
        public virtual int PriceIndex => 0;
        public virtual string LevelText => string.Empty;

        public ShopItemState State => !IsAvailable ? ShopItemState.Locked
                                    : IsCompleted ? ShopItemState.Completed
                                    : ShopItemState.Available;

        public bool CanPurchase => IsAvailable && !IsCompleted;

        protected abstract bool IsCompleted { get; }

        #endregion

        #region Events

        public event Action OnChanged
        {
            add
            {
                _onChanged += value;
                SubscribePrices();
            }
            remove
            {
                _onChanged -= value;

                if (_onChanged == null)
                    UnsubscribePrices();
            }
        }

        #endregion

        #region ScriptableObject

        protected virtual void OnEnable()
        {
            if (_onChanged != null)
                SubscribePrices();
        }

        protected virtual void OnDisable()
        {
            UnsubscribePrices();
            _isPurchasing = false;
        }

        #endregion

        #region Public

        public BaseShopItemPrice GetPrice(ShopPriceType type, int index = 0)
        {
            var found = 0;
            foreach (var price in _prices)
            {
                if (price == null || price.Type != type)
                    continue;

                if (found == index)
                    return price;

                found++;
            }

            return null;
        }

        public bool TryGetUnmetRequirement(out IShopRequirement requirement)
        {
            foreach (var item in _requirements)
            {
                if (item == null || item.IsMet)
                    continue;

                requirement = item;
                return true;
            }

            requirement = null;
            return false;
        }

        public bool CanPay(BaseShopItemPrice price) => CanPurchase && !_isPurchasing && price != null && price.CanPay(this);

        public void Purchase(BaseShopItemPrice price, Action<bool> onComplete = null)
        {
            if (_isPurchasing || price == null || !_prices.Contains(price) || !CheckCanPurchase())
            {
                onComplete?.Invoke(false);
                return;
            }

            if (!price.CanPay(this))
            {
                FailPayment(price);
                onComplete?.Invoke(false);
                return;
            }

            _isPurchasing = true;
            RaiseChanged();

            price.Pay(this, isSuccess =>
            {
                _isPurchasing = false;

                var isCompleted = isSuccess && CanPurchase;
                if (isCompleted)
                    CompletePurchase();
                else
                    FailPayment(price);

                onComplete?.Invoke(isCompleted);
                RaiseChanged();
            });
        }

        public bool GrantPurchase()
        {
            if (!CanPurchase)
            {
                Log("grant skipped, item cannot be purchased");
                return false;
            }

            CompletePurchase();
            RaiseChanged();
            return true;
        }

        public virtual void Apply() {}

        public virtual bool TryGetSaveState(out int state)
        {
            state = 0;
            return false;
        }

        public virtual void LoadSaveState(int state) {}

        public virtual string GetCurrentValueText() => string.Empty;
        public virtual string GetNextValueText() => string.Empty;

        #endregion

        #region Protected

        protected abstract void OnPurchaseCompleted();

        protected void RaiseChanged() => _onChanged?.Invoke();

        #endregion

        #region Private

        private void SubscribePrices()
        {
            if (_isPricesSubscribed)
                return;

            _isPricesSubscribed = true;

            foreach (var price in _prices)
                price?.Subscribe(RaiseChanged);

            foreach (var requirement in _requirements)
                requirement?.Subscribe(RaiseChanged);
        }

        private void UnsubscribePrices()
        {
            if (!_isPricesSubscribed)
                return;

            _isPricesSubscribed = false;

            foreach (var price in _prices)
                price?.Unsubscribe(RaiseChanged);

            foreach (var requirement in _requirements)
                requirement?.Unsubscribe(RaiseChanged);
        }

        private void CompletePurchase()
        {
            OnPurchaseCompleted();

            foreach (var reward in _rewards)
                reward?.Grant();

            Log("purchased");
            OnPurchased?.Invoke();
        }

        private void FailPayment(BaseShopItemPrice price)
        {
            Log($"payment failed ({price.Type})");
            OnPaymentFailed?.Invoke(price);
        }

        private bool CheckCanPurchase()
        {
            if (!IsAvailable)
            {
                Log("is not available");
                return false;
            }

            if (IsCompleted)
            {
                Log("is completed");
                return false;
            }

            return true;
        }

        private bool AreRequirementsMet()
        {
            foreach (var requirement in _requirements)
            {
                if (requirement != null && !requirement.IsMet)
                    return false;
            }

            return true;
        }

        private bool IsRequirementsValid(List<IShopRequirement> requirements)
        {
            foreach (var requirement in requirements)
            {
                if (requirement is ShopItemPurchasedRequirement purchased && purchased.Item != null &&
                    (purchased.Item == this || purchased.Item.IsConsumable))
                    return false;
            }

            return true;
        }

        private void Log(string message)
        {
            if (_showDebugInfo)
                Debug.Log($"[Shop] {name} {message}");
        }

        #endregion
    }
}
