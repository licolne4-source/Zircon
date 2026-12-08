using System;
using System.Linq;
using System.Collections.Generic;
using System.Text.Json;
using Library.Network.CodexPackets;
using Library.SystemModels;
using Server.Envir;

namespace Server.Models
{
    public static class MonsterCodexProtocol
    {
        public const int PageSize = 25;

        public static CodexResponse Handle(PlayerObject player, CodexRequest request)
        {
            var response = new CodexResponse
            {
                Action = request.Action, RequestId = request.RequestId,
                Result = "InvalidRequest", Data = "", ObserverPacket = false
            };

            if (player?.Character == null || !Enum.IsDefined(request.Action) ||
                request.Offset < 0 || (request.Id?.Length ?? 0) > 64)
                return response;
            if (!MonsterCodexProgress.TryLoad(player.Character, out var progress))
            {
                response.Result = "InvalidProgress";
                return response;
            }

            // All mutations execute on the game thread using the logged-in character.
            switch (request.Action)
            {
                case CodexAction.FollowTrace:
                case CodexAction.UseBait:
                    response.Result = NemesisHunt.Act(player, progress, request.Action);
                    break;
                case CodexAction.PurchaseSkill:
                    response.Result = MonsterCodexSkillTree.TryPurchase(player.Character, request.Id, request.ExpectedRank).ToString();
                    break;
                case CodexAction.FreeReset:
                    response.Result = MonsterCodexSkillTree.TryReset(player.Character).ToString();
                    break;
                case CodexAction.ClaimReward:
                    response.Result = MonsterCodexRewards.TryClaim(player, request.Id).ToString();
                    break;
                default:
                    response.Result = "Success";
                    break;
            }

            if (!MonsterCodexProgress.TryLoad(player.Character, out progress))
            {
                response.Result = "InvalidProgress";
                return response;
            }

            var view = new CodexView
            {
                EarnedPoints = progress.EarnedPoints,
                SpentPoints = progress.SpentPoints,
                AvailablePoints = progress.AvailablePoints,
                NextFreeResetUnixSeconds = progress.NextSkillResetUtc?.ToUnixTimeSeconds() ?? 0,
                FreeResetEnabled = Config.CodexSkillResetHours > 0 && Config.CodexSkillResetHours <= 8760,
                ItemResetEnabled = Config.CodexItemResetEnabled,
                Offset = request.Offset,
                Category = request.Category
            };

            switch (request.Action)
            {
                case CodexAction.Nemesis:
                case CodexAction.FollowTrace:
                case CodexAction.UseBait:
                    view.HuntStage = progress.NemesisStage;
                    view.HuntFragments = progress.NemesisFragments;
                    view.HuntHint = NemesisHunt.Hint(progress);
                    break;
                case CodexAction.Overview:
                    view.Titles = progress.UnlockedTitles.OrderBy(x => x, StringComparer.Ordinal).Take(200).ToList();
                    break;
                case CodexAction.Monsters:
                case CodexAction.Bosses:
                    FillMonsters(view, progress, request.Action == CodexAction.Bosses);
                    break;
                case CodexAction.Regions:
                    FillRegions(view, progress);
                    break;
                case CodexAction.Skills:
                case CodexAction.PurchaseSkill:
                case CodexAction.FreeReset:
                    FillSkills(view, progress);
                    break;
                case CodexAction.Rewards:
                case CodexAction.ClaimReward:
                    if (!FillRewards(view, progress) && response.Result == "Success")
                        response.Result = "InvalidConfiguration";
                    break;
                case CodexAction.Ranking:
                    if (!Enum.IsDefined((CodexRankingCategory)request.Category))
                    {
                        response.Result = "InvalidCategory";
                        break;
                    }
                    var ranks = MonsterCodexRanking.Get((CodexRankingCategory)request.Category, request.Offset, PageSize, player.Character.Index);
                    view.Total = ranks.Total;
                    view.OwnRank = ranks.OwnRank;
                    view.UpdatedUnixSeconds = ranks.UpdatedUtc.ToUnixTimeSeconds();
                    view.Ranking = ranks.Rows.Select(r => new CodexRankView(r.Rank, r.Entry.Name, r.Entry.Class, r.Entry.Level, r.Score)).ToList();
                    break;
            }

            response.Data = JsonSerializer.Serialize(view);
            return response;
        }

        private static MonsterInfo[] Monsters() => SEnvir.MonsterInfoList == null
            ? Array.Empty<MonsterInfo>()
            : SEnvir.MonsterInfoList.Binding.Where(m => m != null && m.CodexEnabled && m.Index > 0)
                .OrderBy(m => m.MonsterName, StringComparer.OrdinalIgnoreCase).ThenBy(m => m.Index).ToArray();

        private static void FillMonsters(CodexView view, MonsterCodexProgress progress, bool boss)
        {
            var monsters = Monsters().Where(m => m.IsBoss == boss).ToArray();
            view.Total = monsters.Length;
            foreach (var m in monsters.Skip(view.Offset).Take(PageSize))
            {
                if (!MonsterCodexRegions.TryGetMilestones(m, out var milestones)) continue;
                progress.Kills.TryGetValue(m.Index, out int kills);
                view.Monsters.Add(new CodexMonsterView(m.Index, m.MonsterName, m.CodexRegion,
                    m.IsBoss, kills, milestones[milestones.Count - 1].RequiredKills,
                    milestones.Count(x => x.RequiredKills <= kills), milestones.Count));
            }
        }

        private static void FillRegions(CodexView view, MonsterCodexProgress progress)
        {
            var monsters = Monsters();
            var regions = monsters.GroupBy(m => MonsterCodexRegions.Key(m.CodexRegion))
                .Where(g => g.Key.Length > 0).OrderBy(g => g.Key, StringComparer.Ordinal).ToArray();
            view.Total = regions.Length;
            foreach (var region in regions.Skip(view.Offset).Take(PageSize))
            {
                var summary = MonsterCodexRegions.Summarize(region.Key, region, progress.Kills);
                progress.AwardedRegionTiers.TryGetValue(region.Key, out int tier);
                view.Regions.Add(new CodexRegionView(region.First().CodexRegion.Trim(), summary.Mastered,
                    summary.Eligible, summary.Percent, tier));
            }
        }

        private static void FillSkills(CodexView view, MonsterCodexProgress progress)
        {
            var nodes = MonsterCodexSkillTree.Nodes;
            foreach (var node in nodes)
            {
                if (!MonsterCodexSkillTree.TryParse(node.Settings, out var settings)) continue;
                progress.SkillRanks.TryGetValue(node.Id, out int rank);
                long cost = rank >= 0 && rank < settings.MaximumRank ? (long)settings.BaseCost * (rank + 1) : 0;
                bool prerequisite = node.Requires == null;
                if (!prerequisite)
                {
                    var required = nodes.FirstOrDefault(n => n.Id == node.Requires);
                    prerequisite = required != null && MonsterCodexSkillTree.TryParse(required.Settings, out var requiredSettings) &&
                        progress.SkillRanks.TryGetValue(required.Id, out int requiredRank) &&
                        Math.Min(requiredRank, requiredSettings.MaximumRank) >= node.RequiredRank;
                }
                view.Skills.Add(new CodexSkillView(node.Id, node.Branch, rank, settings.MaximumRank, cost,
                    MonsterCodexSkillTree.BonusPercent(progress, node.Id, nodes), node.Requires, node.RequiredRank,
                    prerequisite && cost > 0 && progress.AvailablePoints >= cost));
            }
            view.Total = view.Skills.Count;
        }

        private static bool FillRewards(CodexView view, MonsterCodexProgress progress)
        {
            if (!MonsterCodexRewards.TryGetDefinitions(Config.CodexRewardDefinitions, out var rewards)) return false;
            var monsters = Monsters();
            view.Total = rewards.Count;
            foreach (var reward in rewards.Skip(view.Offset).Take(PageSize))
                view.Rewards.Add(new CodexRewardView(reward.Id, reward.Name, reward.Requirement, reward.Target,
                    MonsterCodexRewards.Progress(progress, reward, monsters), reward.Points, reward.Title,
                    reward.ItemIndex, reward.ItemCount, progress.ClaimedRewards.Contains(reward.Id)));
            return true;
        }
    }
}
