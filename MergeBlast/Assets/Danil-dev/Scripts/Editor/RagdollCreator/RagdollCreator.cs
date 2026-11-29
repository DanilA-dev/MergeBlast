using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace D_Dev.RagdollCreator
{
    [Serializable]
    public class RagdollBones
    {
        public Transform Pelvis;
        public Transform Spine;
        public Transform Head;

        public Transform LeftUpperLeg;
        public Transform LeftLowerLeg;
        public Transform LeftFoot;
        public Transform LeftToes;
        public Transform RightUpperLeg;
        public Transform RightLowerLeg;
        public Transform RightFoot;
        public Transform RightToes;

        public Transform LeftUpperArm;
        public Transform LeftLowerArm;
        public Transform LeftHand;
        public Transform RightUpperArm;
        public Transform RightLowerArm;
        public Transform RightHand;

        public bool FillFromAnimator(Animator animator)
        {
            if (animator == null || !animator.isHuman)
                return false;

            Pelvis = animator.GetBoneTransform(HumanBodyBones.Hips);
            Spine = FirstNotNull(
                animator.GetBoneTransform(HumanBodyBones.Chest),
                animator.GetBoneTransform(HumanBodyBones.Spine));
            Head = animator.GetBoneTransform(HumanBodyBones.Head);

            LeftUpperLeg = animator.GetBoneTransform(HumanBodyBones.LeftUpperLeg);
            LeftLowerLeg = animator.GetBoneTransform(HumanBodyBones.LeftLowerLeg);
            LeftFoot = animator.GetBoneTransform(HumanBodyBones.LeftFoot);
            LeftToes = animator.GetBoneTransform(HumanBodyBones.LeftToes);
            RightUpperLeg = animator.GetBoneTransform(HumanBodyBones.RightUpperLeg);
            RightLowerLeg = animator.GetBoneTransform(HumanBodyBones.RightLowerLeg);
            RightFoot = animator.GetBoneTransform(HumanBodyBones.RightFoot);
            RightToes = animator.GetBoneTransform(HumanBodyBones.RightToes);

            LeftUpperArm = animator.GetBoneTransform(HumanBodyBones.LeftUpperArm);
            LeftLowerArm = animator.GetBoneTransform(HumanBodyBones.LeftLowerArm);
            LeftHand = animator.GetBoneTransform(HumanBodyBones.LeftHand);
            RightUpperArm = animator.GetBoneTransform(HumanBodyBones.RightUpperArm);
            RightLowerArm = animator.GetBoneTransform(HumanBodyBones.RightLowerArm);
            RightHand = animator.GetBoneTransform(HumanBodyBones.RightHand);
            return true;
        }

        public List<string> GetMissingRequired()
        {
            var missing = new List<string>();
            Check(Pelvis, nameof(Pelvis));
            Check(Spine, nameof(Spine));
            Check(Head, nameof(Head));
            Check(LeftUpperLeg, nameof(LeftUpperLeg));
            Check(LeftLowerLeg, nameof(LeftLowerLeg));
            Check(RightUpperLeg, nameof(RightUpperLeg));
            Check(RightLowerLeg, nameof(RightLowerLeg));
            Check(LeftUpperArm, nameof(LeftUpperArm));
            Check(LeftLowerArm, nameof(LeftLowerArm));
            Check(RightUpperArm, nameof(RightUpperArm));
            Check(RightLowerArm, nameof(RightLowerArm));
            return missing;

            void Check(Transform t, string boneName)
            {
                if (t == null)
                    missing.Add(boneName);
            }
        }

        private static Transform FirstNotNull(Transform a, Transform b) => a != null ? a : b;
    }

    [Serializable]
    public class RagdollPartSettings
    {
        public float MassWeight;
        public float RadiusScale;
        [Range(-177f, 0f)] public float LowXLimit;
        [Range(0f, 177f)] public float HighXLimit;
        [Range(0f, 177f)] public float YLimit;
        [Range(0f, 177f)] public float ZLimit;

        public RagdollPartSettings(float massWeight, float radiusScale, float lowX, float highX, float y, float z)
        {
            MassWeight = massWeight;
            RadiusScale = radiusScale;
            LowXLimit = lowX;
            HighXLimit = highX;
            YLimit = y;
            ZLimit = z;
        }
    }

    [Serializable]
    public class RagdollCreatorSettings
    {
        public float TotalMass = 70f;
        public RigidbodyInterpolation Interpolation = RigidbodyInterpolation.Interpolate;
        public CollisionDetectionMode CollisionDetection = CollisionDetectionMode.Discrete;
        public bool EnablePreprocessing;
        public bool EnableCollisionWithConnected;

        public RagdollPartSettings Pelvis = new(2.5f, 0f, 0f, 0f, 0f, 0f);
        public RagdollPartSettings Spine = new(2.5f, 0f, -20f, 30f, 20f, 20f);
        public RagdollPartSettings Head = new(1f, 0.3f, -40f, 50f, 25f, 45f);
        public RagdollPartSettings UpperLeg = new(1.5f, 0.3f, -20f, 90f, 30f, 15f);
        public RagdollPartSettings LowerLeg = new(1.5f, 0.25f, -130f, 0f, 0f, 0f);
        public bool IncludeFeet = true;
        public RagdollPartSettings Foot = new(0.5f, 0.5f, -30f, 30f, 0f, 15f);
        public RagdollPartSettings UpperArm = new(1f, 0.25f, -100f, 40f, 80f, 45f);
        public RagdollPartSettings LowerArm = new(1f, 0.2f, -140f, 0f, 0f, 0f);
    }

    public static class RagdollCreator
    {
        #region Types

        private enum ColliderKind
        {
            Capsule,
            Box,
            Sphere
        }

        private class Part
        {
            public Transform Bone;
            public Transform Parent;
            public RagdollPartSettings Settings;
            public ColliderKind Collider;
            public Vector3 CapsuleEnd;
            public Vector3[] BoxPoints;
            public Vector3 Axis;
            public Vector3 SecondaryAxis;
            public Rigidbody Body;
        }

        #endregion

        #region Public

        public static bool Create(Transform characterRoot, RagdollBones bones, RagdollCreatorSettings settings, out string error)
        {
            error = null;
            if (characterRoot == null)
            {
                error = "Character root is not assigned.";
                return false;
            }

            var missing = bones.GetMissingRequired();
            if (missing.Count > 0)
            {
                error = "Missing bones: " + string.Join(", ", missing);
                return false;
            }

            Undo.SetCurrentGroupName("Create Ragdoll");
            int group = Undo.GetCurrentGroup();

            Remove(bones.Pelvis);

            var parts = BuildParts(characterRoot, bones, settings);

            float totalWeight = 0f;
            foreach (var part in parts)
                totalWeight += Mathf.Max(0.0001f, part.Settings.MassWeight);

            foreach (var part in parts)
            {
                part.Body = AddRigidbody(part, settings, totalWeight);
                AddCollider(part, bones, characterRoot);
            }

            foreach (var part in parts)
            {
                if (part.Parent == null)
                    continue;

                var parentPart = parts.Find(p => p.Bone == part.Parent);
                AddJoint(part, parentPart.Body, settings);
            }

            Undo.CollapseUndoOperations(group);
            return true;
        }

        public static void Remove(Transform pelvis)
        {
            if (pelvis == null)
                return;

            Undo.SetCurrentGroupName("Remove Ragdoll");
            int group = Undo.GetCurrentGroup();

            foreach (var joint in pelvis.GetComponentsInChildren<Joint>(true))
                Undo.DestroyObjectImmediate(joint);

            foreach (var body in pelvis.GetComponentsInChildren<Rigidbody>(true))
                Undo.DestroyObjectImmediate(body);

            foreach (var coll in pelvis.GetComponentsInChildren<Collider>(true))
                Undo.DestroyObjectImmediate(coll);

            Undo.CollapseUndoOperations(group);
        }

        #endregion

        #region Parts

        private static List<Part> BuildParts(Transform root, RagdollBones b, RagdollCreatorSettings s)
        {
            Vector3 right = root.right;
            Vector3 up = root.up;
            Vector3 forward = root.forward;

            float hipsWidth = Vector3.Distance(b.LeftUpperLeg.position, b.RightUpperLeg.position);
            float shouldersWidth = Vector3.Distance(b.LeftUpperArm.position, b.RightUpperArm.position);

            var parts = new List<Part>
            {
                new()
                {
                    Bone = b.Pelvis, Settings = s.Pelvis, Collider = ColliderKind.Box,
                    BoxPoints = WithDepth(forward, hipsWidth * 0.35f,
                        b.LeftUpperLeg.position, b.RightUpperLeg.position, b.Spine.position)
                },
                new()
                {
                    Bone = b.Spine, Parent = b.Pelvis, Settings = s.Spine, Collider = ColliderKind.Box,
                    BoxPoints = WithDepth(forward, shouldersWidth * 0.3f,
                        b.Spine.position, b.LeftUpperArm.position, b.RightUpperArm.position),
                    Axis = right, SecondaryAxis = forward
                },
                new()
                {
                    Bone = b.Head, Parent = b.Spine, Settings = s.Head, Collider = ColliderKind.Sphere,
                    Axis = right, SecondaryAxis = forward
                },

                Limb(b.LeftUpperLeg, b.Pelvis, b.LeftLowerLeg.position, s.UpperLeg, right, forward),
                Limb(b.LeftLowerLeg, b.LeftUpperLeg, LimbEnd(b.LeftLowerLeg, b.LeftUpperLeg, b.LeftFoot), s.LowerLeg, right, forward),
                Limb(b.RightUpperLeg, b.Pelvis, b.RightLowerLeg.position, s.UpperLeg, right, forward),
                Limb(b.RightLowerLeg, b.RightUpperLeg, LimbEnd(b.RightLowerLeg, b.RightUpperLeg, b.RightFoot), s.LowerLeg, right, forward),

                Limb(b.LeftUpperArm, b.Spine, b.LeftLowerArm.position, s.UpperArm, up, forward),
                Limb(b.LeftLowerArm, b.LeftUpperArm, LimbEnd(b.LeftLowerArm, b.LeftUpperArm, b.LeftHand), s.LowerArm, up, forward),
                Limb(b.RightUpperArm, b.Spine, b.RightLowerArm.position, s.UpperArm, -up, forward),
                Limb(b.RightLowerArm, b.RightUpperArm, LimbEnd(b.RightLowerArm, b.RightUpperArm, b.RightHand), s.LowerArm, -up, forward),
            };

            if (s.IncludeFeet)
            {
                TryAddFoot(parts, b.LeftFoot, b.LeftToes, b.LeftLowerLeg, s.Foot, root);
                TryAddFoot(parts, b.RightFoot, b.RightToes, b.RightLowerLeg, s.Foot, root);
            }

            return parts;
        }

        private static void TryAddFoot(List<Part> parts, Transform foot, Transform toes, Transform lowerLeg,
            RagdollPartSettings settings, Transform root)
        {
            if (foot == null || lowerLeg == null)
                return;

            parts.Add(new Part
            {
                Bone = foot,
                Parent = lowerLeg,
                Settings = settings,
                Collider = ColliderKind.Box,
                BoxPoints = FootPoints(foot, toes, lowerLeg, settings.RadiusScale, root),
                Axis = root.right,
                SecondaryAxis = root.forward
            });
        }

        private static Vector3[] FootPoints(Transform foot, Transform toes, Transform lowerLeg, float widthScale, Transform root)
        {
            Vector3 up = root.up;
            Vector3 ankle = foot.position;

            Vector3 toeDirection = toes != null
                ? Vector3.ProjectOnPlane(toes.position - ankle, up)
                : Vector3.zero;

            if (toeDirection.sqrMagnitude < 0.0001f)
                toeDirection = Vector3.ProjectOnPlane(root.forward, up) * Vector3.Distance(lowerLeg.position, ankle) * 0.35f;

            float length = toeDirection.magnitude * (toes != null ? 1.4f : 1f);
            Vector3 forward = toeDirection.normalized;
            Vector3 groundAnkle = ankle - up * Vector3.Dot(ankle - root.position, up);

            Vector3 heel = groundAnkle - forward * length * 0.25f;
            Vector3 toeTip = groundAnkle + forward * length;
            Vector3 toeTop = toeTip + up * Vector3.Dot(ankle - groundAnkle, up) * 0.4f;

            return WithDepth(Vector3.Cross(up, forward).normalized, length * widthScale * 0.5f,
                ankle, heel, toeTip, toeTop);
        }

        private static Part Limb(Transform bone, Transform parent, Vector3 end, RagdollPartSettings settings,
            Vector3 axis, Vector3 secondaryAxis)
        {
            return new Part
            {
                Bone = bone,
                Parent = parent,
                Settings = settings,
                Collider = ColliderKind.Capsule,
                CapsuleEnd = end,
                Axis = axis,
                SecondaryAxis = secondaryAxis
            };
        }

        private static Vector3 LimbEnd(Transform bone, Transform parent, Transform child)
        {
            if (child != null)
                return child.position;

            return bone.position + (bone.position - parent.position);
        }

        private static Vector3[] WithDepth(Vector3 forward, float halfDepth, params Vector3[] points)
        {
            var result = new Vector3[points.Length * 2];
            for (int i = 0; i < points.Length; i++)
            {
                result[i * 2] = points[i] + forward * halfDepth;
                result[i * 2 + 1] = points[i] - forward * halfDepth;
            }

            return result;
        }

        #endregion

        #region Components

        private static Rigidbody AddRigidbody(Part part, RagdollCreatorSettings settings, float totalWeight)
        {
            var body = Undo.AddComponent<Rigidbody>(part.Bone.gameObject);
            body.mass = settings.TotalMass * Mathf.Max(0.0001f, part.Settings.MassWeight) / totalWeight;
            body.interpolation = settings.Interpolation;
            body.collisionDetectionMode = settings.CollisionDetection;
            return body;
        }

        private static void AddCollider(Part part, RagdollBones bones, Transform root)
        {
            switch (part.Collider)
            {
                case ColliderKind.Capsule:
                    AddCapsule(part.Bone, part.CapsuleEnd, part.Settings.RadiusScale);
                    break;
                case ColliderKind.Box:
                    AddBox(part.Bone, part.BoxPoints);
                    break;
                case ColliderKind.Sphere:
                    float shoulders = Vector3.Distance(bones.LeftUpperArm.position, bones.RightUpperArm.position);
                    AddSphere(part.Bone, root.up, shoulders * part.Settings.RadiusScale);
                    break;
            }
        }

        private static void AddCapsule(Transform bone, Vector3 endWorld, float radiusScale)
        {
            Vector3 localEnd = bone.InverseTransformPoint(endWorld);
            int direction = LargestAxis(localEnd);
            float length = Mathf.Abs(localEnd[direction]);

            var center = Vector3.zero;
            center[direction] = localEnd[direction] * 0.5f;

            var capsule = Undo.AddComponent<CapsuleCollider>(bone.gameObject);
            capsule.direction = direction;
            capsule.center = center;
            capsule.height = length;
            capsule.radius = length * radiusScale;
        }

        private static void AddBox(Transform bone, Vector3[] worldPoints)
        {
            var bounds = new Bounds(bone.InverseTransformPoint(worldPoints[0]), Vector3.zero);
            for (int i = 1; i < worldPoints.Length; i++)
                bounds.Encapsulate(bone.InverseTransformPoint(worldPoints[i]));

            var box = Undo.AddComponent<BoxCollider>(bone.gameObject);
            box.center = bounds.center;
            box.size = bounds.size;
        }

        private static void AddSphere(Transform bone, Vector3 worldUp, float worldRadius)
        {
            float scale = MaxAbs(bone.lossyScale);
            var sphere = Undo.AddComponent<SphereCollider>(bone.gameObject);
            sphere.radius = worldRadius / scale;
            sphere.center = bone.InverseTransformPoint(bone.position + worldUp * worldRadius);
        }

        private static void AddJoint(Part part, Rigidbody connectedBody, RagdollCreatorSettings settings)
        {
            var s = part.Settings;
            var joint = Undo.AddComponent<ConfigurableJoint>(part.Bone.gameObject);

            joint.axis = part.Bone.InverseTransformDirection(part.Axis).normalized;
            joint.secondaryAxis = part.Bone.InverseTransformDirection(part.SecondaryAxis).normalized;
            joint.anchor = Vector3.zero;
            joint.autoConfigureConnectedAnchor = true;
            joint.connectedBody = connectedBody;

            joint.xMotion = ConfigurableJointMotion.Locked;
            joint.yMotion = ConfigurableJointMotion.Locked;
            joint.zMotion = ConfigurableJointMotion.Locked;

            joint.angularXMotion = Mathf.Approximately(s.LowXLimit, 0f) && Mathf.Approximately(s.HighXLimit, 0f)
                ? ConfigurableJointMotion.Locked
                : ConfigurableJointMotion.Limited;
            joint.angularYMotion = s.YLimit <= 0f ? ConfigurableJointMotion.Locked : ConfigurableJointMotion.Limited;
            joint.angularZMotion = s.ZLimit <= 0f ? ConfigurableJointMotion.Locked : ConfigurableJointMotion.Limited;

            joint.lowAngularXLimit = new SoftJointLimit { limit = s.LowXLimit };
            joint.highAngularXLimit = new SoftJointLimit { limit = s.HighXLimit };
            joint.angularYLimit = new SoftJointLimit { limit = s.YLimit };
            joint.angularZLimit = new SoftJointLimit { limit = s.ZLimit };

            joint.rotationDriveMode = RotationDriveMode.Slerp;
            joint.enablePreprocessing = settings.EnablePreprocessing;
            joint.enableCollision = settings.EnableCollisionWithConnected;
        }

        #endregion

        #region Helpers

        private static int LargestAxis(Vector3 v)
        {
            float x = Mathf.Abs(v.x), y = Mathf.Abs(v.y), z = Mathf.Abs(v.z);
            if (x >= y && x >= z)
                return 0;
            return y >= z ? 1 : 2;
        }

        private static float MaxAbs(Vector3 v) =>
            Mathf.Max(0.0001f, Mathf.Max(Mathf.Abs(v.x), Mathf.Max(Mathf.Abs(v.y), Mathf.Abs(v.z))));

        #endregion
    }
}
