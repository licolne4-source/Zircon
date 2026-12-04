using System;
using Library;

static void Check(bool condition, string name)
{
    if (!condition) throw new Exception(name);
    Console.WriteLine("PASS: " + name);
}
Check(RelicProgression.Advance(1, 0, 999) == (1, 999L), "Below threshold");
Check(RelicProgression.Advance(1, 999, 1) == (2, 0L), "Exact threshold");
Check(RelicProgression.Advance(1, 0, 5001) == (3, 1L), "Multiple levels");
Check(RelicProgression.Advance(49, 0, long.MaxValue) == (50, 0L), "Overflow-safe cap");
Check(RelicProgression.Advance(50, 0, 1000) == (50, 0L), "Maximum level");
Check(RelicProgression.Stage(9) == RelicStage.Dormant && RelicProgression.Stage(10) == RelicStage.Awakened, "Evolution boundary");
Check(RelicProgression.Stage(50) == RelicStage.Divine, "Divine stage");
Check(RelicProgression.TalentPoints(50) == 10, "Talent budget");
bool rejected = false;
try { RelicProgression.Advance(1, 0, -1); } catch (ArgumentOutOfRangeException) { rejected = true; }
Check(rejected, "Negative reward rejected");

var status = new Library.Network.ServerPackets.RelicStatus
{
    Indices = new() { 1 }, Names = new() { "Heart of the Dragon" },
    Levels = new() { 50 }, Experience = new() { 0L }, Active = new() { true },
    Destruction = new() { 5 }, Protection = new() { 0 }, Mastery = new() { 5 },
    Evolution = new() { 5 }, EvolutionMaterial = new() { "" }, EvolutionCount = new() { 0 },
    Hp = new() { 1250 }, PvE = new() { 2000 }, PvP = new() { 350 }
};
var decoded = Library.Network.Packet.ReceivePacket(status.GetPacketBytes(), out var extra)
    as Library.Network.ServerPackets.RelicStatus;
Check(decoded != null && extra.Length == 0 && decoded.Names[0] == status.Names[0] &&
    decoded.Levels[0] == 50 && decoded.Evolution[0] == 5 && decoded.Active[0] &&
    decoded.Experience[0] == 0 && decoded.PvP[0] == 350, "Status packet round trip");
var request = new Library.Network.ClientPackets.RelicEvolve { Index = 42, ExpectedStage = 3 };
var decodedRequest = Library.Network.Packet.ReceivePacket(request.GetPacketBytes(), out extra)
    as Library.Network.ClientPackets.RelicEvolve;
Check(decodedRequest != null && decodedRequest.Index == 42 && decodedRequest.ExpectedStage == 3 &&
    extra.Length == 0, "Evolution request round trip");
Check(Server.Envir.RelicRules.ScaleDamage(null, 1000, false) == 1000, "No character no bonus");
Check(Server.Envir.RelicRules.ScaleDamage(null, -5, false) == -5, "Negative damage unchanged");
Check(Server.Envir.RelicRules.BonusHP(null, null) == 0, "No relic no HP");
Check(!Server.Envir.RelicService.TryEvolve(null, null, 0), "Invalid evolution rejected");
Check(!Server.Envir.RelicService.TrySpend(null, null, Server.Envir.RelicTalent.Mastery, 0), "Invalid spend rejected");
