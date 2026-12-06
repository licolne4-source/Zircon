using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Library.SystemModels;
using Server.Envir;

namespace Server.Models
{
    public sealed record CodexReward(string Id, string Name, string Requirement, int Target,
        int Points = 0, string Title = null, int ItemIndex = 0, int ItemCount = 0);

    public enum CodexRewardResult
    {
        Success, InvalidConfiguration, UnknownReward, InvalidProgress, Locked, AlreadyClaimed, MailFull
    }

    public static class MonsterCodexRewards
    {
        public static IReadOnlyList<CodexReward> Defaults { get; } = Array.AsReadOnly(new CodexReward[]
        {
            new("discovery_10", "First Discovery", "discovered", 10, 25, "Explorer"),
            new("discovery_50", "Monster Hunter", "discovered", 50, 100, "Monster Hunter"),
            new("mastery_25", "Master Collector", "mastered", 25, 250, "Master Collector"),
            new("boss_10", "Boss Hunter", "bosses", 10, 200, "Boss Hunter"),
            new("regions_3", "World Explorer", "regions", 3, 300, "World Explorer")
        });

        public static bool TryGetDefinitions(string json, out IReadOnlyList<CodexReward> definitions)
        {
            definitions = null;
            if (string.IsNullOrWhiteSpace(json))
            {
                definitions = Defaults;
                return true;
            }

            if (json.Length > 65536) return false;
            List<CodexReward> values;
            try { values = JsonSerializer.Deserialize<List<CodexReward>>(json); }
            catch (JsonException) { return false; }
            if (values == null || values.Count > 200) return false;

            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var value in values)
            {
                if (value == null || string.IsNullOrWhiteSpace(value.Id) || value.Id.Length > 64 ||
                    !ids.Add(value.Id) || string.IsNullOrWhiteSpace(value.Name) || value.Name.Length > 100 ||
                    value.Target <= 0 || value.Points < 0 || value.Points > 1000000 ||
                    (value.Title?.Length ?? 0) > 80 || value.ItemIndex < 0 || value.ItemCount < 0 ||
                    ((value.ItemIndex == 0) != (value.ItemCount == 0)) ||
                    value.Requirement is not ("discovered" or "mastered" or "bosses" or "regions"))
                    return false;
            }
            definitions = values.AsReadOnly();
            return true;
        }

        public static int Progress(MonsterCodexProgress progress, CodexReward reward, IEnumerable<MonsterInfo> monsters)
        {
            if (progress?.Kills == null || monsters == null || reward == null) return 0;
            var eligible = monsters.Where(m => m != null && m.CodexEnabled && m.Index > 0)
                .GroupBy(m => m.Index).Select(g => g.First()).ToArray();

            bool Mastered(MonsterInfo monster) =>
                MonsterCodexRegions.TryGetMilestones(monster, out var milestones) &&
                progress.Kills.TryGetValue(monster.Index, out int kills) &&
                kills >= milestones[milestones.Count - 1].RequiredKills;

            return reward.Requirement switch
            {
                "discovered" => eligible.Count(m => progress.Kills.TryGetValue(m.Index, out int count) && count > 0),
                "mastered" => eligible.Count(Mastered),
                "bosses" => eligible.Count(m => m.IsBoss && progress.Kills.TryGetValue(m.Index, out int count) && count > 0),
                "regions" => eligible.Select(m => MonsterCodexRegions.Key(m.CodexRegion))
                    .Where(key => key.Length > 0).Distinct()
                    .Count(key => MonsterCodexRegions.Summarize(key, eligible, progress.Kills).Percent == 100),
                _ => 0
            };
        }

        public static CodexRewardResult TryClaim(MonsterCodexProgress progress, CodexReward reward,
            int achieved)
        {
            if (progress?.ClaimedRewards == null || progress.UnlockedTitles == null ||
                progress.EarnedPoints < 0 || progress.SpentPoints < 0 ||
                progress.SpentPoints > progress.EarnedPoints)
                return CodexRewardResult.InvalidProgress;

            if (reward == null || string.IsNullOrWhiteSpace(reward.Id) ||
                reward.Target <= 0 || reward.Points < 0)
                return CodexRewardResult.InvalidConfiguration;

            if (progress.ClaimedRewards.Contains(reward.Id)) return CodexRewardResult.AlreadyClaimed;
            if (achieved < reward.Target) return CodexRewardResult.Locked;
            if (progress.EarnedPoints > long.MaxValue - reward.Points)
                return CodexRewardResult.InvalidProgress;

            progress.ClaimedRewards.Add(reward.Id);
            progress.EarnedPoints += reward.Points;
            if (!string.IsNullOrWhiteSpace(reward.Title)) progress.UnlockedTitles.Add(reward.Title);
            return CodexRewardResult.Success;
        }
    }
}
