using System;
using Server.DBModels;

namespace Server.Envir
{
    public enum TaoistPetSlot { Weapon, Armor, Soul, Skill1, Skill2, Skill3 }

    public static class TaoistPetEquipmentRules
    {
        public static int RequiredLevel(TaoistPetSlot slot) => slot switch
        {
            TaoistPetSlot.Weapon or TaoistPetSlot.Armor or TaoistPetSlot.Soul => 1,
            TaoistPetSlot.Skill1 => 25,
            TaoistPetSlot.Skill2 => 50,
            TaoistPetSlot.Skill3 => 75,
            _ => int.MaxValue
        };

        public static bool IsUnlocked(CharacterInfo character, TaoistPetSlot slot) =>
            character != null && TaoistPetRules.GetAvailableTier(character) != null &&
            character.TaoistPetLevel >= RequiredLevel(slot);

        public static int GetIndex(CharacterInfo character, TaoistPetSlot slot)
        {
            if (character == null) return 0;
            return slot switch
            {
                TaoistPetSlot.Weapon => character.TaoistPetWeaponIndex,
                TaoistPetSlot.Armor => character.TaoistPetArmorIndex,
                TaoistPetSlot.Soul => character.TaoistPetSoulIndex,
                TaoistPetSlot.Skill1 => character.TaoistPetSkill1Index,
                TaoistPetSlot.Skill2 => character.TaoistPetSkill2Index,
                TaoistPetSlot.Skill3 => character.TaoistPetSkill3Index,
                _ => 0
            };
        }

        public static bool CanInstall(CharacterInfo character, TaoistPetSlot slot, int itemIndex)
        {
            if (!IsUnlocked(character, slot) || itemIndex <= 0 || GetIndex(character, slot) != 0)
                return false;
            foreach (TaoistPetSlot other in Enum.GetValues<TaoistPetSlot>())
                if (GetIndex(character, other) == itemIndex) return false;
            return true;
        }
    }
}
