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

// Exercise rejected requests through the real player handlers without a live world.
var player = (Server.Models.PlayerObject)System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(typeof(Server.Models.PlayerObject));
var connection = (SConnection)System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(typeof(SConnection));
connection.Observers = new();
connection.SendList = new System.Collections.Concurrent.ConcurrentQueue<Library.Network.Packet>();
connection.Connected = true;
player.Connection = connection;
connection.Player = player;
var tokenField = typeof(Server.Models.PlayerObject).GetField("spellUpgradeToken", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
    ?? throw new Exception("Missing token field");
var expiryField = typeof(Server.Models.PlayerObject).GetField("spellUpgradeQuoteExpiry", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
    ?? throw new Exception("Missing expiry field");
var indexField = typeof(Server.Models.PlayerObject).GetField("spellUpgradeQuotedIndex", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
    ?? throw new Exception("Missing index field");
void SeedToken(DateTime expiry)
{
    tokenField.SetValue(player, "test-token");
    expiryField.SetValue(player, expiry);
    indexField.SetValue(player, magic.Index);
}
void Reject(string token, int index, string name)
{
    player.SpellUpgradeAttempt(index, token);
    Check(connection.SendList.TryDequeue(out var packet) &&
        packet is Library.Network.ServerPackets.SpellUpgradeResult result && !result.Accepted, name);
}
SeedToken(SEnvir.Now.AddSeconds(30));
Reject("wrong-token", magic.Index, "Forged token rejected");
Check((string)tokenField.GetValue(player) == "test-token", "Forged token does not consume valid quote");
Reject("test-token", magic.Index + 1, "Wrong spell rejected");
Check(tokenField.GetValue(player) == null, "Rejected matching token consumed");
Reject("test-token", magic.Index, "Consumed token replay rejected");
SeedToken(SEnvir.Now);
Reject("test-token", magic.Index, "Expired token rejected");
SeedToken(SEnvir.Now.AddSeconds(30));
Reject("test-token", magic.Index, "Missing NPC rejected");
Check(tokenField.GetValue(player) == null, "Missing NPC consumes matching token");

Console.WriteLine($"{checks} checks passed.");
