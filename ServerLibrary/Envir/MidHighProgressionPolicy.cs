using System;

namespace Server.Envir
{
    public sealed class MidHighProgressionPolicy
    {
        public int? QuestPercent { get; }
        public int? SkillPercent { get; }
        public int? CraftingPercent { get; }
        public int? CompanionPercent { get; }

        public MidHighProgressionPolicy(int? questPercent, int? skillPercent, int? craftingPercent, int? companionPercent)
        {
            QuestPercent = Validate(questPercent);
            SkillPercent = Validate(skillPercent);
            CraftingPercent = Validate(craftingPercent);
            CompanionPercent = Validate(companionPercent);
        }

        private static int? Validate(int? percent)
        {
            if (percent.HasValue && (percent.Value < 1 || percent.Value > 10000))
                throw new ArgumentOutOfRangeException(nameof(percent), "A rate must be in 1..10000 percent.");
            return percent;
        }

        public decimal GetQuestExperience(decimal baseExperience, int rebirth)
        {
            if (!QuestPercent.HasValue || baseExperience <= 0M) return 0M;
            decimal result = baseExperience * QuestPercent.Value / 100M;
            for (int i = 0; i < rebirth && result > 0M; i++)
                result *= 0.5M;
            return result;
        }

        public static long Scale(long amount, int percent)
        {
            if (amount <= 0 || percent <= 0) return 0;
            return (long)Math.Min(long.MaxValue, (decimal)amount * percent / 100M);
        }

        public static long AddSaturated(long existing, long gain)
        {
            if (gain <= 0) return existing;
            return (long)Math.Min(long.MaxValue, (decimal)existing + gain);
        }

        public static int AddSaturated(int existing, long gain)
        {
            if (gain <= 0) return existing;
            return (int)Math.Min(int.MaxValue, (decimal)existing + gain);
        }
    }
}
