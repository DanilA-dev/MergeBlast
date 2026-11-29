using System;
using System.Collections.Generic;
using System.Linq;
using D_Dev.Singleton;
using UnityEngine;

namespace D_Dev.AdsService
{
    #region Enums

    public enum AdType
    {
        Banner,
        Interstitial,
        Rewarded
    }

    public enum AdResult
    {
        Shown, 
        Rewarded,  
        Skipped,    
        Failed,     
        NotSupported
    }

    #endregion
    
    public class AdsService : BaseSingleton<AdsService>
    {
        
        #region Fields

        [SerializeField] private bool _loadAllTypesOnStart = true;
        [SerializeField] private bool _showBannerOnStart;
        [SerializeField, Min(0f)] private float _interstitialInterval;
        [SerializeField, Min(0f)] private float _firstInterstitialDelay;
        [SerializeField] private bool _resetInterstitialIntervalOnRewarded;
        [SerializeReference] private List<IAdsModule> _adsModules = new();

        private Dictionary<AdType, bool> _adTypes = new Dictionary<AdType, bool>
        {
            { AdType.Banner, false },
            { AdType.Interstitial, false },
            { AdType.Rewarded, false }
        };

        private readonly HashSet<object> _bannerBlockers = new();
        private float _lastInterstitialTime;

        #endregion

        #region Properties

        public bool IsBannerBlocked => _bannerBlockers.Count > 0;

        public float BannerHeight
        {
            get
            {
                foreach (var module in _adsModules)
                {
                    if (module != null && module.IsInitialized)
                        return module.BannerHeight;
                }

                return 0f;
            }
        }

        #endregion

        #region Events

        public event Action<float> OnBannerHeightChanged;

        #endregion

        #region Monobehaviour

        private void Start() => InitializeAdsModules();
        private void OnDestroy() => DisposeAdsModules();

        #endregion

        #region Public
        public void SetAdTypeLoadState(AdType adType, bool isLoaded) => _adTypes[adType] = isLoaded;
        public void LoadInterstitialAd() => SetAdTypeLoadState(AdType.Interstitial, true);
        public void LoadRewardedAd() => SetAdTypeLoadState(AdType.Rewarded, true);
        public void LoadBannerAd() => SetAdTypeLoadState(AdType.Banner, true);
        
        public void LoadAllAdTypes()
        {
            foreach (var adType in _adTypes.Keys.ToList())
                SetAdTypeLoadState(adType, true);
        }

        public bool CanShow(AdType adType)
        {
            if (!_adTypes[adType])
                return false;

            if (adType == AdType.Interstitial && !IsInterstitialTimerReady())
                return false;

            foreach (var module in _adsModules)
            {
                if (module != null && module.IsInitialized)
                    return module.CanShow(adType);
            }

            return false;
        }

        public void Show(AdType adType, Action<AdResult> callback)
        {
            switch (adType)
            {
                case AdType.Banner:
                    ShowBanner(callback);
                    break;
                case AdType.Interstitial:
                    ShowInterstitial(callback);
                    break;
                case AdType.Rewarded:
                    ShowRewarded(callback);
                    break;
                default:
                    callback?.Invoke(AdResult.NotSupported);
                    break;
            }
        }

        public void ShowBanner() => ShowBanner(null);

        public void ShowBanner(Action<AdResult> callback)
        {
            if (!_adTypes[AdType.Banner])
            {
                Debug.Log("[AdsService] Banner ad is not loaded");
                callback?.Invoke(AdResult.Failed);
                return;
            }
        
            foreach (var module in _adsModules)
            {
                if(module == null)
                    continue;
                
                if (module.IsInitialized)
                {
                    module.SetBannerVisible(!IsBannerBlocked);
                    module.ShowBannerAd((result) => {
                        Debug.Log("[AdsService] " + module.GetType().Name + " banner ad result: " + result);
                        callback?.Invoke(result);
                    });
                    return;
                }
            }
        
            Debug.Log("[AdsService] No banner ad modules are initialized");
            callback?.Invoke(AdResult.Failed);
        }

        public void AddBannerBlocker(object blocker)
        {
            if (blocker == null || !_bannerBlockers.Add(blocker))
                return;

            if (_bannerBlockers.Count == 1)
                SetBannerVisible(false);
        }

        public void RemoveBannerBlocker(object blocker)
        {
            if (blocker == null || !_bannerBlockers.Remove(blocker))
                return;

            if (_bannerBlockers.Count == 0)
                SetBannerVisible(true);
        }

        public void ShowInterstitial(Action<AdResult> callback)
        {
            if (!_adTypes[AdType.Interstitial])
            {
                Debug.Log("[AdsService] Interstitial ad is not loaded");
                callback?.Invoke(AdResult.Failed);
                return;
            }
 
            foreach (var module in _adsModules)
            {
                if (module == null) continue;
                if (module.IsInitialized)
                {
                    _lastInterstitialTime = Time.realtimeSinceStartup;
                    module.ShowInterstitialAd((result) => {
                        Debug.Log($"[AdsService] {module.GetType().Name} interstitial ad result: {result}");
                        callback?.Invoke(result);
                    });
                    return;
                }
            }
 
            Debug.Log("[AdsService] No interstitial ad modules are initialized");
            callback?.Invoke(AdResult.Failed);
        }

        public void ShowRewarded(Action<AdResult> callback)
        {
            if (!_adTypes[AdType.Rewarded])
            {
                Debug.Log("[AdsService] Rewarded ad is not loaded");
                callback?.Invoke(AdResult.Failed);
                return;
            }
 
            foreach (var module in _adsModules)
            {
                if (module == null) continue;
                if (module.IsInitialized)
                {
                    module.ShowRewardedAd((result) => {
                        Debug.Log($"[AdsService] {module.GetType().Name} rewarded ad result: {result}");
                        if (_resetInterstitialIntervalOnRewarded && (result == AdResult.Rewarded || result == AdResult.Skipped))
                            _lastInterstitialTime = Time.realtimeSinceStartup;
                        callback?.Invoke(result);
                    });
                    return;
                }
            }
 
            Debug.Log("[AdsService] No rewarded ad modules are initialized");
            callback?.Invoke(AdResult.Failed);
        }
        
        #endregion

        #region Private
        private async void InitializeAdsModules()
        {
            foreach (var module in _adsModules)
            {
                if(module == null)
                    continue;

                module.OnBannerHeightChanged += OnModuleBannerHeightChanged;
                await module.Initialize();
                Debug.Log($"[AdsModule] Initialized module {module.GetType().Name}");
            }
            
            if(_loadAllTypesOnStart)
                LoadAllAdTypes();

            if (_showBannerOnStart)
                ShowBanner();
        }

        private bool IsInterstitialTimerReady()
        {
            var now = Time.realtimeSinceStartup;
            return now >= _firstInterstitialDelay && now - _lastInterstitialTime >= _interstitialInterval;
        }

        private void SetBannerVisible(bool visible)
        {
            foreach (var module in _adsModules)
            {
                if (module != null && module.IsInitialized)
                    module.SetBannerVisible(visible);
            }
        }

        private void DisposeAdsModules()
        {
            foreach (var module in _adsModules)
            {
                if(module == null)
                    continue;

                module.OnBannerHeightChanged -= OnModuleBannerHeightChanged;
                module.Dispose();
            }
        }
        #endregion

        #region Listeners

        private void OnModuleBannerHeightChanged(float height) => OnBannerHeightChanged?.Invoke(height);

        #endregion
    }
}
