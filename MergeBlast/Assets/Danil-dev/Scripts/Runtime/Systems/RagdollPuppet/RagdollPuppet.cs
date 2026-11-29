using System;
using System.Collections.Generic;
using Sirenix.OdinInspector;
using UnityEngine;

namespace D_Dev.Puppet
{
    [DefaultExecutionOrder(-10000)]
    public class RagdollPuppet : MonoBehaviour
    {
        #region Types

        public enum PuppetMode
        {
            Active,
            Kinematic,
            Disabled
        }

        #endregion

        #region Fields

        [Title("Components")]
        [SerializeField] private Animator _animator;
        [SerializeField] private Transform _puppetRoot;
        [SerializeField] private Collider[] _ignoredColliders;

        [Title("Mode")]
        [SerializeField] private PuppetMode _mode = PuppetMode.Active;

        [Title("Weights")]
        [SerializeField, Range(0f, 1f)] private float _muscleWeight = 1f;
        [SerializeField, Range(0f, 1f)] private float _pinWeight = 1f;
        [SerializeField, Range(0f, 1f)] private float _mappingWeight = 1f;

        [Title("Muscles")]
        [SerializeField, Min(0f)] private float _muscleSpring = 1000f;
        [SerializeField, Min(0f)] private float _muscleDamper = 50f;
        [SerializeField, Min(0f)] private float _maxMuscleForce = 100000f;
        [SerializeField] private bool _scaleByMass = true;

        [Title("Pin")]
        [SerializeField, Min(0f)] private float _pinSpring = 300f;
        [SerializeField, Min(0f)] private float _pinDamper = 20f;
        [SerializeField, Min(0f)] private float _maxPinAcceleration = 1000f;

        [Title("Bodies")]
        [SerializeField, Min(1)] private int _solverIterations = 12;
        [SerializeField, Min(1f)] private float _maxAngularVelocity = 50f;
        [SerializeField] private bool _internalCollisions;

        [FoldoutGroup("Muscles List")]
        [SerializeField] private List<PuppetMuscle> _muscles = new();

        public event Action<PuppetMuscle, Collision> OnMuscleCollision;
        public event Action<PuppetMode> OnModeChanged;

        private const float WEIGHT_EPSILON = 0.001f;

        private readonly Dictionary<Rigidbody, PuppetMuscle> _musclesByBody = new();
        private PuppetMuscle _rootMuscle;
        private PuppetMode _appliedMode;
        private bool _initialized;
        private bool _hasPhysicsPose;
        private bool _hasAnimatedPose;
        private bool _hasInterpolatedBodies;
        private bool _snapRequested;
        private float _profileBlendSpeed = float.MaxValue;

        #endregion

        #region Properties

        public PuppetMode Mode
        {
            get => _mode;
            set => SetMode(value);
        }

        public float MuscleWeight
        {
            get => _muscleWeight;
            set => _muscleWeight = Mathf.Clamp01(value);
        }

        public float PinWeight
        {
            get => _pinWeight;
            set => _pinWeight = Mathf.Clamp01(value);
        }

        public float MappingWeight
        {
            get => _mappingWeight;
            set => _mappingWeight = Mathf.Clamp01(value);
        }

        public Animator Animator => _animator;
        public IReadOnlyList<PuppetMuscle> Muscles => _muscles;
        public PuppetMuscle RootMuscle => _rootMuscle;
        public bool IsInitialized => _initialized;
        public bool IsActive => _initialized && _mode == PuppetMode.Active;

        #endregion

        #region Monobehaviour

        private void Awake() => Init();

        private void OnDisable()
        {
            _hasPhysicsPose = false;
            _hasAnimatedPose = false;
        }

        private void FixedUpdate()
        {
            if (!IsActive)
                return;

            BlendProfile(Time.fixedDeltaTime);
            UpdateDrives();

            if (_hasAnimatedPose)
                ApplyPins();
        }

        private void Update()
        {
            if (!_initialized)
                return;

            if (_mode != _appliedMode)
                ApplyMode(_mode);

            if (_mode == PuppetMode.Active)
                CapturePhysicsPose();
            else
                _hasPhysicsPose = false;
        }

        private void LateUpdate()
        {
            if (!_initialized || _mode == PuppetMode.Disabled)
                return;

            CaptureAnimatedPose(Time.deltaTime);

            if (_mode != PuppetMode.Active || !_hasPhysicsPose)
                return;

            UpdateMuscleTargets();

            if (_snapRequested)
            {
                _snapRequested = false;
                SetVelocitiesFromAnimation();
                return;
            }

            WriteVisualPose();
        }

        #endregion

        #region Public

        public void SetMode(PuppetMode mode)
        {
            _mode = mode;
            if (_initialized && _mode != _appliedMode)
                ApplyMode(_mode);
        }

        public void SnapToAnimation() => _snapRequested = true;

        public void Translate(Vector3 offset)
        {
            foreach (var muscle in _muscles)
            {
                var body = muscle.Body;
                var position = body.position + offset;
                body.position = position;
                muscle.Transform.position = position;
                muscle.BodyPosition += offset;
                muscle.PhysicsPosition += offset;
                muscle.AnimatedPosition += offset;
                muscle.LastAnimatedPosition += offset;

                if (body.isKinematic)
                    continue;

                body.linearVelocity = Vector3.zero;
                body.angularVelocity = Vector3.zero;
            }
        }

        public void ApplyProfile(PuppetProfile profile)
        {
            if (profile == null)
                return;

            foreach (var muscle in _muscles)
            {
                profile.GetWeights(muscle.Group, out var muscleWeight, out var pinWeight);
                muscle.TargetProfileMuscleWeight = muscleWeight;
                muscle.TargetProfilePinWeight = pinWeight;
            }

            SetProfileBlendTime(profile.BlendTime);
        }

        public void ResetProfile(float blendTime = 0f)
        {
            foreach (var muscle in _muscles)
            {
                muscle.TargetProfileMuscleWeight = 1f;
                muscle.TargetProfilePinWeight = 1f;
            }

            SetProfileBlendTime(blendTime);
        }

        public void ResetAnimatedVelocities()
        {
            foreach (var muscle in _muscles)
            {
                muscle.HasLastAnimatedPosition = false;
                muscle.AnimatedVelocity = Vector3.zero;
            }
        }

        public bool TryGetMuscle(Rigidbody body, out PuppetMuscle muscle)
        {
            muscle = null;
            return body != null && _musclesByBody.TryGetValue(body, out muscle);
        }

        public bool IsMuscle(Rigidbody body) => body != null && _musclesByBody.ContainsKey(body);

        public void IgnoreCollisionsWith(Collider other, bool ignore = true)
        {
            if (other == null)
                return;

            foreach (var muscle in _muscles)
            {
                foreach (var coll in muscle.Colliders)
                    Physics.IgnoreCollision(coll, other, ignore);
            }
        }

        [FoldoutGroup("Muscles List")]
        [Button]
        public void CollectMuscles()
        {
            var root = _puppetRoot != null ? _puppetRoot : transform;
            var animator = _animator != null ? _animator : GetComponentInChildren<Animator>();
            var humanBones = BuildHumanBoneMap(animator);

            var muscleBodies = new HashSet<Rigidbody>();
            foreach (var joint in root.GetComponentsInChildren<ConfigurableJoint>(true))
            {
                var body = joint.GetComponent<Rigidbody>();
                if (body != null)
                    muscleBodies.Add(body);

                if (joint.connectedBody != null && joint.connectedBody.transform.IsChildOf(root))
                    muscleBodies.Add(joint.connectedBody);
            }

            _muscles.Clear();
            foreach (var body in root.GetComponentsInChildren<Rigidbody>(true))
            {
                if (!muscleBodies.Contains(body))
                    continue;

                var joint = body.GetComponent<ConfigurableJoint>();
                _muscles.Add(new PuppetMuscle
                {
                    Body = body,
                    Joint = joint,
                    Group = GetGroup(body.transform, joint, humanBones)
                });
            }
        }

        #endregion

        #region Internal

        internal void HandleMuscleCollision(PuppetMuscle muscle, Collision collision)
        {
            if (!_initialized || IsMuscle(collision.rigidbody))
                return;

            OnMuscleCollision?.Invoke(muscle, collision);
        }

        #endregion

        #region Init

        private void Init()
        {
            if (_animator == null)
                _animator = GetComponentInChildren<Animator>();

            if (_puppetRoot == null)
                _puppetRoot = transform;

            if (_muscles.Count == 0)
                CollectMuscles();

            _muscles.RemoveAll(m => m.Body == null);
            _muscles.Sort((a, b) => GetDepth(a.Body.transform).CompareTo(GetDepth(b.Body.transform)));

            if (_animator != null && _animator.updateMode == AnimatorUpdateMode.Fixed)
                Debug.LogWarning($"{nameof(RagdollPuppet)}: Animator update mode must be Normal or UnscaledTime.", this);

            _musclesByBody.Clear();
            for (int i = 0; i < _muscles.Count; i++)
            {
                var muscle = _muscles[i];
                muscle.Init(i);
                _musclesByBody[muscle.Body] = muscle;

                muscle.Body.solverIterations = _solverIterations;
                muscle.Body.maxAngularVelocity = _maxAngularVelocity;

                if (muscle.Body.interpolation != RigidbodyInterpolation.None)
                    _hasInterpolatedBodies = true;

                if (!muscle.Body.TryGetComponent(out PuppetMuscleCollisionBroadcaster broadcaster))
                    broadcaster = muscle.Body.gameObject.AddComponent<PuppetMuscleCollisionBroadcaster>();
                broadcaster.Setup(this, muscle);
            }

            foreach (var muscle in _muscles)
            {
                if (muscle.HasJoint && _musclesByBody.TryGetValue(muscle.Joint.connectedBody, out var parent))
                {
                    muscle.ParentIndex = parent.Index;
                    parent.AddChild(muscle.Index);
                }
                else if (_rootMuscle == null)
                {
                    _rootMuscle = muscle;
                }
            }

            SetupCollisions();

            _initialized = true;
            ApplyMode(_mode);
        }

        private void SetupCollisions()
        {
            if (_ignoredColliders != null)
            {
                foreach (var ignored in _ignoredColliders)
                    IgnoreCollisionsWith(ignored);
            }

            if (_internalCollisions)
                return;

            var colliders = new List<Collider>();
            foreach (var muscle in _muscles)
                colliders.AddRange(muscle.Colliders);

            for (int i = 0; i < colliders.Count; i++)
            {
                for (int j = i + 1; j < colliders.Count; j++)
                    Physics.IgnoreCollision(colliders[i], colliders[j]);
            }
        }

        private void ApplyMode(PuppetMode mode)
        {
            bool wasKinematicMode = _appliedMode == PuppetMode.Kinematic;

            foreach (var muscle in _muscles)
            {
                muscle.Body.isKinematic = mode != PuppetMode.Active;
                muscle.AppliedMuscleWeight = -1f;

                foreach (var coll in muscle.Colliders)
                    coll.enabled = mode != PuppetMode.Disabled;
            }

            if (mode == PuppetMode.Active && wasKinematicMode)
                SetVelocitiesFromAnimation();

            if (mode == PuppetMode.Disabled)
                ResetAnimatedVelocities();

            _hasPhysicsPose = false;
            _appliedMode = mode;
            OnModeChanged?.Invoke(mode);
        }

        #endregion

        #region Pose

        private void CapturePhysicsPose()
        {
            foreach (var muscle in _muscles)
            {
                var body = muscle.Body;
                bool interpolated = body.interpolation != RigidbodyInterpolation.None;

                muscle.BodyPosition = body.position;
                muscle.BodyRotation = body.rotation;
                muscle.PhysicsPosition = interpolated ? muscle.Transform.position : body.position;
                muscle.PhysicsRotation = interpolated ? muscle.Transform.rotation : body.rotation;
            }

            _hasPhysicsPose = true;
        }

        private void CaptureAnimatedPose(float deltaTime)
        {
            foreach (var muscle in _muscles)
            {
                Vector3 position = muscle.Transform.position;

                muscle.AnimatedVelocity = muscle.HasLastAnimatedPosition && deltaTime > 0f
                    ? (position - muscle.LastAnimatedPosition) / deltaTime
                    : Vector3.zero;

                muscle.AnimatedPosition = position;
                muscle.AnimatedRotation = muscle.Transform.rotation;
                muscle.LastAnimatedPosition = position;
                muscle.HasLastAnimatedPosition = true;
            }

            _hasAnimatedPose = true;
        }

        private void WriteVisualPose()
        {
            bool blend = _mappingWeight < 1f - WEIGHT_EPSILON;

            foreach (var muscle in _muscles)
            {
                Vector3 position = blend
                    ? Vector3.Lerp(muscle.AnimatedPosition, muscle.PhysicsPosition, _mappingWeight)
                    : muscle.PhysicsPosition;
                Quaternion rotation = blend
                    ? Quaternion.Slerp(muscle.AnimatedRotation, muscle.PhysicsRotation, _mappingWeight)
                    : muscle.PhysicsRotation;

                muscle.Transform.SetPositionAndRotation(position, rotation);
            }

            if (!blend && !_hasInterpolatedBodies)
                return;

            Physics.SyncTransforms();

            foreach (var muscle in _muscles)
            {
                muscle.Body.position = muscle.BodyPosition;
                muscle.Body.rotation = muscle.BodyRotation;
            }
        }

        private void SetVelocitiesFromAnimation()
        {
            foreach (var muscle in _muscles)
            {
                if (muscle.Body.isKinematic)
                    continue;

                muscle.Body.linearVelocity = muscle.AnimatedVelocity;
                muscle.Body.angularVelocity = Vector3.zero;
            }
        }

        #endregion

        #region Physics

        private void SetProfileBlendTime(float blendTime) =>
            _profileBlendSpeed = blendTime > 0f ? 1f / blendTime : float.MaxValue;

        private void BlendProfile(float deltaTime)
        {
            float delta = _profileBlendSpeed * deltaTime;
            foreach (var muscle in _muscles)
            {
                muscle.ProfileMuscleWeight = Mathf.MoveTowards(muscle.ProfileMuscleWeight, muscle.TargetProfileMuscleWeight, delta);
                muscle.ProfilePinWeight = Mathf.MoveTowards(muscle.ProfilePinWeight, muscle.TargetProfilePinWeight, delta);
            }
        }

        private void UpdateDrives()
        {
            foreach (var muscle in _muscles)
            {
                if (!muscle.HasJoint)
                    continue;

                float weight = Mathf.Clamp01(_muscleWeight * muscle.MuscleWeight * muscle.ProfileMuscleWeight * muscle.StateMuscleWeight);
                if (Mathf.Abs(weight - muscle.AppliedMuscleWeight) < WEIGHT_EPSILON)
                    continue;

                float mass = _scaleByMass ? muscle.Body.mass : 1f;
                muscle.Joint.slerpDrive = new JointDrive
                {
                    positionSpring = _muscleSpring * weight * mass,
                    positionDamper = _muscleDamper * weight * mass,
                    maximumForce = _maxMuscleForce
                };
                muscle.AppliedMuscleWeight = weight;
            }
        }

        private void UpdateMuscleTargets()
        {
            foreach (var muscle in _muscles)
            {
                if (!muscle.HasJoint || muscle.ParentIndex < 0)
                    continue;

                var parent = _muscles[muscle.ParentIndex];
                Quaternion animatedRelative = Quaternion.Inverse(parent.AnimatedRotation) * muscle.AnimatedRotation;

                muscle.Joint.targetRotation = muscle.JointSpaceInverse
                                              * (Quaternion.Inverse(animatedRelative) * muscle.StartRelativeRotation)
                                              * muscle.JointSpace;
            }
        }

        private void ApplyPins()
        {
            foreach (var muscle in _muscles)
            {
                float weight = _pinWeight * muscle.PinWeight * muscle.ProfilePinWeight * muscle.StatePinWeight;
                if (weight <= WEIGHT_EPSILON)
                    continue;

                var body = muscle.Body;
                Vector3 acceleration = (muscle.AnimatedPosition - body.position) * _pinSpring
                                       + (muscle.AnimatedVelocity - body.linearVelocity) * _pinDamper;

                body.AddForce(Vector3.ClampMagnitude(acceleration * weight, _maxPinAcceleration), ForceMode.Acceleration);
            }
        }

        #endregion

        #region Helpers

        private static Dictionary<Transform, HumanBodyBones> BuildHumanBoneMap(Animator animator)
        {
            var map = new Dictionary<Transform, HumanBodyBones>();
            if (animator == null || !animator.isHuman)
                return map;

            for (var bone = HumanBodyBones.Hips; bone < HumanBodyBones.LastBone; bone++)
            {
                var t = animator.GetBoneTransform(bone);
                if (t != null)
                    map.TryAdd(t, bone);
            }

            return map;
        }

        private static PuppetMuscleGroup GetGroup(Transform bone, ConfigurableJoint joint,
            Dictionary<Transform, HumanBodyBones> humanBones)
        {
            if (!humanBones.TryGetValue(bone, out var humanBone))
                return joint == null ? PuppetMuscleGroup.Hips : PuppetMuscleGroup.Spine;

            switch (humanBone)
            {
                case HumanBodyBones.Hips:
                    return PuppetMuscleGroup.Hips;
                case HumanBodyBones.Head:
                    return PuppetMuscleGroup.Head;
                case HumanBodyBones.LeftShoulder:
                case HumanBodyBones.RightShoulder:
                case HumanBodyBones.LeftUpperArm:
                case HumanBodyBones.RightUpperArm:
                case HumanBodyBones.LeftLowerArm:
                case HumanBodyBones.RightLowerArm:
                    return PuppetMuscleGroup.Arm;
                case HumanBodyBones.LeftHand:
                case HumanBodyBones.RightHand:
                    return PuppetMuscleGroup.Hand;
                case HumanBodyBones.LeftUpperLeg:
                case HumanBodyBones.RightUpperLeg:
                case HumanBodyBones.LeftLowerLeg:
                case HumanBodyBones.RightLowerLeg:
                    return PuppetMuscleGroup.Leg;
                case HumanBodyBones.LeftFoot:
                case HumanBodyBones.RightFoot:
                case HumanBodyBones.LeftToes:
                case HumanBodyBones.RightToes:
                    return PuppetMuscleGroup.Foot;
                default:
                    return PuppetMuscleGroup.Spine;
            }
        }

        private static int GetDepth(Transform t)
        {
            int depth = 0;
            while (t.parent != null)
            {
                t = t.parent;
                depth++;
            }

            return depth;
        }

        #endregion
    }
}
