using Library.SystemModels;
using MirDB;
using Server.DBModels;
using Server.Envir;

string root = Path.Combine(Path.GetTempPath(), "ZirconSpellChecks-" + Guid.NewGuid().ToString("N"));
var session = new Session(SessionMode.System | SessionMode.Users, root + Path.DirectorySeparatorChar);
session.Initialize(typeof(MagicInfo).Assembly, typeof(UserMagic).Assembly);
var magic = session.GetCollection<UserMagic>().CreateNewObject();
magic.Info = session.GetCollection<MagicInfo>().CreateNewObject();
magic.Level = 3;
int checks = 0;
void Check(bool condition, string name)
{
    if (!condition) throw new Exception(name);
    checks++;
    Console.WriteLine("PASS: " + name);
}
Config.SpellUpgradeEnabled = true;
Config.SpellUpgradeChance34 = 80;
Config.SpellUpgradeChance45 = 60;
Config.SpellUpgradeChance56 = 40;
Config.SpellUpgradeProtectionFailuresPerBonus = 5;
Config.SpellUpgradeProtectionChanceBonus = 5;
Config.SpellUpgradePvELevel1 = 5;
Config.SpellUpgradePvELevel2 = 10;
Config.SpellUpgradePvELevel3 = 15;
Config.SpellUpgradePvPLevel1 = 3;
Config.SpellUpgradePvPLevel2 = 6;
Config.SpellUpgradePvPLevel3 = 9;
for (int tier = 0; tier <= 3; tier++)
{
    magic.UpgradeLevel = tier;
    magic.UpgradeProtection = 0;
    Check(SpellUpgradeRules.GetAttemptChance(magic) == (tier == 3 ? 0 : 80 - tier * 20), $"Base chance tier {tier}");
    Check(SpellUpgradeRules.GetDamageBonusPercent(magic, false) == tier * 5, $"PvE tier {tier}");
    Check(SpellUpgradeRules.GetDamageBonusPercent(magic, true) == tier * 3, $"PvP tier {tier}");
}
magic.UpgradeLevel = 0;
foreach (var pair in new[] { (0,80), (4,80), (5,85), (9,85), (10,90), (20,100), (int.MaxValue,100) })
{
    magic.UpgradeProtection = pair.Item1;
    Check(SpellUpgradeRules.GetAttemptChance(magic) == pair.Item2, $"Protection {pair.Item1}");
}
magic.UpgradeProtection = -100;
Check(magic.UpgradeProtection == 0, "Negative protection clamped");
magic.UpgradeLevel = 999;
Check(magic.UpgradeLevel == 3, "Maximum tier clamped");
magic.UpgradeLevel = -1;
Check(magic.UpgradeLevel == 0, "Negative tier clamped");
magic.UpgradeLevel = 2;
magic.Level = 2;
Check(SpellUpgradeRules.GetAttemptChance(magic) == 0 && SpellUpgradeRules.GetDamageBonusPercent(magic, false) == 0, "Native rank below three rejected");
magic.Level = 3;
Config.SpellUpgradeEnabled = false;
Check(SpellUpgradeRules.GetAttemptChance(magic) == 0 && SpellUpgradeRules.GetDamageBonusPercent(magic, true) == 0, "Disabled feature has no bonus");
Config.SpellUpgradeEnabled = true;
Config.SpellUpgradeChance56 = 150;
Check(SpellUpgradeRules.GetAttemptChance(magic) == 100, "Chance capped");
Config.SpellUpgradeChance56 = -1;
Check(SpellUpgradeRules.GetAttemptChance(magic) == 0, "Negative chance clamped");
Config.SpellUpgradePvELevel2 = -50;
Check(SpellUpgradeRules.GetDamageBonusPercent(magic, false) == 0, "Negative damage bonus clamped");
Console.WriteLine($"{checks} checks passed.");
