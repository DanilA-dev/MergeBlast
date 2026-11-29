using System;
using System.Collections.Generic;

namespace D_Dev.LeaderboardService
{
    [Serializable]
    public class LeaderboardEntry
    {
        public int Rank;
        public string Name;
        public int Score;
        public string AvatarUrl;
        public bool IsCurrentPlayer;
    }

    public class LeaderboardData
    {
        public string Id;
        public List<LeaderboardEntry> Entries = new();
        public LeaderboardEntry CurrentPlayer;
    }
}
