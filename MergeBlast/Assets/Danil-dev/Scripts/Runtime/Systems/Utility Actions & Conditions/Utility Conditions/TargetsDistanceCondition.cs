using System;
using D_Dev.Base;
using D_Dev.PolymorphicValueSystem;
using D_Dev.PositionRotationConfig;
using Sirenix.OdinInspector;
using UnityEngine;

namespace D_Dev.Conditions
{
    [System.Serializable]
    public class TargetsDistanceCondition : ICondition
    {
        #region Fields

        [SerializeField] private ValueCompareType _checkType;
        [SerializeReference] private BasePositionSettings _fromTarget = new();
        [SerializeReference] private BasePositionSettings _toTarget = new();
        [SerializeField] private bool _useDistanceValue;
        [HideIf(nameof(_useDistanceValue))]
        [SerializeField] private float _distance;
        [ShowIf(nameof(_useDistanceValue))]
        [SerializeReference] private PolymorphicValue<float> _distanceValue = new FloatConstantValue();

        #endregion

        #region Properties

        private float TargetDistance => _useDistanceValue && _distanceValue != null
            ? _distanceValue.Value
            : _distance;

        #endregion

        #region ICondition

        public bool IsConditionMet()
        {
            var distance = Vector3.Distance(_fromTarget.GetPosition(), _toTarget.GetPosition());
            var target = TargetDistance;

            return _checkType switch
            {
                ValueCompareType.Less => distance < target,
                ValueCompareType.Equal => Mathf.Approximately(distance, target),
                ValueCompareType.Bigger => distance > target,
                ValueCompareType.EqualOrLess => distance <= target,
                ValueCompareType.EqualOrBigger => distance >= target,
                _ => throw new ArgumentOutOfRangeException()
            };
        }

        public void Reset() {}

        #endregion
    }
}
