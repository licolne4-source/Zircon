using System;
using System.Collections.Generic;

namespace Library.Network.CodexPackets
{
    public enum CodexAction
    {
        Overview, Monsters, Bosses, Regions, Skills, Rewards, Ranking,
        PurchaseSkill, FreeReset, ClaimReward, Nemesis, FollowTrace, UseBait
    }

    // Only the server determines requirements, prices, balances and results.
    public sealed class CodexRequest : Packet
    {
        public CodexAction Action { get; set; }
        public int Offset { get; set; }
        public int Category { get; set; }
        public string Id { get; set; }
        public int ExpectedRank { get; set; }
        public int RequestId { get; set; }
    }

    public sealed class CodexResponse : Packet
    {
        public CodexAction Action { get; set; }
        public int RequestId { get; set; }
        public string Result { get; set; }
        public string Data { get; set; }
    }

    // JSON view models keep the network packet surface small. No server DB objects are sent.
    public sealed record CodexMonsterView(int Index, string Name, string Region, bool Boss, int Kills,
        int RequiredKills, int Rank, int MaximumRank);
    public sealed record CodexRegionView(string Name, int Mastered, int Eligible, int Percent, int AwardedTier);
    public sealed record CodexSkillView(string Id, string Branch, int Rank, int MaximumRank,
        long NextCost, int BonusPercent, string Requires, int RequiredRank, bool CanPurchase);
    public sealed record CodexRewardView(string Id, string Name, string Requirement, int Target, int Progress,
        int Points, string Title, int ItemIndex, int ItemCount, bool Claimed);
    public sealed record CodexRankView(int Rank, string Name, MirClass Class, int Level, long Score);

    public sealed class CodexView
    {
        public long EarnedPoints { get; set; }
        public long SpentPoints { get; set; }
        public long AvailablePoints { get; set; }
        public long NextFreeResetUnixSeconds { get; set; }
        public bool FreeResetEnabled { get; set; }
        public bool ItemResetEnabled { get; set; }
        public int Total { get; set; }
        public int Offset { get; set; }
        public int Category { get; set; }
        public string HuntHint { get; set; }
        public int HuntStage { get; set; }
        public int HuntFragments { get; set; }
        public int OwnRank { get; set; }
        public long UpdatedUnixSeconds { get; set; }
        public List<string> Titles { get; set; } = new();
        public List<CodexMonsterView> Monsters { get; set; } = new();
        public List<CodexRegionView> Regions { get; set; } = new();
        public List<CodexSkillView> Skills { get; set; } = new();
        public List<CodexRewardView> Rewards { get; set; } = new();
        public List<CodexRankView> Ranking { get; set; } = new();
    }
}
