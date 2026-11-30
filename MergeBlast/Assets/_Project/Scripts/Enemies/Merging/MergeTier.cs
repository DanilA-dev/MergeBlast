using System;
using UnityEngine;

namespace MergeBlast.Enemies.Merging
{
    [Serializable]
    public struct MergeTier
    {
        #region Fields

        [SerializeField] private int _value;
        [SerializeField] private float _diameter;
        [SerializeField] private float _mass;
        [SerializeField] private Material _material;

        #endregion

        #region Properties

        public int Value => _value;
        public float Diameter => _diameter;
        public float Mass => _mass;
        public Material Material => _material;

        #endregion
    }
}
