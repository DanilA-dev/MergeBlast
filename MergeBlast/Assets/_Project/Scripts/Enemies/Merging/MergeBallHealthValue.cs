using System;
using D_Dev.PolymorphicValueSystem;
using UnityEngine;

namespace MergeBlast.Enemies.Merging
{
    [Serializable]
    public sealed class MergeBallHealthValue : FloatValue
    {
        #region Fields

        [SerializeField] private MergeBall _ball;

        #endregion

        #region Properties

        public override float Value
        {
            get => _ball != null ? _ball.MaxHealth : 1f;
            set { }
        }

        #endregion

        #region Overrides

        public override PolymorphicValue<float> Clone() => new MergeBallHealthValue { _ball = _ball };

        #endregion
    }
}
