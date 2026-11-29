using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.Events;

namespace D_Dev.Puppet
{
    public class PuppetBalance : MonoBehaviour
    {
        #region Types

        public enum BalanceState
        {
            Balanced,
            Unbalanced,
            GettingUp
        }

        #endregion

        #region Fields

        [SerializeField, ReadOnly] private BalanceState _state;

        [Title("Components")]
        [SerializeField] private RagdollPuppet _puppet;
        [SerializeField] private Transform _characterRoot;
        [SerializeField] private Rigidbody _characterBody;
        [SerializeField] private Collider _characterCollider;

        [Title("Collisions")]
        [SerializeField] private LayerMask _collisionLayers = ~0;
        [SerializeField, Min(0f)] private float _collisionThreshold = 5f;
        [SerializeField, Min(0f)] private float _impulseDamage = 0.05f;
        [SerializeField, Range(0f, 1f)] private float _muscleDamageRatio = 0.5f;
        [SerializeField, Range(0f, 1f)] private float _neighbourFalloff = 0.5f;

        [Title("Regain")]
        [SerializeField, Min(0f)] private float _regainPinSpeed = 1f;
        [SerializeField, Min(0f)] private float _regainMuscleSpeed = 2f;

        [Title("Balance")]
        [SerializeField, Range(0f, 1f)] private float _loseBalanceThreshold = 0.3f;
        [SerializeField, Range(0f, 1f)] private float _unbalancedMuscleWeight = 0.2f;
        [SerializeField] private string _fallState;
        [SerializeField, Min(0f)] private float _fallTransition = 0.2f;
        [SerializeField] private int _animatorLayer;
        [SerializeField] private bool _followPelvisWhileUnbalanced = true;

        [Title("Get Up")]
        [SerializeField] private bool _canGetUp = true;
        [ShowIf(nameof(_canGetUp))]
        [SerializeField] private bool _autoGetUp;
        [ShowIf(nameof(_canGetUp))]
        [SerializeField, Min(0f)] private float _getUpDelay = 2f;
        [ShowIf(nameof(_canGetUp))]
        [SerializeField, Min(0f)] private float _maxGetUpVelocity = 0.5f;
        [ShowIf(nameof(_canGetUp))]
        [SerializeField] private bool _playGetUpAnimation = true;
        [ShowIf("@_canGetUp && _playGetUpAnimation")]
        [SerializeField] private string _getUpFromBackState = "GetUpBack";
        [ShowIf("@_canGetUp && _playGetUpAnimation")]
        [SerializeField] private string _getUpFromFrontState = "GetUpFront";
        [ShowIf(nameof(_canGetUp))]
        [SerializeField] private bool _feetForwardOnBack = true;
        [ShowIf(nameof(_canGetUp))]
        [SerializeField, Min(0.01f)] private float _getUpBlendTime = 1f;
        [ShowIf("@_canGetUp || _followPelvisWhileUnbalanced")]
        [SerializeField] private LayerMask _groundMask = ~0;
        [ShowIf("@_canGetUp || _followPelvisWhileUnbalanced")]
        [SerializeField, Min(0f)] private float _groundCheckDistance = 2f;

        [FoldoutGroup("Events")]
        public UnityEvent OnLoseBalance;
        [FoldoutGroup("Events")]
        public UnityEvent OnGetUp;
        [FoldoutGroup("Events")]
        public UnityEvent OnRegainBalance;

        private const float FACING_THRESHOLD = 0.0001f;

        private readonly RaycastHit[] _groundHits = new RaycastHit[16];

        private PuppetMuscle _pelvis;
        private Vector3 _pelvisLocalForward;
        private Vector3 _pelvisLocalUp;
        private float _unbalancedTime;
        private float _getUpTime;
        private bool _characterBodyWasKinematic;

        #endregion

        #region Properties

        public BalanceState State => _state;
        public RagdollPuppet Puppet => _puppet;

        public bool CanGetUp
        {
            get => _canGetUp;
            set => _canGetUp = value;
        }

        public bool AutoGetUp
        {
            get => _autoGetUp;
            set => _autoGetUp = value;
        }

        public bool IsReadyToGetUp =>
            _canGetUp &&
            _state == BalanceState.Unbalanced &&
            _pelvis != null &&
            _unbalancedTime >= _getUpDelay &&
            _pelvis.Body.linearVelocity.magnitude <= _maxGetUpVelocity;

        public bool IsLyingOnBack =>
            _pelvis != null && _pelvis.Transform.TransformDirection(_pelvisLocalForward).y > 0f;

        #endregion

        #region Monobehaviour

        private void Awake()
        {
            if (_puppet == null)
                _puppet = GetComponent<RagdollPuppet>();

            if (_characterRoot == null)
                _characterRoot = transform;
        }

        private void Start()
        {
            _pelvis = _puppet.RootMuscle;
            if (_pelvis != null)
            {
                _pelvisLocalForward = _pelvis.Transform.InverseTransformDirection(_characterRoot.forward);
                _pelvisLocalUp = _pelvis.Transform.InverseTransformDirection(_characterRoot.up);
            }

            _puppet.IgnoreCollisionsWith(_characterCollider);
        }

        private void OnEnable()
        {
            if (_puppet != null)
                _puppet.OnMuscleCollision += HandleMuscleCollision;
        }

        private void OnDisable()
        {
            if (_puppet != null)
                _puppet.OnMuscleCollision -= HandleMuscleCollision;
        }

        private void Update()
        {
            if (!_puppet.IsActive)
                return;

            float dt = Time.deltaTime;
            switch (_state)
            {
                case BalanceState.Balanced:
                    Regain(_regainPinSpeed * dt, _regainMuscleSpeed * dt);
                    break;
                case BalanceState.Unbalanced:
                    UpdateUnbalanced(dt);
                    break;
                case BalanceState.GettingUp:
                    UpdateGettingUp(dt);
                    break;
            }
        }

        #endregion

        #region Public

        public void Hit(PuppetMuscle muscle, float damage)
        {
            if (_state == BalanceState.Unbalanced || muscle == null || damage <= 0f)
                return;

            Damage(muscle, damage);

            float neighbourDamage = damage * _neighbourFalloff;
            var muscles = _puppet.Muscles;
            if (muscle.ParentIndex >= 0)
                Damage(muscles[muscle.ParentIndex], neighbourDamage);

            foreach (var child in muscle.Children)
                Damage(muscles[child], neighbourDamage);

            if (_state == BalanceState.Balanced && GetBalance() < _loseBalanceThreshold)
                LoseBalance();
        }

        public void LoseBalance()
        {
            if (_state == BalanceState.Unbalanced)
                return;

            _state = BalanceState.Unbalanced;
            _unbalancedTime = 0f;

            foreach (var muscle in _puppet.Muscles)
            {
                muscle.StatePinWeight = 0f;
                muscle.StateMuscleWeight = _unbalancedMuscleWeight;
            }

            SetCharacterPhysicsActive(false);

            if (!string.IsNullOrEmpty(_fallState) && _puppet.Animator != null)
                _puppet.Animator.CrossFadeInFixedTime(_fallState, _fallTransition, _animatorLayer);

            OnLoseBalance?.Invoke();
        }

        public void GetUp()
        {
            if (!_canGetUp || _state != BalanceState.Unbalanced || _pelvis == null)
                return;

            var pelvis = _pelvis.Transform;
            Vector3 bodyUp = pelvis.TransformDirection(_pelvisLocalUp);
            bool onBack = IsLyingOnBack;

            Vector3 facing = onBack == _feetForwardOnBack ? -bodyUp : bodyUp;
            facing = Vector3.ProjectOnPlane(facing, Vector3.up);

            Vector3 position = GetGroundPoint(pelvis.position);

            Quaternion rotation = facing.sqrMagnitude > FACING_THRESHOLD
                ? Quaternion.LookRotation(facing.normalized, Vector3.up)
                : _characterRoot.rotation;

            _characterRoot.SetPositionAndRotation(position, rotation);
            SetCharacterPhysicsActive(true);
            _puppet.ResetAnimatedVelocities();

            if (_playGetUpAnimation)
                PlayGetUpAnimation(onBack);

            _state = BalanceState.GettingUp;
            _getUpTime = 0f;
            OnGetUp?.Invoke();
        }

        public float GetBalance()
        {
            float sum = 0f;
            int count = 0;

            foreach (var muscle in _puppet.Muscles)
            {
                if (muscle.Group != PuppetMuscleGroup.Hips &&
                    muscle.Group != PuppetMuscleGroup.Leg &&
                    muscle.Group != PuppetMuscleGroup.Foot)
                    continue;

                sum += muscle.StatePinWeight;
                count++;
            }

            if (count > 0)
                return sum / count;

            foreach (var muscle in _puppet.Muscles)
            {
                sum += muscle.StatePinWeight;
                count++;
            }

            return count > 0 ? sum / count : 1f;
        }

        #endregion

        #region Private

        private void HandleMuscleCollision(PuppetMuscle muscle, Collision collision)
        {
            if ((_collisionLayers.value & (1 << collision.gameObject.layer)) == 0)
                return;

            float impulse = collision.impulse.magnitude;
            if (impulse <= _collisionThreshold)
                return;

            Hit(muscle, (impulse - _collisionThreshold) * _impulseDamage);
        }

        private void Damage(PuppetMuscle muscle, float damage)
        {
            muscle.StatePinWeight = Mathf.Clamp01(muscle.StatePinWeight - damage);
            muscle.StateMuscleWeight = Mathf.Clamp01(muscle.StateMuscleWeight - damage * _muscleDamageRatio);
        }

        private void Regain(float pinDelta, float muscleDelta)
        {
            foreach (var muscle in _puppet.Muscles)
            {
                muscle.StatePinWeight = Mathf.MoveTowards(muscle.StatePinWeight, 1f, pinDelta);
                muscle.StateMuscleWeight = Mathf.MoveTowards(muscle.StateMuscleWeight, 1f, muscleDelta);
            }
        }

        private void UpdateUnbalanced(float dt)
        {
            _unbalancedTime += dt;

            if (_followPelvisWhileUnbalanced)
                FollowPelvis();

            if (_autoGetUp && IsReadyToGetUp)
                GetUp();
        }

        private void PlayGetUpAnimation(bool onBack)
        {
            string state = onBack ? _getUpFromBackState : _getUpFromFrontState;
            if (!string.IsNullOrEmpty(state) && _puppet.Animator != null)
                _puppet.Animator.CrossFadeInFixedTime(state, 0f, _animatorLayer);
        }

        private void FollowPelvis()
        {
            if (_pelvis == null)
                return;

            _characterRoot.position = GetGroundPoint(_pelvis.Transform.position);
        }

        private Vector3 GetGroundPoint(Vector3 position)
        {
            int count = Physics.RaycastNonAlloc(position, Vector3.down, _groundHits, _groundCheckDistance, _groundMask, QueryTriggerInteraction.Ignore);
            float closestDistance = float.MaxValue;
            Vector3 groundPoint = position;

            for (int i = 0; i < count; i++)
            {
                var hit = _groundHits[i];
                if (hit.distance >= closestDistance || _puppet.IsMuscle(hit.rigidbody) || hit.collider == _characterCollider)
                    continue;

                closestDistance = hit.distance;
                groundPoint = hit.point;
            }

            return groundPoint;
        }

        private void UpdateGettingUp(float dt)
        {
            float delta = dt / _getUpBlendTime;
            Regain(delta, delta);

            _getUpTime += dt;
            if (_getUpTime < _getUpBlendTime)
                return;

            _state = BalanceState.Balanced;
            OnRegainBalance?.Invoke();
        }

        private void SetCharacterPhysicsActive(bool active)
        {
            if (_characterCollider != null)
                _characterCollider.enabled = active;

            if (_characterBody == null)
                return;

            if (active)
            {
                _characterBody.isKinematic = _characterBodyWasKinematic;
                if (!_characterBody.isKinematic)
                {
                    _characterBody.linearVelocity = Vector3.zero;
                    _characterBody.angularVelocity = Vector3.zero;
                }
            }
            else
            {
                _characterBodyWasKinematic = _characterBody.isKinematic;
                _characterBody.isKinematic = true;
            }
        }

        #endregion

        #region Debug

        [FoldoutGroup("Debug")]
        [Button]
        private void DebugLoseBalance() => LoseBalance();

        [FoldoutGroup("Debug")]
        [Button]
        private void DebugGetUp() => GetUp();

        [FoldoutGroup("Debug")]
        [Button]
        private void DebugHitRoot(float damage = 0.5f) => Hit(_puppet.RootMuscle, damage);

        #endregion
    }
}
