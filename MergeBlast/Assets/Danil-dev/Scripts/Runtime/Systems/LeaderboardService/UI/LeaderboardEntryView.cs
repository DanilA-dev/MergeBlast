using System.Threading;
using Cysharp.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace D_Dev.LeaderboardService.UI
{
    public class LeaderboardEntryView : MonoBehaviour
    {
        #region Fields

        [SerializeField] private TMP_Text _rankText;
        [SerializeField] private TMP_Text _nameText;
        [SerializeField] private TMP_Text _scoreText;
        [SerializeField] private Image _avatarImage;
        [SerializeField] private Sprite _defaultAvatar;
        [SerializeField] private string _anonymousName = "Anonymous";
        [SerializeField] private string _scoreFormat = "{0}";
        [SerializeField] private GameObject[] _currentPlayerObjects = new GameObject[0];
        [SerializeField] private GameObject[] _otherPlayerObjects = new GameObject[0];
        [SerializeField] private GameObject[] _rankObjects = new GameObject[0];

        private CancellationTokenSource _avatarCts;

        #endregion

        #region Monobehaviour

        private void OnDestroy() => CancelAvatarLoad();

        #endregion

        #region Public

        public void Set(LeaderboardEntry entry)
        {
            if (entry == null)
                return;

            if (_rankText != null)
                _rankText.text = entry.Rank.ToString();

            if (_nameText != null)
                _nameText.text = string.IsNullOrEmpty(entry.Name) ? _anonymousName : entry.Name;

            if (_scoreText != null)
                _scoreText.text = string.Format(_scoreFormat, entry.Score);

            SetActive(_currentPlayerObjects, entry.IsCurrentPlayer);
            SetActive(_otherPlayerObjects, !entry.IsCurrentPlayer);

            for (int i = 0; i < _rankObjects.Length; i++)
            {
                if (_rankObjects[i] != null)
                    _rankObjects[i].SetActive(entry.Rank == i + 1);
            }

            SetAvatar(entry.AvatarUrl);
        }

        #endregion

        #region Private

        private void SetAvatar(string url)
        {
            CancelAvatarLoad();

            if (_avatarImage == null)
                return;

            _avatarImage.sprite = _defaultAvatar;

            if (string.IsNullOrEmpty(url))
                return;

            _avatarCts = new CancellationTokenSource();
            LoadAvatar(url, _avatarCts.Token).Forget();
        }

        private async UniTaskVoid LoadAvatar(string url, CancellationToken token)
        {
            var (isCanceled, sprite) = await LeaderboardAvatarLoader.Load(url, token).SuppressCancellationThrow();
            if (isCanceled || sprite == null || _avatarImage == null)
                return;

            _avatarImage.sprite = sprite;
        }

        private void CancelAvatarLoad()
        {
            if (_avatarCts == null)
                return;

            _avatarCts.Cancel();
            _avatarCts.Dispose();
            _avatarCts = null;
        }

        private static void SetActive(GameObject[] objects, bool isActive)
        {
            foreach (var target in objects)
            {
                if (target != null)
                    target.SetActive(isActive);
            }
        }

        #endregion
    }
}
