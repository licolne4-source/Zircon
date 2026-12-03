using Server.DBModels;

namespace Server.Envir
{
    /// <summary>
    /// Centralised rules for the separate 3-to-6 spell enhancement system.
    /// UpgradeLevel is 0 for native tier 3, 1 for tier 4, 2 for tier 5 and 3 for tier 6.
    /// </summary>
    public static class SpellUpgradeRules
    {
        public static int GetBaseChance(int upgradeLevel)
        {
            if (!Config.SpellUpgradeEnabled) return 0;

            switch (upgradeLevel)
            {
                case 0: return ClampChance(Config.SpellUpgradeChance34);
                case 1: return ClampChance(Config.SpellUpgradeChance45);
                case 2: return ClampChance(Config.SpellUpgradeChance56);
                default: return 0;
            }
        }

        public static int GetAttemptChance(UserMagic magic)
        {
            if (!Config.SpellUpgradeEnabled || magic?.Info == null || magic.Level != 3 || magic.UpgradeLevel < 0 || magic.UpgradeLevel >= 3) return 0;

            int baseChance = GetBaseChance(magic.UpgradeLevel);
            int failuresPerBonus = Config.SpellUpgradeProtectionFailuresPerBonus;
            int chanceBonus = Config.SpellUpgradeProtectionChanceBonus;

            if (failuresPerBonus <= 0 || chanceBonus <= 0) return baseChance;

            long protectionBonus = (long)(System.Math.Max(0, magic.UpgradeProtection) / failuresPerBonus) * chanceBonus;
            return (int)System.Math.Clamp(baseChance + protectionBonus, 0L, 100L);
        }

        public static int GetDamageBonusPercent(UserMagic magic, bool playerVersusPlayer)
        {
            if (!Config.SpellUpgradeEnabled || magic?.Info == null || magic.Level != 3) return 0;

            return GetDamageBonusPercent(magic.UpgradeLevel, playerVersusPlayer);
        }

        public static int GetDamageBonusPercent(int upgradeLevel, bool playerVersusPlayer)
        {
            if (!Config.SpellUpgradeEnabled) return 0;
            switch (upgradeLevel)
            {
                case 1:
                    return NonNegative(playerVersusPlayer ? Config.SpellUpgradePvPLevel1 : Config.SpellUpgradePvELevel1);
                case 2:
                    return NonNegative(playerVersusPlayer ? Config.SpellUpgradePvPLevel2 : Config.SpellUpgradePvELevel2);
                case 3:
                    return NonNegative(playerVersusPlayer ? Config.SpellUpgradePvPLevel3 : Config.SpellUpgradePvELevel3);
                default:
                    return 0;
            }
        }

        private static int ClampChance(int chance)
        {
            return chance < 0 ? 0 : chance > 100 ? 100 : chance;
        }

        private static int NonNegative(int value)
        {
            return value < 0 ? 0 : value;
        }
    }
}
