using System;

namespace Library
{
    public enum CompanionLootProfile : byte
    {
        Custom,
        Training,
        Bosses,
        Materials,
    }

    public static class CompanionAdventures
    {
        public const int DailyBondLimit = 50;
        public const int MaximumBond = 500;
        public const int MaxMaterialNamesLength = 256;
        public const int MaxMaterialNames = 8;

        public static string[] MaterialNames(string text)
        {
            return (text ?? string.Empty).Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        }

        public static int BagWeightBonusPercent(int bond) => Math.Clamp(bond, 0, MaximumBond) / 100 * 5;

        public static bool IsMaterial(ItemType type)
        {
            return type is ItemType.Ore or ItemType.Meat or ItemType.DarkStone or ItemType.RefineSpecial
                or ItemType.ItemPart or ItemType.SocketGem or ItemType.CompanionFood;
        }

        public static int LootPriority(CompanionLootProfile profile, Rarity rarity, bool questItem)
        {
            if (profile != CompanionLootProfile.Bosses) return 0;
            if (questItem) return 3;

            return rarity switch
            {
                Rarity.Elite => 2,
                Rarity.Superior => 1,
                _ => 0,
            };
        }

        public static int BondGain(int total, int today, bool boss, bool bossBonusAwarded)
        {
            int amount = boss && !bossBonusAwarded ? 10 : 1;
            return Math.Max(0, Math.Min(amount, Math.Min(MaximumBond - total, DailyBondLimit - today)));
        }
    }
}
