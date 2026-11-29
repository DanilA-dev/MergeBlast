using System;
using System.Collections.Generic;
using UnityEngine;

namespace D_Dev.Puppet
{
    [Serializable]
    public class PuppetMuscle
    {
        #region Fields

        public Rigidbody Body;
        public ConfigurableJoint Joint;
        public PuppetMuscleGroup Group;
        [Range(0f, 1f)] public float MuscleWeight = 1f;
        [Range(0f, 1f)] public float PinWeight = 1f;

        [NonSerialized] internal Vector3 PhysicsPosition;
        [NonSerialized] internal Quaternion PhysicsRotation;
        [NonSerialized] internal Vector3 BodyPosition;
        [NonSerialized] internal Quaternion BodyRotation;
        [NonSerialized] internal Vector3 LastAnimatedPosition;
        [NonSerialized] internal bool HasLastAnimatedPosition;
        [NonSerialized] internal Quaternion StartRelativeRotation;
        [NonSerialized] internal Quaternion JointSpace;
        [NonSerialized] internal Quaternion JointSpaceInverse;
        [NonSerialized] internal float AppliedMuscleWeight;
        [NonSerialized] internal float TargetProfileMuscleWeight = 1f;
        [NonSerialized] internal float TargetProfilePinWeight = 1f;

        [NonSerialized] private readonly List<int> _children = new();

        #endregion

        #region Properties

        public int Index { get; private set; }
        public int ParentIndex { get; internal set; } = -1;
        public IReadOnlyList<int> Children => _children;
        public Transform Transform { get; private set; }
        public Collider[] Colliders { get; private set; }
        public bool HasJoint => Joint != null && Joint.connectedBody != null;

        public float StateMuscleWeight { get; set; } = 1f;
        public float StatePinWeight { get; set; } = 1f;

        public float ProfileMuscleWeight { get; internal set; } = 1f;
        public float ProfilePinWeight { get; internal set; } = 1f;

        public Vector3 AnimatedPosition { get; internal set; }
        public Quaternion AnimatedRotation { get; internal set; }
        public Vector3 AnimatedVelocity { get; internal set; }

        #endregion

        #region Internal

        internal void Init(int index)
        {
            Index = index;
            Transform = Body.transform;
            ParentIndex = -1;
            _children.Clear();
            StateMuscleWeight = 1f;
            StatePinWeight = 1f;
            ProfileMuscleWeight = 1f;
            ProfilePinWeight = 1f;
            TargetProfileMuscleWeight = 1f;
            TargetProfilePinWeight = 1f;
            AppliedMuscleWeight = -1f;
            HasLastAnimatedPosition = false;
            AnimatedPosition = Transform.position;
            AnimatedRotation = Transform.rotation;
            AnimatedVelocity = Vector3.zero;

            var colliders = new List<Collider>();
            foreach (var coll in Transform.GetComponentsInChildren<Collider>(true))
            {
                if (coll.GetComponentInParent<Rigidbody>(true) == Body)
                    colliders.Add(coll);
            }

            Colliders = colliders.ToArray();

            if (!HasJoint)
                return;

            StartRelativeRotation = Quaternion.Inverse(Joint.connectedBody.rotation) * Body.rotation;

            Vector3 right = Joint.axis.normalized;
            Vector3 forward = Vector3.Cross(Joint.axis, Joint.secondaryAxis).normalized;
            Vector3 up = Vector3.Cross(forward, right).normalized;
            JointSpace = Quaternion.LookRotation(forward, up);
            JointSpaceInverse = Quaternion.Inverse(JointSpace);

            Joint.rotationDriveMode = RotationDriveMode.Slerp;
        }

        internal void AddChild(int index) => _children.Add(index);

        #endregion
    }
}
