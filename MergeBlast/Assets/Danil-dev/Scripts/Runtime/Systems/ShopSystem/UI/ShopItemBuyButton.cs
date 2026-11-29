using System;
using D_Dev.PolymorphicValueSystem;
using D_Dev.ShopSystem.Prices;
using Sirenix.OdinInspector;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace D_Dev.ShopSystem.UI
{
    public class ShopItemBuyButton : MonoBehaviour
    {
        #region Enums

        public enum ButtonState
        {
            None = 0,
            Hidden = 1,
            Unavailable = 2,
            Completed = 3,
            Ready = 4,
            NotEnoughCurrency = 5,
            Paying = 6
        }

        #endregion

        #region Fields

        private const float DynamicRefreshInterval = 0.2f;

        [Title("Item")]
        [SerializeField] private ShopItemInfo _info;
        [Title("Price")]
        [SerializeField] private ShopPriceType _priceType;
        [SerializeField, Min(0)] private int _priceTypeIndex;
        [SerializeField] private bool _showOnlyAsFallback;
        [SerializeField] private bool _hideWhenCannotPay;
        [Title("UI")]
        [SerializeField] private Button _button;
        [SerializeField] private TMP_Text _priceText;
        [SerializeField] private Image _icon;
        [SerializeReference] private PolymorphicValue<string> _completedText = new StringConstantValue();
        [SerializeReference] private PolymorphicValue<string> _freeText = new StringConstantValue();

        [FoldoutGroup("Click Result Events")]
        [SerializeField] private UnityEvent _onPurchased;
        [FoldoutGroup("Click Result Events")]
        [SerializeField] private UnityEvent _onPaymentFailed;
        [FoldoutGroup("State Events")]
        [SerializeField] private UnityEvent _onReady;
        [FoldoutGroup("State Events")]
        [SerializeField] private UnityEvent _onNotEnoughCurrency;
        [FoldoutGroup("State Events")]
        [SerializeField] private UnityEvent _onPaying;
        [FoldoutGroup("State Events")]
        [SerializeField] private UnityEvent _onCompleted;
        [FoldoutGroup("State Events")]
        [SerializeField] private UnityEvent _onUnavailable;
        [FoldoutGroup("State Events")]
        [SerializeField] private UnityEvent _onHidden;

        private BaseShopItemPrice _price;
        private ButtonState _state;
        private bool _isSubscribed;
        private bool _isHidePending;
        private bool _isEnabling;
        private float _nextDynamicRefreshTime;

        public event Action<ShopItemInfo> OnPurchased;
        public event Action<ShopItemInfo> OnPaymentFailed;

        #endregion

        #region Properties

        public ShopItemInfo Info => _info;
        public BaseShopItemPrice Price => _price;
        public ButtonState State => _state;

        #endregion

        #region Monobehaviour

        private void Awake()
        {
            if (_button != null)
                _button.onClick.AddListener(OnClicked);

            Subscribe();
        }

        private void OnEnable()
        {
            _price = FindPrice();
            Subscribe();
            _state = ButtonState.None;
            _isHidePending = false;
            _isEnabling = true;
            Refresh();
            _isEnabling = false;
        }

        private void OnDestroy()
        {
            if (_button != null)
                _button.onClick.RemoveListener(OnClicked);

            Unsubscribe();
        }

        private void Update()
        {
            if (_isHidePending)
            {
                _isHidePending = false;
                gameObject.SetActive(false);
                return;
            }

            if (_price == null || !_price.IsDynamic || Time.unscaledTime < _nextDynamicRefreshTime)
                return;

            _nextDynamicRefreshTime = Time.unscaledTime + DynamicRefreshInterval;
            Refresh();
        }

        #endregion

        #region Public

        public void Init(ShopItemInfo info)
        {
            Unsubscribe();
            _info = info;
            _price = FindPrice();
            _state = ButtonState.None;
            Subscribe();
            Refresh();
        }

        #endregion

        #region Private

        private BaseShopItemPrice FindPrice() => _info != null ? _info.GetPrice(_priceType, _priceTypeIndex) : null;

        private void Subscribe()
        {
            if (_isSubscribed || _info == null)
                return;

            _isSubscribed = true;
            _info.OnChanged += OnInfoChanged;
        }

        private void Unsubscribe()
        {
            if (!_isSubscribed)
                return;

            _isSubscribed = false;

            if (_info != null)
                _info.OnChanged -= OnInfoChanged;
        }

        public void Refresh()
        {
            var state = GetState();

            SetSelfVisible(state != ButtonState.Hidden);

            if (state != ButtonState.Hidden)
            {
                _priceText?.SetText(GetPriceText(state));

                if (_icon != null)
                {
                    var icon = _price.GetIcon(_info);
                    _icon.sprite = icon;
                    _icon.gameObject.SetActive(icon != null && state != ButtonState.Completed && !_price.IsFree(_info));
                }
            }

            if (_button != null)
                _button.interactable = state is ButtonState.Ready or ButtonState.NotEnoughCurrency;

            if (state == _state)
                return;

            _state = state;
            InvokeStateEvent(state);
        }

        private ButtonState GetState()
        {
            if (_info == null || _price == null || !_price.IsSupported)
                return ButtonState.Hidden;

            if (!_info.IsAvailable)
                return _showOnlyAsFallback ? ButtonState.Hidden : ButtonState.Unavailable;

            if (_info.State == ShopItemState.Completed)
                return _showOnlyAsFallback ? ButtonState.Hidden : ButtonState.Completed;

            if (_showOnlyAsFallback && CanPayWithOtherPrice())
                return ButtonState.Hidden;

            if (_hideWhenCannotPay && !_price.CanPay(_info))
                return ButtonState.Hidden;

            if (_info.IsPurchasing)
                return ButtonState.Paying;

            return _price.CanPay(_info) ? ButtonState.Ready : ButtonState.NotEnoughCurrency;
        }

        private void SetSelfVisible(bool value)
        {
            if (value)
            {
                _isHidePending = false;
                if (!gameObject.activeSelf)
                    gameObject.SetActive(true);
                return;
            }

            if (!gameObject.activeSelf)
                return;

            if (_isEnabling)
                _isHidePending = true;
            else
                gameObject.SetActive(false);
        }

        private bool CanPayWithOtherPrice()
        {
            foreach (var price in _info.Prices)
            {
                if (price != null && price != _price && price.CanPay(_info))
                    return true;
            }

            return false;
        }

        private string GetPriceText(ButtonState state)
        {
            if (state == ButtonState.Completed)
                return _completedText?.Value;

            if (_price.IsFree(_info))
                return _freeText?.Value;

            return _price.GetLabel(_info);
        }

        private void InvokeStateEvent(ButtonState state)
        {
            switch (state)
            {
                case ButtonState.Hidden:
                    _onHidden?.Invoke();
                    break;
                case ButtonState.Unavailable:
                    _onUnavailable?.Invoke();
                    break;
                case ButtonState.Completed:
                    _onCompleted?.Invoke();
                    break;
                case ButtonState.Ready:
                    _onReady?.Invoke();
                    break;
                case ButtonState.NotEnoughCurrency:
                    _onNotEnoughCurrency?.Invoke();
                    break;
                case ButtonState.Paying:
                    _onPaying?.Invoke();
                    break;
            }
        }

        #endregion

        #region Listeners

        private void OnInfoChanged()
        {
            if (this == null)
            {
                Unsubscribe();
                return;
            }

            Refresh();
        }

        private void OnClicked()
        {
            if (_info == null || _price == null || _info.IsPurchasing)
                return;

            var info = _info;
            info.Purchase(_price, isSuccess =>
            {
                if (this == null)
                    return;

                if (isSuccess)
                {
                    OnPurchased?.Invoke(info);
                    _onPurchased?.Invoke();
                }
                else
                {
                    OnPaymentFailed?.Invoke(info);
                    _onPaymentFailed?.Invoke();
                }

                Refresh();
            });
        }

        #endregion
    }
}
