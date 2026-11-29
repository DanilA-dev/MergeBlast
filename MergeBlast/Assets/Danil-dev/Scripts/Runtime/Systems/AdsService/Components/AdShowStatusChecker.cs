using D_Dev.PolymorphicValueSystem;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.Events;

namespace D_Dev.AdsService.Components
{
    public class AdShowStatusChecker : MonoBehaviour
    {
        #region Fields

        [SerializeField] private AdType _adType = AdType.Interstitial;
        [SerializeReference] private PolymorphicValue<bool> _condition = new BoolConstantValue { Value = true };

        [FoldoutGroup("Events")]
        [SerializeField] private UnityEvent _onAvailable;
        [FoldoutGroup("Events")]
        [SerializeField] private UnityEvent _onUnavailable;

        #endregion

        #region Public

        public void Check()
        {
            var service = AdsService.Instance;
            if (service != null && (_condition == null || _condition.Value) && service.CanShow(_adType))
                _onAvailable?.Invoke();
            else
                _onUnavailable?.Invoke();
        }

        #endregion
    }
}
