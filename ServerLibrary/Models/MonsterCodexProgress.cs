using System;
using System.Collections.Generic;
using System.Text.Json;
using Library.SystemModels;
using Server.DBModels;

namespace Server.Models
{
    public sealed class MonsterCodexProgress
    {
        public Dictionary<int, int> Kills { get; set; } = new();
        public long EarnedPoints { get; set; }
        public long SpentPoints { get; set; }

        public static bool TryRecord(CharacterInfo character, MonsterInfo monster)
        {
            if (character == null || monster == null || monster.Index <= 0) return false;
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

            if (progress?.Kills == null || progress.EarnedPoints < 0 ||
                progress.SpentPoints < 0 || progress.SpentPoints > progress.EarnedPoints)
                return false;

            var milestones = monster.IsBoss ? MonsterCodexRules.BossDefaults : MonsterCodexRules.MonsterDefaults;
            progress.Kills.TryGetValue(monster.Index, out int previous);
            if (previous < 0 || previous >= milestones[milestones.Count - 1].RequiredKills)
                return false;

            int next = MonsterCodexRules.RecordKill(previous, milestones);
            long points = MonsterCodexRules.EarnedPoints(previous, next, milestones);
            if (progress.EarnedPoints > long.MaxValue - points) return false;
            progress.Kills[monster.Index] = next;
            progress.EarnedPoints += points;
            character.MonsterCodexData = JsonSerializer.Serialize(progress);
            return true;
        }
    }
}
