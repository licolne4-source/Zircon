using Server.Models;
using Library.SystemModels;

int checks = 0;
void Check(bool ok, string description)
{
    if (!ok) throw new Exception(description);
    checks++;
}

Check(MonsterCodexRegions.Key("  Wooma Temple ") == MonsterCodexRegions.Key("wooma temple"), "Region key normalization");
Check(MonsterCodexRules.RegionPercent(0, 0) == 0, "Empty regions never complete");
Check(MonsterCodexRules.RegionPercent(6, 8) == 75, "Six of eight completed");
Check(MonsterCodexRules.RegionPercent(1, 3) == 33, "Fraction rounds down");
Check(MonsterCodexRegions.ReachedTier(24) == 0, "No early rewards");
Check(MonsterCodexRegions.ReachedTier(25) == 1, "First reward");
Check(MonsterCodexRegions.ReachedTier(100) == 4, "Final reward");
int[] rewards = { 25, 50, 100, 250 };
Check(MonsterCodexRegions.NewReward(0, 4, rewards) == 425, "All crossed rewards paid");
Check(MonsterCodexRegions.NewReward(3, 4, rewards) == 250, "Only new tier paid");
Check(MonsterCodexRegions.NewReward(4, 4, rewards) == 0, "No repeated payment");
Check(MonsterCodexRegions.NewReward(4, 1, rewards) == 0, "No repayment after progress decreases");
Check(MonsterCodexRegions.Summarize("Wooma", Array.Empty<MonsterInfo>(), new Dictionary<int, int>()).Percent == 0, "Empty collection");
Check(CodexMilestoneConfig.TryParse("1:1,100:5", out var milestones) && milestones.Count == 2, "Valid custom thresholds");
Check(!CodexMilestoneConfig.TryParse("100:1,100:5", out _), "Duplicate thresholds rejected");
Check(!CodexMilestoneConfig.TryParse("1:-5", out _), "Negative reward rejected");
Check(MonsterCodexRules.EarnedPoints(99, 100, MonsterCodexRules.MonsterDefaults) == 5, "Monster milestone points");
var skillProgress = new MonsterCodexProgress { EarnedPoints = 200 };
var nodes = new CodexSkillNode[]
{
    new("pve_damage", "Combat", "2:25:1"),
    new("boss_damage", "Combat", "5:50:1", "pve_damage", 2)
};
Check(MonsterCodexSkillTree.TryPurchase(skillProgress, "boss_damage", 0, nodes) == CodexPurchaseResult.PrerequisiteMissing, "Advanced skill requires prerequisite");
Check(MonsterCodexSkillTree.TryPurchase(skillProgress, "invalid", 0, nodes) == CodexPurchaseResult.InvalidNode, "Unknown skill rejected");
Check(MonsterCodexSkillTree.TryPurchase(skillProgress, "pve_damage", 0, nodes) == CodexPurchaseResult.Success, "First skill purchased");
Check(skillProgress.AvailablePoints == 175, "First rank costs 25");
Check(MonsterCodexSkillTree.TryPurchase(skillProgress, "pve_damage", 0, nodes) == CodexPurchaseResult.StaleRank, "Replay rejected");
Check(MonsterCodexSkillTree.TryPurchase(skillProgress, "pve_damage", 1, nodes) == CodexPurchaseResult.Success, "Second rank purchased");
Check(skillProgress.AvailablePoints == 125, "Second rank costs 50");
Check(MonsterCodexSkillTree.TryPurchase(skillProgress, "pve_damage", 2, nodes) == CodexPurchaseResult.MaximumRank, "Rank cap enforced");
Check(MonsterCodexSkillTree.TryPurchase(skillProgress, "boss_damage", 0, nodes) == CodexPurchaseResult.Success, "Advanced node unlocked");
Check(MonsterCodexSkillTree.TryPurchase(skillProgress, "boss_damage", 1, nodes) == CodexPurchaseResult.InsufficientPoints, "Cannot overspend");
Check(skillProgress.AvailablePoints == 75, "Failed purchase does not spend CP");
Check(MonsterCodexSkillTree.BonusPercent(skillProgress, "pve_damage", nodes) == 2, "Rank bonus");
Check(MonsterCodexSkillTree.BonusPercent(skillProgress, "boss_damage", nodes) == 1, "Advanced rank bonus");
Check(!MonsterCodexSkillTree.TryParse("5:0:1", out _), "Free purchases rejected");
Check(!MonsterCodexSkillTree.TryParse("20:25:5", out _), "Excessive bonus rejected");
Check(MonsterCodexSkillTree.TryParse("0:25:1", out _), "Disabled node accepted");

var resetAt = new DateTimeOffset(2026, 12, 5, 12, 0, 0, TimeSpan.Zero);
skillProgress.Kills[1] = 100;
skillProgress.AwardedRanks[1] = 2;
skillProgress.AwardedRegionTiers["WOOMA"] = 1;
Check(MonsterCodexSkillTree.TryReset(skillProgress, resetAt, 0) == CodexResetResult.Disabled, "Reset can be disabled");
Check(MonsterCodexSkillTree.TryReset(skillProgress, resetAt, -1) == CodexResetResult.InvalidConfiguration, "Invalid cooldown rejected");
Check(skillProgress.AvailablePoints == 75 && skillProgress.SkillRanks.Count == 2, "Rejected resets do not change state");
Check(MonsterCodexSkillTree.TryReset(skillProgress, resetAt, 72) == CodexResetResult.Success, "First reset succeeds");
Check(skillProgress.AvailablePoints == 200 && skillProgress.SpentPoints == 0 && skillProgress.SkillRanks.Count == 0, "Full actual CP refund");
Check(skillProgress.Kills[1] == 100 && skillProgress.AwardedRanks[1] == 2 && skillProgress.AwardedRegionTiers["WOOMA"] == 1, "Collection progress preserved");
Check(skillProgress.NextSkillResetUtc == resetAt.AddHours(72), "Three-day cooldown persisted");
var restored = System.Text.Json.JsonSerializer.Deserialize<MonsterCodexProgress>(System.Text.Json.JsonSerializer.Serialize(skillProgress));
Check(restored.NextSkillResetUtc == resetAt.AddHours(72), "Cooldown survives serialization");
Check(MonsterCodexSkillTree.TryPurchase(restored, "pve_damage", 0, nodes) == CodexPurchaseResult.Success, "Points can be redistributed immediately");
Check(MonsterCodexSkillTree.TryReset(restored, resetAt.AddHours(72).AddTicks(-1), 72) == CodexResetResult.Cooldown, "Reset blocked before deadline");
Check(restored.AvailablePoints == 175 && restored.SkillRanks["pve_damage"] == 1, "Cooldown preserves build");
Check(MonsterCodexSkillTree.TryReset(restored, resetAt.AddHours(72), 72) == CodexResetResult.Success, "Reset allowed exactly at deadline");
Check(MonsterCodexSkillTree.TryReset(restored, resetAt.AddHours(144), 72) == CodexResetResult.NothingToReset, "Empty reset rejected");
Check(restored.NextSkillResetUtc == resetAt.AddHours(144), "Empty reset does not extend cooldown");

var paidResetDeadline = restored.NextSkillResetUtc;
Check(MonsterCodexSkillTree.TryPurchase(restored, "pve_damage", 0, nodes) == CodexPurchaseResult.Success, "New build during cooldown");
Check(MonsterCodexSkillTree.TryResetWithItem(restored, false) == CodexResetResult.Disabled, "Item reset can be disabled");
Check(restored.SpentPoints == 25 && restored.SkillRanks["pve_damage"] == 1, "Disabled item reset preserves build");
Check(MonsterCodexSkillTree.TryResetWithItem(restored, true) == CodexResetResult.Success, "Item reset bypasses free cooldown");
Check(restored.AvailablePoints == 200 && restored.SkillRanks.Count == 0, "Item reset refunds actual spent CP");
Check(restored.NextSkillResetUtc == paidResetDeadline, "Item reset preserves free deadline");
Check(MonsterCodexSkillTree.TryResetWithItem(restored, true) == CodexResetResult.NothingToReset, "Empty item reset fails");
Check(MonsterCodexSkillTree.TryPurchase(restored, "pve_damage", 0, nodes) == CodexPurchaseResult.Success &&
    MonsterCodexSkillTree.TryResetWithItem(restored, true) == CodexResetResult.Success, "Repeated item reset with a new build");
Check(restored.Kills[1] == 100 && restored.AwardedRegionTiers["WOOMA"] == 1, "Item reset preserves collection progress");

Check(MonsterCodexBonuses.ScaleDamage(10000, 5) == 10500, "PvE damage increase");
Check(MonsterCodexBonuses.ScaleDamage(10000, 10) == 11000, "Combined boss damage");
Check(MonsterCodexBonuses.ScaleDamage(10000, -10) == 9000, "Combined boss resistance");
Check(MonsterCodexBonuses.ScaleDamage(10000, 100) == 15000, "Damage bonus hard cap");
Check(MonsterCodexBonuses.ScaleDamage(10000, -100) == 5000, "Resistance hard cap");
Check(MonsterCodexBonuses.ScaleDamage(int.MaxValue, 50) == int.MaxValue, "Damage overflow prevented");
Check(MonsterCodexBonuses.ScaleDamage(0, 5) == 0, "Zero damage unchanged");
Check(MonsterCodexBonuses.ScaleDamage(-5, 5) == -5, "Negative damage unchanged");
Check(!MonsterCodexBonuses.IsWildMonster(null), "Missing monster is ineligible");
Check(MonsterCodexBonuses.OutgoingDamage(null, null, 1000) == 1000, "Ineligible outgoing damage unchanged");
Check(MonsterCodexBonuses.IncomingDamage(null, null, 1000) == 1000, "Ineligible incoming damage unchanged");
Check(MonsterCodexBonuses.Experience(null, null, 1000M) == 1000M, "Ineligible experience unchanged");
Check(MonsterCodexBonuses.DropRate(null, null, 1M) == 1M, "Ineligible drop unchanged");

var rewardProgress = new MonsterCodexProgress { EarnedPoints = 100, SpentPoints = 25 };
var reward = new CodexReward("explorer", "Explorer", "discovered", 10, 50, "Explorer");
Check(MonsterCodexRewards.TryClaim(rewardProgress, reward, 9) == CodexRewardResult.Locked, "Locked reward not claimable");
Check(rewardProgress.AvailablePoints == 75 && rewardProgress.ClaimedRewards.Count == 0, "Failed claim unchanged");
Check(MonsterCodexRewards.TryClaim(rewardProgress, reward, 10) == CodexRewardResult.Success, "Achievement claim");
Check(rewardProgress.AvailablePoints == 125 && rewardProgress.UnlockedTitles.Contains("Explorer"), "Points and title granted");
Check(MonsterCodexRewards.TryClaim(rewardProgress, reward, 20) == CodexRewardResult.AlreadyClaimed, "Duplicate claim rejected");
var reloadedRewards = System.Text.Json.JsonSerializer.Deserialize<MonsterCodexProgress>(System.Text.Json.JsonSerializer.Serialize(rewardProgress));
Check(MonsterCodexRewards.TryClaim(reloadedRewards, reward, 20) == CodexRewardResult.AlreadyClaimed, "Claim survives persistence");
Check(reloadedRewards.UnlockedTitles.Contains("Explorer"), "Title survives persistence");
Check(MonsterCodexRewards.TryGetDefinitions("", out var defaultRewards) && defaultRewards.Count == 5, "Default achievements");
Check(!MonsterCodexRewards.TryGetDefinitions("not json", out _), "Invalid JSON rejected");
Check(!MonsterCodexRewards.TryGetDefinitions(System.Text.Json.JsonSerializer.Serialize(new[] { reward, reward }), out _), "Duplicate reward IDs rejected");
Check(MonsterCodexRewards.Progress(rewardProgress, reward, Array.Empty<MonsterInfo>()) == 0, "Empty collection does not unlock reward");

var rankingEntries = new CodexRankingEntry[]
{
    new(3, "Third", Library.MirClass.Warrior, 100, 500, 20, 10, 4, 1),
    new(2, "Second", Library.MirClass.Wizard, 90, 500, 30, 5, 6, 2),
    new(1, "First", Library.MirClass.Taoist, 80, 1000, 10, 8, 1, 0),
    new(4, "Empty", Library.MirClass.Assassin, 50, 0, 0, 0, 0, 0)
};
var pointRanks = MonsterCodexRanking.Sort(rankingEntries, CodexRankingCategory.CollectionPoints);
Check(pointRanks.Length == 3, "Zero scores excluded");
Check(pointRanks[0].Entry.CharacterIndex == 1, "Highest lifetime CP leads");
Check(pointRanks[1].Entry.CharacterIndex == 2 && pointRanks[2].Entry.CharacterIndex == 3, "Stable tie break");
Check(MonsterCodexRanking.Sort(rankingEntries, CodexRankingCategory.Discovered)[0].Entry.CharacterIndex == 2, "Discovery ranking");
Check(MonsterCodexRanking.Sort(rankingEntries, CodexRankingCategory.Mastered)[0].Entry.CharacterIndex == 3, "Mastery ranking");
Check(MonsterCodexRanking.Sort(rankingEntries, CodexRankingCategory.Bosses)[0].Entry.CharacterIndex == 2, "Boss ranking");
Check(MonsterCodexRanking.Sort(rankingEntries, CodexRankingCategory.Regions).Length == 2, "Region ranking excludes zero");
Check(MonsterCodexRanking.Sort(rankingEntries, (CodexRankingCategory)999).Length == 0, "Invalid category rejected");
var rankPage = MonsterCodexRanking.Page(pointRanks, 1, 1, 1, resetAt);
Check(rankPage.Total == 3 && rankPage.Rows.Count == 1 && rankPage.Rows[0].Rank == 2, "Page keeps global rank");
Check(rankPage.OwnRank == 1 && rankPage.UpdatedUtc == resetAt, "Own rank and update timestamp");
Check(MonsterCodexRanking.Page(pointRanks, int.MaxValue, 50, 4, resetAt).Rows.Count == 0, "Extreme offset safe");
Check(MonsterCodexRanking.Page(pointRanks, -1, 0, 4, resetAt).OwnRank == 0, "Unranked player and invalid page bounds");
var manyRanks = MonsterCodexRanking.Sort(Enumerable.Range(1, 100).Select(i =>
    new CodexRankingEntry(i, "Player" + i, Library.MirClass.Warrior, 100, i, 0, 0, 0, 0)),
    CodexRankingCategory.CollectionPoints);
Check(MonsterCodexRanking.Page(manyRanks, 0, int.MaxValue, 1, resetAt).Rows.Count == 50, "Maximum page size");

var codexRequest = new Library.Network.CodexPackets.CodexRequest
{
    Action = Library.Network.CodexPackets.CodexAction.PurchaseSkill,
    Id = "pve_damage", ExpectedRank = 2, RequestId = 42
};
var requestBytes = codexRequest.GetPacketBytes();
var decodedRequest = Library.Network.Packet.ReceivePacket(requestBytes, out var requestExtra)
    as Library.Network.CodexPackets.CodexRequest;
Check(decodedRequest != null && decodedRequest.Action == codexRequest.Action &&
    decodedRequest.Id == codexRequest.Id && decodedRequest.ExpectedRank == 2 &&
    decodedRequest.RequestId == 42 && requestExtra.Length == 0, "Codex request wire round trip");
var codexView = new Library.Network.CodexPackets.CodexView
{
    EarnedPoints = 200, SpentPoints = 25, AvailablePoints = 175,
    NextFreeResetUnixSeconds = resetAt.ToUnixTimeSeconds()
};
codexView.Skills.Add(new("pve_damage", "Combat", 1, 5, 50, 1, null, 0, true));
var codexResponse = new Library.Network.CodexPackets.CodexResponse
{
    Action = codexRequest.Action, RequestId = 42, Result = "Success",
    Data = System.Text.Json.JsonSerializer.Serialize(codexView)
};
var decodedResponse = Library.Network.Packet.ReceivePacket(codexResponse.GetPacketBytes(), out var responseExtra)
    as Library.Network.CodexPackets.CodexResponse;
Check(decodedResponse != null && decodedResponse.RequestId == 42 && decodedResponse.Result == "Success" &&
    responseExtra.Length == 0, "Codex response wire round trip");
var decodedView = System.Text.Json.JsonSerializer.Deserialize<Library.Network.CodexPackets.CodexView>(decodedResponse.Data);
Check(decodedView.AvailablePoints == 175 && decodedView.Skills.Count == 1 &&
    decodedView.Skills[0].NextCost == 50, "Codex view JSON round trip");
Check(decodedView.NextFreeResetUnixSeconds == resetAt.ToUnixTimeSeconds(), "Reset timestamp sent to client");
var invalidCodex = MonsterCodexProtocol.Handle(null, codexRequest);
Check(invalidCodex.Result == "InvalidRequest" && !invalidCodex.ObserverPacket, "Invalid player rejected and response private");
var registry = (System.Collections.Generic.List<Type>)typeof(Library.Network.Packet)
    .GetField("Packets", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)
    .GetValue(null);
Check(registry[^2] == typeof(Library.Network.CodexPackets.CodexRequest) &&
    registry[^1] == typeof(Library.Network.CodexPackets.CodexResponse), "Codex packets appended to legacy registry");

var hunt = System.Text.Json.JsonSerializer.Deserialize<MonsterCodexProgress>("{}");
Check(hunt.NemesisStage == 0 && hunt.NemesisFragments == 0, "Legacy character starts without a trace");
Check(hunt.AwardNemesisFragment() && hunt.AwardNemesisFragment() && hunt.UnlockedTitles.Count == 0,
    "First two fragments do not grant the trophy");
hunt.NemesisStage = 3;
hunt = System.Text.Json.JsonSerializer.Deserialize<MonsterCodexProgress>(System.Text.Json.JsonSerializer.Serialize(hunt));
Check(hunt.NemesisStage == 3 && hunt.AwardNemesisFragment() && hunt.UnlockedTitles.Contains("BV Nemesis Hunter"),
    "Saved hunt resumes and third fragment unlocks the title");
Check(!hunt.AwardNemesisFragment() && hunt.NemesisFragments == 3, "Trophy is capped");

Console.WriteLine($"Passed {checks} Codex checks.");
