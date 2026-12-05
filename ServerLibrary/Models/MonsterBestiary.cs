using System;

namespace Server.Models
{
    // Pure progression rules; persistence and reward hooks are separate.
    public static class MonsterBestiary
    {
        public const int MaximumKills = 25000;

        public static int RecordKill(int kills)
        {
            return Math.Min(MaximumKills, Math.Max(0, kills) + (kills >= MaximumKills ? 0 : 1));
        }

        public static int Rank(int kills)
        {
            if (kills >= 25000) return 6;
            if (kills >= 10000) return 5;
            if (kills >= 5000) return 4;
            if (kills >= 1000) return 3;
            if (kills >= 500) return 2;
            if (kills >= 100) return 1;
            return 0;
        }

        public static int ExperienceBonusPercent(int kills)
        {
            return Math.Min(3, Rank(kills));
        }

        public static int DamageBonusPercent(int kills)
        {
            switch (Rank(kills))
            {
                case 6: return 5;
                case 5: return 3;
                case 4: return 2;
                default: return 0;
            }
        }

        public static decimal ApplyExperienceBonus(decimal experience, int kills)
        {
            if (experience <= 0) return experience;
            return experience * (1M + ExperienceBonusPercent(kills) / 100M);
        }
    }
}
