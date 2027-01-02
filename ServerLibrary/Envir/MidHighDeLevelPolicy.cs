using System;

namespace Server.Envir
{
    public sealed class MidHighDeLevelPolicy
    {
        public int MinimumLevel { get; }
        public int MaximumLoss { get; }
        public int CooldownHours { get; }
        public int GoldPerLevel { get; }

        public MidHighDeLevelPolicy(int minimumLevel, int maximumLoss, int cooldownHours, int goldPerLevel)
        {
            if (minimumLevel < 20 || minimumLevel > 99 || maximumLoss < 1 || maximumLoss > 20 ||
                cooldownHours < 1 || cooldownHours > 720 || goldPerLevel < 0 || goldPerLevel > 1000000)
                throw new ArgumentException("Invalid DeLevel limits: minimum 20..99, loss 1..20, cooldown 1..720h, Gold/level 0..1000000.");
            MinimumLevel = minimumLevel;
            MaximumLoss = maximumLoss;
            CooldownHours = cooldownHours;
            GoldPerLevel = goldPerLevel;
        }

        public bool TryQuote(int level, int levels, int progressionFloor, out int target, out long cost)
        {
            target = level;
            cost = 0;
            if (level < 1 || level > 100 || levels < 1 || levels > MaximumLoss ||
                progressionFloor < 0 || level - levels < Math.Max(MinimumLevel, progressionFloor)) return false;
            target = level - levels;
            cost = (long)levels * GoldPerLevel;
            return true;
        }

        public int CooldownSeconds(DateTime now, DateTime last)
        {
            if (last == DateTime.MinValue) return 0;
            // A future timestamp fails closed until the clock catches up and cooldown elapses.
            double remaining = CooldownHours * 3600d - (now - last).TotalSeconds;
            return remaining <= 0 ? 0 : (int)Math.Min(int.MaxValue, Math.Ceiling(remaining));
        }

        public static int SkillFloor(int rank, int need1, int need2, int need3)
        {
            if (rank < 0 || need1 < 0 || need2 < 0 || need3 < 0) return int.MaxValue;
            return Math.Max(need1, rank >= 3 ? Math.Max(need2, need3) : rank >= 2 ? need2 : 0);
        }

        public static int HermitFloor(int spent) =>
            spent < 0 ? int.MaxValue : spent == 0 ? 0 : (int)Math.Min(int.MaxValue, 39L + spent);

        public static int AddCounter(int value, int add) =>
            (int)Math.Min(int.MaxValue, Math.Max(0L, value) + Math.Max(0L, add));
        public static bool BlocksExperience(bool enabled, bool locked, decimal amount) =>
            enabled && locked && amount > 0;
    }
}
