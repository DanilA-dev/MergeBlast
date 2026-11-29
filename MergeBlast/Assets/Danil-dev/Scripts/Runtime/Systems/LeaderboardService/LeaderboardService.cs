using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using D_Dev.Singleton;
using UnityEngine;

namespace D_Dev.LeaderboardService
{
    public class LeaderboardService : BaseSingleton<LeaderboardService>
    {
        #region Classes

        private class SubmitState
        {
            public int SubmittedScore;
            public int PendingScore;
            public bool IsBaselineFetched;
            public bool IsProcessing;
        }

        #endregion

        #region Fields

        [SerializeField, Min(0f)] private float _submitInterval = 1.1f;
        [SerializeReference] private List<ILeaderboardModule> _modules = new();

        private readonly Dictionary<string, SubmitState> _submitStates = new();
        private float _lastSubmitTime = float.NegativeInfinity;

        #endregion

        #region Properties

        public bool IsInitialized => ActiveModule != null;

        private ILeaderboardModule ActiveModule
        {
            get
            {
                foreach (var module in _modules)
                {
                    if (module != null && module.IsInitialized)
                        return module;
                }

                return null;
            }
        }

        #endregion

        #region Events

        public event Action<string, int> OnScoreSubmitted;

        #endregion

        #region Monobehaviour

        private void Start() => InitializeModules().Forget();

        private void OnDestroy()
        {
            foreach (var module in _modules)
                module?.Dispose();
        }

        #endregion

        #region Public

        public void SubmitScore(string leaderboardId, int score)
        {
            if (string.IsNullOrEmpty(leaderboardId))
                return;

            if (!_submitStates.TryGetValue(leaderboardId, out var state))
            {
                state = new SubmitState();
                _submitStates.Add(leaderboardId, state);
            }

            if (score <= state.SubmittedScore || score <= state.PendingScore)
                return;

            state.PendingScore = score;

            if (!state.IsProcessing)
                ProcessSubmit(leaderboardId, state).Forget();
        }

        public async UniTask<LeaderboardData> GetLeaderboard(string leaderboardId, int topCount, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrEmpty(leaderboardId) || topCount <= 0)
                return null;

            using var linked = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, destroyCancellationToken);

            if (await UniTask.WaitUntil(() => IsInitialized, cancellationToken: linked.Token).SuppressCancellationThrow())
                return null;

            var (isCanceled, data) = await ActiveModule.GetLeaderboard(leaderboardId, topCount, linked.Token).SuppressCancellationThrow();
            return isCanceled ? null : data;
        }

        #endregion

        #region Private

        private async UniTaskVoid InitializeModules()
        {
            foreach (var module in _modules)
            {
                if (module == null)
                    continue;

                await module.Initialize();

                if (module.IsInitialized)
                    Debug.Log($"[LeaderboardService] Initialized module {module.GetType().Name}");
            }
        }

        private async UniTaskVoid ProcessSubmit(string leaderboardId, SubmitState state)
        {
            state.IsProcessing = true;
            var token = destroyCancellationToken;

            if (await UniTask.WaitUntil(() => IsInitialized, cancellationToken: token).SuppressCancellationThrow())
                return;

            if (!state.IsBaselineFetched && ActiveModule.CanSubmit)
            {
                var (isCanceled, data) = await ActiveModule.GetLeaderboard(leaderboardId, 1, token).SuppressCancellationThrow();
                if (isCanceled)
                    return;

                if (data?.CurrentPlayer != null)
                    state.SubmittedScore = Mathf.Max(state.SubmittedScore, data.CurrentPlayer.Score);

                state.IsBaselineFetched = true;
            }

            while (state.PendingScore > state.SubmittedScore)
            {
                float wait = _lastSubmitTime + _submitInterval - Time.realtimeSinceStartup;
                if (wait > 0f && await UniTask.Delay(TimeSpan.FromSeconds(wait), DelayType.Realtime, cancellationToken: token).SuppressCancellationThrow())
                    return;

                var module = ActiveModule;
                if (module == null || !module.CanSubmit)
                    break;

                int score = state.PendingScore;
                module.SubmitScore(leaderboardId, score);
                state.SubmittedScore = score;
                _lastSubmitTime = Time.realtimeSinceStartup;
                OnScoreSubmitted?.Invoke(leaderboardId, score);
            }

            state.PendingScore = state.SubmittedScore;
            state.IsProcessing = false;
        }

        #endregion
    }
}
