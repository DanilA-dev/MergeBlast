#if D_DEV_YG2 && Leaderboards_yg
using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using D_Dev.LeaderboardService;
using UnityEngine;
using YG;
using YG.Utils.LB;

namespace D_Dev.PluginYG2
{
    [Serializable]
    public class YG2LeaderboardModule : ILeaderboardModule
    {
        #region Enums

        private enum PhotoSize
        {
            Small,
            Medium,
            Large
        }

        #endregion

        #region Fields

        [SerializeField] private PhotoSize _photoSize = PhotoSize.Small;
        [SerializeField, Range(1, 10)] private int _quantityAround = 1;
        [SerializeField, Min(1f)] private float _responseTimeout = 10f;

        private readonly Dictionary<string, List<UniTaskCompletionSource<LBData>>> _requests = new();

        #endregion

        #region Properties

        public bool IsInitialized { get; private set; }

        public bool CanSubmit
        {
            get
            {
                if (!IsInitialized || !YG2.player.auth)
                    return false;

                return YG2.infoYG.Leaderboards.saveScoreAnonymousPlayers || YG2.player.name != InfoYG.ANONYMOUS;
            }
        }

        #endregion

        #region Public

        public async UniTask Initialize()
        {
            await UniTask.WaitUntil(() => YG2.isSDKEnabled);

            YG2.onGetLeaderboard += OnGetLeaderboard;
            IsInitialized = true;
        }

        public void Dispose()
        {
            YG2.onGetLeaderboard -= OnGetLeaderboard;
            IsInitialized = false;

            foreach (var sources in _requests.Values)
            {
                foreach (var source in sources)
                    source.TrySetResult(null);
            }

            _requests.Clear();
        }

        public void SubmitScore(string leaderboardId, int score) => YG2.SetLeaderboard(leaderboardId, score);

        public async UniTask<LeaderboardData> GetLeaderboard(string leaderboardId, int topCount, CancellationToken cancellationToken)
        {
            if (!_requests.TryGetValue(leaderboardId, out var sources))
            {
                sources = new List<UniTaskCompletionSource<LBData>>();
                _requests.Add(leaderboardId, sources);
            }

            var source = new UniTaskCompletionSource<LBData>();
            sources.Add(source);

            YG2.GetLeaderboard(leaderboardId, topCount, _quantityAround, _photoSize.ToString().ToLowerInvariant());

            try
            {
                var (isTimeout, lbData) = await source.Task
                    .AttachExternalCancellation(cancellationToken)
                    .TimeoutWithoutException(TimeSpan.FromSeconds(_responseTimeout), DelayType.Realtime);

                if (isTimeout)
                {
                    Debug.LogWarning($"[YG2LeaderboardModule] Leaderboard {leaderboardId} response timeout");
                    return null;
                }

                return Convert(leaderboardId, lbData);
            }
            finally
            {
                sources.Remove(source);
            }
        }

        #endregion

        #region Private

        private void OnGetLeaderboard(LBData data)
        {
            if (data == null || !_requests.TryGetValue(data.technoName, out var sources) || sources.Count == 0)
                return;

            var source = sources[0];
            sources.RemoveAt(0);
            source.TrySetResult(data);
        }

        private static LeaderboardData Convert(string leaderboardId, LBData lbData)
        {
            var result = new LeaderboardData { Id = leaderboardId };
            if (lbData == null)
                return result;

            bool isAuthorized = YG2.player.auth && !string.IsNullOrEmpty(YG2.player.id);

            if (lbData.players != null)
            {
                foreach (var player in lbData.players)
                {
                    if (player == null || player.rank <= 0)
                        continue;

                    var entry = new LeaderboardEntry
                    {
                        Rank = player.rank,
                        Name = ToName(player.name),
                        Score = player.score,
                        AvatarUrl = ToAvatarUrl(player.photo),
                        IsCurrentPlayer = isAuthorized && player.uniqueID == YG2.player.id
                    };

                    result.Entries.Add(entry);

                    if (entry.IsCurrentPlayer)
                        result.CurrentPlayer = entry;
                }
            }

            if (result.CurrentPlayer == null && isAuthorized && lbData.currentPlayer != null && lbData.currentPlayer.rank > 0)
            {
                result.CurrentPlayer = new LeaderboardEntry
                {
                    Rank = lbData.currentPlayer.rank,
                    Name = ToName(YG2.player.name),
                    Score = lbData.currentPlayer.score,
                    AvatarUrl = ToAvatarUrl(YG2.player.photo),
                    IsCurrentPlayer = true
                };
            }

            return result;
        }

        private static string ToName(string name)
        {
            if (string.IsNullOrEmpty(name) || name == InfoYG.ANONYMOUS || name == InfoYG.NO_DATA)
                return null;

            return name;
        }

        private static string ToAvatarUrl(string photo)
        {
            if (string.IsNullOrEmpty(photo) || photo == InfoYG.ANONYMOUS || photo == InfoYG.NO_DATA)
                return null;

            return photo;
        }

        #endregion
    }
}
#endif
