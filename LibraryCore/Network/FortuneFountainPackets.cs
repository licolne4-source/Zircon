using System.Collections.Generic;

namespace Library.Network.ClientPackets
{
    public sealed class FortuneFountainRequest : Packet
    {
        public FountainAction Action { get; set; }
        public long ViewId { get; set; }
        public long RoundId { get; set; }
        public int Angle { get; set; }
        public int ShopIndex { get; set; }
        public int SeasonIndex { get; set; }
        public FountainTalentBranch TalentBranch { get; set; }
        public int Page { get; set; }
        public bool Extra { get; set; }
    }
}

namespace Library.Network.ServerPackets
{
    public sealed class FortuneFountainState : Packet
    {
        public FountainPhase Phase { get; set; }
        public long ViewId { get; set; }
        public FountainTalentBranch TalentBranch { get; set; }
        public int TalentPointsTotal { get; set; }
        public int TalentPointsAvailable { get; set; }
        public bool TalentCanFreeReset { get; set; }
        public bool TalentCanScrollReset { get; set; }
        public System.DateTime TalentNextResetUtc { get; set; }
        public string TalentResetItemName { get; set; }
        public string TalentSummary { get; set; }
        public int AnglePenaltyPercent { get; set; } = 100;
        public List<string> RowHints { get; set; } = new List<string>();
        public int FortuneLevel { get; set; }
        public long FortuneXP { get; set; }
        public long LevelStartXP { get; set; }
        public long LevelNextXP { get; set; }
        public int XPAward { get; set; }
        public int SeasonAward { get; set; }
        public int SeasonIndex { get; set; }
        public string SeasonName { get; set; }
        public long SeasonScore { get; set; }
        public bool SeasonEarning { get; set; }
        public System.DateTime SeasonEndUtc { get; set; }
        public System.DateTime SeasonClaimUntilUtc { get; set; }
        public List<bool> RowEnabled { get; set; } = new List<bool>();
        public int TolerancePercent { get; set; }
        public int BestStreak { get; set; }
        public int DailyGood { get; set; }
        public int DailyMissionTarget { get; set; }
        public int DailyMissionBonus { get; set; }
        public bool DailyMissionClaimed { get; set; }
        public int ComboEvery { get; set; }
        public int ComboBonusPoints { get; set; }
        public int ComboAward { get; set; }
        public int MissionAward { get; set; }
        public long LifetimePoints { get; set; }
        public string Name { get; set; }
        public string Message { get; set; }
        public long RoundId { get; set; }
        public int Distance { get; set; }
        public int IdealAngle { get; set; }
        public int Angle { get; set; }
        public int PeriodMs { get; set; }
        public int TargetPower { get; set; }
        public int ActualPower { get; set; }
        public FountainGrade Grade { get; set; }
        public long Points { get; set; }
        public int FreeLeft { get; set; }
        public int ExtraLeft { get; set; }
        public string CoinName { get; set; }
        public long Coins { get; set; }
        public long TotalThrows { get; set; }
        public long Perfects { get; set; }
        public long WeeklyScore { get; set; }
        public int Streak { get; set; }
        public int Page { get; set; }
        public int PageCount { get; set; }
        public List<int> ShopIds { get; set; } = new List<int>();
        public List<string> Rows { get; set; } = new List<string>();
    }
}
