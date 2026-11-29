using System;
using Cysharp.Threading.Tasks;

namespace D_Dev.AdsService
{
    public interface IAdsModule
    {
        public event Action<float> OnBannerHeightChanged;
        public bool IsInitialized { get; }
        public float BannerHeight { get; }
        public bool CanShow(AdType adType);
        public UniTask Initialize();
        public void Dispose();
        public void ShowBannerAd(Action<AdResult> callback);
        public void SetBannerVisible(bool visible);
        public void ShowInterstitialAd(Action<AdResult> callback);
        public void ShowRewardedAd(Action<AdResult> callback);
    }
}
