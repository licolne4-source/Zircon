using System;
using System.Collections.Generic;
using System.Linq;
using Library;
using Library.SystemModels;
using Server.DBModels;
using Server.Models;

namespace Server.Envir
{
    // Game-thread only; one best result per account, profile, UTC week and mode.
    public static class MythicRiftWeeklyService
    {
        private static bool Enabled => MythicRiftService.TestEntryEnabled && SEnvir.UserMythicRiftWeeklyRankList != null;
        private static IOrderedEnumerable<UserMythicRiftWeeklyRank> Order(IEnumerable<UserMythicRiftWeeklyRank> rows) =>
            rows.OrderByDescending(r => r.Level).ThenBy(r => r.EffectiveTicks).ThenBy(r => r.Deaths)
                .ThenBy(r => r.CompletedAt).ThenBy(r => r.Index);

        public static void RecordCompletion(MythicRiftReservation reservation, MythicRiftInfo profile, Map map)
        {
            if (!Enabled || reservation?.Run?.Status != MythicRiftStatus.Completed || profile == null ||
                map?.Instance == null) return;
            var run = reservation.Run;
            DateTime now = DateTime.UtcNow;
            long week = MythicRiftRanking.WeekStartUtc(now).Ticks;
            long time = (run.Limit - run.Remaining).Ticks;
            bool party = reservation.Participants.Count > 1;
            string runId = reservation.Id.ToString("N");
            var participants = SEnvir.Players.Where(p => p.Character?.Account != null &&
                reservation.Participants.Contains(p.Character.Index) &&
                p.CurrentMap?.Instance == map.Instance && p.CurrentMap.InstanceSequence == map.InstanceSequence)
                .GroupBy(p => p.Character.Account).Select(g => g.OrderBy(p => p.Character.Index).First()).ToArray();

            foreach (var member in participants)
            {
                try
                {
                    var account = member.Character.Account;
                    var row = account.MythicRiftWeeklyRanks.FirstOrDefault(r =>
                        r.Profile == profile && r.WeekTicks == week && r.Party == party);
                    if (row != null && (row.Frozen || row.RunId == runId ||
                        MythicRiftRanking.Compare(run.Level, time, run.Deaths, row.Level, row.EffectiveTicks, row.Deaths) >= 0)) continue;
                    if (row == null)
                    {
                        row = SEnvir.UserMythicRiftWeeklyRankList.CreateNewObject();
                        row.Profile = profile; row.WeekTicks = week; row.Party = party;
                        row.Account = account;
                    }
                    row.CharacterName = member.Name;
                    row.RunId = runId;
                    row.Level = run.Level;
                    row.EffectiveTicks = time;
                    row.Deaths = run.Deaths;
                    row.PartySize = reservation.Participants.Count;
                    row.CompletedAt = now;
                }
                catch (Exception ex) { SEnvir.Log("Mythic Rift ranking record: " + ex); }
            }
        }

        public static void ProcessClosedWeeks()
        {
            if (!Enabled) return;
            long current = MythicRiftRanking.WeekStartUtc(DateTime.UtcNow).Ticks;
            var groups = SEnvir.UserMythicRiftWeeklyRankList.Binding
                .Where(r => r.Profile != null && r.Account != null && r.WeekTicks > 0 && r.WeekTicks < current &&
                    (!r.Frozen || !r.AwardQueued))
                .Select(r => (r.Profile, r.WeekTicks, r.Party)).Distinct().Take(20).ToArray();
            foreach (var group in groups)
            {
                try
                {
                    var rows = Order(SEnvir.UserMythicRiftWeeklyRankList.Binding.Where(r =>
                        r.Profile == group.Profile && r.Account != null && r.WeekTicks == group.WeekTicks && r.Party == group.Party)).ToArray();
                    // Freeze the complete placement before queuing any award. Refuse mixed state after a partial failure.
                    if (rows.Any(r => r.Frozen) && rows.Any(r => !r.Frozen))
                    {
                        SEnvir.Log($"Mythic Rift weekly mixed settlement requires review: {group.Profile.Index}/{group.WeekTicks}/{group.Party}");
                        continue;
                    }
                    if (rows.All(r => !r.Frozen))
                    {
                        bool pay = Config.EnableMythicRiftTestRewards && Config.EnableMythicRiftWeeklyRewards &&
                            group.Profile.Enabled && group.Profile.Validate() == null;
                        for (int i = 0; i < rows.Length; i++)
                        {
                            rows[i].FinalRank = i + 1;
                            rows[i].WeeklyTokens = pay ? MythicRiftRanking.Award(i + 1, group.Profile.WeeklyFirstTokens,
                                group.Profile.WeeklySecondTokens, group.Profile.WeeklyThirdTokens) : 0;
                            rows[i].WeeklyTokenItem = pay ? group.Profile.TokenItem : null;
                            rows[i].AwardQueued = rows[i].WeeklyTokens == 0;
                        }
                        foreach (var row in rows) row.Frozen = true;
                    }
                    foreach (var row in rows.Where(r => !r.AwardQueued))
                    {
                        if (row.WeeklyTokens == 0 || MythicRiftRewardService.QueueWeekly(row)) row.AwardQueued = true;
                    }
                }
                catch (Exception ex) { SEnvir.Log("Mythic Rift weekly settlement: " + ex); }
            }
        }

        public static List<string> GetTopRows(MythicRiftInfo profile, bool party, bool previous, AccountInfo own, out string title)
        {
            DateTime week = MythicRiftRanking.WeekStartUtc(DateTime.UtcNow).AddDays(previous ? -7 : 0);
            title = $"{(party ? "Party" : "Solo")} | {week:yyyy-MM-dd} UTC";
            var result = new List<string>();
            if (!Enabled || profile == null) return result;
            var rows = Order(SEnvir.UserMythicRiftWeeklyRankList.Binding.Where(r => r.Profile == profile &&
                r.Account != null && r.WeekTicks == week.Ticks && r.Party == party)).ToArray();
            for (int i = 0; i < Math.Min(10, rows.Length); i++)
            {
                var row = rows[i];
                int rank = row.Frozen ? row.FinalRank : i + 1;
                TimeSpan time = TimeSpan.FromTicks(Math.Max(0, row.EffectiveTicks));
                result.Add($"#{rank} {row.CharacterName} | +{row.Level} | {(int)time.TotalMinutes:00}:{time.Seconds:00} | deaths {row.Deaths}");
            }
            int ownIndex = Array.FindIndex(rows, r => r.Account == own);
            if (ownIndex >= 10)
            {
                var row = rows[ownIndex];
                result.Add($"Your rank: #{(row.Frozen ? row.FinalRank : ownIndex + 1)} | +{row.Level}");
            }
            return result;
        }

        // Text fallback for the chat command.
        public static void Show(PlayerObject player, int profileIndex, bool party, bool previous)
        {
            if (!Enabled || player?.Connection == null) return;
            var profile = SEnvir.MythicRiftInfoList.Binding.FirstOrDefault(p => p.Index == profileIndex);
            if (profile == null) { player.Connection.ReceiveChat("Unknown Rift profile.", MessageType.System); return; }
            DateTime week = MythicRiftRanking.WeekStartUtc(DateTime.UtcNow).AddDays(previous ? -7 : 0);
            var rows = Order(SEnvir.UserMythicRiftWeeklyRankList.Binding.Where(r => r.Profile == profile &&
                r.Account != null && r.WeekTicks == week.Ticks && r.Party == party)).ToArray();
            player.Connection.ReceiveChat($"{profile.Name} | {(party ? "Party" : "Solo")} | week {week:yyyy-MM-dd} UTC", MessageType.System);
            for (int i = 0; i < Math.Min(10, rows.Length); i++)
            {
                var row = rows[i];
                int rank = row.Frozen ? row.FinalRank : i + 1;
                TimeSpan time = TimeSpan.FromTicks(Math.Max(0, row.EffectiveTicks));
                player.Connection.ReceiveChat($"#{rank} {row.CharacterName} | +{row.Level} | {time.TotalMinutes:0.00} min | deaths {row.Deaths}", MessageType.System);
            }
            if (rows.Length == 0) player.Connection.ReceiveChat("No completed runs this week.", MessageType.System);
            int own = Array.FindIndex(rows, r => r.Account == player.Character.Account);
            if (own >= 10)
            {
                var row = rows[own];
                player.Connection.ReceiveChat($"Your rank: #{(row.Frozen ? row.FinalRank : own + 1)} | +{row.Level}", MessageType.System);
            }
        }
    }
}
