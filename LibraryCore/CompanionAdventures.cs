using Library.SystemModels;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Library
{
    public readonly record struct CompanionLevelSettings(int MaxExperience, int InventorySpace, int InventoryWeight, int MaxHunger);

    public static class CompanionAdventures
    {
        public const int DailyBondLimit = 50;
        public const int MaximumBond = 500;

        public const int ExpeditionStartLevel = 15;
        public const int DefaultMaximumLevel = 25;
        public const int BondBonusLevel = 17;
        public const int AidHealthLevel = 19;
        public const int ExperienceBonusLevel = 21;
        public const int AidManaLevel = 23;
        public const int AidCooldownLevel = 25;

        public static CompanionLevelSettings? FindLevel(IEnumerable<CompanionLevelInfo> levels, int level)
        {
            var configured = levels.FirstOrDefault(info => info.Level == level);
            if (configured != null && (level != ExpeditionStartLevel || configured.MaxExperience > 0))
                return new(configured.MaxExperience, configured.InventorySpace, configured.InventoryWeight, configured.MaxHunger);

            if (level < ExpeditionStartLevel || level > DefaultMaximumLevel) return null;

            var startingLevel = configured ?? levels.FirstOrDefault(info => info.Level == ExpeditionStartLevel);
            if (startingLevel == null) return null;

            int experience = level == DefaultMaximumLevel ? 0 : 150 + (level - ExpeditionStartLevel) * 50;
            return new(experience, startingLevel.InventorySpace, startingLevel.InventoryWeight, startingLevel.MaxHunger);
        }

        public static bool UsesExpeditionExperience(int level) => level >= ExpeditionStartLevel && level < DefaultMaximumLevel;

        public static int AidHealthPercent(int rank, int level) => rank == 0 ? 0 : rank * 2 + (level >= AidHealthLevel ? 2 : 0);

        public static int AidManaPercent(int rank, int level) => rank == 0 ? 0 : rank + (level >= AidManaLevel ? 2 : 0);

        public static int AidCooldownSeconds(int level) => level >= AidCooldownLevel ? 45 : 60;

        public static int PlayerExperiencePercent(int level) => level >= ExperienceBonusLevel ? 3 : 0;

        public static int FieldAidRank(int bond) => Math.Clamp(bond, 0, MaximumBond) / 100;

        public static int Recovery(int maximum, int current, int percent)
        {
            if (maximum <= 0 || current >= maximum || percent <= 0) return 0;

            return (int)Math.Min((long)maximum - current, Math.Max(1L, (long)maximum * percent / 100));
        }

        public static int BondGain(int total, int today, bool boss, bool bossBonusAwarded, int level = 1)
        {
            int amount = boss && !bossBonusAwarded ? 10 : level >= BondBonusLevel ? 2 : 1;
            return Math.Max(0, Math.Min(amount, Math.Min(MaximumBond - total, DailyBondLimit - today)));
        }
    }
}
