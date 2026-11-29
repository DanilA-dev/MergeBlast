using UnityEngine;

namespace D_Dev.DamageableSystem
{
    [System.Serializable]
    public struct DamageData
    {
        public float Damage;
        public float Force;
        public float UpwardModifier;
        public ForceMode ForceMode;

        [HideInInspector] public GameObject DamageSource;
        [HideInInspector] public Vector3 HitPoint;

        public Vector3 GetForceDirection(Vector3 receiverPosition)
        {
            var from = DamageSource != null ? DamageSource.transform.position : HitPoint;
            var direction = receiverPosition - from;
            direction.y = 0f;

            if (direction.sqrMagnitude < 0.0001f)
                return UpwardModifier > 0f ? Vector3.up : Vector3.zero;

            return (direction.normalized + Vector3.up * UpwardModifier).normalized;
        }
    }
}
