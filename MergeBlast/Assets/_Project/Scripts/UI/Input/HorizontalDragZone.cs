using System;
using D_Dev.PolymorphicValueSystem;
using UnityEngine;
using UnityEngine.EventSystems;

namespace MergeBlast.UI.Input
{
    [DefaultExecutionOrder(-10)]
    public sealed class HorizontalDragZone : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        #region Fields

        [SerializeReference] private PolymorphicValue<Transform> _player = new TransformScriptableVariableValue();
        [SerializeReference] private PolymorphicValue<Vector3> _dir = new Vector3ScriptableVariableValue();

        private int? _pointerId;
        private Camera _cam;
        private float _screenX;

        #endregion

        #region Monobehaviour

        private void Awake()
        {
            _cam = Camera.main;
        }

        private void OnDisable() => EndDrag();

        private void Update()
        {
            if (!_pointerId.HasValue || _dir == null)
                return;

            var player = _player?.Value;
            _dir.Value = player != null && _cam != null
                ? Vector3.right * GetHorizontalOffset(_cam, player.position)
                : Vector3.zero;
        }

        #endregion

        #region Public

        public void OnBeginDrag(PointerEventData eventData)
        {
            if (_pointerId.HasValue || eventData.button != PointerEventData.InputButton.Left)
                return;

            _pointerId = eventData.pointerId;
            eventData.eligibleForClick = false;
            OnDrag(eventData);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (_pointerId == eventData.pointerId)
                _screenX = eventData.position.x;
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            if (_pointerId == eventData.pointerId)
                EndDrag();
        }

        #endregion

        #region Private

        private void EndDrag()
        {
            if (!_pointerId.HasValue)
                return;

            _pointerId = null;
            if (_dir != null)
                _dir.Value = Vector3.zero;
        }

        private float GetHorizontalOffset(Camera camera, Vector3 position)
        {
            var from = camera.WorldToScreenPoint(position);
            var to = camera.WorldToScreenPoint(position + Vector3.right);
            if (from.z <= 0f || to.z <= 0f || Mathf.Approximately(from.x, to.x))
                return 0f;

            var fraction = (_screenX - from.x) / (to.x - from.x);
            if (camera.orthographic)
                return fraction;

            var depth = Mathf.LerpUnclamped(to.z, from.z, fraction);
            return depth > 0f ? fraction * from.z / depth : 0f;
        }

        #endregion
    }
}
