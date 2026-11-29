#if D_DEV_YANDEX_MOBILE_ADS
using System;
using Cysharp.Threading.Tasks;
using D_Dev.AdsService;
using Sirenix.OdinInspector;
using UnityEngine;
using YandexMobileAds;
using YandexMobileAds.Base;

namespace D_Dev.PluginYandexMobileAds
{
    [Serializable]
    public class YandexMobileAdsModule : IAdsModule
    {
        #region Fields

        [Title("Ad Units")]
        [SerializeField] private string _rewardedAdUnitId = "demo-rewarded-yandex";
        [SerializeField] private string _interstitialAdUnitId = "demo-interstitial-yandex";
        [SerializeField] private string _bannerAdUnitId = "demo-banner-yandex";

        [Title("Settings")]
        [SerializeField] private bool _ageRestricted;
        [SerializeField, SuffixLabel("sec"), Min(0f)] private float _reloadDelay = 10f;
        [SerializeField, SuffixLabel("dp"), Min(0)] private int _maxBannerWidthDp = 320;
        [SerializeField] private AdPosition _bannerPosition = AdPosition.TopCenter;

        private RewardedAdLoader _rewardedLoader;
        private InterstitialAdLoader _interstitialLoader;
        private RewardedAd _rewardedAd;
        private Interstitial _interstitial;
        private Banner _banner;
        private BannerAdSize _bannerSize;

        private Action<AdResult> _rewardedCallback;
        private Action<AdResult> _interstitialCallback;
        private Action<AdResult> _bannerCallback;
        private bool _isRewardedLoading;
        private bool _isInterstitialLoading;
        private bool _rewardReceived;
        private bool _isBannerLoaded;
        private bool _isBannerVisible = true;

        #endregion

        #region Properties

        public bool IsInitialized { get; private set; }
        public float BannerHeight { get; private set; }

        #endregion

        #region Events

        public event Action<float> OnBannerHeightChanged;

        #endregion

        #region Public

        public UniTask Initialize()
        {
            if (Application.isEditor)
                return UniTask.CompletedTask;

            YandexAds.SetAgeRestricted(_ageRestricted);

            _rewardedLoader = new RewardedAdLoader();
            _interstitialLoader = new InterstitialAdLoader();

            LoadRewarded();
            LoadInterstitial();

            IsInitialized = true;
            return UniTask.CompletedTask;
        }

        public void Dispose()
        {
            IsInitialized = false;

            _rewardedLoader?.CancelLoading();
            _interstitialLoader?.CancelLoading();

            DestroyRewarded();
            DestroyInterstitial();
            DestroyBanner();

            _rewardedCallback = null;
            _interstitialCallback = null;
            _bannerCallback = null;
        }

        public bool CanShow(AdType adType)
        {
            if (!IsInitialized || IsAnyAdPlaying())
                return false;

            switch (adType)
            {
                case AdType.Banner:
                    return !string.IsNullOrEmpty(_bannerAdUnitId);
                case AdType.Interstitial:
                    return _interstitial != null;
                case AdType.Rewarded:
                    return _rewardedAd != null;
                default:
                    return false;
            }
        }

        public void ShowRewardedAd(Action<AdResult> callback)
        {
            if (IsAnyAdPlaying())
            {
                callback?.Invoke(AdResult.Failed);
                return;
            }

            if (_rewardedAd == null)
            {
                LoadRewarded();
                callback?.Invoke(AdResult.Failed);
                return;
            }

            _rewardReceived = false;
            _rewardedCallback = callback;
            _rewardedAd.Show();
        }

        public void ShowInterstitialAd(Action<AdResult> callback)
        {
            if (IsAnyAdPlaying())
            {
                callback?.Invoke(AdResult.Failed);
                return;
            }

            if (_interstitial == null)
            {
                LoadInterstitial();
                callback?.Invoke(AdResult.Skipped);
                return;
            }

            _interstitialCallback = callback;
            _interstitial.Show();
        }

        public void ShowBannerAd(Action<AdResult> callback)
        {
            if (string.IsNullOrEmpty(_bannerAdUnitId))
            {
                callback?.Invoke(AdResult.NotSupported);
                return;
            }

            DestroyBanner();
            _bannerCallback = callback;

            var bannerWidthDp = ScreenUtils.ConvertPixelsToDp((int)Screen.safeArea.width);
            if (_maxBannerWidthDp > 0)
                bannerWidthDp = Mathf.Min(bannerWidthDp, _maxBannerWidthDp);

            _bannerSize = BannerAdSize.Sticky(bannerWidthDp);
            _banner = new Banner(_bannerSize, _bannerPosition);
            _banner.OnAdLoaded += OnBannerLoaded;
            _banner.OnAdFailedToLoad += OnBannerFailedToLoad;
            _banner.LoadAd(new AdRequest(_bannerAdUnitId));
        }

        public void SetBannerVisible(bool visible)
        {
            _isBannerVisible = visible;
            ApplyBannerVisibility();
        }

        #endregion

        #region Private

        private bool IsAnyAdPlaying() => _rewardedCallback != null || _interstitialCallback != null;

        private void LoadRewarded()
        {
            if (_rewardedLoader == null || _isRewardedLoading || _rewardedAd != null)
                return;

            _isRewardedLoading = true;
            _rewardedLoader.LoadAd(new AdRequest(_rewardedAdUnitId), OnRewardedLoaded, OnRewardedFailedToLoad);
        }

        private void LoadInterstitial()
        {
            if (_interstitialLoader == null || _isInterstitialLoading || _interstitial != null)
                return;

            _isInterstitialLoading = true;
            _interstitialLoader.LoadAd(new AdRequest(_interstitialAdUnitId), OnInterstitialLoaded, OnInterstitialFailedToLoad);
        }

        private async UniTaskVoid ReloadDelayed(Action load)
        {
            await UniTask.Delay(TimeSpan.FromSeconds(_reloadDelay), DelayType.UnscaledDeltaTime);

            if (IsInitialized)
                load();
        }

        private void DestroyRewarded()
        {
            if (_rewardedAd == null)
                return;

            _rewardedAd.OnAdDismissed -= OnRewardedDismissed;
            _rewardedAd.OnAdFailedToShow -= OnRewardedFailedToShow;
            _rewardedAd.OnRewarded -= OnRewardedRewarded;
            _rewardedAd.Destroy();
            _rewardedAd = null;
        }

        private void DestroyInterstitial()
        {
            if (_interstitial == null)
                return;

            _interstitial.OnAdDismissed -= OnInterstitialDismissed;
            _interstitial.OnAdFailedToShow -= OnInterstitialFailedToShow;
            _interstitial.Destroy();
            _interstitial = null;
        }

        private void DestroyBanner()
        {
            if (_banner == null)
                return;

            _banner.OnAdLoaded -= OnBannerLoaded;
            _banner.OnAdFailedToLoad -= OnBannerFailedToLoad;
            _banner.Destroy();
            _banner = null;
            _bannerSize = null;
            _isBannerLoaded = false;
            SetBannerHeight(0f);
        }

        private void ApplyBannerVisibility()
        {
            if (_banner == null || !_isBannerLoaded)
                return;

            if (_isBannerVisible)
            {
                _banner.Show();
                SetBannerHeight(GetBannerHeightInPixels());
            }
            else
            {
                _banner.Hide();
                SetBannerHeight(0f);
            }
        }

        private void SetBannerHeight(float height)
        {
            if (Mathf.Approximately(BannerHeight, height))
                return;

            BannerHeight = height;
            OnBannerHeightChanged?.Invoke(BannerHeight);
        }

        private float GetBannerHeightInPixels()
        {
            if (_bannerSize == null)
                return 0f;

            float height = _bannerSize.Height;
#if UNITY_IOS
            var widthDp = ScreenUtils.ConvertPixelsToDp(Screen.width);
            if (widthDp > 0)
                height *= (float)Screen.width / widthDp;
#endif
            return Mathf.Max(0f, height);
        }

        private async UniTaskVoid CompleteRewardedNextFrame(AdResult? forcedResult)
        {
            await UniTask.Yield();
            var result = forcedResult ?? (_rewardReceived ? AdResult.Rewarded : AdResult.Skipped);
            DestroyRewarded();
            Complete(ref _rewardedCallback, result);
            LoadRewarded();
        }

        private static void Complete(ref Action<AdResult> callback, AdResult result)
        {
            var pending = callback;
            callback = null;
            pending?.Invoke(result);
        }

        #endregion

        #region Listeners

        private void OnRewardedLoaded(RewardedAd ad)
        {
            _isRewardedLoading = false;
            _rewardedAd = ad;
            _rewardedAd.OnAdDismissed += OnRewardedDismissed;
            _rewardedAd.OnAdFailedToShow += OnRewardedFailedToShow;
            _rewardedAd.OnRewarded += OnRewardedRewarded;
        }

        private void OnRewardedFailedToLoad(AdFailedToLoadEventArgs args)
        {
            _isRewardedLoading = false;
            Debug.LogWarning($"[YandexMobileAdsModule] Rewarded failed to load: {args.Message}");
            ReloadDelayed(LoadRewarded).Forget();
        }

        private void OnRewardedRewarded(object sender, Reward reward) => _rewardReceived = true;
        private void OnRewardedDismissed(object sender, EventArgs args) => CompleteRewardedNextFrame(null).Forget();

        private void OnRewardedFailedToShow(object sender, AdFailureEventArgs args)
        {
            Debug.LogWarning($"[YandexMobileAdsModule] Rewarded failed to show: {args.Message}");
            CompleteRewardedNextFrame(AdResult.Failed).Forget();
        }

        private void OnInterstitialLoaded(Interstitial ad)
        {
            _isInterstitialLoading = false;
            _interstitial = ad;
            _interstitial.OnAdDismissed += OnInterstitialDismissed;
            _interstitial.OnAdFailedToShow += OnInterstitialFailedToShow;
        }

        private void OnInterstitialFailedToLoad(AdFailedToLoadEventArgs args)
        {
            _isInterstitialLoading = false;
            Debug.LogWarning($"[YandexMobileAdsModule] Interstitial failed to load: {args.Message}");
            ReloadDelayed(LoadInterstitial).Forget();
        }

        private void OnInterstitialDismissed(object sender, EventArgs args)
        {
            DestroyInterstitial();
            Complete(ref _interstitialCallback, AdResult.Shown);
            LoadInterstitial();
        }

        private void OnInterstitialFailedToShow(object sender, AdFailureEventArgs args)
        {
            Debug.LogWarning($"[YandexMobileAdsModule] Interstitial failed to show: {args.Message}");
            DestroyInterstitial();
            Complete(ref _interstitialCallback, AdResult.Failed);
            LoadInterstitial();
        }

        private void OnBannerLoaded(object sender, EventArgs args)
        {
            _isBannerLoaded = true;
            ApplyBannerVisibility();
            Complete(ref _bannerCallback, AdResult.Shown);
        }

        private void OnBannerFailedToLoad(object sender, AdFailureEventArgs args)
        {
            Debug.LogWarning($"[YandexMobileAdsModule] Banner failed to load: {args.Message}");
            DestroyBanner();
            Complete(ref _bannerCallback, AdResult.Failed);
        }

        #endregion
    }
}
#endif
