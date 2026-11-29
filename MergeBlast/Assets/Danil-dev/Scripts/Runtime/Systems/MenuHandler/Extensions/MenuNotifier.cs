using D_Dev.CustomEventManager;
using D_Dev.ScriptableVariables;
using Sirenix.OdinInspector;
using UnityEngine;

namespace D_Dev.MenuHandler.Extensions
{
    public class MenuNotifier : MonoBehaviour
    {
        #region Fields

        [Title("Notification")]
        [SerializeField] private MenuInfo _notificationMenu;
        [SerializeField] private StringScriptableVariable _notificationText;

        #endregion

        #region Public

        public void Show(string message)
        {
            if (_notificationText != null)
                _notificationText.Value = message;

            if (_notificationMenu != null)
                EventManager.Invoke(EventNameConstants.MenuOpen.ToString(), _notificationMenu);
        }

        #endregion
    }
}
