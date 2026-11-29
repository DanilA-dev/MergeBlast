using UnityEngine;

namespace D_Dev.IAPService
{
    public class IAPAvailabilityObject : MonoBehaviour
    {
        #region Monobehaviour

        private void Awake()
        {
            IAPService.OnInitialized += Refresh;
            Refresh();
        }

        private void OnDestroy() => IAPService.OnInitialized -= Refresh;

        #endregion

        #region Listeners

        private void Refresh()
        {
            var service = IAPService.Instance;
            gameObject.SetActive(service != null && service.IsInitialized);
        }

        #endregion
    }
}
