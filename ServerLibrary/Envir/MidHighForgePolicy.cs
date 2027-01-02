using System;

namespace Server.Envir
{
    // Independent rank progression, never changes ItemInfo, legacy refine level or sockets.
    public sealed class MidHighForgePolicy
    {
        public const int MaxRank = 10;
        public const int MaxFailures = 9;
        public const int PityPerFailure = 10;
        private static readonly int[] BaseChances = { 100, 100, 90, 80, 70, 60, 45, 35, 25, 15 };

        public int GoldBase { get; }
        public string MaterialName { get; }
        public int MaterialBaseCount { get; }

        public MidHighForgePolicy(int goldBase, string materialName, int materialBaseCount)
        {
            if (goldBase < 1 || goldBase > 10_000_000) throw new ArgumentOutOfRangeException(nameof(goldBase));
            if (materialBaseCount < 1 || materialBaseCount > 100) throw new ArgumentOutOfRangeException(nameof(materialBaseCount));
            GoldBase = goldBase;
            MaterialName = (materialName ?? "").Trim();
            MaterialBaseCount = materialBaseCount;
        }

        public (int Rank, int Chance, long Gold, int MaterialCount) Quote(int rank, int failures)
        {
            if (rank < 0 || rank >= MaxRank) throw new ArgumentOutOfRangeException(nameof(rank));
            if (failures < 0 || failures > MaxFailures) throw new ArgumentOutOfRangeException(nameof(failures));
            int next = rank + 1;
            return (next, Math.Min(100, BaseChances[rank] + failures * PityPerFailure),
                (long)GoldBase * next * next, MaterialName.Length == 0 ? 0 : MaterialBaseCount * ((next + 1) / 2));
        }

        public (int Rank, int Failures, bool Success) Resolve(int rank, int failures, int roll)
        {
            var quote = Quote(rank, failures);
            if (roll < 0 || roll >= 100) throw new ArgumentOutOfRangeException(nameof(roll));
            return roll < quote.Chance
                ? (quote.Rank, 0, true)
                : (rank, Math.Min(MaxFailures, failures + 1), false);
        }

        // Two percent of positive base value per rank; floor, never scales added/refined stats.
        public static int Bonus(int baseValue, int rank)
        {
            if (baseValue <= 0 || rank < 0 || rank > MaxRank) return 0;
            return (int)((long)baseValue * rank * 2 / 100);
        }
    }
}
