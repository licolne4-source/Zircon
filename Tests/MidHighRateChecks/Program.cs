using Server.Envir;
using Library;
using System.Drawing;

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

// Boss opt-in map/type, phase boundaries, power, reward idempotence and bounded pursuit.
var bossPolicy = new MidHighBossPolicy("Regional Test|MapA|Regional||0;Elite Test|MapB|Elite|Boss Crest|20;Raid Test|MapC|Raid|Boss Seal|35");
Equal(3, bossPolicy.Count, "Boss rule count");
Equal(0, new MidHighBossPolicy("").Count, "Empty Boss rules activate no bosses");
var regionalBoss = bossPolicy.Find("regional test", "mapa");
var eliteBoss = bossPolicy.Find("Elite Test", "MapB");
var raidBoss = bossPolicy.Find("Raid Test", "MapC");
Equal(0, bossPolicy.Find("Elite Test", "MapA") == null ? 0 : 1, "Boss exact map");
Equal(0, bossPolicy.Find("Normal mob", "MapA") == null ? 0 : 1, "Boss explicit name");
Equal(100, regionalBoss.HealthPercent, "Regional HP");
Equal(125, eliteBoss.HealthPercent, "Elite HP");
Equal(150, raidBoss.HealthPercent, "Raid HP");
Equal(100, regionalBoss.PowerPercent(1), "Regional phase 1");
Equal(105, regionalBoss.PowerPercent(2), "Regional phase 2");
Equal(110, regionalBoss.PowerPercent(3), "Regional phase 3");
Equal(105, eliteBoss.PowerPercent(1), "Elite phase 1");
Equal(115, eliteBoss.PowerPercent(2), "Elite phase 2");
Equal(125, eliteBoss.PowerPercent(3), "Elite phase 3");
Equal(110, raidBoss.PowerPercent(1), "Raid phase 1");
Equal(125, raidBoss.PowerPercent(2), "Raid phase 2");
Equal(140, raidBoss.PowerPercent(3), "Raid phase 3");
Equal(1, MidHighBossRule.HealthPhase(71, 100), "Phase above 70%");
Equal(2, MidHighBossRule.HealthPhase(70, 100), "Phase 70%");
Equal(2, MidHighBossRule.HealthPhase(36, 100), "Phase above 35%");
Equal(3, MidHighBossRule.HealthPhase(35, 100), "Phase 35%");
Equal(3, MidHighBossRule.HealthPhase(1, int.MaxValue), "Phase wide arithmetic");
Equal(1, MidHighBossRule.HealthPhase(0, 100), "Dead no phase");
Equal(1, MidHighBossRule.HealthPhase(1, 0), "Invalid HP no phase");
Equal(1500, MidHighBossRule.Scale(1000, 150), "Boss scale HP");
Equal(140, MidHighBossRule.Scale(100, 140), "Boss scale power");
Equal(1, MidHighBossRule.Scale(1, 105), "Boss positive floor");
Equal(0, MidHighBossRule.Scale(0, 140), "Zero unchanged");
Equal(int.MaxValue, MidHighBossRule.Scale(int.MaxValue, 150), "Boss wide power");
Equal(20, Enumerable.Range(0, 100).Count(eliteBoss.RewardRoll), "Boss exact 20% roll");
Equal(0, Enumerable.Range(0, 100).Count(regionalBoss.RewardRoll), "Boss no reward");
Equal(0, eliteBoss.RewardRoll(-1) ? 1 : 0, "Invalid reward roll lower");
Equal(0, eliteBoss.RewardRoll(100) ? 1 : 0, "Invalid reward roll upper");
bool attemptedBossReward = false;
Equal(1, MidHighBossRule.TakeRewardAttempt(ref attemptedBossReward) ? 1 : 0, "First boss reward attempt");
Equal(0, MidHighBossRule.TakeRewardAttempt(ref attemptedBossReward) ? 1 : 0, "No repeated boss reward");
Reject(() => new MidHighBossPolicy("Boss|Map|Invalid||0"), "Invalid boss tier");
Reject(() => new MidHighBossPolicy("Boss|Map|1||0"), "Numeric boss tier rejected");
Reject(() => new MidHighBossPolicy("Boss|Map|Elite|Stone|101"), "Invalid boss chance");
Reject(() => new MidHighBossPolicy("Boss|Map|Elite||1"), "Missing reward material");
Reject(() => new MidHighBossPolicy("Boss|Map|Elite|Stone|0"), "Reward probability mismatch");
Reject(() => new MidHighBossPolicy("Boss|Map|Elite||0;boss|map|Raid||0"), "Duplicate boss map");
Reject(() => new MidHighBossPolicy("Boss|Map|Elite||0;"), "Empty trailing boss rule");
Reject(() => new MidHighBossPolicy("Boss||Elite||0"), "Empty map");
Point start = new Point(1, 3), target = new Point(5, 3);
bool Passable(Point point) => point.X >= 0 && point.X <= 6 && point.Y >= 0 && point.Y <= 6 &&
    !(point.X == 3 && point.Y >= 1 && point.Y <= 5); // wall, opening at top/bottom
var pursuit = MidHighBossPursuit.FindPath(start, target, Passable);
Equal(1, pursuit != null && pursuit.Count > 0 ? 1 : 0, "Boss detour around wall");
Point previousStep = start;
foreach (Point step in pursuit)
{
    Equal(1, MidHighBossPursuit.Distance(previousStep, step), "Boss legal adjacent step");
    Equal(1, Passable(step) ? 1 : 0, "Boss avoids wall");
    previousStep = step;
}
Equal(1, MidHighBossPursuit.Distance(previousStep, target), "Boss path ends beside target");
Equal(0, MidHighBossPursuit.FindPath(start, target, p => p.X < 3) == null ? 0 : 1, "Unreachable no teleport");
Equal(0, MidHighBossPursuit.FindPath(start, new Point(100, 100), _ => true) == null ? 0 : 1, "Boss search radius");
Equal(0, MidHighBossPursuit.FindPath(start, new Point(2, 3), _ => true) == null ? 0 : 1, "Already adjacent");
var traversed = new HashSet<Point>();
MidHighBossPursuit.FindPath(new Point(0, 0), new Point(12, 12), p => { traversed.Add(p); return true; });
Equal(1, traversed.Count <= MidHighBossPursuit.MaxVisited ? 1 : 0, "Pursuit search bounded");

var mechanics = new MidHighBossMechanicPolicy("Boss|Map|GroundStrike,Barrier,Adds|Guardian;Other|Map|Barrier|");
Equal(2, mechanics.Count, "Boss mechanic profiles");
var mechanicRule = mechanics.Find("boss", "MAP");
Equal(1, mechanicRule.Has(MidHighBossMechanic.GroundStrike) ? 1 : 0, "Ground strike opt-in");
Equal(1, mechanicRule.Has(MidHighBossMechanic.Adds) ? 1 : 0, "Adds opt-in");
Equal(0, mechanics.Find("Other", "Map").Has(MidHighBossMechanic.Adds) ? 1 : 0, "Per boss mechanics");
Equal(0, mechanics.Find("Boss", "OtherMap") == null ? 0 : 1, "Mechanics exact map");
Equal(0, new MidHighBossMechanicPolicy("").Count, "Empty mechanics profile");
Reject(() => new MidHighBossMechanicPolicy("Boss|Map|Adds|"), "Missing helper");
Reject(() => new MidHighBossMechanicPolicy("Boss|Map|Barrier|Guardian"), "Unexpected helper");
Reject(() => new MidHighBossMechanicPolicy("Boss|Map|GroundStrike,GroundStrike|"), "Duplicate mechanic");
Reject(() => new MidHighBossMechanicPolicy("Boss|Map|3|"), "Numeric mechanics rejected");
Reject(() => new MidHighBossMechanicPolicy("Boss|Map|Unknown|"), "Unknown mechanic rejected");
Reject(() => new MidHighBossMechanicPolicy("Boss|Map|Barrier|;boss|map|Adds|Guardian"), "Duplicate mechanic boss map");
Reject(() => new MidHighBossMechanicPolicy("Boss|Map||"), "Empty mechanic rejected");
foreach (var (tier, rawDamage, cooldown, helpers) in new (MidHighBossTier, int, int, int)[]
{
    (MidHighBossTier.Regional, 80, 18, 2),
    (MidHighBossTier.Elite, 120, 16, 3),
    (MidHighBossTier.Raid, 160, 14, 4)
})
{
    Equal(rawDamage, MidHighBossMechanicPolicy.GroundPower(1000, tier), "Ground power per player HP " + tier);
    Equal(cooldown, MidHighBossMechanicPolicy.CooldownSeconds(tier), "Ground cooldown " + tier);
    Equal(helpers, MidHighBossMechanicPolicy.HelperCount(tier), "Bounded helper wave " + tier);
}
Equal(0, MidHighBossMechanicPolicy.GroundPower(0, MidHighBossTier.Raid), "Zero HP");
Equal((long)int.MaxValue * 16 / 100, MidHighBossMechanicPolicy.GroundPower(int.MaxValue, MidHighBossTier.Raid), "Ground overflow");
Equal(60, MidHighBossMechanicPolicy.BarrierDamage(100), "40% reduction");
Equal(1, MidHighBossMechanicPolicy.BarrierDamage(1), "Barrier never makes positive hit zero");
Equal(0, MidHighBossMechanicPolicy.BarrierDamage(0), "Barrier no new damage");
var center = new Point(50, 50);
Equal(9, Enumerable.Range(-2, 5).SelectMany(x => Enumerable.Range(-2, 5)
    .Select(y => new Point(center.X + x, center.Y + y))).Count(x => MidHighBossMechanicPolicy.IsMarked(center, x)), "3x3 fixed strike");
Equal(0, MidHighBossMechanicPolicy.IsMarked(center, new Point(52, 50)) ? 1 : 0, "Outside hazard");
var cast = new DateTime(2026, 12, 31);
var impact = cast.AddMilliseconds(MidHighBossMechanicPolicy.WarningMilliseconds);
Equal(0, MidHighBossMechanicPolicy.CanResolve(impact.AddMilliseconds(-1), impact) ? 1 : 0, "No early strike");
Equal(1, MidHighBossMechanicPolicy.CanResolve(impact, impact) ? 1 : 0, "Strike on due");
Equal(1, MidHighBossMechanicPolicy.CanResolve(impact.AddMilliseconds(500), impact) ? 1 : 0, "Late tolerance");
Equal(0, MidHighBossMechanicPolicy.CanResolve(impact.AddMilliseconds(501), impact) ? 1 : 0, "Expired warning cancelled");
bool barrierUsed = false;
Equal(0, MidHighBossMechanicPolicy.TakePhaseAction(ref barrierUsed, 1, 2) ? 1 : 0, "No early barrier");
Equal(1, MidHighBossMechanicPolicy.TakePhaseAction(ref barrierUsed, 2, 2) ? 1 : 0, "First phase barrier");
Equal(0, MidHighBossMechanicPolicy.TakePhaseAction(ref barrierUsed, 3, 2) ? 1 : 0, "No repeated barrier after phase");
bool waveUsed = false;
Equal(0, MidHighBossMechanicPolicy.TakePhaseAction(ref waveUsed, 2, 3) ? 1 : 0, "No early adds");
Equal(1, MidHighBossMechanicPolicy.TakePhaseAction(ref waveUsed, 3, 3) ? 1 : 0, "First adds");
Equal(0, MidHighBossMechanicPolicy.TakePhaseAction(ref waveUsed, 3, 3) ? 1 : 0, "No repeated adds");

var hunts = new MidHighHuntContractPolicy("low-b|MapB|MobB|20|40|100|75000;low-a|MapA|MobA|20|40|75|50000;high|MapC|Boss|75|100|2|300000");
Equal(3, hunts.Count, "Hunt contract rule count");
int huntDay = MidHighHuntContractPolicy.UtcDay(new DateTime(2027, 1, 2, 0, 0, 0, DateTimeKind.Utc));
int huntNextDay = MidHighHuntContractPolicy.UtcDay(new DateTime(2027, 1, 3, 0, 0, 0, DateTimeKind.Utc));
Equal(huntDay + 1, huntNextDay, "UTC reset day");
Equal(huntDay, MidHighHuntContractPolicy.UtcDay(new DateTime(2027, 1, 2, 23, 59, 59, DateTimeKind.Utc)), "Same UTC date all day");
var todayHunt = hunts.Offer(huntDay, 25);
Equal(1, todayHunt != null && todayHunt.Id.StartsWith("low") ? 1 : 0, "Level-filtered offer");
Equal(0, hunts.Offer(huntNextDay, 25).Id == todayHunt.Id ? 1 : 0, "Rotates on next day");
var reorderedHunts = new MidHighHuntContractPolicy("high|MapC|Boss|75|100|2|300000;low-a|MapA|MobA|20|40|75|50000;low-b|MapB|MobB|20|40|100|75000");
Equal(1, reorderedHunts.Offer(huntDay, 25).Key == todayHunt.Key ? 1 : 0, "Stable order independent of config ordering");
Equal(1, hunts.Offer(huntDay, 75).Id == "high" ? 1 : 0, "Higher level contract");
Equal(0, hunts.Offer(huntDay, 41) == null ? 0 : 1, "No level eligible contract");
Equal(1, hunts.FindAccepted(todayHunt.Key) == todayHunt ? 1 : 0, "Exact accepted snapshot");
Equal(0, new MidHighHuntContractPolicy("low-a|MapA|MobA|20|40|75|100000;low-b|MapB|MobB|20|40|100|100000").FindAccepted(todayHunt.Key) == null ? 0 : 1, "Changed reward cannot mutate accepted contract");
Equal(1, todayHunt.Matches(todayHunt.MapFileName.ToLowerInvariant(), todayHunt.MonsterName) ? 1 : 0, "Exact map/mob match case-insensitive");
Equal(0, todayHunt.Matches("OtherMap", todayHunt.MonsterName) ? 1 : 0, "Wrong map");
Equal(0, todayHunt.Matches(todayHunt.MapFileName, "OtherMob") ? 1 : 0, "Wrong monster");
Equal(1, MidHighHuntContractPolicy.CanAccept(huntDay, 0) ? 1 : 0, "New account can accept");
Equal(0, MidHighHuntContractPolicy.CanAccept(huntDay, huntDay) ? 1 : 0, "Cannot reroll on same day");
Equal(1, MidHighHuntContractPolicy.CanAccept(huntNextDay, huntDay) ? 1 : 0, "Reset next day");
Equal(0, MidHighHuntContractPolicy.CanAccept(huntDay, huntNextDay) ? 1 : 0, "Clock rollback blocked");
Equal(1, MidHighHuntContractPolicy.CanProgress(huntDay, huntDay, 7, 7, false, 0, 75) ? 1 : 0, "Progress on bound character");
Equal(0, MidHighHuntContractPolicy.CanProgress(huntDay, huntDay, 8, 7, false, 0, 75) ? 1 : 0, "Alt cannot progress");
Equal(0, MidHighHuntContractPolicy.CanProgress(huntNextDay, huntDay, 7, 7, false, 0, 75) ? 1 : 0, "Expired hunt");
Equal(0, MidHighHuntContractPolicy.CanProgress(huntDay, huntDay, 7, 7, false, 75, 75) ? 1 : 0, "No overcount");
Equal(0, MidHighHuntContractPolicy.CanClaim(huntDay, huntDay, 7, 7, false, 74, 75) ? 1 : 0, "No premature reward");
Equal(1, MidHighHuntContractPolicy.CanClaim(huntDay, huntDay, 7, 7, false, 75, 75) ? 1 : 0, "Completed hunt can claim");
Equal(0, MidHighHuntContractPolicy.CanClaim(huntDay, huntDay, 7, 7, true, 75, 75) ? 1 : 0, "Replay denied");
Equal(0, MidHighHuntContractPolicy.CanClaim(huntDay, huntDay, 8, 7, false, 75, 75) ? 1 : 0, "Alt claim denied");
Equal(0, MidHighHuntContractPolicy.CanClaim(huntNextDay, huntDay, 7, 7, false, 75, 75) ? 1 : 0, "Expired reward denied");
Equal(0, MidHighHuntContractPolicy.CanClaim(huntDay, huntDay, 7, 7, false, 76, 75) ? 1 : 0, "Corrupt overcount blocked");
Equal(1, MidHighHuntContractPolicy.LevelAllowed(60, 40) ? 1 : 0, "Level difference 20");
Equal(0, MidHighHuntContractPolicy.LevelAllowed(61, 40) ? 1 : 0, "Overlevel excluded");
Equal(1, MidHighHuntContractPolicy.CanCreditGold(long.MaxValue - 50, 50) ? 1 : 0, "Gold exactly fits");
Equal(0, MidHighHuntContractPolicy.CanCreditGold(long.MaxValue - 49, 50) ? 1 : 0, "Gold overflow denied");
Equal(0, MidHighHuntContractPolicy.CanCreditGold(-1, 50) ? 1 : 0, "Negative balance denied");
Equal(0, new MidHighHuntContractPolicy("").Count, "Empty hunt config");
Reject(() => new MidHighHuntContractPolicy("a|Map|Mob|1|40|0|50000"), "Zero kills");
Reject(() => new MidHighHuntContractPolicy("a|Map|Mob|1|40|1001|50000"), "Unbounded kills");
Reject(() => new MidHighHuntContractPolicy("a|Map|Mob|40|20|50|50000"), "Invalid level range");
Reject(() => new MidHighHuntContractPolicy("a|Map|Mob|1|100|50|1000001"), "Excess reward");
Reject(() => new MidHighHuntContractPolicy("a|Map|Mob|1|40|50|50000;A|MapB|MobB|1|40|50|50000"), "Duplicate hunt ID");
Reject(() => new MidHighHuntContractPolicy("a||Mob|1|40|50|50000"), "Missing map");
Reject(() => new MidHighHuntContractPolicy("a|Map|Mob|1|40|50|-1"), "Negative reward");

var deLevelPolicy = new MidHighDeLevelPolicy(40, 10, 72, 50000);
Equal(1, deLevelPolicy.TryQuote(70, 5, 40, out int deLevelTarget, out long deLevelCost) ? 1 : 0, "Valid DeLevel quote");
Equal(65, deLevelTarget, "Target level");
Equal(250000, deLevelCost, "Gold cost per surrendered level");
Equal(1, deLevelPolicy.TryQuote(50, 10, 40, out _, out _) ? 1 : 0, "Floor inclusive");
Equal(0, deLevelPolicy.TryQuote(49, 10, 40, out _, out _) ? 1 : 0, "Cannot cross configured floor");
Equal(0, deLevelPolicy.TryQuote(80, 11, 40, out _, out _) ? 1 : 0, "Cannot reduce above configured cap");
Equal(0, deLevelPolicy.TryQuote(80, 5, 76, out _, out _) ? 1 : 0, "Cannot cross learned skill floor");
Equal(0, deLevelPolicy.TryQuote(80, 0, 40, out _, out _) ? 1 : 0, "No zero delta");
Equal(0, deLevelPolicy.TryQuote(80, int.MinValue, 40, out _, out _) ? 1 : 0, "No negative or overflow delta");
Equal(0, deLevelPolicy.TryQuote(101, 5, 40, out _, out _) ? 1 : 0, "No unsupported level");
Equal(20, MidHighDeLevelPolicy.SkillFloor(0, 20, 40, 60), "Untrained magic minimum");
Equal(20, MidHighDeLevelPolicy.SkillFloor(1, 20, 40, 60), "Rank one minimum");
Equal(40, MidHighDeLevelPolicy.SkillFloor(2, 20, 40, 60), "Rank two minimum");
Equal(60, MidHighDeLevelPolicy.SkillFloor(3, 20, 40, 60), "Rank three minimum");
Equal(60, MidHighDeLevelPolicy.SkillFloor(6, 20, 40, 60), "Extended rank conservative floor");
Equal(0, MidHighDeLevelPolicy.HermitFloor(0), "No spent Hermit points");
Equal(54, MidHighDeLevelPolicy.HermitFloor(15), "Hermit spent points floor");
Equal(int.MaxValue, MidHighDeLevelPolicy.HermitFloor(int.MaxValue), "Hermit overflow blocked");
var deLevelNow = new DateTime(2027, 1, 2, 0, 0, 0, DateTimeKind.Utc);
Equal(0, deLevelPolicy.CooldownSeconds(deLevelNow, DateTime.MinValue), "No previous DeLevel");
Equal(72 * 3600, deLevelPolicy.CooldownSeconds(deLevelNow, deLevelNow), "72 hour cooldown");
Equal(1, deLevelPolicy.CooldownSeconds(deLevelNow, deLevelNow.AddHours(-72).AddSeconds(1)), "Cooldown last second");
Equal(0, deLevelPolicy.CooldownSeconds(deLevelNow, deLevelNow.AddHours(-72)), "Cooldown expires");
Equal(73 * 3600, deLevelPolicy.CooldownSeconds(deLevelNow, deLevelNow.AddHours(1)), "Clock rollback extends cooldown");
Equal(1, MidHighDeLevelPolicy.BlocksExperience(true, true, 1M) ? 1 : 0, "Positive EXP lock");
Equal(0, MidHighDeLevelPolicy.BlocksExperience(false, true, 1M) ? 1 : 0, "Feature OFF ignores saved lock");
Equal(0, MidHighDeLevelPolicy.BlocksExperience(true, false, 1M) ? 1 : 0, "Unlocked");
Equal(0, MidHighDeLevelPolicy.BlocksExperience(true, true, -1M) ? 1 : 0, "EXP losses retained");
Equal(0, MidHighDeLevelPolicy.BlocksExperience(true, true, 0M) ? 1 : 0, "Zero gain unchanged");
Equal(int.MaxValue, MidHighDeLevelPolicy.AddCounter(int.MaxValue, 10), "History counter saturates");
Reject(() => new MidHighDeLevelPolicy(1, 10, 72, 50000), "Unsafe minimum");
Reject(() => new MidHighDeLevelPolicy(40, 21, 72, 50000), "Unsafe maximum delta");
Reject(() => new MidHighDeLevelPolicy(40, 10, 0, 50000), "Missing cooldown");
Reject(() => new MidHighDeLevelPolicy(40, 10, 72, -1), "Negative cost");

var masteryPolicy = new MidHighMasteryPolicy(60, 200, 300, 72, 2, 1, 2, 2, 1);
var masteryNow = new DateTime(2027, 1, 2, 0, 0, 0, DateTimeKind.Utc);
Equal(2000, masteryPolicy.Goal, "Mastery lifetime credit goal");
Equal(0, masteryPolicy.LevelAllowed(59, 59) ? 1 : 0, "Level gate");
Equal(1, masteryPolicy.LevelAllowed(60, 45) ? 1 : 0, "Level gap 15 inclusive");
Equal(0, masteryPolicy.LevelAllowed(60, 44) ? 1 : 0, "Level gap 16 rejected");
Equal(1, MidHighMasteryPolicy.ReadCredits(0, out int masteryTotal, out _, out _) ? 1 : 0, "Old DB credit default");
Equal(0, masteryTotal, "Old DB total");
Equal(0, MidHighMasteryPolicy.ReadCredits(-1, out _, out _, out _) ? 1 : 0, "Corrupt credit rejected");
Equal(0, MidHighMasteryPolicy.ReadCredits(long.MaxValue, out _, out _, out _) ? 1 : 0, "Credit overflow rejected");
long masteryProgress = 0;
for (int i = 0; i < 299; i++)
{
    if (!masteryPolicy.TryCredit(masteryProgress, masteryNow, false, out masteryProgress))
        throw new Exception("Mastery natural kill failed");
}
Equal(299, masteryPolicy.UsedToday(masteryProgress, masteryNow), "Daily credits");
Equal(1, masteryPolicy.TryCredit(masteryProgress, masteryNow, true, out masteryProgress) ? 1 : 0, "Boss clipped to daily remaining");
MidHighMasteryPolicy.ReadCredits(masteryProgress, out masteryTotal, out _, out _);
Equal(300, masteryTotal, "Daily cap exact");
Equal(1, masteryPolicy.Earned(masteryTotal), "One point earned");
Equal(0, masteryPolicy.TryCredit(masteryProgress, masteryNow, false, out _) ? 1 : 0, "Daily cap enforced");
Equal(0, masteryPolicy.TryCredit(masteryProgress, masteryNow.AddDays(-1), true, out _) ? 1 : 0, "Clock rollback blocked");
Equal(1, masteryPolicy.TryCredit(masteryProgress, masteryNow.AddDays(1), true, out masteryProgress) ? 1 : 0, "New UTC day");
Equal(5, masteryPolicy.UsedToday(masteryProgress, masteryNow.AddDays(1)), "Boss five credits");
MidHighMasteryPolicy.ReadCredits(masteryProgress, out masteryTotal, out _, out _);
Equal(305, masteryTotal, "Lifetime retained");
for (int day = 2; day <= 8; day++)
    for (int i = 0; i < 60; i++) masteryPolicy.TryCredit(masteryProgress, masteryNow.AddDays(day), true, out masteryProgress);
MidHighMasteryPolicy.ReadCredits(masteryProgress, out masteryTotal, out _, out _);
Equal(2000, masteryTotal, "Lifetime goal exact");
Equal(10, masteryPolicy.Earned(masteryTotal), "Point budget cap");
Equal(0, masteryPolicy.TryCredit(masteryProgress, masteryNow.AddDays(9), true, out _) ? 1 : 0, "No extra credits at cap");
long masteryBuild = 0;
Equal(0, masteryPolicy.TrySpend(masteryBuild, 0, MasteryBranch.Offensive, out _) ? 1 : 0, "No unearned point");
Equal(0, masteryPolicy.TrySpend(masteryBuild, 10, (MasteryBranch)99, out _) ? 1 : 0, "Invalid branch rejected");
for (int i = 0; i < 5; i++)
{
    if (!masteryPolicy.TrySpend(masteryBuild, 10, MasteryBranch.Offensive, out masteryBuild))
        throw new Exception("Mastery rank upgrade failed");
}
Equal(0, masteryPolicy.TrySpend(masteryBuild, 10, MasteryBranch.Offensive, out _) ? 1 : 0, "Branch capped");
Equal(10, masteryPolicy.Percent(masteryBuild, 10, MasteryBranch.Offensive), "Offensive max +10%");
Equal(0, masteryPolicy.Percent(masteryBuild, 3, MasteryBranch.Offensive), "Overspent build disabled");
for (int i = 0; i < 5; i++)
    masteryPolicy.TrySpend(masteryBuild, 10, MasteryBranch.Defensive, out masteryBuild);
Equal(5, masteryPolicy.Percent(masteryBuild, 10, MasteryBranch.Defensive), "Default Defense max 5%");
Equal(0, masteryPolicy.TrySpend(masteryBuild, 10, MasteryBranch.PvP, out _) ? 1 : 0, "No overspend");
Equal(1, masteryPolicy.TryReset(masteryBuild, masteryNow, out masteryBuild) ? 1 : 0, "Reset returns build points");
MidHighMasteryPolicy.ReadBuild(masteryBuild, out int masteryRanks, out _);
Equal(0, MasteryRules.Spent(masteryRanks), "Reset clears all allocations");
Equal(72 * 3600, masteryPolicy.ResetSeconds(masteryBuild, masteryNow), "Reset cooldown");
Equal(1, masteryPolicy.TrySpend(masteryBuild, 10, MasteryBranch.Boss, out masteryBuild) ? 1 : 0, "Allocate after reset");
Equal(0, masteryPolicy.TryReset(masteryBuild, masteryNow.AddHours(71), out _) ? 1 : 0, "Reset cooldown enforced");
Equal(1, masteryPolicy.TryReset(masteryBuild, masteryNow.AddHours(72), out _) ? 1 : 0, "Reset at boundary");
Equal(-1, MasteryRules.Spent(7), "Invalid branch rank rejected");
Equal(1100, MidHighMasteryPolicy.ScalePower(1000, 10), "Damage scale");
Equal(950, MidHighMasteryPolicy.ScalePower(1000, -5), "Defense scale");
Equal(1, MidHighMasteryPolicy.ScalePower(1, -10), "Positive power preserved");
Equal(19, MidHighMasteryPolicy.ScalePower(19, -5), "Small hits do not get exaggerated mitigation");
Equal(int.MaxValue, MidHighMasteryPolicy.ScalePower(int.MaxValue, 10), "Saturated power");
Equal(1100M, MidHighMasteryPolicy.ScaleExperience(1000M, 10), "Hunting bonus");
Equal(-1000M, MidHighMasteryPolicy.ScaleExperience(-1000M, 10), "No EXP loss change");
Equal(decimal.MaxValue, MidHighMasteryPolicy.ScaleExperience(decimal.MaxValue, 10), "Overflow guard");
Reject(() => new MidHighMasteryPolicy(60, 200, 0, 72, 2, 1, 2, 2, 1), "Mastery invalid daily cap");
Reject(() => new MidHighMasteryPolicy(60, 200, 300, 72, 2, 1, 2, 2, 2), "PvP hard cap");

Equal(1, MidHighAchievementPolicy.TryAdvance(0, 1, false, out long achievementCount) ? 1 : 0, "First claim increments");
Equal(1, achievementCount, "Claim count");
Equal(1, MidHighAchievementPolicy.TryAdvance(7, 1, false, out achievementCount) ? 1 : 0, "Next distinct claim");
Equal(8, achievementCount, "Distinct claims");
Equal(1, MidHighAchievementPolicy.TryAdvance(3, 6, true, out achievementCount) ? 1 : 0, "New highest forge rank");
Equal(6, achievementCount, "Forge peak not sum");
Equal(0, MidHighAchievementPolicy.TryAdvance(6, 3, true, out achievementCount) ? 1 : 0, "Lower rank does not increase");
Equal(6, achievementCount, "Previous peak retained");
Equal(0, MidHighAchievementPolicy.TryAdvance(10, 10, true, out _) ? 1 : 0, "Mastery reset cannot repeat peak");
Equal(0, MidHighAchievementPolicy.TryAdvance(-1, 1, false, out _) ? 1 : 0, "Reject corrupt negative count");
Equal(0, MidHighAchievementPolicy.TryAdvance(1, -1, false, out _) ? 1 : 0, "Reject negative increment");
Equal(1, MidHighAchievementPolicy.TryAdvance(long.MaxValue - 1, 100, false, out achievementCount) ? 1 : 0, "Saturating addition");
Equal(long.MaxValue, achievementCount, "Never wrap");
Equal(0, MidHighAchievementPolicy.TryAdvance(long.MaxValue, 1, false, out _) ? 1 : 0, "Max count stays unchanged");

// Weekly Challenges: UTC rotation, one-character ownership and fixed reward snapshots.
var weekly = new MidHighWeeklyChallengePolicy(40, "Test|3|2|2|2|10|20|30|40;Other|3|2|2|2|10|20|30|40");
var sunday = new DateTime(2027, 1, 3, 23, 59, 59, DateTimeKind.Utc);
var monday = sunday.AddSeconds(1);
Equal(1, MidHighWeeklyChallengePolicy.WeekKey(monday) - MidHighWeeklyChallengePolicy.WeekKey(sunday), "Weekly Monday reset");
Equal(1, MidHighWeeklyChallengePolicy.SecondsToReset(sunday), "One second to reset");
Equal(604800, MidHighWeeklyChallengePolicy.SecondsToReset(monday), "Fresh week");
Equal(1, weekly.Offer(sunday).Key != weekly.Offer(monday).Key ? 1 : 0, "Weekly profile rotation");
Equal(1, weekly.Offer(monday.AddDays(14)).Key == weekly.Offer(monday).Key ? 1 : 0, "Profile cycle");
Equal(1, weekly.LevelAllowed(40, 25) ? 1 : 0, "Weekly gap boundary");
Equal(0, weekly.LevelAllowed(40, 24) ? 1 : 0, "Reject low-level farm");
Equal(0, weekly.LevelAllowed(39, 39) ? 1 : 0, "Minimum level");
Equal(1, MidHighWeeklyChallengePolicy.CanJoin(null, monday) ? 1 : 0, "Fresh account");
var weekState = weekly.Join(monday, 42);
Equal(0, MidHighWeeklyChallengePolicy.CanJoin(weekState.Encode(), monday) ? 1 : 0, "No account reroll");
Equal(0, MidHighWeeklyChallengePolicy.CanJoin(weekState.Encode(), sunday) ? 1 : 0, "Future state rejects rollback");
Equal(1, MidHighWeeklyChallengePolicy.CanJoin(weekState.Encode(), monday.AddDays(7)) ? 1 : 0, "New week eligible");
Equal(0, MidHighWeeklyChallengePolicy.CanJoin("corrupt", monday) ? 1 : 0, "Corrupt state fails closed");
Equal(0, MidHighWeeklyChallengePolicy.Credit(weekState, monday, 41, false) ? 1 : 0, "Other character blocked");
Equal(0, MidHighWeeklyChallengePolicy.Claim(weekState, monday, 42, 1, out _) ? 1 : 0, "Premature claim");
MidHighWeeklyChallengePolicy.Credit(weekState, monday, 42, true);
Equal(0, weekState.HuntProgress, "Boss not normal hunt");
Equal(0, weekState.DailyProgress, "Boss not active day");
for (int i = 0; i < 10; i++) MidHighWeeklyChallengePolicy.Credit(weekState, monday, 42, false);
Equal(3, weekState.HuntProgress, "Hunt cap");
Equal(1, weekState.ActiveDays, "One active day only");
Equal(2, weekState.DailyProgress, "Daily cap");
Equal(1, MidHighWeeklyChallengePolicy.TryRead(weekState.Encode(), out weekState) ? 1 : 0, "Persisted weekly state round trip");
Equal(1, MidHighWeeklyChallengePolicy.Claim(weekState, monday, 42, 1, out int weekReward) ? 1 : 0, "Hunt claim");
Equal(10, weekReward, "Fixed reward");
Equal(0, MidHighWeeklyChallengePolicy.Claim(weekState, monday, 42, 1, out _) ? 1 : 0, "Replay denied");
Equal(0, MidHighWeeklyChallengePolicy.Claim(weekState, monday, 42, 8, out _) ? 1 : 0, "Bonus early denied");
var tuesday = monday.AddDays(1);
MidHighWeeklyChallengePolicy.Credit(weekState, tuesday, 42, false);
Equal(1, weekState.DailyProgress, "Daily progress resets");
Equal(0, MidHighWeeklyChallengePolicy.Credit(weekState, monday, 42, false) ? 1 : 0, "Reject day rollback");
MidHighWeeklyChallengePolicy.Credit(weekState, tuesday, 42, false);
MidHighWeeklyChallengePolicy.Credit(weekState, tuesday, 42, true);
Equal(2, weekState.ActiveDays, "Second qualifying day");
Equal(1, MidHighWeeklyChallengePolicy.Claim(weekState, tuesday, 42, 2, out _) ? 1 : 0, "Boss claim");
Equal(1, MidHighWeeklyChallengePolicy.Claim(weekState, tuesday, 42, 4, out _) ? 1 : 0, "Activity claim");
Equal(0, MidHighWeeklyChallengePolicy.Claim(weekState, tuesday, 42, 3, out _) ? 1 : 0, "Combined flag denied");
Equal(1, MidHighWeeklyChallengePolicy.Claim(weekState, tuesday, 42, 8, out weekReward) ? 1 : 0, "Bonus claim");
Equal(40, weekReward, "Fixed completion bonus");
Equal(15, weekState.Claimed, "All flags");
Equal(1, MidHighWeeklyChallengePolicy.TryRead(weekState.Encode(), out var finishedWeek) ? 1 : 0, "All claims round trip");
Equal(0, finishedWeek.Available, "No remaining claim");
Equal(0, MidHighWeeklyChallengePolicy.Credit(finishedWeek, monday.AddDays(7), 42, true) ? 1 : 0, "Expired credit");
Equal(0, MidHighWeeklyChallengePolicy.TryRead(weekState.Encode().Replace("|Test|", "|!|").Replace("|Other|", "|!|"), out _) ? 1 : 0, "Invalid profile snapshot");
Reject(() => new MidHighWeeklyChallengePolicy(40, "Test|1|1|1|1|1|1|1|1;test|1|1|1|1|1|1|1|1"), "Duplicate profiles");
Reject(() => new MidHighWeeklyChallengePolicy(19, MidHighWeeklyChallengePolicy.DefaultProfiles), "Minimum level bounds");
Reject(() => new MidHighWeeklyChallengePolicy(40, "Test|1|1|1|1|500000|500000|500000|500000;Other|1|1|1|1|1|1|1|1"), "Weekly economic cap");

// Treasure Hunt — routes are account-bound, deterministic policy checks with a seeded RNG.
var treasurePolicy = new MidHighTreasurePolicy(40, MidHighTreasurePolicy.DefaultGold, MidHighTreasurePolicy.DefaultXP);
var treasureNow = new DateTime(2027, 1, 2, 23, 59, 59, DateTimeKind.Utc);
Equal(1, MidHighTreasurePolicy.SecondsToReset(treasureNow), "Treasure UTC day reset");
Equal(86400, MidHighTreasurePolicy.SecondsToReset(treasureNow.AddSeconds(1)), "New treasure day");
Equal(1, MidHighTreasurePolicy.HunterLevel(0), "Initial hunter level");
Equal(20, MidHighTreasurePolicy.HunterLevel(1900), "Max hunter level");
Equal(20, MidHighTreasurePolicy.HunterLevel(int.MaxValue), "Hunter level cap");
Equal(-1, MidHighTreasurePolicy.HighestTier(1900, 1), "Too few maps");
Equal(0, MidHighTreasurePolicy.HighestTier(0, 5), "Common at level 1");
Equal(1, MidHighTreasurePolicy.HighestTier(300, 5), "Rare at hunter level 4");
Equal(2, MidHighTreasurePolicy.HighestTier(700, 5), "Epic at hunter level 8");
Equal(3, MidHighTreasurePolicy.HighestTier(1100, 5), "Legendary at hunter level 12");
Equal(4, MidHighTreasurePolicy.HighestTier(1500, 5), "Mythic at hunter level 16");
Equal(2, MidHighTreasurePolicy.HighestTier(1900, 3), "Require enough distinct eligible maps");
Equal(0, MidHighTreasurePolicy.RollTier(0, 5, new Random(7)), "Only unlocked tier rolls");
Equal(2, MidHighTreasurePolicy.ParseRules("m1|r1|Find the ruined tower;m2|r2|Find the stone bridge").Length, "Valid site syntax");
Reject(() => MidHighTreasurePolicy.ParseRules("m1|r1|Find the ruined tower;m1|r2|Find the stone bridge"), "Sites on same map");
Reject(() => MidHighTreasurePolicy.ParseRules("m1|r1|Find the ruined tower;M1|R1|Find the stone bridge"), "Duplicate site");
Reject(() => MidHighTreasurePolicy.ParseRules("m1|r1|short;m2|r2|Find the stone bridge"), "Hint minimum");
Reject(() => new MidHighTreasurePolicy(19, MidHighTreasurePolicy.DefaultGold, MidHighTreasurePolicy.DefaultXP), "Treasure minimum level");
Reject(() => new MidHighTreasurePolicy(40, "1,2,3,4,500001", MidHighTreasurePolicy.DefaultXP), "Gold cap");
Reject(() => new MidHighTreasurePolicy(40, MidHighTreasurePolicy.DefaultGold, "1,2,3,4,201"), "Hunter XP cap");
Equal(1, MidHighTreasurePolicy.CanStart(null, treasureNow, out _) ? 1 : 0, "Empty account starts");
Equal(0, treasurePolicy.Start(null, treasureNow, 42, 4, new[] { 1, 2, 3, 4, 5 }) != null ? 1 : 0, "Mythic locked");
Equal(0, treasurePolicy.Start(null, treasureNow, 42, 0, new[] { 1, 1 }) != null ? 1 : 0, "Duplicate region rejected");
var treasureState = treasurePolicy.Start(null, treasureNow, 42, 0, new[] { 1, 2 });
Equal(0, MidHighTreasurePolicy.CanStart(treasureState.Encode(), treasureNow, out _) ? 1 : 0, "No same-day reroll");
Equal(0, MidHighTreasurePolicy.CanStart(treasureState.Encode(), treasureNow.AddDays(-1), out _) ? 1 : 0, "Clock rollback blocked");
Equal(0, MidHighTreasurePolicy.Search(treasureState, treasureNow, 41, 1) ? 1 : 0, "Alt blocked");
Equal(0, MidHighTreasurePolicy.Search(treasureState, treasureNow, 42, 2) ? 1 : 0, "Cannot skip clue");
Equal(0, MidHighTreasurePolicy.Claim(treasureState, treasureNow, 42, out _) ? 1 : 0, "Incomplete claim");
Equal(1, MidHighTreasurePolicy.Search(treasureState, treasureNow, 42, 1) ? 1 : 0, "First clue");
Equal(0, MidHighTreasurePolicy.Search(treasureState, treasureNow, 42, 1) ? 1 : 0, "No same-site replay");
Equal(1, MidHighTreasurePolicy.TryRead(treasureState.Encode(), out treasureState) ? 1 : 0, "Save/reload");
Equal(2, treasureState.NextRegion, "Next clue retained");
Equal(0, MidHighTreasurePolicy.Search(treasureState, treasureNow.AddSeconds(1), 42, 2) ? 1 : 0, "Expired clue");
Equal(1, MidHighTreasurePolicy.Search(treasureState, treasureNow, 42, 2) ? 1 : 0, "Final clue");
Equal(1, MidHighTreasurePolicy.Claim(treasureState, treasureNow, 42, out int treasureReward) ? 1 : 0, "Claim once");
Equal(75000, treasureReward, "Fixed Gold");
Equal(30, treasureState.XP, "Hunter XP awarded");
Equal(0, MidHighTreasurePolicy.Claim(treasureState, treasureNow, 42, out _) ? 1 : 0, "Duplicate claim");
Equal(1, MidHighTreasurePolicy.TryRead(treasureState.Encode(), out treasureState) ? 1 : 0, "Claim persisted");
Equal(1, MidHighTreasurePolicy.CanStart(treasureState.Encode(), treasureNow.AddDays(1), out int treasureXp) ? 1 : 0, "Next day");
Equal(30, treasureXp, "Lifetime XP retained");
Equal(0, MidHighTreasurePolicy.CanStart("corrupt", treasureNow.AddDays(1), out _) ? 1 : 0, "Malformed state fails closed");
for (int day = 1; day <= 70; day++)
{
    var t = treasureNow.AddDays(day);
    treasureState = treasurePolicy.Start(treasureState.Encode(), t, 42, 0, new[] { 1, 2 });
    if (treasureState == null) throw new Exception("New treasure day rejected");
    MidHighTreasurePolicy.Search(treasureState, t, 42, 1);
    MidHighTreasurePolicy.Search(treasureState, t, 42, 2);
    MidHighTreasurePolicy.Claim(treasureState, t, 42, out _);
}
Equal(1900, treasureState.XP, "Hunter XP hard cap");
var mythicHunt = treasurePolicy.Start(treasureState.Encode(), treasureNow.AddDays(71), 42, 4, new[] { 1, 2, 3, 4, 5 });
Equal(5, mythicHunt.Goal, "Mythic has five clues");
Equal(375000, mythicHunt.Gold, "Mythic payout");
Equal(100, mythicHunt.AwardXP, "Mythic hunter XP");
Equal(0, MidHighTreasurePolicy.TryRead("v1|1|42|0|4|0|375000|100|0|1,2,3,4,5", out _) ? 1 : 0, "Impossible tier snapshot rejected");
Equal(0, MidHighTreasurePolicy.TryRead("v1|1|42|0|0|0|75000|30|1|1,2", out _) ? 1 : 0, "Premature claimed snapshot rejected");

// Monster Mutations — exact chance and weight boundaries, bounded effects and one-shot gate.
var mutationPolicy = new MidHighMutationPolicy(300, 35, MidHighMutationPolicy.DefaultWeights,
    MidHighMutationPolicy.DefaultExperience, MidHighMutationPolicy.DefaultGold);
Equal(1, mutationPolicy.ChancePassed(0) ? 1 : 0, "Mutation lower boundary");
Equal(1, mutationPolicy.ChancePassed(299) ? 1 : 0, "Mutation last 3 percent roll");
Equal(0, mutationPolicy.ChancePassed(300) ? 1 : 0, "Mutation failed chance");
Equal(0, mutationPolicy.ChancePassed(-1) ? 1 : 0, "Invalid negative roll");
Equal(100, mutationPolicy.TotalWeight, "Mutation default weights");
Equal((int)MutationKind.Vampiric, (int)mutationPolicy.Pick(0).Kind, "Vampiric weight start");
Equal((int)MutationKind.Vampiric, (int)mutationPolicy.Pick(29).Kind, "Vampiric weight end");
Equal((int)MutationKind.Berserker, (int)mutationPolicy.Pick(30).Kind, "Berserker weight start");
Equal((int)MutationKind.Frozen, (int)mutationPolicy.Pick(55).Kind, "Frozen weight start");
Equal((int)MutationKind.Explosive, (int)mutationPolicy.Pick(75).Kind, "Explosive weight start");
Equal((int)MutationKind.Legendary, (int)mutationPolicy.Pick(95).Kind, "Legendary weight start");
Equal((int)MutationKind.Legendary, (int)mutationPolicy.Pick(99).Kind, "Legendary weight end");
Equal(0, mutationPolicy.Pick(100) == null ? 0 : 1, "Invalid weight roll");
Equal(115, mutationPolicy.Profiles[0].HealthPercent, "Vampiric HP");
Equal(150, mutationPolicy.Profiles[4].HealthPercent, "Legendary HP");
Equal(175, mutationPolicy.Profiles[4].ExperiencePercent, "Legendary EXP");
Equal(12000, mutationPolicy.Profiles[4].Gold, "Legendary Gold");
Equal(100, mutationPolicy.Profiles[1].PowerPercent(351, 1000), "No rage above threshold");
Equal(125, mutationPolicy.Profiles[1].PowerPercent(350, 1000), "Rage at 35%");
Equal(125, mutationPolicy.Profiles[1].PowerPercent(1, 1000), "Rage low HP");
Equal(100, mutationPolicy.Profiles[1].PowerPercent(0, 1000), "No rage on death");
Equal(115, mutationPolicy.Profiles[4].PowerPercent(1000, 1000), "Legendary power");
Equal(1500, MidHighMutationPolicy.Scale(1000, 150), "Mutation HP scale");
Equal(int.MaxValue, MidHighMutationPolicy.Scale(int.MaxValue, 150), "Saturated health scale");
Equal(0, MidHighMutationPolicy.Scale(0, 150), "No arbitrary positive damage");
Equal(8, MidHighMutationPolicy.Leech(100, 500, 1000), "Leech actual HP loss");
Equal(20, MidHighMutationPolicy.Leech(5000, 500, 1000), "Per-hit leech cap");
Equal(5, MidHighMutationPolicy.Leech(5000, 995, 1000), "Missing HP cap");
Equal(0, MidHighMutationPolicy.Leech(5000, 1000, 1000), "No over-heal");
Equal(0, MidHighMutationPolicy.Leech(5000, 0, 1000), "No resurrect by leech");
Equal(80, MidHighMutationPolicy.BurstPower(1000), "Burst raw power cap");
Equal((int)((long)int.MaxValue * 8 / 100), MidHighMutationPolicy.BurstPower(int.MaxValue), "Burst overflow guard");
Equal(1, MidHighMutationPolicy.EligibleRewardLevel(55, 40) ? 1 : 0, "Level gap 15");
Equal(0, MidHighMutationPolicy.EligibleRewardLevel(56, 40) ? 1 : 0, "Reject gap 16");
bool mutationUsed = false;
Equal(1, MidHighMutationPolicy.TakeOnce(ref mutationUsed) ? 1 : 0, "First reward attempt");
Equal(0, MidHighMutationPolicy.TakeOnce(ref mutationUsed) ? 1 : 0, "No repeated reward");
Equal(2, MidHighMutationPolicy.ParseRules("map1|Monster 1;map2|Monster 2").Length, "Valid explicit map/monster rules");
Reject(() => MidHighMutationPolicy.ParseRules("map1|Monster 1;MAP1|MONSTER 1"), "Duplicate mutation rule");
Reject(() => MidHighMutationPolicy.ParseRules("map1"), "Incomplete mutation rule");
Reject(() => new MidHighMutationPolicy(1001, 35, MidHighMutationPolicy.DefaultWeights, MidHighMutationPolicy.DefaultExperience, MidHighMutationPolicy.DefaultGold), "Chance cap");
Reject(() => new MidHighMutationPolicy(300, 19, MidHighMutationPolicy.DefaultWeights, MidHighMutationPolicy.DefaultExperience, MidHighMutationPolicy.DefaultGold), "Minimum monster level");
Reject(() => new MidHighMutationPolicy(300, 35, "30,25,20,20,0", MidHighMutationPolicy.DefaultExperience, MidHighMutationPolicy.DefaultGold), "Invalid weight");
Reject(() => new MidHighMutationPolicy(300, 35, MidHighMutationPolicy.DefaultWeights, "125,135,130,145,201", MidHighMutationPolicy.DefaultGold), "EXP cap");
Reject(() => new MidHighMutationPolicy(300, 35, MidHighMutationPolicy.DefaultWeights, MidHighMutationPolicy.DefaultExperience, "3000,4000,4000,6000,50001"), "Gold cap");

// WP1: world thresholds, capped points, account snapshots and claims.
var world = new MidHighWorldProgressPolicy(40, 150, 750, 10, MidHighWorldProgressPolicy.DefaultGoals,
    MidHighWorldProgressPolicy.DefaultPersonal, MidHighWorldProgressPolicy.DefaultGold);
var wpMonday = new DateTime(2027, 1, 4, 0, 0, 0, DateTimeKind.Utc);
Equal(1, world.LevelAllowed(40, 25) ? 1 : 0, "WP level lower boundary");
Equal(0, world.LevelAllowed(40, 56) ? 1 : 0, "WP level higher boundary");
Equal(0, world.LevelAllowed(39, 39) ? 1 : 0, "WP minimum level");
Equal(0, world.Unlocked(2499), "WP before first global stage");
Equal(1, world.Unlocked(2500), "WP first global stage");
Equal(7, world.Unlocked(15000), "WP third global stage");
Equal(15, world.Unlocked(25000), "WP all stages");
Equal(1, world.Credit(null, wpMonday, false, out var wpState, out int wpGain) ? 1 : 0, "WP new account");
Equal(1, wpGain, "WP normal point");
Equal(0, world.Available(wpState, 25000), "WP inactive account cannot claim");
for (int i = 0; i < 15; i++)
{
    Equal(1, world.Credit(wpState.Encode(), wpMonday, true, out wpState, out wpGain) ? 1 : 0, "WP boss credit " + i);
}
Equal(9, wpGain, "WP boss clipped to daily remaining");
Equal(150, wpState.Today, "WP daily cap");
Equal(0, world.Credit(wpState.Encode(), wpMonday, true, out _, out _) ? 1 : 0, "WP no credit beyond cap");
Equal(0, world.Available(wpState, 2499), "WP no claim with locked world");
Equal(7, world.Available(wpState, 25000), "WP contribution gates fourth reward");
Equal(0, world.Claim(wpState, 25000, 3, out _) ? 1 : 0, "WP rejects composite claim");
Equal(1, world.Claim(wpState, 25000, 1, out int wpReward) ? 1 : 0, "WP claim stage one");
Equal(50000, wpReward, "WP Gold");
Equal(0, world.Claim(wpState, 25000, 1, out _) ? 1 : 0, "WP no duplicate");
Equal(1, MidHighWorldProgressPolicy.TryCurrent(wpState.Encode(), wpMonday.AddDays(1), out var wpTomorrow) ? 1 : 0, "WP parse persisted next day");
Equal(150, wpTomorrow.Points, "WP week total survives restart/day");
Equal(0, wpTomorrow.Today, "WP day reset");
Equal(1, wpTomorrow.Claimed, "WP claim survives next day");
for (int d = 1; d <= 4; d++)
    for (int i = 0; i < 15; i++)
        Equal(1, world.Credit(wpState.Encode(), wpMonday.AddDays(d), true, out wpState, out _) ? 1 : 0, "WP capped weekly credit");
Equal(750, wpState.Points, "WP weekly cap");
Equal(0, world.Credit(wpState.Encode(), wpMonday.AddDays(5), true, out _, out _) ? 1 : 0, "WP weekly cap holds next day");
Equal(1, MidHighWorldProgressPolicy.TryCurrent(wpState.Encode(), wpMonday.AddDays(7), out var wpNextWeek) ? 1 : 0, "WP new week");
Equal(0, wpNextWeek.Points, "WP week resets total");
Equal(0, wpNextWeek.Claimed, "WP week resets claimed");
Equal(0, MidHighWorldProgressPolicy.TryCurrent(wpState.Encode(), wpMonday, out _) ? 1 : 0, "WP future date denied");
Equal(0, MidHighWorldProgressPolicy.TryCurrent("v1|1|1|-1|0|0", wpMonday, out _) ? 1 : 0, "WP corrupt rejected");
Equal(604800, MidHighWorldProgressPolicy.SecondsToReset(wpMonday), "WP Monday reset countdown");
Reject(() => new MidHighWorldProgressPolicy(40, 150, 150, 10, MidHighWorldProgressPolicy.DefaultGoals,
    MidHighWorldProgressPolicy.DefaultPersonal, MidHighWorldProgressPolicy.DefaultGold), "WP personal above cap");
Reject(() => new MidHighWorldProgressPolicy(40, 150, 750, 10, "2500,2000,15000,25000",
    MidHighWorldProgressPolicy.DefaultPersonal, MidHighWorldProgressPolicy.DefaultGold), "WP non-increasing global goals");
Reject(() => new MidHighWorldProgressPolicy(40, 150, 750, 10, MidHighWorldProgressPolicy.DefaultGoals,
    MidHighWorldProgressPolicy.DefaultPersonal, "500000,500000,500000,500000"), "WP Gold budget");

// WE1 — scheduled world event policy and safe profile/reward bounds.
var worldEvent = new MidHighWorldEventPolicy(40, 15, 10, MidHighWorldEventPolicy.DefaultTimes,
    MidHighWorldEventPolicy.DefaultContribution, MidHighWorldEventPolicy.DefaultGold);
var weNoon = new DateTime(2027, 1, 2, 12, 0, 0, DateTimeKind.Utc);
Equal(1, worldEvent.TrySlot(weNoon, out long weSlot, out long weRotation) ? 1 : 0, "WE UTC slot");
Equal(0, worldEvent.TrySlot(weNoon.AddSeconds(11), out _, out _) ? 1 : 0, "WE no late catchup");
Equal(0, worldEvent.TrySlot(weNoon.AddMinutes(-1), out _, out _) ? 1 : 0, "WE no early event");
Equal(1, worldEvent.TrySlot(weNoon.AddHours(6), out long weNextSlot, out long weNextRotation) ? 1 : 0, "WE evening slot");
Equal(360, weNextSlot - weSlot, "WE slot ID");
Equal(1, weNextRotation - weRotation, "WE profile rotation");
Equal(21600, worldEvent.SecondsToNext(weNoon), "WE next countdown");
Equal(54000, worldEvent.SecondsToNext(weNoon.AddHours(9)), "WE next UTC day");
Equal(0, worldEvent.LevelAllowed(39, 40) ? 1 : 0, "WE minimum level");
Equal(1, worldEvent.LevelAllowed(40, 55) ? 1 : 0, "WE level gap boundary");
Equal(0, worldEvent.LevelAllowed(40, 56) ? 1 : 0, "WE level gap rejected");
Equal(0, worldEvent.RewardFor(2), "WE no reward without contributions");
Equal(25000, worldEvent.RewardFor(3), "WE bronze");
Equal(50000, worldEvent.RewardFor(8), "WE silver");
Equal(100000, worldEvent.RewardFor(15), "WE gold best tier only");
Equal(0, worldEvent.CanClaim(weSlot, 0, 15, false) ? 1 : 0, "WE claim requires victory");
Equal(1, worldEvent.CanClaim(weSlot, 0, 3, true) ? 1 : 0, "WE eligible claim");
Equal(0, worldEvent.CanClaim(weSlot, weSlot, 15, true) ? 1 : 0, "WE no replay");
Equal(0, worldEvent.CanClaim(weSlot, weSlot + 1, 15, true) ? 1 : 0, "WE future last claim denied");
var weRules = worldEvent.ParseRules("Invasion|map1|Area1|WE_Mob|12,16,20;Siege|map2|Area2|WE_Mob2|10,15,20");
Equal(2, weRules.Length, "WE two profiles");
Equal(48, weRules[0].Total, "WE total waves");
Equal(16, weRules[0].Wave(1), "WE second wave");
Reject(() => worldEvent.ParseRules("Invasion|map1|Area1|Mob|12,16,20;Other|MAP1|AREA1|Mob|10,15,20"), "WE duplicate site");
Reject(() => worldEvent.ParseRules("Invasion|map1|Area1|Mob|12,12,20"), "WE ascending waves");
Reject(() => worldEvent.ParseRules("Invasion|map1|Area1|Mob|26,27,28"), "WE bounded population");
Reject(() => worldEvent.ParseRules("Invasion|map1|Area1|Mob|3,4,5"), "WE highest tier attainable");
Reject(() => new MidHighWorldEventPolicy(40, 15, 10, "23:55,00:05", "3,8,15", "25000,50000,100000"), "WE midnight overlap");
Reject(() => new MidHighWorldEventPolicy(40, 15, 10, "12:00,15:00,18:00,21:00", "3,8,15", "25000,50000,100000"), "WE max three events");
Reject(() => new MidHighWorldEventPolicy(40, 15, 10, "25:00", "3,8,15", "25000,50000,100000"), "WE invalid hour");

Console.WriteLine($"MidHighRate policy: {count} checks passed.");

enum TestSkill { None, FireBall, Massacre, Other }
