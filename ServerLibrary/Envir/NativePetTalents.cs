using System;
using Server.DBModels;

namespace Server.Envir
{
    public static class NativePetTalents
    {
        public static int Earned(CharacterInfo c, NativePetKind kind) =>
            c == null || kind == NativePetKind.None ? 0 : NativePetProgression.Level(c, kind) / 5;

        public static int StoredRank(CharacterInfo c, NativePetKind kind, TaoistPetTalent talent)
        {
            if (c == null) return 0;
            return (kind, talent) switch
            {
                (NativePetKind.Skeleton, TaoistPetTalent.Destruction) => c.NativePetSkeletonDestructionRank,
                (NativePetKind.Skeleton, TaoistPetTalent.Protection) => c.NativePetSkeletonProtectionRank,
                (NativePetKind.Skeleton, TaoistPetTalent.SoulMastery) => c.NativePetSkeletonSoulMasteryRank,
                (NativePetKind.Dead, TaoistPetTalent.Destruction) => c.NativePetDeadDestructionRank,
                (NativePetKind.Dead, TaoistPetTalent.Protection) => c.NativePetDeadProtectionRank,
                (NativePetKind.Dead, TaoistPetTalent.SoulMastery) => c.NativePetDeadSoulMasteryRank,
                (NativePetKind.DemonicCreature, TaoistPetTalent.Destruction) => c.NativePetDemonicCreatureDestructionRank,
                (NativePetKind.DemonicCreature, TaoistPetTalent.Protection) => c.NativePetDemonicCreatureProtectionRank,
                (NativePetKind.DemonicCreature, TaoistPetTalent.SoulMastery) => c.NativePetDemonicCreatureSoulMasteryRank,
                (NativePetKind.JinSkeleton, TaoistPetTalent.Destruction) => c.NativePetJinSkeletonDestructionRank,
                (NativePetKind.JinSkeleton, TaoistPetTalent.Protection) => c.NativePetJinSkeletonProtectionRank,
                (NativePetKind.JinSkeleton, TaoistPetTalent.SoulMastery) => c.NativePetJinSkeletonSoulMasteryRank,
                (NativePetKind.Shinsu, TaoistPetTalent.Destruction) => c.NativePetShinsuDestructionRank,
                (NativePetKind.Shinsu, TaoistPetTalent.Protection) => c.NativePetShinsuProtectionRank,
                (NativePetKind.Shinsu, TaoistPetTalent.SoulMastery) => c.NativePetShinsuSoulMasteryRank,
                _ => 0
            };
        }

        public static int Spent(CharacterInfo c, NativePetKind kind) =>
            StoredRank(c, kind, TaoistPetTalent.Destruction) +
            StoredRank(c, kind, TaoistPetTalent.Protection) +
            StoredRank(c, kind, TaoistPetTalent.SoulMastery);

        public static int Bonus(CharacterInfo c, NativePetKind kind, TaoistPetTalent talent, int perRank)
        {
            if (!NativePetProgression.Enabled(c) || !Config.TaoistPetSkillTreeEnabled ||
                Spent(c, kind) > Earned(c, kind)) return 0;
            return StoredRank(c, kind, talent) * Math.Clamp(perRank, 0, 50);
        }

        public static bool TrySpend(CharacterInfo c, NativePetKind kind, TaoistPetTalent talent, int expectedSpent)
        {
            if (!NativePetProgression.Enabled(c) || !Config.TaoistPetSkillTreeEnabled ||
                Spent(c, kind) != expectedSpent || expectedSpent >= Earned(c, kind)) return false;
            switch (kind, talent)
            {
                case (NativePetKind.Skeleton, TaoistPetTalent.Destruction): c.NativePetSkeletonDestructionRank++; break;
                case (NativePetKind.Skeleton, TaoistPetTalent.Protection): c.NativePetSkeletonProtectionRank++; break;
                case (NativePetKind.Skeleton, TaoistPetTalent.SoulMastery): c.NativePetSkeletonSoulMasteryRank++; break;
                case (NativePetKind.Dead, TaoistPetTalent.Destruction): c.NativePetDeadDestructionRank++; break;
                case (NativePetKind.Dead, TaoistPetTalent.Protection): c.NativePetDeadProtectionRank++; break;
                case (NativePetKind.Dead, TaoistPetTalent.SoulMastery): c.NativePetDeadSoulMasteryRank++; break;
                case (NativePetKind.DemonicCreature, TaoistPetTalent.Destruction): c.NativePetDemonicCreatureDestructionRank++; break;
                case (NativePetKind.DemonicCreature, TaoistPetTalent.Protection): c.NativePetDemonicCreatureProtectionRank++; break;
                case (NativePetKind.DemonicCreature, TaoistPetTalent.SoulMastery): c.NativePetDemonicCreatureSoulMasteryRank++; break;
                case (NativePetKind.JinSkeleton, TaoistPetTalent.Destruction): c.NativePetJinSkeletonDestructionRank++; break;
                case (NativePetKind.JinSkeleton, TaoistPetTalent.Protection): c.NativePetJinSkeletonProtectionRank++; break;
                case (NativePetKind.JinSkeleton, TaoistPetTalent.SoulMastery): c.NativePetJinSkeletonSoulMasteryRank++; break;
                case (NativePetKind.Shinsu, TaoistPetTalent.Destruction): c.NativePetShinsuDestructionRank++; break;
                case (NativePetKind.Shinsu, TaoistPetTalent.Protection): c.NativePetShinsuProtectionRank++; break;
                case (NativePetKind.Shinsu, TaoistPetTalent.SoulMastery): c.NativePetShinsuSoulMasteryRank++; break;
                default: return false;
            }
            return true;
        }
    }
}
