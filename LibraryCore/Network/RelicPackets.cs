using System.Collections.Generic;

namespace Library.Network.ClientPackets
{
    public sealed class RelicStatusRequest : Packet { }
    public sealed class RelicActivate : Packet
    {
        public int Index { get; set; }
    }
    public sealed class RelicEvolve : Packet
    {
        public int Index { get; set; }
        public int ExpectedStage { get; set; }
    }
    public sealed class RelicSpend : Packet
    {
        public int Index { get; set; }
        public int Talent { get; set; }
        public int ExpectedSpent { get; set; }
    }
}

namespace Library.Network.ServerPackets
{
    public sealed class RelicStatus : Packet
    {
        public List<int> Indices { get; set; }
        public List<string> Names { get; set; }
        public List<int> Levels { get; set; }
        public List<long> Experience { get; set; }
        public List<bool> Active { get; set; }
        public List<int> Destruction { get; set; }
        public List<int> Protection { get; set; }
        public List<int> Mastery { get; set; }
        public List<int> Evolution { get; set; }
        public List<string> EvolutionMaterial { get; set; }
        public List<int> EvolutionCount { get; set; }
        public List<int> Hp { get; set; }
        public List<int> PvE { get; set; }
        public List<int> PvP { get; set; }
    }
}
