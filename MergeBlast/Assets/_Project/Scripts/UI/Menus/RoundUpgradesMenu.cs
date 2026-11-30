using D_Dev.MenuHandler;
using TMPro;
using UnityEngine;
using UnityEngine.Events;

namespace MergeBlast.UI.Menus
{
    public sealed class RoundUpgradesMenu : MonoBehaviour
    {
        #region Fields

        [SerializeField] private BaseMenu _menu;
        [SerializeField] private TMP_Text _balance;
        [SerializeField] private TMP_Text _rate;
        [SerializeField] private TMP_Text _buyLabel;
        [SerializeField] private UnityEngine.UI.Button _buy;
        [SerializeField] private UnityEngine.UI.Button _play;

        #endregion

        #region Public

        public void Initialize(UnityAction buy, UnityAction play)
        {
            _buy.onClick.AddListener(buy);
            _play.onClick.AddListener(play);
        }

        public void Refresh(long balance, float rate, int cost, bool canUpgrade)
        {
            _balance.text = balance.ToString();
            _rate.text = $"{rate:0.##} SHOTS / SEC";
            _buy.interactable = canUpgrade && balance >= cost;
            _buyLabel.text = canUpgrade ? $"UPGRADE   {cost}" : "MAX LEVEL";
        }

        public void Show() => _menu.Open();

        public void Hide() => _menu.Close();

        #endregion
    }
}
