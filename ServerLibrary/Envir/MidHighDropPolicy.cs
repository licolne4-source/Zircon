using System;

namespace Server.Envir
{
    public enum MidHighDropCategory
    {
        Normal,
        Rare,
        Boss,
        BossChase
    }

    // Pure policy; one category per roll, no legacy BaseDropRate in the calculation.
    public sealed class MidHighDropPolicy
    {
        private readonly int _normal, _rare, _boss, _chase, _personalCap;

        public MidHighDropPolicy(int normal, int rare, int boss, int chase, int personalCap)
        {
            ValidateRate(normal, nameof(normal));
            ValidateRate(rare, nameof(rare));
            ValidateRate(boss, nameof(boss));
            ValidateRate(chase, nameof(chase));
            ValidateCap(personalCap);
            _normal = normal;
            _rare = rare;
            _boss = boss;
            _chase = chase;
            _personalCap = personalCap;
        }

        public static MidHighDropCategory Classify(bool boss, bool common, bool elite)
        {
            if (boss) return elite ? MidHighDropCategory.BossChase : MidHighDropCategory.Boss;
            return common ? MidHighDropCategory.Normal : MidHighDropCategory.Rare;
        }

        public static bool UseProfile(int denominator, bool partOnly, bool eventOnly, bool protectedItem)
        {
            // Guaranteed rows, parts, events and protected reward types retain their legacy route.
            return denominator > 1 && !partOnly && !eventOnly && !protectedItem;
        }

        public decimal Multiplier(MidHighDropCategory category)
        {
            return (category switch
            {
                MidHighDropCategory.Normal => _normal,
                MidHighDropCategory.Rare => _rare,
                MidHighDropCategory.Boss => _boss,
                MidHighDropCategory.BossChase => _chase,
                _ => throw new ArgumentOutOfRangeException(nameof(category))
            }) / 100M;
        }

        // A threshold in [0, int.MaxValue]. Random.Next() is exclusive at int.MaxValue.
        public long Chance(int denominator, int players, MidHighDropCategory category,
            decimal personalPercent, decimal environmentRate)
        {
            if (denominator <= 0 || players <= 0) return 0;
            decimal threshold = int.MaxValue / ((decimal)denominator * players) *
                Multiplier(category) * PersonalMultiplier(personalPercent, _personalCap) *
                Math.Max(0M, environmentRate);
            return (long)Math.Clamp(threshold, 0M, int.MaxValue);
        }

        public static bool RollFailed(int roll, long threshold) => roll >= threshold;

        internal static void ValidateRate(int percent, string name)
        {
            if (percent < 1 || percent > 10000) throw new ArgumentOutOfRangeException(name);
        }

        internal static void ValidateCap(int cap)
        {
            if (cap < 0 || cap > 100) throw new ArgumentOutOfRangeException(nameof(cap));
        }

        internal static decimal PersonalMultiplier(decimal percent, int cap) =>
            1M + Math.Clamp(percent, -100M, cap) / 100M;
    }

    // Gold rate changes the amount only. The original gold chance and distribution are retained.
    public sealed class MidHighGoldPolicy
    {
        private readonly int _percent, _personalCap;

        public MidHighGoldPolicy(int percent, int personalCap)
        {
            MidHighDropPolicy.ValidateRate(percent, nameof(percent));
            MidHighDropPolicy.ValidateCap(personalCap);
            _percent = percent;
            _personalCap = personalCap;
        }

        public long Amount(long rolledAmount, int players, decimal personalPercent,
            decimal mapPercent, decimal growthPercent)
        {
            if (rolledAmount <= 0 || players <= 0) return 0;
            long share = rolledAmount / players;
            if (share == 0) return 0;
            decimal amount = share * (_percent / 100M) *
                MidHighDropPolicy.PersonalMultiplier(personalPercent, _personalCap) *
                Math.Max(0M, 1M + mapPercent / 100M) *
                Math.Max(0M, 1M + growthPercent / 100M);
            return (long)Math.Clamp(amount, 0M, long.MaxValue);
        }
    }
}
