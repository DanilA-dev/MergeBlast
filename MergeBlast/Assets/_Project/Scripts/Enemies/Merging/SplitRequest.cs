using UnityEngine;

namespace MergeBlast.Enemies.Merging
{
    public readonly struct SplitRequest
    {
        #region Fields

        public readonly long Nominal;
        public readonly Vector3 Position;
        public readonly Vector3 Velocity;
        public readonly Vector3 Axis;
        public readonly float Separation;

        #endregion

        #region Constructors

        public SplitRequest(long nominal, Vector3 position, Vector3 velocity, Vector3 axis, float separation)
        {
            Nominal = nominal;
            Position = position;
            Velocity = velocity;
            Axis = axis;
            Separation = separation;
        }

        #endregion
    }
}
