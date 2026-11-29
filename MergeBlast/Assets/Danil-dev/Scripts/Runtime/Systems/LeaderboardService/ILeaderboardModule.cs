using System.Threading;
using Cysharp.Threading.Tasks;

namespace D_Dev.LeaderboardService
{
    public interface ILeaderboardModule
    {
        public bool IsInitialized { get; }
        public bool CanSubmit { get; }
        public UniTask Initialize();
        public void Dispose();
        public void SubmitScore(string leaderboardId, int score);
        public UniTask<LeaderboardData> GetLeaderboard(string leaderboardId, int topCount, CancellationToken cancellationToken);
    }
}
