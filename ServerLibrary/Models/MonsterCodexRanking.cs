using System;
using System.Collections.Generic;
using System.Linq;
using Library;
using Library.SystemModels;
using Server.Envir;

namespace Server.Models
{
    public enum CodexRankingCategory
    {
        CollectionPoints, Discovered, Mastered, Bosses, Regions
    }

    public sealed record CodexRankingEntry(int CharacterIndex, string Name, MirClass Class,
        int Level, long Points, int Discovered, int Mastered, int Bosses, int Regions);

    public sealed record CodexRankRow(int Rank, CodexRankingEntry Entry, long Score);
    public sealed record CodexRankingPage(int Total, IReadOnlyList<CodexRankRow> Rows,
        int OwnRank, DateTimeOffset UpdatedUtc);

    public static class MonsterCodexRanking
    {
        private sealed record Definition(int Index, bool Boss, string Region, int RequiredKills);

        // Only accessed from the game thread. Rebuild when a new character collection is loaded.
        private static object source;
        private static DateTimeOffset updatedUtc;
        private static IReadOnlyDictionary<CodexRankingCategory, CodexRankRow[]> boards;

        public static long Score(CodexRankingEntry entry, CodexRankingCategory category) => category switch
        {
            CodexRankingCategory.CollectionPoints => entry.Points,
            CodexRankingCategory.Discovered => entry.Discovered,
            CodexRankingCategory.Mastered => entry.Mastered,
            CodexRankingCategory.Bosses => entry.Bosses,
            CodexRankingCategory.Regions => entry.Regions,
            _ => 0
        };

        public static CodexRankRow[] Sort(IEnumerable<CodexRankingEntry> entries, CodexRankingCategory category)
        {
            if (entries == null || !Enum.IsDefined(category)) return Array.Empty<CodexRankRow>();
            return entries.Where(x => x != null && x.CharacterIndex > 0 && Score(x, category) > 0)
                .OrderByDescending(x => Score(x, category))
                .ThenBy(x => x.CharacterIndex)
                .Select((x, i) => new CodexRankRow(i + 1, x, Score(x, category))).ToArray();
        }

        public static CodexRankingPage Page(IReadOnlyList<CodexRankRow> rows, int offset,
            int count, int ownCharacterIndex, DateTimeOffset updated)
        {
            rows ??= Array.Empty<CodexRankRow>();
            int ownRank = rows.FirstOrDefault(x => x.Entry.CharacterIndex == ownCharacterIndex)?.Rank ?? 0;
            return new CodexRankingPage(rows.Count,
                Array.AsReadOnly(rows.Skip(Math.Clamp(offset, 0, rows.Count))
                    .Take(Math.Clamp(count, 1, 50)).ToArray()), ownRank, updated);
        }

        private static Definition[] Definitions(IEnumerable<MonsterInfo> monsters) =>
            monsters.Where(m => m != null && m.CodexEnabled && m.Index > 0)
                .GroupBy(m => m.Index).Select(g => g.First())
                .Select(m => new Definition(m.Index, m.IsBoss, MonsterCodexRegions.Key(m.CodexRegion),
                    MonsterCodexRegions.TryGetMilestones(m, out var milestones)
                        ? milestones[milestones.Count - 1].RequiredKills : 0)).ToArray();

        private static void Refresh(DateTimeOffset now)
        {
            var definitions = Definitions(SEnvir.MonsterInfoList.Binding);
            var byId = definitions.ToDictionary(d => d.Index);
            var regionTotals = definitions.Where(d => d.Region.Length > 0).GroupBy(d => d.Region)
                .ToDictionary(g => g.Key, g => g.Count());
            var entries = new List<CodexRankingEntry>();

            foreach (var character in SEnvir.CharacterInfoList.Binding)
            {
                if (character == null || character.Deleted || character.Account == null ||
                    character.Account.Admin || (character.Account.Banned && character.Account.BanExpiry > SEnvir.Now) ||
                    string.IsNullOrEmpty(character.MonsterCodexData) ||
                    !MonsterCodexProgress.TryLoad(character, out var progress))
                    continue;

                int discovered = 0, mastered = 0, bosses = 0;
                var regionMastered = new Dictionary<string, int>();
                foreach (var pair in progress.Kills)
                {
                    if (pair.Value <= 0 || !byId.TryGetValue(pair.Key, out var definition)) continue;
                    discovered++;
                    if (definition.Boss) bosses++;
                    if (definition.RequiredKills <= 0 || pair.Value < definition.RequiredKills) continue;
                    mastered++;
                    if (definition.Region.Length == 0) continue;
                    regionMastered.TryGetValue(definition.Region, out int completed);
                    regionMastered[definition.Region] = completed + 1;
                }

                int regions = regionMastered.Count(p => p.Value == regionTotals[p.Key]);
                entries.Add(new CodexRankingEntry(character.Index, character.CharacterName,
                    character.Class, character.Level, progress.EarnedPoints,
                    discovered, mastered, bosses, regions));
            }

            boards = Enum.GetValues<CodexRankingCategory>()
                .ToDictionary(category => category, category => Sort(entries, category));
            source = SEnvir.CharacterInfoList;
            updatedUtc = now;
        }

        public static CodexRankingPage Get(CodexRankingCategory category, int offset, int count,
            int ownCharacterIndex)
        {
            var now = DateTimeOffset.UtcNow;
            if (!Enum.IsDefined(category) || !Config.CodexRankingEnabled ||
                SEnvir.CharacterInfoList == null || SEnvir.MonsterInfoList == null)
                return Page(null, 0, count, ownCharacterIndex, now);

            int seconds = Math.Clamp(Config.CodexRankingRefreshSeconds, 60, 3600);
            if (boards == null || !ReferenceEquals(source, SEnvir.CharacterInfoList) ||
                now < updatedUtc || now - updatedUtc >= TimeSpan.FromSeconds(seconds))
                Refresh(now);

            return Page(boards[category], offset, count, ownCharacterIndex, updatedUtc);
        }
    }
}
