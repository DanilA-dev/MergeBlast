using Sirenix.OdinInspector;
using UnityEngine;

namespace D_Dev.Utility
{
    [RequireComponent(typeof(RectTransform))]
    public class SafeArea : MonoBehaviour
    {
        #region Fields

        [Title("Edges")]
        [SerializeField] private bool _applyLeft = true;
        [SerializeField] private bool _applyRight = true;
        [SerializeField] private bool _applyTop = true;
        [SerializeField] private bool _applyBottom = true;

        [Title("Editor")]
        [SerializeField] private bool _simulateInEditor;
        [SerializeField, ShowIf(nameof(_simulateInEditor))] private Rect _simulatedSafeArea = new(0f, 0f, 1f, 1f);

        private RectTransform _rectTransform;
        private Rect _lastSafeArea;
        private Vector2Int _lastScreenSize;
        private ScreenOrientation _lastOrientation;

        #endregion

        #region Monobehaviour

        private void Awake()
        {
            _rectTransform = GetComponent<RectTransform>();
        }

        private void OnEnable()
        {
            Refresh(true);
        }

        private void Update()
        {
            Refresh(false);
        }

        #endregion

        #region Public

        [Button]
        public void ForceRefresh()
        {
            if (_rectTransform == null)
                _rectTransform = GetComponent<RectTransform>();

            Refresh(true);
        }

        #endregion

        #region Private

        private void Refresh(bool force)
        {
            var safeArea = GetSafeArea();
            var screenSize = new Vector2Int(Screen.width, Screen.height);

            if (!force && safeArea == _lastSafeArea && screenSize == _lastScreenSize && Screen.orientation == _lastOrientation)
                return;

            _lastSafeArea = safeArea;
            _lastScreenSize = screenSize;
            _lastOrientation = Screen.orientation;

            Apply(safeArea, screenSize);
        }

        private Rect GetSafeArea()
        {
#if UNITY_EDITOR
            if (_simulateInEditor)
            {
                return new Rect(
                    _simulatedSafeArea.x * Screen.width,
                    _simulatedSafeArea.y * Screen.height,
                    _simulatedSafeArea.width * Screen.width,
                    _simulatedSafeArea.height * Screen.height);
            }
#endif
            return Screen.safeArea;
        }

        private void Apply(Rect safeArea, Vector2Int screenSize)
        {
            if (screenSize.x <= 0 || screenSize.y <= 0)
                return;

            var anchorMin = safeArea.position;
            var anchorMax = safeArea.position + safeArea.size;

            anchorMin.x /= screenSize.x;
            anchorMin.y /= screenSize.y;
            anchorMax.x /= screenSize.x;
            anchorMax.y /= screenSize.y;

            if (!_applyLeft)
                anchorMin.x = 0f;

            if (!_applyBottom)
                anchorMin.y = 0f;

            if (!_applyRight)
                anchorMax.x = 1f;

            if (!_applyTop)
                anchorMax.y = 1f;

            _rectTransform.anchorMin = anchorMin;
            _rectTransform.anchorMax = anchorMax;
            _rectTransform.offsetMin = Vector2.zero;
            _rectTransform.offsetMax = Vector2.zero;
        }

        #endregion
    }
}
