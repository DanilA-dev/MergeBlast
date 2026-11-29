using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using Sirenix.OdinInspector;
using UnityEngine;

namespace D_Dev.AdsService
{
    [Serializable]
    public class DebugAdsModule : IAdsModule
    {
        #region Fields

        [Title("Settings")]
        [SerializeField] private bool _editorOnly = true;
        [SerializeField, SuffixLabel("sec")] private float _initializeDelay;
        [SerializeField, SuffixLabel("sec")] private float _showDelay = 1f;

        [Title("Results")]
        [SerializeField] private AdResult _bannerResult = AdResult.Shown;
        [SerializeField] private AdResult _interstitialResult = AdResult.Shown;
        [SerializeField] private AdResult _rewardedResult = AdResult.Rewarded;

        [Title("Banner")]
        [SerializeField, SuffixLabel("dp"), Min(0f)] private float _bannerHeightDp = 50f;

        private CancellationTokenSource _cts;
        private bool _isBannerShown;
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

        public async UniTask Initialize()
        {
            if (_editorOnly && !Application.isEditor)
                return;

            _cts = new CancellationTokenSource();

            if (await Wait(_initializeDelay))
                return;

            IsInitialized = true;
        }

        public void Dispose()
        {
            IsInitialized = false;
            _isBannerShown = false;
            SetBannerHeight(0f);
            _cts?.Cancel();
            _cts?.Dispose();
            _cts = null;
        }

        public bool CanShow(AdType adType) => IsInitialized;

        public void ShowBannerAd(Action<AdResult> callback) => ShowBanner(callback).Forget();
        public void ShowInterstitialAd(Action<AdResult> callback) => Show(_interstitialResult, callback).Forget();
        public void ShowRewardedAd(Action<AdResult> callback) => Show(_rewardedResult, callback).Forget();

        public void SetBannerVisible(bool visible)
        {
            _isBannerVisible = visible;
            UpdateBannerHeight();
        }

        #endregion

        #region Private

        private async UniTaskVoid Show(AdResult result, Action<AdResult> callback)
        {
            if (await Wait(_showDelay))
                return;

            callback?.Invoke(result);
        }

        private async UniTaskVoid ShowBanner(Action<AdResult> callback)
        {
            if (await Wait(_showDelay))
                return;

            _isBannerShown = _bannerResult == AdResult.Shown;
            UpdateBannerHeight();
            callback?.Invoke(_bannerResult);
        }

        private void UpdateBannerHeight() => SetBannerHeight(_isBannerShown && _isBannerVisible ? DpToPixels(_bannerHeightDp) : 0f);

        private void SetBannerHeight(float height)
        {
            if (Mathf.Approximately(BannerHeight, height))
                return;

            BannerHeight = height;
            OnBannerHeightChanged?.Invoke(BannerHeight);
        }

        private static float DpToPixels(float dp)
        {
            const float DEFAULT_DPI = 160f;
            var dpi = Screen.dpi > 0f ? Screen.dpi : DEFAULT_DPI;
            return dp * dpi / DEFAULT_DPI;
        }

        private async UniTask<bool> Wait(float seconds)
        {
            if (seconds <= 0f)
                return false;

            return await UniTask.Delay(TimeSpan.FromSeconds(seconds), DelayType.Realtime, cancellationToken: _cts.Token)
                .SuppressCancellationThrow();
        }

        #endregion
    }
}
