using System;

namespace Server.Envir
{
    /// <summary>Pure Mid/High Rate monster reward rules. Percent values are full multipliers
    /// (2000 = x20), not the legacy additive Server.ini rate percentages.</summary>
    public sealed class MidHighRatePolicy
    {
        private readonly int[] _bandPercent;
        private readonly int _personalBonusCap;
        private readonly int _weaponPercent;

        public MidHighRatePolicy(int[] bandPercent, int personalBonusCap, int weaponPercent)
        {
            if (bandPercent == null || bandPercent.Length != 7)
                throw new ArgumentException("Exactly seven EXP bands are required.", nameof(bandPercent));
            foreach (int percent in bandPercent)
                ValidatePercent(percent, nameof(bandPercent));
            ValidatePercent(weaponPercent, nameof(weaponPercent));
            if (personalBonusCap < 0 || personalBonusCap > 100)
                throw new ArgumentOutOfRangeException(nameof(personalBonusCap));

            _bandPercent = (int[])bandPercent.Clone();
            _personalBonusCap = personalBonusCap;
            _weaponPercent = weaponPercent;
        }

        private static void ValidatePercent(int value, string name)
        {
            if (value < 1 || value > 10000)
                throw new ArgumentOutOfRangeException(name, "A rate must be in 1..10000 percent.");
        }

        public decimal GetLevelMultiplier(int level)
        {
            int index = level <= 20 ? 0 : level <= 40 ? 1 : level <= 55 ? 2 :
                level <= 65 ? 3 : level <= 75 ? 4 : level <= 85 ? 5 : 6;
            return _bandPercent[index] / 100M;
        }

        public static decimal GetMonsterLevelMultiplier(int playerLevel, int monsterLevel)
        {
            long difference = (long)playerLevel - monsterLevel;
            return difference <= 10 ? 1M : difference <= 20 ? 0.5M : 0.1M;
        }

        public MidHighMonsterAward Calculate(decimal baseShare, int level, int monsterLevel,
            int personalBonusPercent, int rebirth)
        {
            if (baseShare < 0 || rebirth < 0)
                throw new ArgumentOutOfRangeException("Monster reward inputs must be non-negative.");

            decimal levelMultiplier = GetLevelMultiplier(level);
            decimal levelPenalty = GetMonsterLevelMultiplier(level, monsterLevel);
            int bonus = Math.Clamp(personalBonusPercent, -100, _personalBonusCap);

            decimal rebirthMultiplier = 1M;
            for (int i = 0; i < rebirth && rebirthMultiplier > 0M; i++)
                rebirthMultiplier *= 0.5M;

            decimal adjustedBase = baseShare * levelPenalty * rebirthMultiplier;
            return new MidHighMonsterAward(
                adjustedBase * levelMultiplier * (1M + bonus / 100M),
                adjustedBase * (_weaponPercent / 100M) / 10M,
                levelMultiplier, levelPenalty, bonus);
        }
    }

    public readonly record struct MidHighMonsterAward(decimal PlayerExperience,
        decimal WeaponExperience, decimal LevelMultiplier, decimal LevelPenalty, int PersonalBonusPercent);
}
