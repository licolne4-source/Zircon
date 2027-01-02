using Library;
using System;

namespace Server.Envir
{
    public sealed class MidHighMasteryPolicy
    {
        // Both packed states are kept in a single primitive each, so a saved credit
        // cannot diverge from its daily limit, nor can a reset diverge from its build.
        private const long CreditBase = 100000L, DayBase = CreditBase * CreditBase;
        public const int MaxCredits = 50000, MaxDailyCredits = 5000;
        public int MinimumLevel { get; }
        public int CreditsPerPoint { get; }
        public int DailyCap { get; }
        public int ResetHours { get; }
        public int Goal => CreditsPerPoint * MasteryRules.PointBudget;
        private readonly int[] _rates;

        public MidHighMasteryPolicy(int minimumLevel, int creditsPerPoint, int dailyCap, int resetHours,
            int offensive, int defensive, int hunting, int boss, int pvp)
        {
            if (minimumLevel < 20 || minimumLevel > 100 || creditsPerPoint < 10 || creditsPerPoint > 5000 ||
                dailyCap < 1 || dailyCap > MaxDailyCredits || resetHours < 1 || resetHours > 720)
                throw new ArgumentException("Invalid Mastery progression settings.");
            if (offensive < 0 || offensive > 2 || defensive < 0 || defensive > 2 || hunting < 0 || hunting > 2 ||
                boss < 0 || boss > 2 || pvp < 0 || pvp > 1)
                throw new ArgumentException("Invalid Mastery per-rank rate.");
            MinimumLevel = minimumLevel;
            CreditsPerPoint = creditsPerPoint;
            DailyCap = dailyCap;
            ResetHours = resetHours;
            _rates = new[] { offensive, defensive, hunting, boss, pvp };
        }

        public int Rate(MasteryBranch branch) => MasteryRules.IsBranch(branch) ? _rates[(int)branch] : 0;
        public int Earned(int total) => Math.Min(MasteryRules.PointBudget, Math.Max(0, total) / CreditsPerPoint);
        public bool LevelAllowed(int player, int monster) => player >= MinimumLevel && player > 0 &&
            monster > 0 && (long)player - monster <= 15;
        private static int Day(DateTime utc) => (int)(utc.Ticks / TimeSpan.TicksPerDay);

        public static bool ReadCredits(long state, out int total, out int day, out int todayCredits)
        {
            total = day = todayCredits = 0;
            if (state < 0 || state / DayBase > DateTime.MaxValue.Ticks / TimeSpan.TicksPerDay) return false;
            total = (int)(state % CreditBase);
            todayCredits = (int)(state / CreditBase % CreditBase);
            day = (int)(state / DayBase);
            return total <= MaxCredits && todayCredits <= MaxDailyCredits && todayCredits <= total;
        }

        public int UsedToday(long state, DateTime utc)
        {
            if (!ReadCredits(state, out _, out int day, out int used) || day > Day(utc)) return DailyCap;
            return day == Day(utc) ? used : 0;
        }

        public bool TryCredit(long state, DateTime utc, bool boss, out long next)
        {
            next = state;
            if (!ReadCredits(state, out int total, out int day, out int used) || day > Day(utc) || total >= Goal)
                return false;
            int today = Day(utc);
            if (day != today) used = 0;
            int delta = Math.Min(boss ? 5 : 1, Math.Min(DailyCap - used, Goal - total));
            if (delta <= 0) return false;
            next = (long)today * DayBase + (used + delta) * CreditBase + total + delta;
            return true;
        }

        public static bool ReadBuild(long state, out int packed, out long resetSeconds)
        {
            packed = 0; resetSeconds = 0;
            if (state < 0) return false;
            packed = (int)(state % MasteryRules.RankBase);
            resetSeconds = state / MasteryRules.RankBase;
            return resetSeconds <= DateTime.MaxValue.Ticks / TimeSpan.TicksPerSecond && MasteryRules.Spent(packed) >= 0;
        }

        public bool TrySpend(long build, int earned, MasteryBranch branch, out long next)
        {
            next = build;
            if (!MasteryRules.IsBranch(branch) || !ReadBuild(build, out int ranks, out _) ||
                earned < 0 || earned > MasteryRules.PointBudget || MasteryRules.Spent(ranks) >= earned ||
                MasteryRules.Rank(ranks, branch) >= MasteryRules.MaxRank) return false;
            next = build + (1L << (3 * (int)branch));
            return true;
        }

        public int ResetSeconds(long build, DateTime utc)
        {
            if (!ReadBuild(build, out _, out long last)) return int.MaxValue;
            if (last == 0) return 0;
            long left = last + ResetHours * 3600L - utc.Ticks / TimeSpan.TicksPerSecond;
            return (int)Math.Min(int.MaxValue, Math.Max(0L, left));
        }

        public bool TryReset(long build, DateTime utc, out long next)
        {
            next = build;
            if (!ReadBuild(build, out int ranks, out _) || MasteryRules.Spent(ranks) <= 0 ||
                ResetSeconds(build, utc) != 0) return false;
            next = (utc.Ticks / TimeSpan.TicksPerSecond) * MasteryRules.RankBase;
            return true;
        }

        public int Percent(long build, int earned, MasteryBranch branch)
        {
            if (!ReadBuild(build, out int rank, out _) || MasteryRules.Spent(rank) > earned) return 0;
            return MasteryRules.Rank(rank, branch) * Rate(branch);
        }

        // Saturating integer power, never turn a positive incoming hit into zero.
        public static int ScalePower(int power, int percent)
        {
            if (power <= 0 || percent < -10 || percent > 10 || percent == 0) return power;
            // Truncate the added/subtracted bonus, not the remaining hit: a 5% reduction
            // must not halve very small attacks through integer rounding.
            return (int)Math.Min(int.MaxValue, Math.Max(1L, power + (long)power * percent / 100));
        }

        public static decimal ScaleExperience(decimal amount, int percent)
        {
            if (amount <= 0M || percent <= 0 || percent > 10) return amount;
            decimal factor = 1M + percent / 100M;
            return amount > decimal.MaxValue / factor ? amount : amount * factor;
        }
    }
}
