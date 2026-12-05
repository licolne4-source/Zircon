using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Linq;
using Library.SystemModels;
using Server.DBModels;

namespace Server.Models
{
    public sealed class MonsterCodexProgress
    {
        public Dictionary<int, int> Kills { get; set; } = new();
        public Dictionary<int, int> AwardedRanks { get; set; } = new();
        public long EarnedPoints { get; set; }
        public long SpentPoints { get; set; }

        public static bool TryRecord(CharacterInfo character, MonsterInfo monster)
        {
            if (character == null || monster == null || monster.Index <= 0 || !monster.CodexEnabled) return false;
            MonsterCodexProgress progress;
            try
            {
                progress = string.IsNullOrEmpty(character.MonsterCodexData)
                    ? new MonsterCodexProgress()
                    : JsonSerializer.Deserialize<MonsterCodexProgress>(character.MonsterCodexData);
            }
            catch (JsonException)
            {
                // Preserve unreadable data instead of resetting progression.
                return false;
            }

            if (progress?.Kills == null || progress.AwardedRanks == null || progress.EarnedPoints < 0 ||
                progress.SpentPoints < 0 || progress.SpentPoints > progress.EarnedPoints)
                return false;

            var defaults = monster.IsBoss ? MonsterCodexRules.BossDefaults : MonsterCodexRules.MonsterDefaults;
            if (!CodexMilestoneConfig.TryParse(monster.CodexMilestones, out var custom))
                return false;

            IReadOnlyList<CodexMilestone> milestones = custom.Count == 0
                ? defaults
                : custom.Select(x => new CodexMilestone(x.Kills, x.Points)).ToArray();

            progress.Kills.TryGetValue(monster.Index, out int previous);
            if (previous < 0) return false;

            // Migrate old snapshots using the original default rank schedule.
            if (!progress.AwardedRanks.TryGetValue(monster.Index, out int awarded))
                awarded = defaults.Count(m => m.RequiredKills <= previous);
            if (awarded < 0 || awarded > CodexMilestoneConfig.MaximumMilestones) return false;

            // Never reduce existing kills or re-award a rank after a configuration edit.
            int next = previous >= milestones[milestones.Count - 1].RequiredKills
                ? previous : previous + 1;
            int reached = milestones.Count(m => m.RequiredKills <= next);
            long points = 0;
            for (int i = awarded; i < reached; i++)
                points += milestones[i].Points;

            if (next == previous && reached <= awarded) return false;
            if (progress.EarnedPoints > long.MaxValue - points) return false;
            progress.Kills[monster.Index] = next;
            progress.AwardedRanks[monster.Index] = Math.Max(awarded, reached);
            progress.EarnedPoints += points;
            character.MonsterCodexData = JsonSerializer.Serialize(progress);
            return true;
        }
    }
}
