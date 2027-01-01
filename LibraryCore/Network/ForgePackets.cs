using System.Collections.Generic;

namespace Library.Network.ClientPackets
{
    public sealed class ZirconForgeRequest : Packet
    {
        public int RequestId { get; set; }
        public ForgeWindowAction Action { get; set; }
        public int Slot { get; set; }
        public long Token { get; set; }
        public ForgeRuneType Rune { get; set; }
    }
}

namespace Library.Network.ServerPackets
{
    public sealed class ZirconForgeState : Packet
    {
        public int RequestId { get; set; }
        public int Slot { get; set; }
        public long Token { get; set; }
        public string ItemName { get; set; } = "";
        public int Rank { get; set; }
        public int Failures { get; set; }
        public int Chance { get; set; }
        public long GoldCost { get; set; }
        public string MaterialName { get; set; } = "";
        public int MaterialCount { get; set; }
        public string Bonus { get; set; } = "";
        public bool CanUpgrade { get; set; }
        public string UpgradeReason { get; set; } = "";
        public bool RunesEnabled { get; set; }
        public ForgeRuneType Rune1 { get; set; }
        public ForgeRuneType Rune2 { get; set; }
        public ForgeRuneType Rune3 { get; set; }
        public List<ForgeRuneOptionInfo> Options { get; set; } = new List<ForgeRuneOptionInfo>();
        public string Message { get; set; } = "";
    }
}
