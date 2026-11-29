using D_Dev.CustomEventManager.Listeners;
using D_Dev.MenuHandler;
using UnityEngine;

namespace D_Dev.MenuHandler.Extensions.EventBehaviours
{
    public class MenuEventListener : BaseParamEventListener<MenuInfo>
    {
        #region Fields

        [SerializeField] private MenuInfo _menuToListen;

        #endregion

        #region Overrides

        protected override bool CanRaise(MenuInfo value) => _menuToListen == null || value == _menuToListen;

        #endregion
    }
}