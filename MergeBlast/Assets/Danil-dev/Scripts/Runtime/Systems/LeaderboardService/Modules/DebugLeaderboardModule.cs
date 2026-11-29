using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace D_Dev.LeaderboardService
{
    [Serializable]
    public class DebugLeaderboardModule : ILeaderboardModule
    {
        #region Classes

        [Serializable]
        private class DebugEntry
        {
            public string Name;
            public int Score;
            public string AvatarUrl;
        }

        #endregion

        #region Fields

        [SerializeField] private bool _editorOnly = true;
        [SerializeField, Min(0f)] private float _responseDelay = 0.5f;
        [SerializeField] private bool _isAuthorized = true;
        [SerializeField] private DebugEntry _player = new() { Name = "Player" };
        [SerializeField] private List<DebugEntry> _entries = new();

        #endregion

        #region Properties

        public bool IsInitialized { get; private set; }
        public bool CanSubmit => IsInitialized && _isAuthorized;

        #endregion

        #region Public

        public UniTask Initialize()
        {
            IsInitialized = !_editorOnly || Application.isEditor;
            return UniTask.CompletedTask;
        }

        public void Dispose() => IsInitialized = false;

        public void SubmitScore(string leaderboardId, int score)
        {
            _player.Score = score;
            Debug.Log($"[DebugLeaderboardModule] Submitted {score} to {leaderboardId}");
        }

        public async UniTask<LeaderboardData> GetLeaderboard(string leaderboardId, int topCount, CancellationToken cancellationToken)
        {
            if (_responseDelay > 0f)
                await UniTask.Delay(TimeSpan.FromSeconds(_responseDelay), DelayType.Realtime, cancellationToken: cancellationToken);

            var sorted = _entries
                .Select(e => new LeaderboardEntry { Name = e.Name, Score = e.Score, AvatarUrl = e.AvatarUrl })
                .ToList();

            LeaderboardEntry player = null;
            if (_isAuthorized)
            {
                player = new LeaderboardEntry
                {
                    Name = _player.Name,
                    Score = _player.Score,
                    AvatarUrl = _player.AvatarUrl,
                    IsCurrentPlayer = true
                };
                sorted.Add(player);
            }

            sorted = sorted.OrderByDescending(e => e.Score).ToList();
            for (int i = 0; i < sorted.Count; i++)
                sorted[i].Rank = i + 1;

            return new LeaderboardData
            {
                Id = leaderboardId,
                Entries = sorted.Take(topCount).ToList(),
                CurrentPlayer = player
            };
        }

        #endregion
    }
}
