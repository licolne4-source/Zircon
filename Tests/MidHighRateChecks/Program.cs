using Server.Envir;
using Library;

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

var dropPolicy = new MidHighDropPolicy(300, 150, 200, 150, 20);
var goldPolicy = new MidHighGoldPolicy(200, 20);
foreach (var (boss, common, elite, category, multiplier) in
    new (bool, bool, bool, MidHighDropCategory, decimal)[]
    {
        (false, true, false, MidHighDropCategory.Normal, 3M),
        (false, false, false, MidHighDropCategory.Rare, 1.5M),
        (false, false, true, MidHighDropCategory.Rare, 1.5M),
        (true, true, false, MidHighDropCategory.Boss, 2M),
        (true, false, false, MidHighDropCategory.Boss, 2M),
        (true, false, true, MidHighDropCategory.BossChase, 1.5M)
    })
{
    var actual = MidHighDropPolicy.Classify(boss, common, elite);
    Equal((int)category, (int)actual, "drop category");
    Equal(multiplier, dropPolicy.Multiplier(actual), "category multiplier");
    Equal((long)(int.MaxValue / 100M * multiplier), dropPolicy.Chance(100, 1, actual, 0, 1), "category threshold");
}
Equal((long)(int.MaxValue / 100M * 3M * 1.2M), dropPolicy.Chance(100, 1, MidHighDropCategory.Normal, 250, 1), "drop bonus capped");
Equal((long)(int.MaxValue / 400M * 3M * 1.1M), dropPolicy.Chance(100, 4, MidHighDropCategory.Normal, 0, 1.1M), "group divisor and environment");
Equal(int.MaxValue, dropPolicy.Chance(2, 1, MidHighDropCategory.Normal, 20, 1), "chance capped");
Equal(0, dropPolicy.Chance(100, 1, MidHighDropCategory.Normal, -100, 1), "drop negative cap");
Equal(0, dropPolicy.Chance(0, 1, MidHighDropCategory.Normal, 0, 1), "invalid denominator");
Equal(0, dropPolicy.Chance(100, 0, MidHighDropCategory.Normal, 0, 1), "invalid player count");
Equal(0, dropPolicy.Chance(100, 1, MidHighDropCategory.Normal, 0, -1), "nonpositive environment");
Equal(1, MidHighDropPolicy.RollFailed(0, 0) ? 1 : 0, "zero threshold");
Equal(0, MidHighDropPolicy.RollFailed(int.MaxValue - 1, int.MaxValue) ? 1 : 0, "certain roll");
Equal(1, MidHighDropPolicy.RollFailed(10, 10) ? 1 : 0, "exclusive boundary");
Equal(0, MidHighDropPolicy.RollFailed(9, 10) ? 1 : 0, "successful boundary");
Equal(1, MidHighDropPolicy.UseProfile(100, false, false, false) ? 1 : 0, "ordinary row eligible");
Equal(0, MidHighDropPolicy.UseProfile(1, false, false, false) ? 1 : 0, "guaranteed row legacy");
Equal(0, MidHighDropPolicy.UseProfile(100, true, false, false) ? 1 : 0, "part-only legacy");
Equal(0, MidHighDropPolicy.UseProfile(100, false, true, false) ? 1 : 0, "event legacy");
Equal(0, MidHighDropPolicy.UseProfile(100, false, false, true) ? 1 : 0, "protected currency legacy");
Equal(2000, goldPolicy.Amount(1000, 1, 0, 0, 0), "gold amount x2");
Equal(600, goldPolicy.Amount(1000, 4, 500, 0, 0), "gold division and cap");
Equal(2640, goldPolicy.Amount(1000, 1, 0, 10, 20), "gold map and growth");
Equal(0, goldPolicy.Amount(1, 2, 0, 0, 0), "zero share");
Equal(0, goldPolicy.Amount(100, 1, -100, 0, 0), "gold negative cap");
Equal(0, goldPolicy.Amount(100, 0, 0, 0, 0), "invalid gold players");
Equal(long.MaxValue, goldPolicy.Amount(long.MaxValue, 1, 20, 0, 0), "gold saturation");
Reject(() => new MidHighDropPolicy(0, 150, 200, 150, 20), "invalid normal rate");
Reject(() => new MidHighDropPolicy(300, 150, 200, 10001, 20), "invalid boss chase rate");
Reject(() => new MidHighDropPolicy(300, 150, 200, 150, 101), "invalid drop cap");
Reject(() => new MidHighGoldPolicy(0, 20), "invalid gold rate");
Reject(() => new MidHighGoldPolicy(200, -1), "invalid gold cap");

var massacre = new MidHighMassacrePolicy(3);
Equal(1, MidHighMassacrePolicy.CanTrigger(false, true, -500) ? 1 : 0, "Massacre regular overkill");
Equal(0, MidHighMassacrePolicy.CanTrigger(true, true, -500) ? 1 : 0, "Massacre cannot chain itself");
Equal(0, MidHighMassacrePolicy.CanTrigger(false, false, -500) ? 1 : 0, "Massacre living source");
Equal(0, MidHighMassacrePolicy.CanTrigger(false, true, 0) ? 1 : 0, "Massacre no overkill");
Equal(150, MidHighMassacrePolicy.OverkillPower(-500, 30), "Massacre original overkill formula");
Equal(int.MaxValue, MidHighMassacrePolicy.OverkillPower(int.MinValue, 200), "Massacre overflow clamp");
Equal(0, MidHighMassacrePolicy.OverkillPower(-500, 0), "Massacre zero spell power");
Equal(1, MidHighMassacrePolicy.InRadius(11, 9, 10, 10) ? 1 : 0, "Massacre diagonal radius");
Equal(0, MidHighMassacrePolicy.InRadius(12, 10, 10, 10) ? 1 : 0, "Massacre outside wave");
Equal(0, MidHighMassacrePolicy.InRadius(int.MinValue, 0, int.MaxValue, 0) ? 1 : 0, "Massacre extreme coordinates");
Equal(3, massacre.LimitDistinct(new[] { 1, 1, 2, 3, 4 }).Count(), "Massacre unique cap");
Equal(6, massacre.LimitDistinct(new[] { 1, 1, 2, 3, 4 }).Sum(), "Massacre order preserved");
Reject(() => new MidHighMassacrePolicy(0), "Massacre invalid lower cap");
Reject(() => new MidHighMassacrePolicy(9), "Massacre invalid upper cap");

var skillDamage = new MidHighSkillDamagePolicy<TestSkill>("FireBall:110:85;Massacre:100:100");
Equal(2, skillDamage.Count, "skill count");
Equal(1100, skillDamage.Scale(1000, new[] { TestSkill.FireBall }, false), "skill PvE 110%");
Equal(850, skillDamage.Scale(1000, new[] { TestSkill.FireBall }, true), "skill PvP 85%");
Equal(1000, skillDamage.Scale(1000, new[] { TestSkill.Massacre }, false), "skill neutral");
Equal(1000, skillDamage.Scale(1000, new[] { TestSkill.FireBall, TestSkill.Massacre }, false), "composite attack untouched");
Equal(1000, skillDamage.Scale(1000, new[] { TestSkill.FireBall, TestSkill.FireBall }, false), "duplicate attack list untouched");
Equal(1000, skillDamage.Scale(1000, new[] { TestSkill.Other }, false), "unconfigured skill untouched");
Equal(1000, skillDamage.Scale(1000, Array.Empty<TestSkill>(), true), "basic attack untouched");
Equal(-5, skillDamage.Scale(-5, new[] { TestSkill.FireBall }, true), "negative power unchanged");
Equal(1, skillDamage.Scale(1, new[] { TestSkill.FireBall }, true), "positive hit floor");
Equal(int.MaxValue, skillDamage.Scale(int.MaxValue, new[] { TestSkill.FireBall }, false), "skill overflow");
Equal(0, new MidHighSkillDamagePolicy<TestSkill>("").Count, "empty configuration");
Reject(() => new MidHighSkillDamagePolicy<TestSkill>("FireBall:0:100"), "skill zero rate");
Reject(() => new MidHighSkillDamagePolicy<TestSkill>("FireBall:100:201"), "skill excessive rate");
Reject(() => new MidHighSkillDamagePolicy<TestSkill>("FireBall:100"), "skill incomplete rule");
Reject(() => new MidHighSkillDamagePolicy<TestSkill>("NoSuchSkill:100:100"), "unknown skill");
Reject(() => new MidHighSkillDamagePolicy<TestSkill>("None:100:100"), "none not a skill");
Reject(() => new MidHighSkillDamagePolicy<TestSkill>("1:100:100"), "numeric skill rejected");
Reject(() => new MidHighSkillDamagePolicy<TestSkill>("FireBall:100:100;fireball:110:100"), "duplicate skill rejected");
Reject(() => new MidHighSkillDamagePolicy<TestSkill>("FireBall:100:100;"), "empty rule rejected");

var forge = new MidHighForgePolicy(50_000, "Forge Shard", 1);
int[] forgeChances = { 100, 100, 90, 80, 70, 60, 45, 35, 25, 15 };
for (int rank = 0; rank < MidHighForgePolicy.MaxRank; rank++)
{
    int next = rank + 1;
    var quote = forge.Quote(rank, 0);
    Equal(next, quote.Rank, "Forge target rank");
    Equal(forgeChances[rank], quote.Chance, "Forge base chance");
    Equal(50_000L * next * next, quote.Gold, "Forge quadratic gold cost");
    Equal((next + 1) / 2, quote.MaterialCount, "Forge material tier");
    int failures = 0;
    while (true)
    {
        var attempt = forge.Resolve(rank, failures, 99); // force worst possible outcome
        if (attempt.Success)
        {
            Equal(next, attempt.Rank, "Forge guaranteed eventual advance");
            Equal(0, attempt.Failures, "Forge success resets pity");
            break;
        }
        Equal(rank, attempt.Rank, "Forge failure never lowers rank");
        Equal(failures + 1, attempt.Failures, "Forge failure advances pity");
        failures = attempt.Failures;
        if (failures > MidHighForgePolicy.MaxFailures) throw new Exception("Forge pity did not terminate");
    }
}
Equal(1, forge.Quote(0, 0).Rank, "Forge first upgrade");
Equal(100, forge.Quote(9, 9).Chance, "Forge final pity reaches certainty");
Equal(25, forge.Quote(9, 1).Chance, "Forge +10 pity step");
Equal(0, new MidHighForgePolicy(50_000, "", 1).Quote(0, 0).MaterialCount, "Forge gold-only mode");
Equal(0, MidHighForgePolicy.Bonus(100, 0), "Forge rank zero gives no bonus");
Equal(2, MidHighForgePolicy.Bonus(100, 1), "Forge rank 1");
Equal(20, MidHighForgePolicy.Bonus(100, 10), "Forge rank 10");
Equal(1, MidHighForgePolicy.Bonus(5, 10), "Forge base rounding");
Equal(0, MidHighForgePolicy.Bonus(4, 10), "Forge small stat remains unchanged");
Equal(0, MidHighForgePolicy.Bonus(-20, 10), "Forge no negative stat bonus");
Equal(429496729, MidHighForgePolicy.Bonus(int.MaxValue, 10), "Forge wide arithmetic");
Equal(0, MidHighForgePolicy.Bonus(100, 11), "Forge invalid rank no bonus");
Reject(() => forge.Quote(10, 0), "Forge max rank");
Reject(() => forge.Quote(-1, 0), "Forge invalid rank");
Reject(() => forge.Quote(0, 10), "Forge invalid pity");
Reject(() => forge.Resolve(0, 0, 100), "Forge invalid roll");
Reject(() => new MidHighForgePolicy(0, "", 1), "Forge invalid cost");
Reject(() => new MidHighForgePolicy(50_000, "Shard", 0), "Forge invalid material count");

// Rune slot compatibility, rank gates and contribution caps.
var runeTypes = Enum.GetValues<ForgeRuneType>().Where(x => x != ForgeRuneType.None).ToArray();
Equal(8, runeTypes.Length, "Forge rune catalog");
Equal(8, runeTypes.Select(ForgeRuneRules.Material).Distinct().Count(), "Forge exact unique material names");
foreach (var rune in runeTypes)
{
    int slot = ForgeRuneRules.Slot(rune), rank = ForgeRuneRules.RequiredRank(slot);
    Equal(0, ForgeRuneRules.CanInsert(rune, slot, rank - 1) ? 1 : 0, "Rune unlock gate");
    Equal(1, ForgeRuneRules.CanInsert(rune, slot, rank) ? 1 : 0, "Rune unlocked");
    Equal(1, ForgeRuneRules.CanInsert(rune, slot, 10) ? 1 : 0, "Rune replacement at +10");
    Equal(0, ForgeRuneRules.CanInsert(rune, slot, 11) ? 1 : 0, "Rune invalid rank");
    Equal(0, ForgeRuneRules.CanInsert(rune, slot % 3 + 1, 10) ? 1 : 0, "Rune incompatible slot");
    Equal(0, ForgeRuneRules.Total(rune, -1), "Rune negative count");
    Equal(ForgeRuneRules.Amount(rune), ForgeRuneRules.Total(rune, 1), "Rune single contribution");
    Equal(ForgeRuneRules.Cap(rune), ForgeRuneRules.Total(rune, int.MaxValue), "Rune cap and overflow");
}
Equal(0, ForgeRuneRules.CanInsert(ForgeRuneType.None, 1, 10) ? 1 : 0, "Empty rune not insertable");
Equal(0, ForgeRuneRules.CanInsert((ForgeRuneType)99, 1, 10) ? 1 : 0, "Unknown rune not insertable");
Equal(0, ForgeRuneRules.Total((ForgeRuneType)99, 10), "Unknown rune no contribution");
Equal(3, ForgeRuneRules.Total(ForgeRuneType.Blood, 10), "LifeSteal max +3%");
Equal(12, ForgeRuneRules.Total(ForgeRuneType.Precision, 10), "Accuracy max +12");
Equal(3, ForgeRuneRules.Total(ForgeRuneType.Evasion, 10), "Evasion max +3 stat");
Equal(150, ForgeRuneRules.Total(ForgeRuneType.Vitality, 10), "Vitality max +150 HP");

Console.WriteLine($"MidHighRate policy: {count} checks passed.");

enum TestSkill { None, FireBall, Massacre, Other }
