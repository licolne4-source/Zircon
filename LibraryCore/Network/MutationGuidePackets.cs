namespace Library.Network.ClientPackets
{
    public sealed class ZirconMutationGuideRequest : Packet
    {
        public int RequestId { get; set; }
    }
}

namespace Library.Network.ServerPackets
{
    public sealed class ZirconMutationGuideState : Packet
    {
        public int RequestId { get; set; }
        public bool Enabled { get; set; }
        public bool CurrentMapEligible { get; set; }
        public int ChanceBasisPoints { get; set; }
        public int MinimumMonsterLevel { get; set; }
        public int Rules { get; set; }
        public int Maps { get; set; }
        public string Vampiric { get; set; } = "";
        public string Berserker { get; set; } = "";
        public string Frozen { get; set; } = "";
        public string Explosive { get; set; } = "";
        public string Legendary { get; set; } = "";
        public string Status { get; set; } = "";
    }
}
