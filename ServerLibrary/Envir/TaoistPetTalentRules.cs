using System;
using Server.DBModels;

namespace Server.Envir
{
    public enum TaoistPetTalent { Destruction, Protection, SoulMastery }

    public static class TaoistPetTalentRules
    {
        public static int Earned(CharacterInfo character) => character == null ? 0 : Math.Clamp(character.TaoistPetLevel, 1, 100) / 5;
        public static int Spent(CharacterInfo character) => character == null ? 0 :
            character.TaoistPetDestructionRank + character.TaoistPetProtectionRank + character.TaoistPetSoulMasteryRank;
        public static int Available(CharacterInfo character) => Math.Max(0, Earned(character) - Spent(character));

        public static int Rank(CharacterInfo character, TaoistPetTalent talent)
        {
            if (character == null || !Config.TaoistPetSkillTreeEnabled || TaoistPetRules.GetAvailableTier(character) == null ||
                Spent(character) > Earned(character)) return 0;
            return talent switch
            {
                TaoistPetTalent.Destruction => character.TaoistPetDestructionRank,
                TaoistPetTalent.Protection => character.TaoistPetProtectionRank,
                TaoistPetTalent.SoulMastery => character.TaoistPetSoulMasteryRank,
                _ => 0
            };
        }

        public static bool TrySpend(CharacterInfo character, TaoistPetTalent talent, int expectedSpent)
        {
            if (character == null || !Config.TaoistPetSkillTreeEnabled || TaoistPetRules.GetAvailableTier(character) == null ||
                Spent(character) != expectedSpent || Available(character) <= 0) return false;
            switch (talent)
            {
                case TaoistPetTalent.Destruction: character.TaoistPetDestructionRank++; break;
                case TaoistPetTalent.Protection: character.TaoistPetProtectionRank++; break;
                case TaoistPetTalent.SoulMastery: character.TaoistPetSoulMasteryRank++; break;
                default: return false;
            }
            return true;
        }

        public static int Bonus(CharacterInfo character, TaoistPetTalent talent, int perRank) =>
            Rank(character, talent) * Math.Clamp(perRank, 0, 50);
    }
}
