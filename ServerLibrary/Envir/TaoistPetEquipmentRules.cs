using System;
using Server.DBModels;

namespace Server.Envir
{
    public enum TaoistSoulKind { Ruby, Emerald, Sapphire, Vampire, Infernal, Berserker, Execution, Guardian }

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

        public static (int Index, int Percent) GetSoul(TaoistSoulKind kind) => kind switch
        {
            TaoistSoulKind.Ruby => (Config.TaoistPetRubySoulIndex, Config.TaoistPetRubySoulPercent),
            TaoistSoulKind.Emerald => (Config.TaoistPetEmeraldSoulIndex, Config.TaoistPetEmeraldSoulPercent),
            TaoistSoulKind.Sapphire => (Config.TaoistPetSapphireSoulIndex, Config.TaoistPetSapphireSoulPercent),
            TaoistSoulKind.Vampire => (Config.TaoistPetVampireSoulIndex, Config.TaoistPetVampireSoulPercent),
            TaoistSoulKind.Infernal => (Config.TaoistPetInfernalSoulIndex, Config.TaoistPetInfernalSoulPercent),
            TaoistSoulKind.Berserker => (Config.TaoistPetBerserkerSoulIndex, Config.TaoistPetBerserkerSoulPercent),
            TaoistSoulKind.Execution => (Config.TaoistPetExecutionSoulIndex, Config.TaoistPetExecutionSoulPercent),
            TaoistSoulKind.Guardian => (Config.TaoistPetGuardianSoulIndex, Config.TaoistPetGuardianSoulPercent),
            _ => (0, 0)
        };

        public static bool IsConfiguredSoul(int index)
        {
            if (index <= 0) return false;
            int matches = 0;
            foreach (TaoistSoulKind kind in Enum.GetValues<TaoistSoulKind>())
                if (GetSoul(kind).Index == index) matches++;
            return matches == 1;
        }

        public static int SoulBonus(CharacterInfo character, TaoistSoulKind kind)
        {
            if (!IsUnlocked(character, TaoistPetSlot.Soul)) return 0;
            var soul = GetSoul(kind);
            return IsConfiguredSoul(soul.Index) && character.TaoistPetSoulIndex == soul.Index
                ? Math.Clamp(soul.Percent, 0, 100) : 0;
        }

        public static bool CanInstall(CharacterInfo character, TaoistPetSlot slot, int itemIndex)
        {
            if (!IsUnlocked(character, slot) || itemIndex <= 0 || GetIndex(character, slot) != 0)
                return false;
            // Other slot item definitions are not implemented yet; fail closed.
            if (slot != TaoistPetSlot.Soul || !IsConfiguredSoul(itemIndex)) return false;
            foreach (TaoistPetSlot other in Enum.GetValues<TaoistPetSlot>())
                if (GetIndex(character, other) == itemIndex) return false;
            return true;
        }
    }
}
