using System;
using Library;
using Server.DBModels;

namespace Server.Envir
{
    public static class RelicRules
    {
        public static bool IsEligible(UserRelic relic, CharacterInfo character) =>
            relic != null && character != null && relic.Character == character &&
            relic.Info != null && relic.Info.Enabled &&
            relic.Info.Class == character.Class &&
            character.Level >= Math.Max(1, relic.Info.MinimumCharacterLevel) &&
            relic.Level >= 1 && relic.Level <= Library.RelicProgression.MaxLevel &&
            relic.EvolutionStage >= 0 && relic.EvolutionStage <= Math.Min(5, relic.Level / 10) &&
            relic.Experience >= 0 &&
            (relic.Level == Library.RelicProgression.MaxLevel
                ? relic.Experience == 0
                : relic.Experience < Library.RelicProgression.RequiredExperience(relic.Level));

        public static bool TryAwardKill(UserRelic relic, CharacterInfo character, bool boss)
        {
            if (!IsEligible(relic, character) || !relic.Active ||
                relic.Level >= Library.RelicProgression.MaxLevel) return false;

            int reward = Math.Clamp(boss ? relic.Info.ExperiencePerBoss :
                relic.Info.ExperiencePerKill, 0, 1000000);
            reward = (int)Math.Min(1000000L, (long)reward * Math.Clamp(relic.Info.ExperienceRatePercent, 0, 10000) / 100);
            if (reward == 0) return false;

            var result = Library.RelicProgression.Advance(relic.Level, relic.Experience, reward);
            relic.Level = result.Level;
            relic.Experience = result.Experience;
            return true;
        }

        public static int DamageBasisPoints(UserRelic relic, CharacterInfo character, bool pvp)
        {
            if (!IsEligible(relic, character) || !relic.Active) return 0;
            int rate = pvp ? relic.Info.PvPDamageBasisPointsPerLevel :
                relic.Info.PvEDamageBasisPointsPerLevel;
            return (int)Math.Clamp((long)Math.Max(0, rate) * relic.Level + ValidRank(relic, relic.OffenseRank) * (long)Math.Clamp(pvp ? relic.Info.DestructionPvPBasisPoints : relic.Info.DestructionPvEBasisPoints, 0, pvp ? 500 : 3000) + (pvp ? 0L : (long)relic.EvolutionStage * Math.Clamp(relic.Info.EvolutionPvEBasisPointsPerStage, 0, 3000)), 0L, pvp ? 500L : 3000L);
        }

        private static int ValidRank(UserRelic relic, int rank)
        {
            if (relic.OffenseRank < 0 || relic.OffenseRank > 5 ||
                relic.DefenseRank < 0 || relic.DefenseRank > 5 ||
                relic.MasteryRank < 0 || relic.MasteryRank > 5 ||
                relic.OffenseRank + relic.DefenseRank + relic.MasteryRank >
                    Library.RelicProgression.TalentPoints(relic.Level)) return 0;
            return rank;
        }

        public static int ScaleDamage(CharacterInfo character, int power, bool pvp, bool boss = false, bool magic = false, bool wounded = false)
        {
            if (power <= 0) return power;
            var relic = RelicService.Active(character);
            int bonus = DamageBasisPoints(relic, character, pvp);
            if (!pvp && boss && relic != null)
                bonus = Math.Min(3000, bonus + ValidRank(relic, relic.MasteryRank) *
                    Math.Clamp(relic.Info.MasteryBossBasisPointsPerRank, 0, 3000));
            if (!pvp && relic != null &&
                ((character.Class == MirClass.Warrior && !magic) ||
                 (character.Class == MirClass.Wizard && magic) ||
                 (character.Class == MirClass.Assassin && wounded)))
                bonus = Math.Min(3000, bonus + ClassAbility(relic));
            return (int)Math.Min(int.MaxValue, power + (long)power * bonus / 10000);
        }

        private static int ClassAbility(UserRelic relic) =>
            relic.EvolutionStage >= Math.Clamp(relic.Info.ClassAbilityMinimumStage, 0, 5)
                ? ValidRank(relic, relic.MasteryRank) * Math.Clamp(relic.Info.ClassAbilityBasisPointsPerRank, 0, 600) : 0;

        public static int ScalePetDamage(CharacterInfo character, int power)
        {
            var relic = RelicService.Active(character);
            if (power <= 0 || relic == null || character.Class != MirClass.Taoist) return power;
            return (int)Math.Min(int.MaxValue, power + (long)power * Math.Min(3000, ClassAbility(relic)) / 10000);
        }

        public static int BonusHP(UserRelic relic, CharacterInfo character)
        {
            if (!IsEligible(relic, character) || !relic.Active) return 0;
            return (int)Math.Clamp((long)Math.Max(0, relic.Info.HpPerLevel) * relic.Level + ValidRank(relic, relic.DefenseRank) * (long)Math.Clamp(relic.Info.ProtectionHpPerRank, 0, 10000) + (long)relic.EvolutionStage * Math.Clamp(relic.Info.EvolutionHpPerStage, 0, 10000), 0L, 10000L);
        }
    }
}
