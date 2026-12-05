using System;
using System.Collections.Generic;
using System.Linq;
using Library.SystemModels;

namespace Server.Models
{
    public sealed record CodexRegionSummary(string Region, int Mastered, int Eligible)
    {
        public int Percent => MonsterCodexRules.RegionPercent(Mastered, Eligible);
    }

    public static class MonsterCodexRegions
    {
        public static string Key(string region) => (region ?? "").Trim().ToUpperInvariant();

        public static bool TryGetMilestones(MonsterInfo monster, out IReadOnlyList<CodexMilestone> milestones)
        {
            milestones = null;
            if (monster == null || !monster.CodexEnabled ||
                !CodexMilestoneConfig.TryParse(monster.CodexMilestones, out var custom))
                return false;

            milestones = custom.Count == 0
                ? (monster.IsBoss ? MonsterCodexRules.BossDefaults : MonsterCodexRules.MonsterDefaults)
                : custom.Select(x => new CodexMilestone(x.Kills, x.Points)).ToArray();
            return true;
        }

        public static CodexRegionSummary Summarize(string region, IEnumerable<MonsterInfo> monsters,
            IReadOnlyDictionary<int, int> kills)
        {
            string key = Key(region);
            int eligible = 0, mastered = 0;
            var seen = new HashSet<int>();
            if (key.Length == 0 || monsters == null || kills == null)
                return new CodexRegionSummary(key, 0, 0);

            foreach (var monster in monsters)
            {
                if (monster == null || monster.Index <= 0 || !monster.CodexEnabled ||
                    Key(monster.CodexRegion) != key || !seen.Add(monster.Index))
                    continue;

                // Invalid configuration must not make completion easier.
                eligible++;
                if (!TryGetMilestones(monster, out var milestones)) continue;
                if (kills.TryGetValue(monster.Index, out int count) &&
                    count >= milestones[milestones.Count - 1].RequiredKills)
                    mastered++;
            }
            return new CodexRegionSummary(key, mastered, eligible);
        }

        public static int ReachedTier(int percent) => Math.Clamp(percent, 0, 100) / 25;

        public static long NewReward(int previousTier, int reachedTier, IReadOnlyList<int> rewards)
        {
            if (previousTier < 0 || previousTier > 4 || reachedTier < 0 || reachedTier > 4 ||
                rewards == null || rewards.Count != 4 || rewards.Any(x => x < 0))
                throw new ArgumentException("Invalid region reward settings.");

            long points = 0;
            for (int i = previousTier; i < reachedTier; i++)
                points += rewards[i];
            return points;
        }
    }
}
