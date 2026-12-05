using System;
using System.Collections.Generic;
using System.Linq;

namespace Server.Models
{
    public sealed record CodexMilestone(int RequiredKills, int Points);

    public static class MonsterCodexRules
    {
        public static IReadOnlyList<CodexMilestone> MonsterDefaults { get; } =
            Array.AsReadOnly(new CodexMilestone[] {
                new(1, 1), new(100, 5), new(500, 10), new(1000, 20),
                new(5000, 30), new(10000, 50), new(25000, 100)
            });

        public static IReadOnlyList<CodexMilestone> BossDefaults { get; } =
            Array.AsReadOnly(new CodexMilestone[] {
                new(1, 5), new(5, 10), new(10, 20), new(25, 30),
                new(50, 50), new(100, 100)
            });

        public static void Validate(IReadOnlyList<CodexMilestone> milestones)
        {
            ArgumentNullException.ThrowIfNull(milestones);
            if (milestones.Count == 0) throw new ArgumentException("At least one milestone is required.");
            int previous = 0;
            foreach (var milestone in milestones)
            {
                if (milestone == null || milestone.RequiredKills <= previous || milestone.Points < 0)
                    throw new ArgumentException("Milestones must have strictly increasing positive thresholds and nonnegative points.");
                previous = milestone.RequiredKills;
            }
        }

        public static int RecordKill(int kills, IReadOnlyList<CodexMilestone> milestones)
        {
            Validate(milestones);
            int cap = milestones[milestones.Count - 1].RequiredKills;
            kills = Math.Clamp(kills, 0, cap);
            return kills < cap ? kills + 1 : kills;
        }

        public static long EarnedPoints(int previousKills, int currentKills, IReadOnlyList<CodexMilestone> milestones)
        {
            Validate(milestones);
            if (previousKills < 0 || currentKills < previousKills)
                throw new ArgumentOutOfRangeException(nameof(currentKills));
            return milestones.Where(m => m.RequiredKills > previousKills && m.RequiredKills <= currentKills)
                .Sum(m => (long)m.Points);
        }

        // Region completion counts fully mastered eligible entries, not total kills.
        public static int RegionPercent(int mastered, int eligible)
        {
            if (eligible < 0 || mastered < 0 || mastered > eligible)
                throw new ArgumentOutOfRangeException(nameof(mastered));
            return eligible == 0 ? 0 : (int)(100L * mastered / eligible);
        }
    }
}
