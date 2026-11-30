using System.Collections.Generic;
using Sirenix.OdinInspector;
using UnityEngine;

namespace MergeBlast.Enemies.Merging
{
    [CreateAssetMenu(menuName = "MergeBlast/Merge Ball Chain")]
    public sealed class MergeBallChain : ScriptableObject
    {
        #region Fields

        [TableList]
        [SerializeField] private List<MergeTier> _tiers = new();

        #endregion

        #region Properties

        public IReadOnlyList<MergeTier> Tiers => _tiers;
        public int MaxTierIndex => _tiers.Count - 1;
        public bool IsValid => _tiers.Count > 0;

        #endregion

        #region Public

        public bool TryGetTier(int index, out MergeTier tier)
        {
            if (index < 0 || index >= _tiers.Count)
            {
                tier = default;
                return false;
            }

            tier = _tiers[index];
            return true;
        }

        public MergeTier GetVisualTier(long nominal)
        {
            for (var index = _tiers.Count - 1; index > 0; index--)
            {
                if (nominal >= _tiers[index].Value)
                    return _tiers[index];
            }

            return _tiers[0];
        }

        #endregion
    }
}
