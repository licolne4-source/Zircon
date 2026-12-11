using System;

namespace Library
{
    public enum FountainAction { Open, Prepare, BeginPower, Throw, Cancel, Shop, Buy, Ranking, Season, ClaimSeasonReward, Progression, Talents, LearnTalent, ResetTalents }
    public enum FountainPhase { Closed, Ready, Aim, Power, Result, Shop, Ranking, Season, Progression, Talents }
    public enum FountainGrade { Miss, Normal, Good, Great, Perfect }
    public enum FountainTalentBranch { Precision, Rewards, Growth }
    public enum FountainTalentEffect
    {
        Tolerance, SweepTime, AngleForgiveness,
        PointBonus, PerfectBonusChance, ComboBonus,
        XPBonus, DailyMissionBonus, SeasonScoreBonus
    }

    // Shared presentation/scoring math; only the server chooses targets and computes results.
    public static class FortuneFountainMath
    {
        public const int MinimumAngle = 20;
        public const int MaximumAngle = 70;
        public const int RoundTimeoutMs = 10000;
        public static bool ValidAngle(int angle) => angle >= MinimumAngle && angle <= MaximumAngle && angle % 5 == 0;
        public static int SweepPeriod(int value) => Math.Clamp(value, 1600, 5000);

        public static int PowerAt(double elapsedMs, int periodMs)
        {
            var phase = Math.Max(0, elapsedMs) % SweepPeriod(periodMs) / SweepPeriod(periodMs);
            return (int)Math.Round((phase <= 0.5 ? phase * 2 : (1 - phase) * 2) * 100);
        }

        public static int TargetPower(int distanceDecimetres, int angle, int idealAngle)
        {
            double basePower = Math.Sqrt(Math.Clamp(distanceDecimetres, 15, 48) / 60.0) * 100;
            double penalty = Math.Abs(angle - idealAngle) * 0.45;
            return Math.Clamp((int)Math.Round(basePower + penalty), 20, 98);
        }

        public static FountainGrade Grade(int power, int targetPower, int angle, int idealAngle, int tolerancePercent, int anglePenaltyPercent = 100)
        {
            int error = Math.Abs(power - targetPower) + AnglePenalty(angle, idealAngle, anglePenaltyPercent);
            int tolerance = Math.Clamp(tolerancePercent, 50, 150);
            if (error <= 3 * tolerance / 100) return FountainGrade.Perfect;
            if (error <= 7 * tolerance / 100) return FountainGrade.Great;
            if (error <= 13 * tolerance / 100) return FountainGrade.Good;
            if (error <= 22 * tolerance / 100) return FountainGrade.Normal;
            return FountainGrade.Miss;
        }

        public static int AnglePenalty(int angle, int idealAngle, int anglePenaltyPercent = 100) =>
            Math.Abs(angle - idealAngle) / 2 * Math.Clamp(anglePenaltyPercent, 50, 100) / 100;

        public static int PerfectPowerRadius(int angle, int idealAngle, int tolerancePercent, int anglePenaltyPercent = 100) =>
            3 * Math.Clamp(tolerancePercent, 50, 150) / 100 - AnglePenalty(angle, idealAngle, anglePenaltyPercent);

        public static bool IsGood(FountainGrade grade) => (int)grade >= (int)FountainGrade.Good;

        public static int ComboReward(int streak, int interval, int points) =>
            interval >= 2 && interval <= 100 && streak > 0 && streak % interval == 0
                ? Math.Clamp(points, 0, 10000) : 0;

        public static bool MissionCompleted(int progress, int target, bool claimed) =>
            !claimed && target > 0 && target <= 100 && progress >= target;

        public const int MaximumFortuneLevel = 50;
        public const long MaximumSeasonScore = 1_000_000_000;

        // Total experience required for a level (not the price of just that level).
        public static long LevelThreshold(int level)
        {
            level = Math.Clamp(level, 1, MaximumFortuneLevel);
            return 5L * (level - 1) * level;
        }

        public static long MaximumXP => LevelThreshold(MaximumFortuneLevel);

        public static int LevelForXP(long xp)
        {
            xp = Math.Clamp(xp, 0, MaximumXP);
            int level = 1;
            while (level < MaximumFortuneLevel && xp >= LevelThreshold(level + 1)) level++;
            return level;
        }

        public static bool LevelUnlocked(long xp, int requirement) =>
            LevelForXP(xp) >= Math.Clamp(requirement, 1, MaximumFortuneLevel);

        public static long SeedXP(long throws, long perfects)
        {
            // V2 kept only total throws and perfects; this one-time conservative seed
            // cannot reconstruct historical grades. Clamp inputs before multiplying.
            long total = Math.Clamp(throws, 0, MaximumXP);
            long perfect = Math.Clamp(perfects, 0, total);
            return Math.Min(MaximumXP, total * 2 + perfect * 10);
        }

        public static int SeasonScoreForXP(int gradeXP, int percent) =>
            Math.Clamp(gradeXP, 0, 1000) * Math.Clamp(percent, 0, 500) / 100;

        public static bool ValidSeasonWindow(DateTime start, DateTime end, DateTime claimUntil) =>
            start < end && end <= claimUntil;

        public static bool SeasonEarnable(DateTime now, DateTime start, DateTime end) =>
            now >= start && now < end;

        public static bool SeasonClaimable(DateTime now, DateTime start, DateTime claimUntil) =>
            now >= start && now < claimUntil;

        public static bool SeasonWindowsOverlap(DateTime firstStart, DateTime firstClaimUntil, DateTime secondStart, DateTime secondClaimUntil) =>
            firstStart < secondClaimUntil && secondStart < firstClaimUntil;

        public static bool SeasonRewardEligible(long score, long xp, long requiredScore, int requiredLevel, bool claimed) =>
            !claimed && requiredScore > 0 && score >= requiredScore && LevelUnlocked(xp, requiredLevel);

        public const int TalentResetHours = 72;
        public static int TalentPointsForLevel(int level) => Math.Clamp(level, 1, MaximumFortuneLevel) / 2;

        public static int TalentAvailable(int level, long spent) =>
            (int)Math.Max(0, TalentPointsForLevel(level) - Math.Clamp(spent, 0, int.MaxValue));

        public static int TalentEffectCap(FountainTalentEffect effect) => effect switch
        {
            FountainTalentEffect.Tolerance => 30,
            FountainTalentEffect.SweepTime => 1200,
            FountainTalentEffect.AngleForgiveness => 50,
            FountainTalentEffect.PointBonus => 100,
            FountainTalentEffect.PerfectBonusChance => 20,
            FountainTalentEffect.ComboBonus => 50,
            FountainTalentEffect.XPBonus => 100,
            FountainTalentEffect.DailyMissionBonus => 50,
            FountainTalentEffect.SeasonScoreBonus => 100,
            _ => 0
        };

        public static int ApplyTalentPercent(int baseValue, int bonusPercent, int maximum)
        {
            long value = Math.Max(0, baseValue);
            return (int)Math.Min(Math.Max(0, maximum), value + value * Math.Clamp(bonusPercent, 0, 100) / 100);
        }

        public static DateTime TalentNextFreeReset(DateTime last)
        {
            if (last == DateTime.MinValue) return DateTime.MinValue;
            return last > DateTime.MaxValue.AddHours(-TalentResetHours)
                ? DateTime.MaxValue : last.AddHours(TalentResetHours);
        }

        public static bool TalentFreeResetReady(DateTime now, DateTime last) => now >= TalentNextFreeReset(last);

        public static DateTime WeekStart(DateTime utc)
        {
            int offset = ((int)utc.DayOfWeek + 6) % 7;
            return utc.Date.AddDays(-offset);
        }
    }
}
