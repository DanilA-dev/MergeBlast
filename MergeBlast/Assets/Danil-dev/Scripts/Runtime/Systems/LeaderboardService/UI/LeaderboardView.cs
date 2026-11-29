using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.Events;

namespace D_Dev.LeaderboardService.UI
{
    public class LeaderboardView : MonoBehaviour
    {
        #region Fields

        [SerializeField] private string _leaderboardId;
        [SerializeField, Min(1)] private int _entriesCount = 10;
        [SerializeField] private Transform _entriesRoot;
        [SerializeField] private LeaderboardEntryView _entryPrefab;
        [SerializeField] private LeaderboardEntryView _playerEntryView;
        [SerializeField] private bool _refreshOnEnable = true;
        [SerializeField] private bool _refreshOnScoreSubmitted;
        [SerializeField] private GameObject _loadingObject;
        [SerializeField] private GameObject _emptyObject;
        [SerializeField] private UnityEvent _onUpdated;

        private readonly List<LeaderboardEntryView> _spawnedViews = new();
        private CancellationTokenSource _refreshCts;
        private LeaderboardService _subscribedService;

        #endregion

        #region Monobehaviour

        private void OnEnable()
        {
            if (_refreshOnScoreSubmitted)
            {
                _subscribedService = LeaderboardService.Instance;
                if (_subscribedService != null)
                    _subscribedService.OnScoreSubmitted += OnScoreSubmitted;
            }

            if (_refreshOnEnable)
                Refresh();
        }

        private void OnDisable()
        {
            if (_subscribedService != null)
                _subscribedService.OnScoreSubmitted -= OnScoreSubmitted;

            _subscribedService = null;
            CancelRefresh();
        }

        #endregion

        #region Public

        public void Refresh()
        {
            CancelRefresh();
            _refreshCts = new CancellationTokenSource();
            RefreshAsync(_refreshCts.Token).Forget();
        }

        #endregion

        #region Private

        private async UniTaskVoid RefreshAsync(CancellationToken token)
        {
            var service = LeaderboardService.Instance;
            if (service == null)
            {
                Show(null);
                return;
            }

            SetActive(_loadingObject, true);
            SetActive(_emptyObject, false);

            var data = await service.GetLeaderboard(_leaderboardId, _entriesCount, token);
            if (token.IsCancellationRequested)
                return;

            Show(data);
        }

        private void Show(LeaderboardData data)
        {
            SetActive(_loadingObject, false);

            var player = data?.CurrentPlayer;
            bool isPlayerOutsideTop = player != null && player.Rank > _entriesCount;
            int topCount = isPlayerOutsideTop ? _entriesCount - 1 : _entriesCount;

            var entries = new List<LeaderboardEntry>();
            if (data != null)
            {
                foreach (var entry in data.Entries)
                {
                    if (entry != null && entry.Rank > 0 && entry.Rank <= topCount)
                        entries.Add(entry);
                }

                entries.Sort((a, b) => a.Rank.CompareTo(b.Rank));
            }

            bool isPlayerInList = isPlayerOutsideTop && _playerEntryView == null;
            int count = entries.Count + (isPlayerInList ? 1 : 0);

            EnsureViews(count);

            for (int i = 0; i < _spawnedViews.Count; i++)
            {
                bool isUsed = i < count;
                _spawnedViews[i].gameObject.SetActive(isUsed);

                if (isUsed)
                    _spawnedViews[i].Set(i < entries.Count ? entries[i] : player);
            }

            if (_playerEntryView != null)
            {
                _playerEntryView.gameObject.SetActive(isPlayerOutsideTop);

                if (isPlayerOutsideTop)
                    _playerEntryView.Set(player);
            }

            SetActive(_emptyObject, count == 0 && !isPlayerOutsideTop);
            _onUpdated?.Invoke();
        }

        private void EnsureViews(int count)
        {
            if (_entryPrefab == null || _entriesRoot == null)
                return;

            while (_spawnedViews.Count < count)
                _spawnedViews.Add(Instantiate(_entryPrefab, _entriesRoot));
        }

        private void OnScoreSubmitted(string leaderboardId, int score)
        {
            if (leaderboardId == _leaderboardId)
                Refresh();
        }

        private void CancelRefresh()
        {
            if (_refreshCts == null)
                return;

            _refreshCts.Cancel();
            _refreshCts.Dispose();
            _refreshCts = null;
        }

        private static void SetActive(GameObject target, bool isActive)
        {
            if (target != null)
                target.SetActive(isActive);
        }

        #endregion
    }
}
