#if D_DEV_GAMEPUSH
using System;
using System.Collections.Generic;
using System.Globalization;
using Cysharp.Threading.Tasks;
using D_Dev.IAPService;
using GamePush;
using UnityEngine;

namespace D_Dev.PluginGamePush
{
    [Serializable]
    public class GamePushIAPModule : IIAPModule
    {
        #region Fields

        [SerializeField] private bool _showCurrencySymbol = true;

        private readonly List<string> _unprocessedPurchases = new();
        private Action<IAPPurchaseResult> _purchaseCallback;
        private bool _isPurchasing;

        #endregion

        #region Properties

        public bool IsInitialized { get; private set; }

        #endregion

        #region Public

        public async UniTask Initialize(IReadOnlyList<IAPProductInfo> products)
        {
            await UniTask.WaitUntil(() => GP_Init.isReady);

            if (!GP_Payments.IsPaymentsAvailable())
            {
                Debug.LogWarning("[GamePushIAPModule] Payments are not available on this platform");
                return;
            }

            _unprocessedPurchases.Clear();
            foreach (var purchase in GP_Payments.GetPurchases())
            {
                var productId = GetProductId(purchase, products);
                if (!string.IsNullOrEmpty(productId))
                    _unprocessedPurchases.Add(productId);
            }

            IsInitialized = true;
        }

        public void Dispose()
        {
            _purchaseCallback = null;
            _isPurchasing = false;
            IsInitialized = false;
        }

        public bool TryGetLocalizedPrice(IAPProductInfo product, out string price)
        {
            price = null;

            var storeProduct = product != null ? FindStoreProduct(product.ProductId) : null;
            if (storeProduct == null)
                return false;

            price = storeProduct.price.ToString("0.##", CultureInfo.InvariantCulture);
            if (_showCurrencySymbol && !string.IsNullOrEmpty(storeProduct.currencySymbol))
                price = $"{price} {storeProduct.currencySymbol}";

            return true;
        }

        public void Purchase(IAPProductInfo product, Action<IAPPurchaseResult> callback)
        {
            if (FindStoreProduct(product.ProductId) == null)
            {
                callback?.Invoke(IAPPurchaseResult.UnknownProduct);
                return;
            }

            if (_isPurchasing)
            {
                callback?.Invoke(IAPPurchaseResult.AlreadyPurchasing);
                return;
            }

            _isPurchasing = true;
            _purchaseCallback = callback;
            GP_Payments.Purchase(product.ProductId, OnPurchaseSuccess, OnPurchaseError);
        }

        public void Confirm(IAPProductInfo product)
        {
            _unprocessedPurchases.Remove(product.ProductId);

            if (product.Type != IAPProductType.Consumable)
                return;

            GP_Payments.Consume(product.ProductId, null,
                () => Debug.LogWarning($"[GamePushIAPModule] Failed to consume {product.ProductId}"));
        }

        public IReadOnlyList<string> GetUnprocessedPurchases() => new List<string>(_unprocessedPurchases);

        #endregion

        #region Private

        private static FetchProducts FindStoreProduct(string productId)
        {
            foreach (var product in GP_Payments.GetProducts())
            {
                if (IsSameProduct(productId, product.tag, product.id))
                    return product;
            }

            return null;
        }

        private static string GetProductId(FetchPlayerPurchases purchase, IReadOnlyList<IAPProductInfo> products)
        {
            foreach (var product in products)
            {
                if (product != null && IsSameProduct(product.ProductId, purchase.tag, purchase.productId))
                    return product.ProductId;
            }

            return string.IsNullOrEmpty(purchase.tag) ? purchase.productId.ToString() : purchase.tag;
        }

        private static bool IsSameProduct(string productId, string tag, int id)
        {
            if (string.IsNullOrEmpty(productId))
                return false;

            return productId == tag || (int.TryParse(productId, out var parsedId) && parsedId == id);
        }

        private void Complete(IAPPurchaseResult result)
        {
            var callback = _purchaseCallback;
            _purchaseCallback = null;
            _isPurchasing = false;

            CompleteNextFrame(callback, result).Forget();
        }

        private static async UniTaskVoid CompleteNextFrame(Action<IAPPurchaseResult> callback, IAPPurchaseResult result)
        {
            await UniTask.Yield();
            callback?.Invoke(result);
        }

        #endregion

        #region Listeners

        private void OnPurchaseSuccess(string productId) => Complete(IAPPurchaseResult.Success);

        private void OnPurchaseError() => Complete(IAPPurchaseResult.Failed);

        #endregion
    }
}
#endif
