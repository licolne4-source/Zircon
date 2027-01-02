namespace Library
{
    public enum WorldEventAction { Inspect, Claim, Close }
    public enum WorldEventPhase { Waiting, Fighting, Intermission, Claim, Failed, Finished }
}

namespace Library.Network.ClientPackets
{
    public sealed class ZirconWorldEventRequest : Packet
    {
        public int RequestId { get; set; }
        public WorldEventAction Action { get; set; }
        public long Token { get; set; }
    }
}

namespace Library.Network.ServerPackets
{
    public sealed class ZirconWorldEventState : Packet
    {
        public int RequestId { get; set; }
        public bool Enabled { get; set; }
        public long Token { get; set; }
        public long Slot { get; set; }
        public WorldEventPhase Phase { get; set; }
        public string Name { get; set; } = "";
        public string Map { get; set; } = "";
        public string Region { get; set; } = "";
        public int Wave { get; set; }
        public int WaveKills { get; set; }
        public int WaveGoal { get; set; }
        public int TotalKills { get; set; }
        public int TotalGoal { get; set; }
        public int Personal { get; set; }
        public int Goal1 { get; set; }
        public int Goal2 { get; set; }
        public int Goal3 { get; set; }
        public int Gold1 { get; set; }
        public int Gold2 { get; set; }
        public int Gold3 { get; set; }
        public int Reward { get; set; }
        public bool Claimed { get; set; }
        public int MinimumLevel { get; set; }
        public int MonsterLevel { get; set; }
        public int SecondsRemaining { get; set; }
        public int SecondsToNext { get; set; }
        public string Status { get; set; } = "";
    }
}
