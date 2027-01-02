namespace Library
{
    public enum HuntWindowAction { Inspect, Accept, Claim, Close }
    public enum DeLevelWindowAction { Inspect, Confirm, SetLock, Close }
}

namespace Library.Network.ClientPackets
{
    public sealed class ZirconHuntRequest : Packet
    {
        public int RequestId { get; set; }
        public HuntWindowAction Action { get; set; }
        public long Token { get; set; }
    }

    public sealed class ZirconDeLevelRequest : Packet
    {
        public int RequestId { get; set; }
        public DeLevelWindowAction Action { get; set; }
        public int Levels { get; set; }
        public long Token { get; set; }
        public bool Lock { get; set; }
    }
}

namespace Library.Network.ServerPackets
{
    public sealed class ZirconHuntState : Packet
    {
        public int RequestId { get; set; }
        public long Token { get; set; }
        public bool Enabled { get; set; }
        public bool CanAccept { get; set; }
        public bool CanClaim { get; set; }
        public string Monster { get; set; } = "";
        public string Map { get; set; } = "";
        public int Progress { get; set; }
        public int Goal { get; set; }
        public int Gold { get; set; }
        public string Status { get; set; } = "";
    }

    public sealed class ZirconDeLevelState : Packet
    {
        public int RequestId { get; set; }
        public long Token { get; set; }
        public bool Enabled { get; set; }
        public int Level { get; set; }
        public int Levels { get; set; }
        public int Target { get; set; }
        public int Floor { get; set; }
        public decimal LostExperience { get; set; }
        public long GoldCost { get; set; }
        public bool CanDeLevel { get; set; }
        public bool Locked { get; set; }
        public bool CanSetLock { get; set; }
        public int CooldownSeconds { get; set; }
        public int RecoveryTarget { get; set; }
        public int DeLevelCount { get; set; }
        public int RecoveredCount { get; set; }
        public int TotalLostLevels { get; set; }
        public string Status { get; set; } = "";
    }
}
