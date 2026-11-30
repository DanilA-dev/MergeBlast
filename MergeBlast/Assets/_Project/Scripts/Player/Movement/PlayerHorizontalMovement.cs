using D_Dev.PolymorphicValueSystem;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.Events;

namespace MergeBlast.Player.Movement
{
    public sealed class PlayerHorizontalMovement : MonoBehaviour
    {
        #region Fields

        [Title("Input")]
        [UnityEngine.Serialization.FormerlySerializedAs("_rawInput")]
        [SerializeReference] private PolymorphicValue<Vector3> _dir = new Vector3ScriptableVariableValue();

        [Title("Movement")]
        [SerializeReference] private PolymorphicValue<float> _speed = new FloatConstantValue { Value = 6f };
        [SerializeReference] private PolymorphicValue<float> _leftLimit = new FloatConstantValue { Value = -4.8f };
        [SerializeReference] private PolymorphicValue<float> _rightLimit = new FloatConstantValue { Value = 4.8f };

        private float _spawnX;
        private float _horizontalVelocity;
        private bool _isStopped;
        

        #endregion

        #region Events

        [SerializeField, FoldoutGroup("Events")] private UnityEvent _onMove = new();
        [SerializeField, FoldoutGroup("Events")] private UnityEvent _onStop = new();

        #endregion

        #region Monobehaviour

        private void Start() => _spawnX = transform.position.x;

        private void Update()
        {
            var deltaTime = Time.deltaTime;
            if (deltaTime <= 0f)
            {
                SetHorizontalVelocity(0f);
                return;
            }

            var speed = Mathf.Max(0f, _speed?.Value ?? 0f);
            var left = _leftLimit?.Value ?? 0f;
            var right = _rightLimit?.Value ?? 0f;

            var position = transform.position;
            var minX = _spawnX + Mathf.Min(left, right);
            var maxX = _spawnX + Mathf.Max(left, right);
            var step = Mathf.MoveTowards(0f, _dir?.Value.x ?? 0f, speed * deltaTime);
            var nextX = Mathf.Clamp(position.x + step, minX, maxX);
            
            if (Mathf.Approximately(nextX, position.x))
            {
                SetHorizontalVelocity(0f);
                if(_isStopped)
                    return;
                
                _isStopped = true;
                _onStop?.Invoke();
                return;
            }
            else
            {
                _isStopped = false;
            }

            var actualVelocity = (nextX - position.x) / deltaTime;
            position.x = nextX;
            transform.position = position;
            SetHorizontalVelocity(actualVelocity);
        }

        private void OnDisable() => SetHorizontalVelocity(0f);

        #endregion

        #region Private

        private void SetHorizontalVelocity(float velocity)
        {
            if (Mathf.Approximately(_horizontalVelocity, velocity))
                return;

            _horizontalVelocity = velocity;
            _onMove.Invoke();
        }

        #endregion
    }
}
