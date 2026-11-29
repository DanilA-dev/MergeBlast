using D_Dev.PolymorphicValueSystem;
using D_Dev.PositionRotationConfig;
using D_Dev.StateMachineBehaviour;
using Sirenix.OdinInspector;
using UnityEngine;

namespace D_Dev.Character.States
{
    public class CharacterMoveRandomPointState : CharacterState, ICompletableState
    {
        #region Enums

        private enum PointMode
        {
            AroundStartPosition = 0,
            AroundCurrentPosition = 1,
            Area = 2,
            AwayFromTarget = 3
        }

        #endregion

        #region Fields

        [Title("Move Random Point")]
        [SerializeReference] private PolymorphicValue<Transform> _body = new TransformConstantValue();
        [SerializeField] private PointMode _pointMode;
        [HideIf(nameof(_pointMode), PointMode.Area)]
        [SerializeReference] private PolymorphicValue<float> _minDistance = new FloatConstantValue { Value = 1f };
        [HideIf(nameof(_pointMode), PointMode.Area)]
        [SerializeReference] private PolymorphicValue<float> _maxDistance = new FloatConstantValue { Value = 3f };
        [ShowIf(nameof(_pointMode), PointMode.Area)]
        [SerializeReference] private BasePositionSettings _area = new();
        [ShowIf(nameof(_pointMode), PointMode.AwayFromTarget)]
        [SerializeReference] private PolymorphicValue<Transform> _awayFrom = new TransformConstantValue();
        [ShowIf(nameof(_pointMode), PointMode.AwayFromTarget)]
        [SerializeField, Range(0f, 180f)] private float _awaySpreadAngle = 60f;
        [SerializeReference] private PolymorphicValue<float> _stopDistance = new FloatConstantValue { Value = 0.2f };

        private Vector3 _startPosition;
        private bool _hasStartPosition;
        private Vector3 _targetPoint;
        private bool _isCompleted;

        #endregion

        #region Properties

        public bool IsCompleted => _isCompleted;
        public Vector3 TargetPoint => _targetPoint;

        #endregion

        #region State

        public override void OnEnter()
        {
            base.OnEnter();

            var body = _body.Value;
            if (body == null)
            {
                _isCompleted = true;
                return;
            }

            if (!_hasStartPosition)
            {
                _startPosition = body.position;
                _hasStartPosition = true;
            }

            _targetPoint = GetRandomPoint(body.position);
            _isCompleted = false;
        }

        public override void OnUpdate()
        {
            var body = _body.Value;
            if (_isCompleted || body == null)
                return;

            var direction = _targetPoint - body.position;
            direction.y = 0f;

            if (direction.magnitude <= _stopDistance.Value)
            {
                Complete();
                return;
            }

            var normalized = direction.normalized;

            if (_canRotate)
                _rotationHandler.RotateTowards(GetRotationDirection(normalized));

            if (_canMove)
                _movementController.SetDirection(normalized);
        }

        public override void OnExit()
        {
            base.OnExit();
            _movementController.SetDirection(Vector3.zero);
        }

        #endregion

        #region Public

        public void ResetStartPosition() => _hasStartPosition = false;

        #endregion

        #region Private

        private Vector3 GetRandomPoint(Vector3 bodyPosition)
        {
            Vector3 point;

            if (_pointMode == PointMode.Area && _area != null)
            {
                point = _area.GetPosition();
            }
            else
            {
                var center = _pointMode == PointMode.AroundStartPosition ? _startPosition : bodyPosition;
                var minDistance = _minDistance.Value;
                var distance = Random.Range(minDistance, Mathf.Max(minDistance, _maxDistance.Value));
                point = center + GetDirection(bodyPosition) * distance;
            }

            point.y = bodyPosition.y;
            return point;
        }

        private Vector3 GetDirection(Vector3 bodyPosition)
        {
            var awayFrom = _pointMode == PointMode.AwayFromTarget ? _awayFrom?.Value : null;
            if (awayFrom != null)
            {
                var away = bodyPosition - awayFrom.position;
                away.y = 0f;

                if (away.sqrMagnitude > 0.0001f)
                {
                    var angle = Random.Range(-_awaySpreadAngle, _awaySpreadAngle);
                    return Quaternion.Euler(0f, angle, 0f) * away.normalized;
                }
            }

            var circle = Random.insideUnitCircle.normalized;
            if (circle == Vector2.zero)
                circle = Vector2.up;

            return new Vector3(circle.x, 0f, circle.y);
        }

        private void Complete()
        {
            _isCompleted = true;
            _movementController.SetDirection(Vector3.zero);
        }

        #endregion

        #region Gizmos

        private void OnDrawGizmosSelected()
        {
            if (!Application.isPlaying || _isCompleted)
                return;

            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(_targetPoint, _stopDistance.Value);
        }

        #endregion
    }
}
