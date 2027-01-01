using Server.Envir;

int count = 0;
void Equal(decimal expected, decimal actual, string name)
{
    if (expected != actual)
        throw new Exception($"{name}: expected {expected}, got {actual}");
    count++;
}
void Reject(Action action, string name)
{
    try { action(); }
    catch (ArgumentException) { count++; return; }
    throw new Exception($"{name}: invalid configuration was accepted");
}

int[] bands = { 2000, 1200, 800, 500, 300, 200, 150 };
var policy = new MidHighRatePolicy(bands, 50, 300);
foreach (var (level, multiplier) in new (int, decimal)[]
{
    (1, 20M), (20, 20M), (21, 12M), (40, 12M),
    (41, 8M), (55, 8M), (56, 5M), (65, 5M),
    (66, 3M), (75, 3M), (76, 2M), (85, 2M),
    (86, 1.5M), (100, 1.5M), (101, 1.5M)
})
    Equal(multiplier, policy.GetLevelMultiplier(level), $"band level {level}");

Equal(1M, MidHighRatePolicy.GetMonsterLevelMultiplier(50, 40), "difference 10");
Equal(0.5M, MidHighRatePolicy.GetMonsterLevelMultiplier(50, 39), "difference 11");
Equal(0.5M, MidHighRatePolicy.GetMonsterLevelMultiplier(50, 30), "difference 20");
Equal(0.1M, MidHighRatePolicy.GetMonsterLevelMultiplier(50, 29), "difference 21");
Equal(1M, MidHighRatePolicy.GetMonsterLevelMultiplier(35, 65), "higher level monster");

var award = policy.Calculate(1000M, 35, 35, 0, 0);
Equal(12000M, award.PlayerExperience, "base monster share");
Equal(300M, award.WeaponExperience, "weapon x3 independently of player band");
Equal(18000M, policy.Calculate(1000M, 35, 35, 200, 0).PlayerExperience, "bonus cap");
Equal(9000M, policy.Calculate(1000M, 35, 35, -25, 0).PlayerExperience, "negative bonus");
Equal(0M, policy.Calculate(1000M, 35, 35, -150, 0).PlayerExperience, "negative cap");
Equal(6000M, policy.Calculate(1000M, 35, 35, 0, 1).PlayerExperience, "rebirth");
Equal(150M, policy.Calculate(1000M, 35, 35, 0, 1).WeaponExperience, "weapon rebirth");
Equal(2500M, policy.Calculate(1000M, 65, 50, 0, 0).PlayerExperience, "low monster penalty");
Equal(150M, policy.Calculate(1000M, 65, 50, 0, 0).WeaponExperience, "weapon penalty");
Equal(0M, policy.Calculate(0M, 35, 35, 0, 0).PlayerExperience, "zero share");

bands[0] = 100;
Equal(20M, policy.GetLevelMultiplier(1), "configuration snapshot");
Reject(() => new MidHighRatePolicy(new[] { 2000 }, 50, 300), "wrong number of bands");
Reject(() => new MidHighRatePolicy(new[] { 0, 1200, 800, 500, 300, 200, 150 }, 50, 300), "zero rate");
Reject(() => new MidHighRatePolicy(bands, 101, 300), "invalid bonus cap");
Reject(() => new MidHighRatePolicy(bands, 50, 10001), "invalid weapon rate");
Reject(() => policy.Calculate(-1, 35, 35, 0, 0), "negative share");
Reject(() => policy.Calculate(1, 35, 35, 0, -1), "negative rebirth");

var party = new MidHighPartyPolicy(12, 30, 90, 6);
foreach (var (members, pool) in new (int, decimal)[]
{
    (0, 0M), (1, 1M), (2, 1.8M), (3, 2.7M), (4, 3.6M),
    (5, 4.5M), (6, 5.4M), (7, 5.4M), (8, 5.4M)
})
    Equal(pool, party.GetPoolMultiplier(members), $"party pool {members}");
Equal(1000M, party.GetMemberShare(1000M, 1), "one active member");
Equal(900M, party.GetMemberShare(1000M, 2), "two active members");
Equal(900M, party.GetMemberShare(1000M, 6), "six active members");
Equal(675M, party.GetMemberShare(1000M, 8), "eight active members capped");
Equal(0M, party.GetMemberShare(1000M, 0), "zero active members");
Equal(0M, party.GetMemberShare(0M, 2), "zero base EXP");
var now = new DateTime(2027, 1, 1, 12, 0, 0, DateTimeKind.Utc);
Equal(1M, party.IsRecent(now, now) ? 1M : 0M, "active now");
Equal(1M, party.IsRecent(now, now.AddSeconds(-30)) ? 1M : 0M, "activity boundary");
Equal(0M, party.IsRecent(now, now.AddSeconds(-30).AddTicks(-1)) ? 1M : 0M, "expired activity");
Equal(0M, party.IsRecent(now, DateTime.MinValue) ? 1M : 0M, "never active");
Equal(0M, party.IsRecent(now, now.AddTicks(1)) ? 1M : 0M, "future timestamp");
Reject(() => new MidHighPartyPolicy(0, 30, 90, 6), "invalid range");
Reject(() => new MidHighPartyPolicy(12, 121, 90, 6), "invalid activity window");
Reject(() => new MidHighPartyPolicy(12, 30, 101, 6), "invalid group rate");
Reject(() => new MidHighPartyPolicy(12, 30, 90, 1), "invalid max members");

var progression = new MidHighProgressionPolicy(200, 500, 300, 300);
Equal(2000M, progression.GetQuestExperience(1000M, 0), "quest x2");
Equal(1000M, progression.GetQuestExperience(1000M, 1), "quest rebirth");
Equal(0M, progression.GetQuestExperience(0M, 0), "no quest EXP");
Equal(0M, new MidHighProgressionPolicy(null, 500, 300, 300).GetQuestExperience(1000, 0), "quest disabled");
Equal(15M, MidHighProgressionPolicy.Scale(3, progression.SkillPercent.Value), "skill x5");
Equal(30M, MidHighProgressionPolicy.Scale(10, progression.CraftingPercent.Value), "craft x3");
Equal(3M, MidHighProgressionPolicy.Scale(1, progression.CompanionPercent.Value), "companion x3");
Equal(15M, MidHighProgressionPolicy.Scale(5, progression.CompanionPercent.Value), "companion catch-up x3");
Equal(0M, MidHighProgressionPolicy.Scale(-1, 300), "invalid negative input");
Equal(long.MaxValue, MidHighProgressionPolicy.Scale(long.MaxValue, 300), "saturated rate");
Equal(long.MaxValue, MidHighProgressionPolicy.AddSaturated(long.MaxValue - 1, 10), "saturated long");
Equal(int.MaxValue, MidHighProgressionPolicy.AddSaturated(int.MaxValue - 1, 10), "saturated int");
Equal(13M, MidHighProgressionPolicy.AddSaturated(10, 3), "normal integer add");
Reject(() => new MidHighProgressionPolicy(0, null, null, null), "quest zero rate");
Reject(() => new MidHighProgressionPolicy(null, 10001, null, null), "skill excessive rate");
Reject(() => new MidHighProgressionPolicy(null, null, -1, null), "craft negative rate");
Reject(() => new MidHighProgressionPolicy(null, null, null, 0), "companion zero rate");

Console.WriteLine($"MidHighRate policy: {count} checks passed.");
