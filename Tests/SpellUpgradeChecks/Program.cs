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


// Real economy commit, isolated from NPC authorization (tested separately above).
foreach (var field in typeof(SEnvir).GetFields(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static))
    if (field.FieldType.IsGenericType && field.FieldType.GetGenericTypeDefinition() == typeof(DBCollection<>))
        field.SetValue(null, session.GetCollection(field.FieldType.GetGenericArguments()[0]));
SEnvir.Session = session;
SEnvir.Random = new Random(123);
Library.Globals.CurrencyInfoList = SEnvir.CurrencyInfoList;
foreach (var type in new[] { Library.CurrencyType.Gold, Library.CurrencyType.GameGold, Library.CurrencyType.HuntGold })
    SEnvir.CurrencyInfoList.CreateNewObject().Type = type;
var account = SEnvir.AccountInfoList.CreateNewObject();
account.Password = Array.Empty<byte>();
var character = SEnvir.CharacterInfoList.CreateNewObject();
character.Account = account;
character.CharacterName = "SpellCheck";
player.Character = character;
player.Inventory = new UserItem[Library.Globals.InventorySize];
player.Equipment = new UserItem[Library.Globals.EquipmentSize];
magic.Character = character;
magic.Level = 3;
magic.UpgradeLevel = 0;
magic.UpgradeProtection = 0;
var material = SEnvir.ItemInfoList.CreateNewObject();
material.StackSize = 100;
var stack = SEnvir.UserItemList.CreateNewObject();
stack.Info = material;
stack.Character = character;
stack.Slot = 0;
stack.Count = 30;
player.Inventory[0] = stack;
Config.SpellUpgradeArcaneCrystalIndex = material.Index;
Config.SpellUpgradeArcaneCrystal34 = 10;
Config.SpellUpgradeGold34 = 200;
Config.SpellUpgradeChance34 = 0;
player.Gold.Amount = 1000;
var commit = typeof(Server.Models.PlayerObject).GetMethod("TryCommitSpellUpgrade", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
    ?? throw new Exception("Missing commit handler");
bool Commit(out bool success)
{
    object[] args = { magic.Index, false };
    bool accepted = (bool)commit.Invoke(player, args);
    success = (bool)args[1];
    return accepted;
}
Check(Commit(out bool won) && !won && player.Gold.Amount == 800 && stack.Count == 20 &&
    magic.UpgradeLevel == 0 && magic.UpgradeProtection == 1, "Failure consumes exact costs without downgrade");
player.Gold.Amount = 199;
Check(!Commit(out _) && stack.Count == 20 && player.Gold.Amount == 199, "Insufficient gold preserves resources");
player.Gold.Amount = 800;
foreach (var flag in new[] { Library.UserItemFlags.Locked, Library.UserItemFlags.Marriage, Library.UserItemFlags.QuestItem })
{
    stack.Flags = flag;
    Check(!Commit(out _) && stack.Count == 20 && player.Gold.Amount == 800, $"Protected material rejected: {flag}");
}
stack.Flags = 0;
Config.SpellUpgradeChance34 = 100;
Check(Commit(out won) && won && player.Gold.Amount == 600 && stack.Count == 10 &&
    magic.UpgradeLevel == 1 && magic.UpgradeProtection == 0, "Success consumes exact costs and resets protection");
magic.UpgradeProtection = 7;
int savedIndex = magic.Index;
session.Save(true);
var reload = new Session(SessionMode.System | SessionMode.Users, root + Path.DirectorySeparatorChar);
reload.Initialize(typeof(MagicInfo).Assembly, typeof(UserMagic).Assembly);
var saved = reload.GetCollection<UserMagic>().Binding.Single(x => x.Index == savedIndex);
Check(saved.Level == 3 && saved.UpgradeLevel == 1 && saved.UpgradeProtection == 7, "Native rank, upgrade and protection survive database reload");

Console.WriteLine($"{checks} checks passed.");
