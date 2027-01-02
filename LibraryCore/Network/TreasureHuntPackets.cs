namespace Library
{
    public enum TreasureWindowAction { Inspect, Start, Search, Claim, Close }
}

namespace Library.Network.ClientPackets
{
    public sealed class ZirconTreasureRequest : Packet
    {
        public int RequestId { get; set; }
        public TreasureWindowAction Action { get; set; }
        public long Token { get; set; }
    }
}

namespace Library.Network.ServerPackets
{
    public sealed class ZirconTreasureState : Packet
    {
        public int RequestId { get; set; }
        public long Token { get; set; }
        public bool Enabled { get; set; }
        public bool CanStart { get; set; }
        public bool CanSearch { get; set; }
        public bool CanClaim { get; set; }
        public bool Claimed { get; set; }
        public int Level { get; set; }
        public int XP { get; set; }
        public int MinimumLevel { get; set; }
        public int SecondsToReset { get; set; }
        public int Stage { get; set; }
        public int Goal { get; set; }
        public int Gold { get; set; }
        public int RewardXP { get; set; }
        public string Rarity { get; set; } = "";
        public string HighestRarity { get; set; } = "";
        public string MapName { get; set; } = "";
        public string Hint { get; set; } = "";
        public string Status { get; set; } = "";
    }
}
