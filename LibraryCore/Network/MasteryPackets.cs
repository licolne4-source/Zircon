namespace Library
{
    public enum MasteryWindowAction { Inspect, Spend, Reset, Close }
}

namespace Library.Network.ClientPackets
{
    public sealed class ZirconMasteryRequest : Packet
    {
        public int RequestId { get; set; }
        public MasteryWindowAction Action { get; set; }
        public MasteryBranch Branch { get; set; }
        public long Token { get; set; }
    }
}

namespace Library.Network.ServerPackets
{
    public sealed class ZirconMasteryState : Packet
    {
        public int RequestId { get; set; }
        public long Token { get; set; }
        public bool Enabled { get; set; }
        public bool Active { get; set; }
        public bool CanChange { get; set; }
        public bool CanReset { get; set; }
        public int MinimumLevel { get; set; }
        public int Credits { get; set; }
        public int Goal { get; set; }
        public int CreditsPerPoint { get; set; }
        public int TodayCredits { get; set; }
        public int DailyCap { get; set; }
        public int Earned { get; set; }
        public int Available { get; set; }
        public int Ranks { get; set; }
        public int ResetSeconds { get; set; }
        public int OffensiveRate { get; set; }
        public int DefensiveRate { get; set; }
        public int HuntingRate { get; set; }
        public int BossRate { get; set; }
        public int PvPRate { get; set; }
        public string Status { get; set; } = "";
    }
}
