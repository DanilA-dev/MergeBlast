using D_Dev.MenuHandler;
using TMPro;
using UnityEngine;
using UnityEngine.Events;

namespace MergeBlast.UI.Menus
{
    public sealed class RoundResultsMenu : MonoBehaviour
    {
        #region Fields

        [SerializeField] private BaseMenu _menu;
        [SerializeField] private TMP_Text _heading;
        [SerializeField] private TMP_Text _score;
        [SerializeField] private TMP_Text _reward;
        [SerializeField] private UnityEngine.UI.Button _retry;
        [SerializeField] private UnityEngine.UI.Button _upgrades;

        #endregion

        #region Public

        public void Initialize(UnityAction retry, UnityAction upgrades)
        {
            _retry.onClick.AddListener(retry);
            _upgrades.onClick.AddListener(upgrades);
        }

        public void Show(bool won, int score, long reward)
        {
            _heading.text = won ? "WAVE CLEARED" : "CANNON LOST";
            _score.text = $"SCORE   {score}";
            _reward.text = $"+{reward}";
            _menu.Open();
        }

        public void Hide() => _menu.Close();

        #endregion
    }
}
