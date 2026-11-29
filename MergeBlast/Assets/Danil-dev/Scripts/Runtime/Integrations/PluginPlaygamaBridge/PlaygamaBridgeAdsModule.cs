#if D_DEV_PLAYGAMA_BRIDGE && UNITY_WEBGL
using System;
using Cysharp.Threading.Tasks;
using D_Dev.AdsService;
using Playgama;
using Playgama.Modules.Advertisement;
using UnityEngine;

namespace D_Dev.PluginPlaygamaBridge
{
    [Serializable]
    public class PlaygamaBridgeAdsModule : IAdsModule
    {
        #region Fields

        [SerializeField] private BannerPosition _bannerPosition = BannerPosition.Bottom;
        [SerializeField] private string _bannerPlacement;
        [SerializeField] private string _interstitialPlacement;
        [SerializeField] private string _rewardedPlacement;
        [Tooltip("Bridge's own minimum delay between interstitials. AdsService already controls the interval.")]
        [SerializeField, Min(0)] private int _bridgeInterstitialDelay;
        [Tooltip("Set Time.timeScale to 0 while an interstitial or rewarded ad is shown and restore the previous value after.")]
        [SerializeField] private bool _pauseTimeDuringAds = true;

        private Action<AdResult> _interstitialCallback;
        private Action<AdResult> _rewardedCallback;
        private bool _rewardReceived;
        private bool _isBannerRequested;
        private bool _isBannerVisible = true;
        private bool _isSubscribed;

        #endregion

        #region Properties

        public bool IsInitialized { get; private set; }
        public float BannerHeight => 0f;

        #endregion

        #region Events

        public event Action<float> OnBannerHeightChanged { add { } remove { } }

        #endregion

        #region Public

        public UniTask Initialize()
        {
            var advertisement = Bridge.advertisement;
            advertisement.interstitialStateChanged += OnInterstitialStateChanged;
            advertisement.rewardedStateChanged += OnRewardedStateChanged;
            advertisement.SetMinimumDelayBetweenInterstitial(_bridgeInterstitialDelay);

            _isSubscribed = true;
            IsInitialized = true;
            return UniTask.CompletedTask;
        }

        public void Dispose()
        {
            if (_isSubscribed && Bridge.instance != null)
            {
                Bridge.advertisement.interstitialStateChanged -= OnInterstitialStateChanged;
                Bridge.advertisement.rewardedStateChanged -= OnRewardedStateChanged;
            }

            ResumeTime();
            _isSubscribed = false;
            IsInitialized = false;
            _interstitialCallback = null;
            _rewardedCallback = null;
        }

        public bool CanShow(AdType adType)
        {
            if (!IsInitialized || IsAnyAdPlaying())
                return false;

            var advertisement = Bridge.advertisement;
            switch (adType)
            {
                case AdType.Banner:
                    return advertisement.isBannerSupported;
                case AdType.Interstitial:
                    return _interstitialCallback == null && advertisement.isInterstitialSupported;
                case AdType.Rewarded:
                    return _rewardedCallback == null && advertisement.isRewardedSupported;
                default:
                    return false;
            }
        }

        public void ShowBannerAd(Action<AdResult> callback)
        {
            if (!Bridge.advertisement.isBannerSupported)
            {
                callback?.Invoke(AdResult.NotSupported);
                return;
            }

            _isBannerRequested = true;
            if (_isBannerVisible)
                Bridge.advertisement.ShowBanner(_bannerPosition, GetPlacement(_bannerPlacement));

            callback?.Invoke(AdResult.Shown);
        }

        public void SetBannerVisible(bool visible)
        {
            if (_isBannerVisible == visible)
                return;

            _isBannerVisible = visible;
            if (!_isBannerRequested || !Bridge.advertisement.isBannerSupported)
                return;

            if (visible)
                Bridge.advertisement.ShowBanner(_bannerPosition, GetPlacement(_bannerPlacement));
            else
                Bridge.advertisement.HideBanner();
        }

        public void ShowInterstitialAd(Action<AdResult> callback)
        {
            if (IsAnyAdPlaying() || _interstitialCallback != null)
            {
                callback?.Invoke(AdResult.Failed);
                return;
            }

            if (!Bridge.advertisement.isInterstitialSupported)
            {
                callback?.Invoke(AdResult.NotSupported);
                return;
            }

            _interstitialCallback = callback;
            PauseTime();
            Bridge.advertisement.ShowInterstitial(GetPlacement(_interstitialPlacement));
        }

        public void ShowRewardedAd(Action<AdResult> callback)
        {
            if (IsAnyAdPlaying() || _rewardedCallback != null)
            {
                callback?.Invoke(AdResult.Failed);
                return;
            }

            if (!Bridge.advertisement.isRewardedSupported)
            {
                callback?.Invoke(AdResult.NotSupported);
                return;
            }

            _rewardReceived = false;
            _rewardedCallback = callback;
            PauseTime();
            Bridge.advertisement.ShowRewarded(GetPlacement(_rewardedPlacement));
        }

        #endregion

        #region Private

        private static bool IsAnyAdPlaying()
        {
            var advertisement = Bridge.advertisement;
            return advertisement.interstitialState == InterstitialState.Opened
                   || advertisement.rewardedState == RewardedState.Opened
                   || advertisement.rewardedState == RewardedState.Rewarded;
        }

        private static string GetPlacement(string placement) => string.IsNullOrEmpty(placement) ? null : placement;

        private void PauseTime()
        {
            if (_pauseTimeDuringAds)
                TimeScaleManager.TimeScaleManager.AddPause(this);
        }

        private void ResumeTime() => TimeScaleManager.TimeScaleManager.RemovePause(this);

        private async UniTaskVoid CompleteInterstitialNextFrame(AdResult result)
        {
            ResumeTime();
            await UniTask.Yield();
            Complete(ref _interstitialCallback, result);
        }

        private async UniTaskVoid CompleteRewardedNextFrame(AdResult result)
        {
            ResumeTime();
            await UniTask.Yield();
            Complete(ref _rewardedCallback, result);
        }

        private static void Complete(ref Action<AdResult> callback, AdResult result)
        {
            Action<AdResult> pending = callback;
            callback = null;
            pending?.Invoke(result);
        }

        #endregion

        #region Listeners

        private void OnInterstitialStateChanged(InterstitialState state)
        {
            if (_interstitialCallback == null)
                return;

            switch (state)
            {
                case InterstitialState.Closed:
                    CompleteInterstitialNextFrame(AdResult.Shown).Forget();
                    break;
                case InterstitialState.Failed:
                    CompleteInterstitialNextFrame(AdResult.Failed).Forget();
                    break;
            }
        }

        private void OnRewardedStateChanged(RewardedState state)
        {
            if (_rewardedCallback == null)
                return;

            switch (state)
            {
                case RewardedState.Rewarded:
                    _rewardReceived = true;
                    break;
                case RewardedState.Closed:
                    CompleteRewardedNextFrame(_rewardReceived ? AdResult.Rewarded : AdResult.Skipped).Forget();
                    break;
                case RewardedState.Failed:
                    CompleteRewardedNextFrame(_rewardReceived ? AdResult.Rewarded : AdResult.Failed).Forget();
                    break;
            }
        }

        #endregion
    }
}
#endif
