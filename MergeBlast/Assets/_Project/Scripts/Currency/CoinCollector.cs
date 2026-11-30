using UnityEngine;

namespace MergeBlast.Currency
{
    public sealed class CoinCollector : MonoBehaviour
    {
        #region Public

        public void Collect(Collider other)
        {
            if (other.attachedRigidbody != null && other.attachedRigidbody.TryGetComponent(out WorldCoin coin))
                coin.Collect();
        }

        #endregion
    }
}
