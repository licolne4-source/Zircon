namespace Library
{
    // Stable values: the five ranks occupy three bits each in the saved build.
    public enum MasteryBranch { Offensive, Defensive, Hunting, Boss, PvP }
    public static class MasteryRules
    {
        public const int BranchCount = 5, MaxRank = 5, PointBudget = 10, RankBase = 1 << (3 * BranchCount);
        public static bool IsBranch(MasteryBranch branch) => (int)branch >= 0 && (int)branch < BranchCount;
        public static int Rank(int packed, MasteryBranch branch) =>
            IsBranch(branch) ? (packed >> (3 * (int)branch)) & 7 : 0;
        public static int Spent(int packed)
        {
            if (packed < 0 || packed >= RankBase) return -1;
            int total = 0;
            for (int i = 0; i < BranchCount; i++)
            {
                int rank = Rank(packed, (MasteryBranch)i);
                if (rank > MaxRank) return -1;
                total += rank;
            }
            return total <= PointBudget ? total : -1;
        }
    }
}
