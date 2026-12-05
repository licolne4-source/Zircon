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
Console.WriteLine($"Passed {checks} Codex checks.");
