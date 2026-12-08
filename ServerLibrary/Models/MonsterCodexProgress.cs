using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Linq;
using Library.SystemModels;
using Server.DBModels;
using Server.Envir;

namespace Server.Models
{
    public sealed class MonsterCodexProgress
    {
        public Dictionary<int, int> Kills { get; set; } = new();
        public Dictionary<int, int> AwardedRanks { get; set; } = new();
        public Dictionary<string, int> AwardedRegionTiers { get; set; } = new();
        public Dictionary<string, int> SkillRanks { get; set; } = new();
        public DateTimeOffset? NextSkillResetUtc { get; set; }
        public HashSet<string> ClaimedRewards { get; set; } = new();
        public HashSet<string> UnlockedTitles { get; set; } = new();
        public int NemesisStage { get; set; }
        public int NemesisFragments { get; set; }
        public bool AwardNemesisFragment()
        {
            if (NemesisFragments >= 3) return false;
            if (++NemesisFragments == 3) UnlockedTitles.Add("BV Nemesis Hunter");
            return true;
        }

        public long AvailablePoints => EarnedPoints - SpentPoints;
        public long EarnedPoints { get; set; }
        public long SpentPoints { get; set; }

        public static bool TryLoad(CharacterInfo character, out MonsterCodexProgress progress)
        {
            progress = null;
            if (character == null) return false;
            try
            {
                progress = string.IsNullOrEmpty(character.MonsterCodexData)
                    ? new MonsterCodexProgress()
                    : JsonSerializer.Deserialize<MonsterCodexProgress>(character.MonsterCodexData);
            }
            catch (JsonException)
            {
                return false;
            }

            return progress?.Kills != null && progress.AwardedRanks != null &&
                progress.AwardedRegionTiers != null && progress.SkillRanks != null &&
                progress.ClaimedRewards != null && progress.UnlockedTitles != null &&
                progress.EarnedPoints >= 0 && progress.SpentPoints >= 0 &&
                progress.SpentPoints <= progress.EarnedPoints;
        }

        internal void Save(CharacterInfo character)
        {
            character.MonsterCodexData = JsonSerializer.Serialize(this);
        }

        public static bool TryRecord(CharacterInfo character, MonsterInfo monster)
        {
            if (monster == null || monster.Index <= 0 || !monster.CodexEnabled ||
                !TryLoad(character, out var progress)) return false;

            var defaults = monster.IsBoss ? MonsterCodexRules.BossDefaults : MonsterCodexRules.MonsterDefaults;
            if (!MonsterCodexRegions.TryGetMilestones(monster, out var milestones))
                return false;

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

            bool changed = next != previous || reached > awarded;
            progress.Kills[monster.Index] = next;
            progress.AwardedRanks[monster.Index] = Math.Max(awarded, reached);

            string region = MonsterCodexRegions.Key(monster.CodexRegion);
            // Completion can change at the last kill threshold or following an admin edit.
            // Recheck on rank advancement and on kills of already mastered entries.
            if (region.Length > 0 && SEnvir.MonsterInfoList != null &&
                (reached > awarded || next >= milestones[milestones.Count - 1].RequiredKills))
            {
                var summary = MonsterCodexRegions.Summarize(region, SEnvir.MonsterInfoList.Binding, progress.Kills);
                int tier = MonsterCodexRegions.ReachedTier(summary.Percent);
                progress.AwardedRegionTiers.TryGetValue(region, out int paidTier);
                int[] rewards = { Config.CodexRegionReward25, Config.CodexRegionReward50,
                    Config.CodexRegionReward75, Config.CodexRegionReward100 };
                if (tier > paidTier && paidTier >= 0 && rewards.All(x => x >= 0))
                {
                    points += MonsterCodexRegions.NewReward(paidTier, tier, rewards);
                    progress.AwardedRegionTiers[region] = tier;
                    changed = true;
                }
            }

            if (!changed || progress.EarnedPoints > long.MaxValue - points) return false;
            progress.EarnedPoints += points;
            progress.Save(character);
            return true;
        }
    }
}
