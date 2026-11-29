using System;
using System.Collections.Generic;
using Sirenix.OdinInspector;
using UnityEngine;

namespace D_Dev.Puppet
{
    [CreateAssetMenu(menuName = "D-Dev/Puppet/Puppet Profile")]
    public class PuppetProfile : ScriptableObject
    {
        #region Types

        [Serializable]
        public struct GroupWeights
        {
            public PuppetMuscleGroup Group;
            [Range(0f, 1f)] public float MuscleWeight;
            [Range(0f, 1f)] public float PinWeight;
        }

        #endregion

        #region Fields

        [Title("Global")]
        [SerializeField, Range(0f, 1f)] private float _muscleWeight = 1f;
        [SerializeField, Range(0f, 1f)] private float _pinWeight = 1f;
        [SerializeField, Min(0f)] private float _blendTime = 0.2f;

        [Title("Groups")]
        [SerializeField] private List<GroupWeights> _groups = new();

        #endregion

        #region Properties

        public float BlendTime => _blendTime;

        #endregion

        #region Public

        public void GetWeights(PuppetMuscleGroup group, out float muscleWeight, out float pinWeight)
        {
            muscleWeight = _muscleWeight;
            pinWeight = _pinWeight;

            foreach (var groupWeights in _groups)
            {
                if (groupWeights.Group != group)
                    continue;

                muscleWeight *= groupWeights.MuscleWeight;
                pinWeight *= groupWeights.PinWeight;
                return;
            }
        }

        #endregion
    }
}
