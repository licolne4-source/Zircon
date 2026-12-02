using System;
using System.Linq;
using Library;
using Server.DBModels;

namespace Server.Envir
{
    public sealed record TaoistPetTier(int Tier, int RequiredLevel, int MonsterIndex,
        int PvEDamage, int PvPDamage, int PvPvsWarrior, int PvPvsWizard,
        int PvPvsTaoist, int PvPvsAssassin, int HPPercent, int DCPercent);

    public static class TaoistPetRules
    {
        public static TaoistPetTier[] GetTiers() => new TaoistPetTier[]
        {
            new(1, Config.TaoistPetTier1RequiredLevel, Config.TaoistPetTier1MonsterIndex, Config.TaoistPetTier1PvEDamage, Config.TaoistPetTier1PvPDamage, Config.TaoistPetTier1PvPvsWarrior, Config.TaoistPetTier1PvPvsWizard, Config.TaoistPetTier1PvPvsTaoist, Config.TaoistPetTier1PvPvsAssassin, Config.TaoistPetTier1HPPercent, Config.TaoistPetTier1DCPercent),
            new(2, Config.TaoistPetTier2RequiredLevel, Config.TaoistPetTier2MonsterIndex, Config.TaoistPetTier2PvEDamage, Config.TaoistPetTier2PvPDamage, Config.TaoistPetTier2PvPvsWarrior, Config.TaoistPetTier2PvPvsWizard, Config.TaoistPetTier2PvPvsTaoist, Config.TaoistPetTier2PvPvsAssassin, Config.TaoistPetTier2HPPercent, Config.TaoistPetTier2DCPercent),
            new(3, Config.TaoistPetTier3RequiredLevel, Config.TaoistPetTier3MonsterIndex, Config.TaoistPetTier3PvEDamage, Config.TaoistPetTier3PvPDamage, Config.TaoistPetTier3PvPvsWarrior, Config.TaoistPetTier3PvPvsWizard, Config.TaoistPetTier3PvPvsTaoist, Config.TaoistPetTier3PvPvsAssassin, Config.TaoistPetTier3HPPercent, Config.TaoistPetTier3DCPercent),
            new(4, Config.TaoistPetTier4RequiredLevel, Config.TaoistPetTier4MonsterIndex, Config.TaoistPetTier4PvEDamage, Config.TaoistPetTier4PvPDamage, Config.TaoistPetTier4PvPvsWarrior, Config.TaoistPetTier4PvPvsWizard, Config.TaoistPetTier4PvPvsTaoist, Config.TaoistPetTier4PvPvsAssassin, Config.TaoistPetTier4HPPercent, Config.TaoistPetTier4DCPercent)
        };

        public static TaoistPetTier GetAvailableTier(CharacterInfo character)
        {
            if (!Config.TaoistPetEnabled || character == null || character.Class != MirClass.Taoist) return null;
            return GetTiers().Where(x => x.RequiredLevel > 0 && x.MonsterIndex > 0 &&
                (character.Level >= x.RequiredLevel || character.TaoistPetUnlockedTier >= x.Tier))
                .OrderByDescending(x => x.Tier).FirstOrDefault();
        }

        public static void UnlockTier(CharacterInfo character, TaoistPetTier tier)
        {
            if (tier == null || character == null || character.Class != MirClass.Taoist ||
                !Config.TaoistPetEnabled || character.Level < tier.RequiredLevel) return;
            character.TaoistPetUnlockedTier = Math.Max(character.TaoistPetUnlockedTier, tier.Tier);
        }

        public static long RequiredExperience(int level)
        {
            if (level < 1 || level >= 100) return 0;
            return Math.Clamp(Config.TaoistPetExperiencePerLevel, 1L, long.MaxValue / 100) * level;
        }

        public static void AwardKillExperience(CharacterInfo character)
        {
            if (GetAvailableTier(character) == null || character.TaoistPetLevel >= 100) return;
            long award = Math.Max(0, Config.TaoistPetExperiencePerKill);
            long exp = character.TaoistPetExperience;
            exp += Math.Min(award, long.MaxValue - exp);
            int level = character.TaoistPetLevel;
            while (level < 100 && exp >= RequiredExperience(level))
            {
                exp -= RequiredExperience(level);
                level++;
            }
            character.TaoistPetLevel = level;
            character.TaoistPetExperience = level == 100 ? 0 : exp;
        }

        public static int ScaleDamage(int power, TaoistPetTier tier, MirClass? targetClass)
        {
            if (!Config.TaoistPetEnabled || tier == null || power <= 0) return power;
            int general = targetClass.HasValue ? tier.PvPDamage : tier.PvEDamage;
            int matchup = targetClass switch
            {
                MirClass.Warrior => tier.PvPvsWarrior,
                MirClass.Wizard => tier.PvPvsWizard,
                MirClass.Taoist => tier.PvPvsTaoist,
                MirClass.Assassin => tier.PvPvsAssassin,
                _ => 100
            };
            return (int)Math.Min(int.MaxValue, (long)power * Math.Clamp(general, 0, 1000) *
                Math.Clamp(matchup, 0, 1000) / 10000);
        }
    }
}
