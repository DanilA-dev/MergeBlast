using UnityEngine;

namespace D_Dev.AdsService.UI
{
    public class BannerBlocker : MonoBehaviour
    {
        #region Fields

        private AdsService _adsService;

        #endregion

        #region Monobehaviour

        private void OnEnable()
        {
            _adsService = AdsService.Instance;
            if (_adsService != null)
                _adsService.AddBannerBlocker(this);
        }

        private void OnDisable()
        {
            if (_adsService != null)
                _adsService.RemoveBannerBlocker(this);

            _adsService = null;
        }

        #endregion
    }
}
