using Library;
using Library.SystemModels;
using System;

namespace Server.Envir
{
    public static class MidHighForgeStats
    {
        private static readonly Stat[] Offense = { Stat.MinDC, Stat.MaxDC, Stat.MinMC, Stat.MaxMC, Stat.MinSC, Stat.MaxSC };
        private static readonly Stat[] Defense = { Stat.MinAC, Stat.MaxAC, Stat.MinMR, Stat.MaxMR, Stat.Health, Stat.Mana };
        private static readonly Stat[] Jewelry = { Stat.MinDC, Stat.MaxDC, Stat.MinMC, Stat.MaxMC, Stat.MinSC, Stat.MaxSC,
            Stat.MinAC, Stat.MaxAC, Stat.MinMR, Stat.MaxMR, Stat.Health, Stat.Mana };

        private static Stat[] GetStats(ItemInfo info)
        {
            if (info == null || info.StackSize != 1 || info.ItemEffect != ItemEffect.None) return Array.Empty<Stat>();
            return info.ItemType switch
            {
                ItemType.Weapon => Offense,
                ItemType.Armour or ItemType.Helmet or ItemType.Shoes or ItemType.Shield => Defense,
                ItemType.Necklace or ItemType.Bracelet or ItemType.Ring => Jewelry,
                _ => Array.Empty<Stat>()
            };
        }

        public static Stats Bonus(ItemInfo info, int rank)
        {
            var bonus = new Stats();
            if (rank < 1 || rank > MidHighForgePolicy.MaxRank) return bonus;
            foreach (Stat stat in GetStats(info))
                bonus[stat] = MidHighForgePolicy.Bonus(info.Stats[stat], rank);
            return bonus;
        }

        public static bool IsEligible(ItemInfo info) => Bonus(info, MidHighForgePolicy.MaxRank).Values.Count > 0;
    }
}
