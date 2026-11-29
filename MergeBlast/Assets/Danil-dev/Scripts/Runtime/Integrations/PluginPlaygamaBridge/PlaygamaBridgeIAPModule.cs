#if D_DEV_PLAYGAMA_BRIDGE && UNITY_WEBGL
using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using D_Dev.IAPService;
using Playgama;
using UnityEngine;

namespace D_Dev.PluginPlaygamaBridge
{
    [Serializable]
    public class PlaygamaBridgeIAPModule : IIAPModule
    {
        #region Fields

        private const string ID_KEY = "id";
        private const string PRICE_KEY = "price";

        private readonly Dictionary<string, string> _prices = new();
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
            if (!Bridge.payments.isSupported)
            {
                Debug.LogWarning("[PlaygamaBridgeIAPModule] Payments are not supported on this platform");
                return;
            }

            _prices.Clear();
            foreach (var item in await GetCatalog())
            {
                if (item.TryGetValue(ID_KEY, out var id) && !string.IsNullOrEmpty(id))
                    _prices[id] = item.TryGetValue(PRICE_KEY, out var price) ? price : null;
            }

            if (_prices.Count == 0)
            {
                Debug.LogWarning("[PlaygamaBridgeIAPModule] Payments catalog is empty");
                return;
            }

            _unprocessedPurchases.Clear();
            foreach (var purchase in await GetPurchases())
            {
                if (purchase.TryGetValue(ID_KEY, out var id) && IsKnownProduct(id, products))
                    _unprocessedPurchases.Add(id);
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
            return product != null
                   && _prices.TryGetValue(product.ProductId, out price)
                   && !string.IsNullOrEmpty(price);
        }

        public void Purchase(IAPProductInfo product, Action<IAPPurchaseResult> callback)
        {
            if (!_prices.ContainsKey(product.ProductId))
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
            Bridge.payments.Purchase(product.ProductId, OnPurchaseCompleted);
        }

        public void Confirm(IAPProductInfo product)
        {
            _unprocessedPurchases.Remove(product.ProductId);

            if (product.Type != IAPProductType.Consumable)
                return;

            Bridge.payments.ConsumePurchase(product.ProductId, (success, _) =>
            {
                if (!success)
                    Debug.LogWarning($"[PlaygamaBridgeIAPModule] Failed to consume {product.ProductId}");
            });
        }

        public IReadOnlyList<string> GetUnprocessedPurchases() => new List<string>(_unprocessedPurchases);

        #endregion

        #region Private

        private static UniTask<List<Dictionary<string, string>>> GetCatalog()
        {
            var source = new UniTaskCompletionSource<List<Dictionary<string, string>>>();
            Bridge.payments.GetCatalog((success, items) =>
            {
                if (!success)
                    Debug.LogWarning("[PlaygamaBridgeIAPModule] Failed to get catalog");

                source.TrySetResult(success && items != null ? items : new List<Dictionary<string, string>>());
            });
            return source.Task;
        }

        private static UniTask<List<Dictionary<string, string>>> GetPurchases()
        {
            var source = new UniTaskCompletionSource<List<Dictionary<string, string>>>();
            Bridge.payments.GetPurchases((success, items) =>
            {
                if (!success)
                    Debug.LogWarning("[PlaygamaBridgeIAPModule] Failed to get purchases");

                source.TrySetResult(success && items != null ? items : new List<Dictionary<string, string>>());
            });
            return source.Task;
        }

        private static bool IsKnownProduct(string productId, IReadOnlyList<IAPProductInfo> products)
        {
            if (string.IsNullOrEmpty(productId))
                return false;

            foreach (var product in products)
            {
                if (product != null && product.ProductId == productId)
                    return true;
            }

            return false;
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

        private void OnPurchaseCompleted(bool success, Dictionary<string, string> purchase)
            => Complete(success ? IAPPurchaseResult.Success : IAPPurchaseResult.Failed);

        #endregion
    }
}
#endif
