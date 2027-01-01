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

Console.WriteLine($"MidHighRate policy: {count} checks passed.");
