using System;

namespace Library
{
    public static class CompanionAdventures
    {
        public const int DailyBondLimit = 50;
        public const int MaximumBond = 500;

        public static int FieldAidRank(int bond) => Math.Clamp(bond, 0, MaximumBond) / 100;

        public static int Recovery(int maximum, int current, int percent)
        {
            if (maximum <= 0 || current >= maximum || percent <= 0) return 0;

            return (int)Math.Min((long)maximum - current, Math.Max(1L, (long)maximum * percent / 100));
        }

        public static int BondGain(int total, int today, bool boss, bool bossBonusAwarded)
        {
            int amount = boss && !bossBonusAwarded ? 10 : 1;
            return Math.Max(0, Math.Min(amount, Math.Min(MaximumBond - total, DailyBondLimit - today)));
        }
    }
}
