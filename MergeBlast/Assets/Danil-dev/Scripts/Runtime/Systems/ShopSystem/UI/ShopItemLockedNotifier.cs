using D_Dev.MenuHandler.Extensions;
using Sirenix.OdinInspector;
using UnityEngine;

namespace D_Dev.ShopSystem.UI
{
    public class ShopItemLockedNotifier : MenuNotifier
    {
        #region Fields

        private const string LOCKED_FALLBACK_TEXT = "Item locked";

        [Title("Item")]
        [SerializeField] private ShopItemView _itemView;

        #endregion

        #region Public

        public void Show()
        {
            var info = _itemView != null ? _itemView.Info : null;
            if (info == null || !info.TryGetUnmetRequirement(out var requirement))
                return;

            var text = requirement.GetLockedText();
            base.Show(string.IsNullOrWhiteSpace(text) ? LOCKED_FALLBACK_TEXT : text);
        }

        #endregion
    }
}
