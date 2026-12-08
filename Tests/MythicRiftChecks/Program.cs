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
var registry = new MythicRiftRegistry();
MythicRiftReservation Reserve(int instance = 1, byte seq = 0, int leader = 10, int[] ids = null, int level = 1, int max = 30) =>
    registry.Reserve(1, instance, seq, leader, ids ?? new[] { 10, 11 }, level, max, 1, 1, Sec(100), Sec(15),
        MythicRiftSettings.DefaultTiers);
var first = Reserve();
Check(first != null && first.Run == null && first.Elapsed == TimeSpan.Zero, "Pending reservation does not run");
Check(first.AllowsEntry(10, true, false) && !first.AllowsEntry(99, true, false) && !first.AllowsEntry(10, false, false), "Only roster may enter during synchronous start");
Check(Reserve() == null && Reserve(seq: 1) == null, "Duplicate slot and participant rejected");
Check(Reserve(instance: 2, leader: 12, ids: new[] { 12, 12 }) == null, "Duplicate roster rejected");
Check(Reserve(instance: 2, leader: 12, ids: new[] { 13 }) == null, "Leader must belong to roster");
Check(Reserve(instance: 2, leader: 12, ids: new[] { 12 }, level: 4, max: 3) == null, "Profile cap enforced");
var second = Reserve(instance: 2, leader: 12, ids: new[] { 12 }, level: 6);
Check(second != null && second.Tier.AffixCount == 2 && first.Id != second.Id, "Independent slots and configured tier");
var tickSnapshot = registry.Snapshot();
Check(tickSnapshot.Length == 2 && tickSnapshot.Contains(first) && tickSnapshot.Contains(second), "Tick snapshot includes both reserved slots");
int deductions = 0;
bool Consume() { deductions++; return true; }
Check(!first.TryActivate(id => id == 10, Consume) && deductions == 0, "Partial teleport never deducts key");
Check(!first.TryActivate(_ => true, () => false) && first.Run == null, "Missing key leaves reservation pending");
Check(first.TryActivate(_ => true, Consume) && deductions == 1 && first.Run != null, "Full roster activates exactly once");
Check(!first.TryActivate(_ => true, Consume) && deductions == 1, "Repeated activation cannot charge");
Check(first.AllowsEntry(11, false, true) && !first.AllowsEntry(11, false, false) && !first.AllowsEntry(99, true, true), "Active roster only; no external rejoin");
Check(registry.FindPlayer(11) == first && registry.FindPlayer(12) == second, "Participant membership is isolated");
Check(registry.Release(1, 0, first.Id) && first.Closed && registry.FindPlayer(10) == null, "Unload releases all participants");
var reused = Reserve();
Check(reused != null && reused.Id != first.Id && !registry.Release(1, 0, first.Id), "Stale run cannot release reused slot");
Check(tickSnapshot.Contains(first) && !tickSnapshot.Contains(reused) && registry.Snapshot().Contains(reused), "Tick snapshot stable across slot reuse");
Check(!first.TryActivate(_ => true, Consume), "Closed reservation cannot reactivate");
Check(!first.AllowsEntry(10, true, true), "Closed run denies admission");
registry.Clear();
Check(reused.Closed && second.Closed && registry.FindPlayer(12) == null && registry.Snapshot().Length == 0, "Shutdown clears all reservations");
Check(MythicRiftKeyPolicy.CanConsume(5, 5, 1, false, false, true), "Valid owned key");
Check(!MythicRiftKeyPolicy.CanConsume(5, 6, 1, false, false, true), "Wrong key");
Check(!MythicRiftKeyPolicy.CanConsume(5, 5, 0, false, false, true), "Empty stack");
Check(!MythicRiftKeyPolicy.CanConsume(5, 5, 1, true, false, true), "Locked key");
Check(!MythicRiftKeyPolicy.CanConsume(5, 5, 1, false, true, true), "Expired key");
Check(!MythicRiftKeyPolicy.CanConsume(5, 5, 1, false, false, false), "Foreign key");
Check(MythicRiftScaling.Scale(1000, 25) == 1250, "Rift health scaling");
Check(MythicRiftScaling.Scale(100, 180) == 280, "Rift attack scaling");
Check(MythicRiftScaling.Scale(int.MaxValue, 500) == int.MaxValue, "Scaling saturates instead of overflowing");
Check(MythicRiftScaling.Scale(0, 25) == 0 && MythicRiftScaling.Scale(-1, 25) == 0, "Nonpositive stats stay zero");
var population = Reserve();
var mobId = Guid.NewGuid(); var bossId = Guid.NewGuid();
Check(population != null && !population.ObjectivesReachable, "Empty population cannot satisfy objectives");
Check(population.RegisterSpawn(mobId, false) && !population.RegisterSpawn(mobId, true), "Spawn token cannot change category");
Check(!population.ObjectivesReachable && population.RegisterSpawn(bossId, true) && population.ObjectivesReachable, "Both objective pools required");
Check(!population.RecordPopulationKill(mobId, 10, Sec(1)), "Pending kill rejected");
Check(population.TryActivate(_ => true, () => true), "Population activates");
Check(!population.RegisterSpawn(Guid.NewGuid(), false), "Late respawns not registered");
Check(!population.RecordPopulationKill(Guid.NewGuid(), 10, Sec(1)), "Unregistered summon rejected");
Check(!population.RecordPopulationKill(mobId, 99, Sec(1)), "Outsider cannot credit");
Check(population.RecordPopulationKill(mobId, 10, Sec(2)) && !population.RecordPopulationKill(mobId, 11, Sec(3)), "Only one credit across party");
Check(population.RecordPopulationKill(bossId, 11, Sec(4)) && population.Run.Status == MythicRiftStatus.Completed &&
    population.NextKeyLevel == 4, "Both objectives complete and calculate next key");
Check(!population.RecordPopulationKill(bossId, 10, Sec(5)), "Completion immutable");
registry.Clear();
Check(MythicRiftProgression.EntryLevel(0, 30) == 1, "New character starts at one");
Check(MythicRiftProgression.EntryLevel(30, 10) == 10, "Current profile cap applies to entry");
Check(MythicRiftProgression.Unlock(1, 1, 4, 30) == 4, "Timed clear unlocks next level");
Check(MythicRiftProgression.Unlock(15, 1, 4, 30) == 15, "Lower clear cannot downgrade");
Check(MythicRiftProgression.Unlock(1, 9, 12, 10) == 10, "Unlock capped by profile");
Check(MythicRiftProgression.Unlock(30, 10, 10, 10) == 30, "Temporary profile cap does not erase earned unlocks");
Check(MythicRiftAffixes.ForCount(0) == MythicRiftAffix.None, "Zero affixes");
Check(MythicRiftAffixes.ForCount(1) == MythicRiftAffix.Fortified, "First affix");
Check(MythicRiftAffixes.ForCount(6) == (MythicRiftAffix)63, "All six affixes");
Check(MythicRiftAffixes.Has(MythicRiftAffixes.ForCount(2), MythicRiftAffix.Enraged) &&
    !MythicRiftAffixes.Has(MythicRiftAffixes.ForCount(2), MythicRiftAffix.Volcanic), "Cumulative affix order");
Check(MythicRiftAffixes.IsEnraged(30, 100) && !MythicRiftAffixes.IsEnraged(31, 100) &&
    !MythicRiftAffixes.IsEnraged(0, 100), "Enrage threshold and dead guard");
Check(MythicRiftAffixes.HasteDelay(1000) == 800 && MythicRiftAffixes.HasteDelay(210) == 200 &&
    MythicRiftAffixes.HasteDelay(100) == 100 && MythicRiftAffixes.HasteDelay(0) == 0, "Haste floor and disabled movement");
Check(MythicRiftAffixes.Percent(1000, 5) == 50 && MythicRiftAffixes.Percent(int.MaxValue, 12) == 257698037, "Percent math avoids overflow");
Check(MythicRiftRewards.Quantity(1, 1, 1) == 1, "Base chest reward");
Check(MythicRiftRewards.Quantity(1, 1, 5) == 1 && MythicRiftRewards.Quantity(1, 1, 6) == 2, "Reward band boundary");
Check(MythicRiftRewards.Quantity(1, 1, 30) == 6, "Maximum band reward");
Check(MythicRiftRewards.TokenQuantity(2, 30) == 60, "Tokens scale per level");
Check(MythicRiftRewards.StackCount(0, 0) == 0 && MythicRiftRewards.StackCount(101, 100) == 2, "Stack splitting");
Check(MythicRiftRewards.Fits(6, 1, 60, 100) && !MythicRiftRewards.Fits(51, 1, 0, 0), "Attachment bounds");
Check(!MythicRiftRewards.Fits(1, 0, 0, 0), "Invalid stack rejected");
Check(MythicRiftRewards.CanDeliver(43, 7, 50) && !MythicRiftRewards.CanDeliver(44, 7, 50), "Mailbox capacity exact boundary");
Check(!MythicRiftRewards.CanDeliver(0, 0, 50) && !MythicRiftRewards.CanDeliver(-1, 5, 50), "Reject empty and corrupt delivery");
var sunday = new DateTime(2026, 12, 6, 23, 59, 59, DateTimeKind.Utc);
var monday = sunday.AddSeconds(1);
Check(MythicRiftRanking.WeekStartUtc(sunday) == new DateTime(2026, 11, 30, 0, 0, 0, DateTimeKind.Utc), "Sunday belongs to previous UTC week");
Check(MythicRiftRanking.WeekStartUtc(monday) == monday, "Monday UTC opens next week");
Check(MythicRiftRanking.WeekStartUtc(new DateTime(2027, 1, 1, 0, 0, 0, DateTimeKind.Utc)) ==
    new DateTime(2026, 12, 28, 0, 0, 0, DateTimeKind.Utc), "Week crossing year boundary");
Check(MythicRiftRanking.Compare(20, 200, 3, 19, 100, 0) < 0, "Level outranks time");
Check(MythicRiftRanking.Compare(20, 100, 3, 20, 200, 0) < 0, "Effective time outranks deaths");
Check(MythicRiftRanking.Compare(20, 100, 1, 20, 100, 2) < 0 &&
    MythicRiftRanking.Compare(20, 100, 1, 20, 100, 1) == 0, "Death count resolves time tie");
Check(MythicRiftRanking.Award(1, 100, 50, 25) == 100 &&
    MythicRiftRanking.Award(2, 100, 50, 25) == 50 &&
    MythicRiftRanking.Award(3, 100, 50, 25) == 25 &&
    MythicRiftRanking.Award(4, 100, 50, 25) == 0, "Only top three get a prize");
Check(MythicRiftRanking.AwardId(monday, 1, false) == "weekly:20261207:1:solo" &&
    MythicRiftRanking.AwardId(monday, 1, true) != MythicRiftRanking.AwardId(monday, 1, false) &&
    MythicRiftRanking.AwardId(monday.AddDays(7), 1, false) != MythicRiftRanking.AwardId(monday, 1, false) &&
    MythicRiftRanking.AwardId(monday, 2, false) != MythicRiftRanking.AwardId(monday, 1, false), "Weekly payout key separates period, mode and profile");
Check(MythicRiftProgression.TrySelectLevel(8, 0, out int highest) && highest == 8, "Legacy entry chooses highest unlock");
Check(MythicRiftProgression.TrySelectLevel(8, 3, out int lower) && lower == 3, "Lower unlocked level allowed");
Check(!MythicRiftProgression.TrySelectLevel(8, 9, out _) &&
    !MythicRiftProgression.TrySelectLevel(8, -1, out _) &&
    !MythicRiftProgression.TrySelectLevel(31, 1, out _), "Forged level rejected");
Check(MythicRiftShopRules.ValidOffer(10, 5, 1, 100) &&
    MythicRiftShopRules.ValidOffer(1000000, 50, 30, 1), "Valid shop offer boundaries");
Check(!MythicRiftShopRules.ValidOffer(0, 1, 1, 1) &&
    !MythicRiftShopRules.ValidOffer(10, 51, 1, 1) &&
    !MythicRiftShopRules.ValidOffer(10, 1, 31, 1) &&
    !MythicRiftShopRules.ValidOffer(10, 1, 1, 0), "Reject free, oversized, invalid shop offers");
Check(MythicRiftShopRules.TryPlanPayment(new long[] { 4, 2, 20 }, 10, out var payment) &&
    payment.SequenceEqual(new long[] { 4, 2, 4 }), "Exact payment across stacks");
Check(!MythicRiftShopRules.TryPlanPayment(new long[] { 4, 5 }, 10, out var insufficient) &&
    insufficient.Length == 0, "Insufficient balance has no debit plan");
Check(!MythicRiftShopRules.TryPlanPayment(new long[] { 100, -1 }, 10, out _) &&
    !MythicRiftShopRules.TryPlanPayment(new long[] { 100 }, 0, out _), "Invalid stack or price rejected");
Check(MythicRiftShopRules.TryPlanPayment(new long[] { long.MaxValue, long.MaxValue }, 1000000, out var largeDebit) &&
    largeDebit.SequenceEqual(new long[] { 1000000, 0 }), "Debit plan does not overflow");
string shopNonce = "9876543210abcdef0123456789abcdef";
Check(MythicRiftShopRules.PurchaseId(shopNonce) == "shop:" + shopNonce &&
    MythicRiftShopRules.PurchaseId(shopNonce.ToUpperInvariant()) == "shop:" + shopNonce, "Canonical idempotency key");
Check(MythicRiftShopRules.PurchaseId("weekly:20261207:1:solo") == null &&
    MythicRiftShopRules.PurchaseId(new string('0', 32)) == null &&
    MythicRiftShopRules.PurchaseId(null) == null, "Reject foreign and empty purchase keys");
var chestWeights = new[] { 70, 20, 7, 2, 1 };
var chestRarities = new[] { 0, 1, 2, 3, 4 };
Check(MythicChestRules.TotalWeight(chestWeights, chestRarities, 0) == 100 &&
    MythicChestRules.TotalWeight(chestWeights, chestRarities, 3) == 3, "Normal and pity weight totals");
Check(MythicChestRules.Select(chestWeights, chestRarities, 0, 0) == 0 &&
    MythicChestRules.Select(chestWeights, chestRarities, 0, 69) == 0 &&
    MythicChestRules.Select(chestWeights, chestRarities, 0, 70) == 1 &&
    MythicChestRules.Select(chestWeights, chestRarities, 0, 99) == 4, "Weighted chest boundaries");
Check(MythicChestRules.Select(chestWeights, chestRarities, 3, 0) == 3 &&
    MythicChestRules.Select(chestWeights, chestRarities, 3, 2) == 4, "Pity excludes lower rarities");
Check(!MythicChestRules.IsGuaranteed(18, 20) && MythicChestRules.IsGuaranteed(19, 20) &&
    MythicChestRules.IsGuaranteed(0, 1) && !MythicChestRules.IsGuaranteed(10000, 0), "Pity exact opening boundary");
Check(MythicChestRules.NextMisses(18, 2, 3) == 19 &&
    MythicChestRules.NextMisses(19, 3, 3) == 0 &&
    MythicChestRules.NextMisses(19, 4, 3) == 0 &&
    MythicChestRules.NextMisses(int.MaxValue, 0, 3) == 10000, "Pity increment, reset and saturation");
Check(MythicChestRules.OpenId(shopNonce) == "chest:" + shopNonce &&
    MythicChestRules.OpenId(shopNonce) != MythicRiftShopRules.PurchaseId(shopNonce) &&
    MythicChestRules.OpenId(new string('0', 32)) == null, "Separate canonical chest receipt IDs");
try { MythicChestRules.TotalWeight(new[] { 0 }, new[] { 0 }, 0); throw new Exception("Invalid weight accepted"); }
catch (ArgumentException) { checks++; }
try { MythicChestRules.Select(chestWeights, chestRarities, 3, 3); throw new Exception("Invalid pity ticket accepted"); }
catch (ArgumentOutOfRangeException) { checks++; }
Console.WriteLine($"Passed {checks} Mythic Rift checks.");
