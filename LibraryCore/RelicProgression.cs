using System;

namespace Library
{
    public enum RelicStage { Dormant, Awakened, Rare, Ascended, Legendary, Divine }

    public static class RelicProgression
    {
        public const int MaxLevel = 50;
        public static long RequiredExperience(int level) =>
            level < 1 || level >= MaxLevel ? 0 : 1000L * level * level;

        public static RelicStage Stage(int level) =>
            level >= 50 ? RelicStage.Divine : level >= 40 ? RelicStage.Legendary :
            level >= 30 ? RelicStage.Ascended : level >= 20 ? RelicStage.Rare :
            level >= 10 ? RelicStage.Awakened : RelicStage.Dormant;

        public static int TalentPoints(int level) => Math.Clamp(level, 1, MaxLevel) / 5;

        // Returns the new level and remaining experience. Invalid persisted state is rejected.
        public static (int Level, long Experience) Advance(int level, long experience, long reward)
        {
            if (level < 1 || level > MaxLevel || experience < 0 || reward < 0 ||
                (level == MaxLevel ? experience != 0 : experience >= RequiredExperience(level)))
                throw new ArgumentOutOfRangeException(nameof(experience), "Invalid relic progression state.");
            while (level < MaxLevel)
            {
                long remaining = RequiredExperience(level) - experience;
                if (reward < remaining) return (level, experience + reward);
                reward -= remaining;
                level++;
                experience = 0;
            }
            return (MaxLevel, 0);
        }
    }
}
