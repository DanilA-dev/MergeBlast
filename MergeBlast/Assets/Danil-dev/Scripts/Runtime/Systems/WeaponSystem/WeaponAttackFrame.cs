using UnityEngine;

namespace D_Dev.WeaponSystem
{
    [System.Serializable]
    public class WeaponAttackFrame
    {
        public AnimationClip Clip;
        [Range(0f, 1f)] public float NormalizedTime = 0.5f;
    }
}
