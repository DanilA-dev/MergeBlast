using D_Dev.ScriptableVariables;
using UnityEngine;
using UnityEngine.AI;

namespace D_Dev.PolymorphicValueSystem
{
    [System.Serializable]
    public abstract class Vector3Value : PolymorphicValue<Vector3> { }

    [System.Serializable]
    public sealed class Vector3ConstantValue : ConstantValue<Vector3>
    {
        #region Cloning

        public override PolymorphicValue<Vector3> Clone()
        {
            return new Vector3ConstantValue { _value = _value };
        }

        #endregion
    }

    [System.Serializable]
    public sealed class Vector3ScriptableVariableValue : ScriptableVariableValue<Vector3ScriptableVariable,Vector3>
    {
        #region Cloning

        public override PolymorphicValue<Vector3> Clone()
        {
            return new Vector3ScriptableVariableValue { _variable = _variable };
        }

        #endregion
    }

    [System.Serializable]
    public sealed class DirectionToTransformValue : Vector3Value
    {
        #region Fields

        [SerializeReference] private PolymorphicValue<Transform> _from = new TransformConstantValue();
        [SerializeReference] private PolymorphicValue<Transform> _to = new TransformConstantValue();
        [SerializeField] private bool _ignoreY = true;
        [SerializeField] private bool _invert;

        #endregion

        #region Properties

        public override Vector3 Value
        {
            get
            {
                var from = _from?.Value;
                var to = _to?.Value;
                if (from == null || to == null)
                    return Vector3.zero;

                var direction = to.position - from.position;
                if (_ignoreY)
                    direction.y = 0f;

                if (_invert)
                    direction = -direction;

                return direction.sqrMagnitude > 0.0001f ? direction.normalized : Vector3.zero;
            }
            set {}
        }

        #endregion

        #region Cloning

        public override PolymorphicValue<Vector3> Clone()
        {
            return new DirectionToTransformValue
            {
                _from = _from?.Clone(),
                _to = _to?.Clone(),
                _ignoreY = _ignoreY,
                _invert = _invert
            };
        }

        #endregion
    }

    [System.Serializable]
    public sealed class NavMeshPathDirectionValue : Vector3Value
    {
        #region Fields

        [SerializeReference] private PolymorphicValue<Transform> _from = new TransformConstantValue();
        [SerializeReference] private PolymorphicValue<Transform> _to = new TransformConstantValue();
        [SerializeField, Min(0f)] private float _repathInterval = 0.25f;
        [SerializeField, Min(0.01f)] private float _cornerReachDistance = 0.3f;
        [SerializeField, Min(0.01f)] private float _sampleRadius = 2f;
        [SerializeField] private int _areaMask = NavMesh.AllAreas;

        private const int MaxCorners = 32;

        private NavMeshPath _path;
        private readonly Vector3[] _corners = new Vector3[MaxCorners];
        private int _cornerCount;
        private int _cornerIndex;
        private float _nextRepathTime;

        #endregion

        #region Properties

        public override Vector3 Value
        {
            get
            {
                var from = _from?.Value;
                var to = _to?.Value;
                if (from == null || to == null)
                    return Vector3.zero;

                var fromPosition = from.position;
                var toPosition = to.position;

                if (Time.time >= _nextRepathTime)
                    Repath(fromPosition, toPosition);

                var targetPosition = _cornerCount > 0 ? GetCurrentCorner(fromPosition, toPosition) : toPosition;

                var direction = targetPosition - fromPosition;
                direction.y = 0f;

                return direction.sqrMagnitude > 0.0001f ? direction.normalized : Vector3.zero;
            }
            set {}
        }

        #endregion

        #region Private

        private void Repath(Vector3 fromPosition, Vector3 toPosition)
        {
            _nextRepathTime = Time.time + _repathInterval;
            _cornerCount = 0;
            _cornerIndex = 0;

            if (!NavMesh.SamplePosition(fromPosition, out var fromHit, _sampleRadius, _areaMask))
                return;

            if (!NavMesh.SamplePosition(toPosition, out var toHit, _sampleRadius, _areaMask))
                return;

            _path ??= new NavMeshPath();

            if (!NavMesh.CalculatePath(fromHit.position, toHit.position, _areaMask, _path))
                return;

            if (_path.status == NavMeshPathStatus.PathInvalid)
                return;

            var count = _path.GetCornersNonAlloc(_corners);
            if (count < 2)
                return;

            _cornerCount = count;
            _cornerIndex = 1;
        }

        private Vector3 GetCurrentCorner(Vector3 fromPosition, Vector3 toPosition)
        {
            var reachSqr = _cornerReachDistance * _cornerReachDistance;
            var lastIndex = _cornerCount - 1;

            while (_cornerIndex < lastIndex && HorizontalSqrDistance(fromPosition, _corners[_cornerIndex]) <= reachSqr)
                _cornerIndex++;

            return _cornerIndex >= lastIndex ? toPosition : _corners[_cornerIndex];
        }

        private static float HorizontalSqrDistance(Vector3 a, Vector3 b)
        {
            var delta = b - a;
            delta.y = 0f;
            return delta.sqrMagnitude;
        }

        #endregion

        #region Cloning

        public override PolymorphicValue<Vector3> Clone()
        {
            return new NavMeshPathDirectionValue
            {
                _from = _from?.Clone(),
                _to = _to?.Clone(),
                _repathInterval = _repathInterval,
                _cornerReachDistance = _cornerReachDistance,
                _sampleRadius = _sampleRadius,
                _areaMask = _areaMask
            };
        }

        #endregion
    }
}
