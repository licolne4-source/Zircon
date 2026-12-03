using System;
using Library;
using Server.DBModels;

namespace Server.Envir
{
    public enum NativePetKind { None, Skeleton, Dead, DemonicCreature, JinSkeleton, Shinsu }

    public static class NativePetProgression
    {
        public static bool Enabled(CharacterInfo c) => Config.TaoistPetEnabled && c != null && c.Class == MirClass.Taoist;
        public static int Level(CharacterInfo c, NativePetKind kind) => kind switch
        {
            NativePetKind.Skeleton => c.NativePetSkeletonLevel,
            NativePetKind.Dead => c.NativePetDeadLevel,
            NativePetKind.DemonicCreature => c.NativePetDemonicCreatureLevel,
            NativePetKind.JinSkeleton => c.NativePetJinSkeletonLevel,
            NativePetKind.Shinsu => c.NativePetShinsuLevel,
            _ => 1
        };
        public static long Experience(CharacterInfo c, NativePetKind kind) => kind switch
        {
            NativePetKind.Skeleton => c.NativePetSkeletonExperience,
            NativePetKind.Dead => c.NativePetDeadExperience,
            NativePetKind.DemonicCreature => c.NativePetDemonicCreatureExperience,
            NativePetKind.JinSkeleton => c.NativePetJinSkeletonExperience,
            NativePetKind.Shinsu => c.NativePetShinsuExperience,
            _ => 0
        };
        public static int Stage(int level) => level >= 75 ? 4 : level >= 50 ? 3 : level >= 25 ? 2 : 1;
        public static bool AwardKill(CharacterInfo c, NativePetKind kind)
        {
            if (!Enabled(c) || kind == NativePetKind.None) return false;
            int oldLevel = Level(c, kind), level = oldLevel;
            if (level >= 100) return false;
            long exp = Experience(c, kind);
            exp += Math.Min(Math.Max(0L, Config.TaoistPetExperiencePerKill), long.MaxValue - exp);
            while (level < 100 && exp >= TaoistPetRules.RequiredExperience(level))
            {
                exp -= TaoistPetRules.RequiredExperience(level);
                level++;
            }
            if (level == 100) exp = 0;
            switch (kind)
            {
                case NativePetKind.Skeleton: c.NativePetSkeletonLevel = level; c.NativePetSkeletonExperience = exp; break;
                case NativePetKind.Dead: c.NativePetDeadLevel = level; c.NativePetDeadExperience = exp; break;
                case NativePetKind.DemonicCreature: c.NativePetDemonicCreatureLevel = level; c.NativePetDemonicCreatureExperience = exp; break;
                case NativePetKind.JinSkeleton: c.NativePetJinSkeletonLevel = level; c.NativePetJinSkeletonExperience = exp; break;
                case NativePetKind.Shinsu: c.NativePetShinsuLevel = level; c.NativePetShinsuExperience = exp; break;
                default: return false;
            }
            return level != oldLevel;
        }
    }
}
