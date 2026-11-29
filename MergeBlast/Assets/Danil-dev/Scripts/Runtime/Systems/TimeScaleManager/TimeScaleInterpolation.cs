using Sirenix.OdinInspector;
using UnityEngine;

namespace D_Dev.TimeScaleManager
{
    public class TimeScaleInterpolation : MonoBehaviour
    {
        #region Fields

        [SerializeField] private bool _includeChildren;
        [SerializeField] private Rigidbody[] _bodies;
        [SerializeField] private RigidbodyInterpolation _slowInterpolation = RigidbodyInterpolation.Interpolate;
        [SerializeField, Range(0f, 1f)] private float _threshold = 0.99f;

        private RigidbodyInterpolation[] _defaultInterpolations;
        private TimeScaleManager _manager;
        private bool _isSlowed;

        #endregion

        #region Monobehaviour

        private void Reset() => CollectBodies();

        private void Awake()
        {
            _bodies ??= new Rigidbody[0];
            _defaultInterpolations = new RigidbodyInterpolation[_bodies.Length];
            for (int i = 0; i < _bodies.Length; i++)
                _defaultInterpolations[i] = _bodies[i] != null ? _bodies[i].interpolation : RigidbodyInterpolation.None;
        }

        private void OnEnable()
        {
            _manager = TimeScaleManager.Instance;
            if (_manager != null)
                _manager.OnTimeScaleChanged += OnTimeScaleChanged;

            OnTimeScaleChanged(Time.timeScale);
        }

        private void OnDisable()
        {
            if (_manager != null)
                _manager.OnTimeScaleChanged -= OnTimeScaleChanged;

            _manager = null;
            SetSlowed(false);
        }

        #endregion

        #region Private

        [Button]
        private void CollectBodies()
        {
            if (_includeChildren)
            {
                _bodies = GetComponentsInChildren<Rigidbody>(true);
                return;
            }

            var body = GetComponent<Rigidbody>();
            _bodies = body != null ? new[] { body } : new Rigidbody[0];
        }

        private void SetSlowed(bool value)
        {
            if (_isSlowed == value)
                return;

            _isSlowed = value;

            for (int i = 0; i < _bodies.Length; i++)
            {
                if (_bodies[i] != null)
                    _bodies[i].interpolation = value ? _slowInterpolation : _defaultInterpolations[i];
            }
        }

        #endregion

        #region Listeners

        private void OnTimeScaleChanged(float timeScale) => SetSlowed(timeScale > 0f && timeScale < _threshold);

        #endregion
    }
}
