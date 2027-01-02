namespace Library
{
    public enum WorldProgressAction { Inspect, Claim, Close }
}

namespace Library.Network.ClientPackets
{
    public sealed class ZirconWorldProgressRequest : Packet
    {
        public int RequestId { get; set; }
        public WorldProgressAction Action { get; set; }
        public long Token { get; set; }
        public int Reward { get; set; }
    }
}

namespace Library.Network.ServerPackets
{
    public sealed class ZirconWorldProgressState : Packet
    {
        public int RequestId { get; set; }
        public bool Enabled { get; set; }
        public long Token { get; set; }
        public long WorldTotal { get; set; }
        public int WeekPoints { get; set; }
        public int TodayPoints { get; set; }
        public int WeeklyCap { get; set; }
        public int DailyCap { get; set; }
        public int MinimumLevel { get; set; }
        public int BossPoints { get; set; }
        public int SecondsToReset { get; set; }
        public int Goal1 { get; set; }
        public int Goal2 { get; set; }
        public int Goal3 { get; set; }
        public int Goal4 { get; set; }
        public int Personal1 { get; set; }
        public int Personal2 { get; set; }
        public int Personal3 { get; set; }
        public int Personal4 { get; set; }
        public int Gold1 { get; set; }
        public int Gold2 { get; set; }
        public int Gold3 { get; set; }
        public int Gold4 { get; set; }
        public int ClaimedMask { get; set; }
        public int ClaimableMask { get; set; }
        public string Status { get; set; } = "";
    }
}
