using Library;
int checks = 0;
void Check(bool ok, string name)
{
    if (!ok) throw new Exception(name);
    checks++;
}
TimeSpan Sec(int seconds) => TimeSpan.FromSeconds(seconds);
MythicRiftRun Run(int level = 1) => new(level, 2, 1, Sec(100), Sec(15));
Check(MythicRiftTier.ForLevel(1).AffixCount == 1, "First tier");
Check(MythicRiftTier.ForLevel(5).HealthBonusPercent == 25, "First tier boundary");
Check(MythicRiftTier.ForLevel(6).AffixCount == 2, "Second tier");
Check(MythicRiftTier.ForLevel(30).DamageBonusPercent == 180, "Maximum tier");
try { MythicRiftTier.ForLevel(31); throw new Exception("Invalid level accepted"); }
catch (ArgumentOutOfRangeException) { checks++; }

var run = Run();
var token = Guid.NewGuid();
Check(!run.RecordKill(Guid.Empty, false, Sec(1)), "Empty token rejected");
Check(run.RecordKill(token, false, Sec(2)), "First kill");
Check(!run.RecordKill(token, false, Sec(3)), "Duplicate rejected");
Check(!run.RecordKill(token, true, Sec(4)), "Duplicate across categories rejected");
Check(run.RecordKill(Guid.NewGuid(), true, Sec(5)), "Boss counted");
Check(run.Status == MythicRiftStatus.Active, "Both objectives required");
Check(run.RecordKill(Guid.NewGuid(), false, Sec(60)), "Final kill");
Check(run.Status == MythicRiftStatus.Completed && run.NextKeyLevel == 4, "60 percent grants +3");
Check(!run.RecordDeath(Sec(61)) && !run.RecordKill(Guid.NewGuid(), false, Sec(62)), "Completed run immutable");
Check(run.Remaining == Sec(40), "Finish time frozen");

foreach (var (time, steps) in new[] { (61, 2), (80, 2), (81, 1), (99, 1) })
{
    var r = new MythicRiftRun(29, 1, 0, Sec(100), Sec(15));
    Check(r.RecordKill(Guid.NewGuid(), false, Sec(time)) && r.UpgradeSteps == steps && r.NextKeyLevel == 30, "Upgrade threshold / cap");
}
var timed = Run();
Check(!timed.RecordKill(Guid.NewGuid(), false, Sec(100)) && timed.Status == MythicRiftStatus.Expired, "Deadline is exclusive");
var deaths = Run();
Check(deaths.RecordDeath(Sec(80)) && deaths.Remaining == Sec(5), "Death penalty");
Check(deaths.RecordDeath(Sec(81)) && deaths.Status == MythicRiftStatus.Expired && deaths.Remaining == TimeSpan.Zero, "Penalty expires run");
Check(!deaths.RecordDeath(Sec(82)), "No terminal mutations");

var abandoned = Run();
abandoned.Abandon(Sec(5));
Check(abandoned.Status == MythicRiftStatus.Abandoned && !abandoned.RecordKill(Guid.NewGuid(), false, Sec(6)), "Abandon is terminal");
var clock = Run();
clock.Tick(Sec(10));
try { clock.Tick(Sec(9)); throw new Exception("Clock rollback accepted"); }
catch (ArgumentOutOfRangeException) { checks++; }
Check(MythicRiftSettings.TryParseTiers(MythicRiftSettings.DefaultTiers, out var tiers) && tiers.Length == 6, "Default tiers parse");
for (int i = 0; i < tiers.Length; i++)
{
    var expected = MythicRiftTier.ForLevel(i * 5 + 1);
    Check(tiers[i].HealthBonusPercent == expected.HealthBonusPercent &&
        tiers[i].DamageBonusPercent == expected.DamageBonusPercent &&
        tiers[i].AffixCount == expected.AffixCount, "Defaults match hardcoded rules");
}
Check(!MythicRiftSettings.TryParseTiers("1,2,3", out _), "Missing tiers rejected");
Check(!MythicRiftSettings.TryParseTiers(MythicRiftSettings.DefaultTiers.Replace("500,180,6", "1001,180,6"), out _), "HP overflow rejected");
Check(!MythicRiftSettings.TryParseTiers(MythicRiftSettings.DefaultTiers.Replace("25,10,1", "25,10,7"), out _), "Too many affixes rejected");
Check(!MythicRiftSettings.TryParseTiers(MythicRiftSettings.DefaultTiers.Replace("25,10,1", "-25,10,1"), out _), "Negative HP rejected");
string Valid(int min = 1, int max = 30, int mobs = 120, int bosses = 3, int minutes = 20, int penalty = 15, int count = 1) =>
    MythicRiftSettings.Validate(min, max, mobs, bosses, minutes, penalty, count, MythicRiftSettings.DefaultTiers);
Check(Valid() == null, "Default settings valid");
Check(Valid(min: 0) != null && Valid(max: 31) != null, "Level limits");
Check(Valid(mobs: 0, bosses: 0) != null && Valid(bosses: -1) != null, "Objective limits");
Check(Valid(minutes: 0) != null && Valid(minutes: 1, penalty: 61) != null, "Time limits");
Check(Valid(count: -1) != null, "Reward limits");
Console.WriteLine($"Passed {checks} Mythic Rift checks.");
