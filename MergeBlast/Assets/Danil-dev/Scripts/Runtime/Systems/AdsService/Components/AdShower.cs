using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.Events;

namespace D_Dev.AdsService.Components
{
    public class AdShower : MonoBehaviour
    {
        #region Fields

        [SerializeField] private AdType _adType = AdType.Interstitial;

        [FoldoutGroup("Events")]
        [SerializeField] private UnityEvent _onShown;
        [FoldoutGroup("Events")]
        [SerializeField] private UnityEvent _onRewarded;
        [FoldoutGroup("Events")]
        [SerializeField] private UnityEvent _onSkipped;
        [FoldoutGroup("Events")]
        [SerializeField] private UnityEvent _onFailed;
        [FoldoutGroup("Events")]
        [SerializeField] private UnityEvent _onFinished;

        private bool _isShowing;

        #endregion

        #region Public

        public void Show()
        {
            if (_isShowing)
                return;

            var service = AdsService.Instance;
            if (service == null)
            {
                OnAdResult(AdResult.Failed);
                return;
            }

            _isShowing = true;
            service.Show(_adType, OnAdResult);
        }

        #endregion

        #region Listeners

        private void OnAdResult(AdResult result)
        {
            if (this == null)
                return;

            _isShowing = false;

            switch (result)
            {
                case AdResult.Shown:
                    _onShown?.Invoke();
                    break;
                case AdResult.Rewarded:
                    _onRewarded?.Invoke();
                    break;
                case AdResult.Skipped:
                    _onSkipped?.Invoke();
                    break;
                default:
                    _onFailed?.Invoke();
                    break;
            }

            _onFinished?.Invoke();
        }

        #endregion
    }
}
