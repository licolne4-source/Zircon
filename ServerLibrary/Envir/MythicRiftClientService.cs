using System;
using System.Linq;
using Library;
using Library.SystemModels;
using Server.Models;
using C = Library.Network.ClientPackets;
using S = Library.Network.ServerPackets;

namespace Server.Envir
{
    // All values are rebuilt from server configuration and persistent character data.
    public static class MythicRiftClientService
    {
        public static void Handle(PlayerObject player, C.MythicRiftRequest request)
        {
            if (player?.Character == null || player.Connection == null || player.Node == null || request == null) return;
            if (request.Action == 3) { SendState(player); return; }
            if (request.Action < 0 || request.Action > 2) return;
            var view = new S.MythicRiftView { ObserverPacket = false };
            if (!MythicRiftService.TestEntryEnabled || SEnvir.MythicRiftInfoList == null)
            {
                view.Message = "Mythic Rift is unavailable on this server.";
                player.Enqueue(view);
                return;
            }

            var profiles = SEnvir.MythicRiftInfoList.Binding.Where(p => p.Enabled && p.Validate() == null &&
                p.Instance.ShowOnDungeonFinder).GroupBy(p => p.Instance).Where(g => g.Count() == 1)
                .Select(g => g.First()).OrderBy(p => p.Name).ThenBy(p => p.Index).Take(100).ToArray();
            foreach (var p in profiles) { view.ProfileIds.Add(p.Index); view.ProfileNames.Add(p.Name); }
            var profile = profiles.FirstOrDefault(p => p.Index == request.ProfileIndex);
            if (request.Action == 1)
            {
                if (profile == null || request.Level < 1)
                {
                    view.Message = "Invalid Rift profile or level.";
                    player.Enqueue(view);
                    return;
                }
                var result = MythicRiftService.TryStart(profile.Instance, player, request.Level);
                if (result == InstanceResult.Success) { SendState(player); return; }
                view.Message = "Unable to start: " + result;
            }
            profile ??= profiles.FirstOrDefault();
            if (profile == null)
            {
                view.Message = "No enabled Rift profiles.";
                player.Enqueue(view);
                return;
            }

            int unlocked = MythicRiftService.GetEntryLevel(player.Character, profile);
            int level = Math.Clamp(request.Level <= 0 ? unlocked : request.Level, 1, unlocked);
            if (!MythicRiftSettings.TryParseTiers(profile.TierTable, out var tiers)) return;
            var tier = tiers[(level - 1) / 5];
            view.Available = true;
            view.ProfileIndex = profile.Index;
            view.Level = level;
            view.UnlockedLevel = unlocked;
            view.HealthBonus = tier.HealthBonusPercent;
            view.DamageBonus = tier.DamageBonusPercent;
            view.Affixes = MythicRiftAffixes.ForCount(tier.AffixCount).ToString();
            view.KeyName = profile.KeyItem.ItemName;
            view.RewardName = profile.RewardItem?.ItemName ?? "";
            view.TokenName = profile.TokenItem?.ItemName ?? "";
            view.RewardQuantity = MythicRiftRewards.Quantity(profile.RewardCount, profile.RewardBonusPerBand, level);
            view.TokenQuantity = MythicRiftRewards.TokenQuantity(profile.TokensPerLevel, level);
            view.RewardsEnabled = Config.EnableMythicRiftTestRewards;
            view.MonsterTarget = profile.MonsterTarget;
            view.BossTarget = profile.BossTarget;
            view.Minutes = profile.TimeLimitMinutes;
            view.DeathPenalty = profile.DeathPenaltySeconds;
            view.HasKey = MythicRiftService.TryFindKey(player, profile, out _, out _);
            view.PartyRequired = profile.Instance.Type == InstanceType.Group;
            view.CanStart = view.HasKey && !player.Dead && player.CurrentMap?.Instance == null &&
                player.Level >= profile.MinimumCharacterLevel && (!view.PartyRequired ||
                (player.GroupMembers?.Count > 0 && player.GroupMembers[0] == player));
            if (request.Action == 2)
            {
                view.RankingIncluded = true;
                view.Rankings = MythicRiftWeeklyService.GetTopRows(profile, request.Party, request.PreviousWeek,
                    player.Character.Account, out string title);
                view.RankingTitle = title;
            }
            player.Enqueue(view);
        }

        public static void SendState(PlayerObject player)
        {
            if (player?.Character == null || player.Connection == null) return;
            var packet = new S.MythicRiftState { ObserverPacket = false };
            var map = player.CurrentMap;
            var reservation = map == null ? null : MythicRiftService.Find(map.Instance, map.InstanceSequence);
            var run = reservation?.Run;
            if (run != null && reservation.Participants.Contains(player.Character.Index))
            {
                run.Tick(reservation.Elapsed);
                packet.HasRun = true;
                packet.RunId = reservation.Id.ToString("N");
                packet.ProfileName = SEnvir.MythicRiftInfoList.Binding.FirstOrDefault(p => p.Index == reservation.ProfileIndex)?.Name ?? "Mythic Rift";
                packet.Level = run.Level;
                packet.Status = run.Status.ToString();
                packet.Affixes = reservation.Affixes.ToString();
                packet.RemainingSeconds = (int)Math.Ceiling(Math.Max(0, run.Remaining.TotalSeconds));
                packet.MonstersKilled = run.MonstersKilled;
                packet.MonsterTarget = run.MonsterTarget;
                packet.BossesKilled = run.BossesKilled;
                packet.BossTarget = run.BossTarget;
                packet.Deaths = run.Deaths;
                packet.NextLevel = reservation.NextKeyLevel;
            }
            player.Enqueue(packet);
        }
    }
}
