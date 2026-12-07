using System.Collections.Generic;

namespace Library.Network.ClientPackets
{
    // Action: 0 = preview, 1 = start, 2 = ranking, 3 = progress.
    public sealed class MythicChestOpenRequest : Packet
    {
        public int Slot { get; set; }
        public int ItemIndex { get; set; }
        public int DefinitionIndex { get; set; }
        public string RequestId { get; set; }
    }

    public sealed class MythicRiftShopRequest : Packet
    {
        public int ProfileIndex { get; set; }
        public int OfferIndex { get; set; } // zero = catalog
        public string RequestId { get; set; }
        public int ExpectedPrice { get; set; }
        public int ExpectedQuantity { get; set; }
        public int ExpectedItemIndex { get; set; }
        public int ExpectedTokenIndex { get; set; }
    }

    public sealed class MythicRiftRequest : Packet
    {
        public int Action { get; set; }
        public int ProfileIndex { get; set; }
        public int Level { get; set; }
        public bool Party { get; set; }
        public bool PreviousWeek { get; set; }
    }
}

namespace Library.Network.ServerPackets
{
    public sealed class MythicChestPreview : Packet
    {
        public bool Available { get; set; }
        public string Message { get; set; }
        public int Slot { get; set; }
        public int ItemIndex { get; set; }
        public int DefinitionIndex { get; set; }
        public string Name { get; set; }
        public int PityThreshold { get; set; }
        public int PityMisses { get; set; }
        public int PityRarity { get; set; }
        public bool Guaranteed { get; set; }
        public List<string> Odds { get; set; } = new();
    }

    public sealed class MythicChestResult : Packet
    {
        public string RequestId { get; set; }
        public bool Accepted { get; set; }
        public string Message { get; set; }
    }

    public sealed class MythicRiftShopOfferView
    {
        public int Index { get; set; }
        public int ItemIndex { get; set; }
        public string Name { get; set; }
        public int Quantity { get; set; }
        public int Price { get; set; }
        public int MinimumLevel { get; set; }
    }

    public sealed class MythicRiftShopView : Packet
    {
        public bool Available { get; set; }
        public int ProfileIndex { get; set; }
        public string ProfileName { get; set; }
        public int TokenIndex { get; set; }
        public string TokenName { get; set; }
        public long Balance { get; set; }
        public int UnlockedLevel { get; set; }
        public bool CanBuy { get; set; }
        public string Message { get; set; }
        public string RequestId { get; set; }
        public List<MythicRiftShopOfferView> Offers { get; set; } = new();
    }

    public sealed class MythicRiftView : Packet
    {
        public bool Available { get; set; }
        public int ProfileIndex { get; set; }
        public int Level { get; set; }
        public int UnlockedLevel { get; set; }
        public int HealthBonus { get; set; }
        public int DamageBonus { get; set; }
        public string Affixes { get; set; }
        public string KeyName { get; set; }
        public string RewardName { get; set; }
        public string TokenName { get; set; }
        public int RewardQuantity { get; set; }
        public int TokenQuantity { get; set; }
        public bool RewardsEnabled { get; set; }
        public int MonsterTarget { get; set; }
        public int BossTarget { get; set; }
        public int Minutes { get; set; }
        public int DeathPenalty { get; set; }
        public bool HasKey { get; set; }
        public bool PartyRequired { get; set; }
        public bool CanStart { get; set; }
        public string Message { get; set; }
        public List<int> ProfileIds { get; set; } = new();
        public List<string> ProfileNames { get; set; } = new();
        public bool RankingIncluded { get; set; }
        public string RankingTitle { get; set; }
        public List<string> Rankings { get; set; } = new();
    }

    public sealed class MythicRiftState : Packet
    {
        public bool HasRun { get; set; }
        public string RunId { get; set; }
        public string ProfileName { get; set; }
        public int Level { get; set; }
        public string Status { get; set; }
        public string Affixes { get; set; }
        public int RemainingSeconds { get; set; }
        public int MonstersKilled { get; set; }
        public int MonsterTarget { get; set; }
        public int BossesKilled { get; set; }
        public int BossTarget { get; set; }
        public int Deaths { get; set; }
        public int NextLevel { get; set; }
    }
}
