using Sirenix.OdinInspector;
using UnityEngine;

namespace D_Dev.AdsService.UI
{
    [RequireComponent(typeof(RectTransform))]
    public class BannerOffset : MonoBehaviour
    {
        #region Enums

        public enum OffsetMode
        {
            ShrinkBottom,
            MoveUp
        }

        #endregion

        #region Fields

        [Title("Settings")]
        [SerializeField] private OffsetMode _mode = OffsetMode.ShrinkBottom;
        [SerializeField, SuffixLabel("units")] private float _extraOffset;

        private RectTransform _rectTransform;
        private Canvas _canvas;
        private AdsService _adsService;
        private Vector2 _initialOffsetMin;
        private Vector2 _initialAnchoredPosition;

        #endregion

        #region Monobehaviour

        private void Awake()
        {
            _rectTransform = GetComponent<RectTransform>();
            _initialOffsetMin = _rectTransform.offsetMin;
            _initialAnchoredPosition = _rectTransform.anchoredPosition;
        }

        private void OnEnable()
        {
            _canvas = GetComponentInParent<Canvas>()?.rootCanvas;
            _adsService = AdsService.Instance;

            if (_adsService == null)
                return;

            _adsService.OnBannerHeightChanged += OnBannerHeightChanged;
            Apply(_adsService.BannerHeight);
        }

        private void OnDisable()
        {
            if (_adsService != null)
                _adsService.OnBannerHeightChanged -= OnBannerHeightChanged;

            _adsService = null;
        }

        #endregion

        #region Private

        private void Apply(float bannerHeightPixels)
        {
            var scaleFactor = _canvas != null && _canvas.scaleFactor > 0f ? _canvas.scaleFactor : 1f;
            var offset = bannerHeightPixels > 0f ? bannerHeightPixels / scaleFactor + _extraOffset : 0f;

            switch (_mode)
            {
                case OffsetMode.ShrinkBottom:
                    _rectTransform.offsetMin = new Vector2(_initialOffsetMin.x, _initialOffsetMin.y + offset);
                    break;
                case OffsetMode.MoveUp:
                    _rectTransform.anchoredPosition = new Vector2(_initialAnchoredPosition.x, _initialAnchoredPosition.y + offset);
                    break;
            }
        }

        #endregion

        #region Listeners

        private void OnBannerHeightChanged(float height) => Apply(height);

        #endregion
    }
}
