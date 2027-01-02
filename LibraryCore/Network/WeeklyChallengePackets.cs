namespace Library
{
    public enum WeeklyWindowAction { Inspect, Join, Claim, Close }
}

namespace Library.Network.ClientPackets
{
    public sealed class ZirconWeeklyRequest : Packet
    {
        public int RequestId { get; set; }
        public WeeklyWindowAction Action { get; set; }
        public long Token { get; set; }
        public int Reward { get; set; }
    }
}

namespace Library.Network.ServerPackets
{
    public sealed class ZirconWeeklyState : Packet
    {
        public int RequestId { get; set; }
        public long Token { get; set; }
        public bool Enabled { get; set; }
        public bool Joined { get; set; }
        public bool CanJoin { get; set; }
        public int ClaimableMask { get; set; }
        public int ClaimedMask { get; set; }
        public int MinimumLevel { get; set; }
        public int SecondsToReset { get; set; }
        public string Profile { get; set; } = "";
        public int HuntGoal { get; set; }
        public int HuntProgress { get; set; }
        public int HuntGold { get; set; }
        public int BossGoal { get; set; }
        public int BossProgress { get; set; }
        public int BossGold { get; set; }
        public int DaysGoal { get; set; }
        public int DaysProgress { get; set; }
        public int DailyGoal { get; set; }
        public int DailyProgress { get; set; }
        public int DaysGold { get; set; }
        public int BonusGold { get; set; }
        public string Status { get; set; } = "";
    }
}
