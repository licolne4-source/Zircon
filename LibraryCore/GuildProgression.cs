using System;

namespace Library
{
    public enum GuildBlessing { Training, Fortune }

    public static class GuildBonuses
    {
        public const int DurationMinutes = 60;
        public static int PassiveTier(int level) => Math.Clamp(level, 0, 20) / 5;
        public static int UnlockLevel(GuildBlessing kind) => kind == GuildBlessing.Training ? 3 : 7;
        public static int Price(GuildBlessing kind) => kind == GuildBlessing.Training ? 25000 : 40000;
        public static int Percent(GuildBlessing kind) => kind == GuildBlessing.Training ? 10 : 20;
    }

    public static class GuildContracts
    {
        public const int PartyTarget = 250;
        public const int BossTarget = 10;
        public const int PartyReward = 25000;
        public const int BossReward = 40000;

        public static DateTime WeekStart(DateTime utc) =>
            utc.Date.AddDays(-(((int)utc.DayOfWeek + 6) % 7));
    }

    public sealed class GuildProgressView
    {
        public int GuildIndex { get; set; }
        public int Level { get; set; }
        public int Experience { get; set; }
        public int Required { get; set; }
        public int Points { get; set; }
        public int Recruitment { get; set; }
        public int Warehouse { get; set; }
        public int Bounty { get; set; }
        public int PartyKills { get; set; }
        public int BossKills { get; set; }
        public int TrainingSeconds { get; set; }
        public int FortuneSeconds { get; set; }
    }
}
