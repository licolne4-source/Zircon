using Library;
using Library.SystemModels;
using MirDB;
using Server.DBModels;
using Server.Envir;
using Server.Envir.Commands;

static void Check(bool success, string message)
{
    if (!success) throw new Exception(message);
}

var root = Directory.CreateTempSubdirectory("zircon-guild-");
try
{
    Session Open()
    {
        var path = root.FullName + Path.DirectorySeparatorChar;
        var db = new Session(SessionMode.Users, path, path) { BackUp = false };
        db.Initialize(typeof(ItemInfo).Assembly, typeof(GuildInfo).Assembly);
        return db;
    }

    SEnvir.Random = new Random(11);
    var session = Open();
    var guild = session.GetCollection<GuildInfo>().CreateNewObject();
    Check(new PlayerCommandHandler().CommandExists("GuildProgress"), "Command registration");
    guild.StarterGuild = true;
    guild.RecordHunt(true, 3);
    Check(guild.HuntExperience == 0 && guild.TalentPoints == 0, "Starter guild");
    guild.StarterGuild = false;
    guild.RecordHunt(false, 0);
    Check(guild.GuildLevel == 1 && guild.HuntExperience == 10, "Legacy guild starts at one");
    guild.RecordHunt(true, 8);
    Check(guild.GuildLevel == 2 && guild.HuntExperience == 85 && guild.TalentPoints == 1, "Group cap and rollover");
    Check(guild.LearnGuildTalent("Bounty", GuildPermission.None) != null, "Permission");
    Check(guild.LearnGuildTalent("invalid", GuildPermission.Leader) != null && guild.TalentPoints == 1, "Invalid talent");
    Check(guild.LearnGuildTalent("bounty", GuildPermission.Leader) == null && guild.TalentPoints == 0, "Purchase");
    Check(guild.LearnGuildTalent("warehouse", GuildPermission.Leader) != null, "Overspend");
    guild.RecordHunt(true, 0);
    session.Save(true);
    guild = Open().GetCollection<GuildInfo>().Binding.Single();
    Check(guild.GuildLevel == 2 && guild.HuntExperience == 185 && guild.BountyRank == 1 &&
          guild.GuildFunds == 100 && guild.DailyGrowth == 100, "MirDB round trip");

    for (int level = 2; level < 20; level++)
    {
        guild.HuntExperience = GuildInfo.ExperienceRequired(level) - 1;
        guild.RecordHunt(false, 0);
        Check(guild.GuildLevel == level + 1, "Level threshold");
    }
    guild.RecordHunt(true, 2);
    Check(guild.HuntExperience == 0 && guild.TalentPoints == 18 && guild.GuildFunds == 200, "Endgame bounty");
    guild.StorageSize = 498;
    guild.MemberLimit = 99;
    Check(guild.LearnGuildTalent("Warehouse", GuildPermission.Leader) == null && guild.StorageSize == 500, "Storage cap");
    Check(guild.LearnGuildTalent("Recruitment", GuildPermission.Leader) == null && guild.MemberLimit == 100, "Member cap");
    Check(guild.LearnGuildTalent("Warehouse", GuildPermission.Leader) != null && guild.TalentPoints == 16, "Full storage");
    for (int rank = 2; rank <= GuildInfo.MaximumTalentRank; rank++)
        Check(guild.LearnGuildTalent("Bounty", GuildPermission.Leader) == null, "Bounty rank");
    Check(guild.LearnGuildTalent("Bounty", GuildPermission.Leader) != null && guild.BountyRank == 8, "Maximum rank");
    var now = new DateTime(2026, 12, 8, 12, 0, 0, DateTimeKind.Utc);
    var leader = GuildPermission.Leader;
    session = Open();
    guild = session.GetCollection<GuildInfo>().Binding.Single();
    guild.GuildFunds = 65000;
    Check(guild.BuyBlessing(GuildBlessing.Training, leader, now) != null, "Level gate");
    guild.GuildLevel = 20;
    Check(guild.HuntBonusPercent(GuildBlessing.Training, now) == 8 &&
          guild.HuntBonusPercent(GuildBlessing.Fortune, now) == 12, "Passive milestones");
    Check(guild.BuyBlessing(GuildBlessing.Training, GuildPermission.None, now) != null, "Shop permission");
    long growth = guild.DailyGrowth;
    Check(guild.BuyBlessing(GuildBlessing.Training, leader, now) == null, "Training purchase");
    Check(guild.BuyBlessing(GuildBlessing.Training, leader, now) != null, "Duplicate purchase");
    Check(guild.BuyBlessing(GuildBlessing.Fortune, leader, now) == null, "Concurrent blessings");
    Check(guild.GuildFunds == 0 && guild.DailyGrowth == growth - 65000, "Treasury reconciliation");
    session.Save(true);
    guild = Open().GetCollection<GuildInfo>().Binding.Single();
    Check(guild.HuntBonusPercent(GuildBlessing.Training, now) == 18 &&
          guild.HuntBonusPercent(GuildBlessing.Fortune, now) == 32, "Reloaded active bonuses");
    var packet = guild.GetUpdatePacket();
    packet.Progress = guild.GetProgressView(now.AddMinutes(15));
    var decoded = (Library.Network.ServerPackets.GuildUpdate)Library.Network.Packet.ReceivePacket(packet.GetPacketBytes(), out _);
    Check(decoded.Progress.FortuneSeconds == 2700 && decoded.Progress.Level == 20, "Client progress snapshot");
    Check(guild.HuntBonusPercent(GuildBlessing.Training, now.AddHours(1)) == 8, "Expiry boundary");
    Check(guild.BuyBlessing(GuildBlessing.Fortune, leader, now.AddHours(1)) != null, "Insufficient funds");
    guild.StarterGuild = true;
    Check(guild.HuntBonusPercent(GuildBlessing.Training, now) == 0 && guild.GetProgressView(now) == null, "Starter exclusion");
    session = Open();
    guild = session.GetCollection<GuildInfo>().CreateNewObject();
    guild.GuildLevel = 20;
    var sunday = new DateTime(2026, 12, 13, 23, 59, 59, DateTimeKind.Utc);
    for (int i = 0; i < GuildContracts.PartyTarget - 1; i++)
        guild.RecordHunt(false, 3, sunday);
    for (int i = 0; i < GuildContracts.BossTarget - 1; i++)
        guild.RecordHunt(true, 0, sunday);
    Check(guild.GuildFunds == 0 && guild.WeeklyPartyKills == 249 && guild.WeeklyBossKills == 9, "Contract qualification");
    guild.RecordHunt(true, 1, sunday);
    guild.RecordHunt(true, 1, sunday);
    Check(guild.GuildFunds == 65000 && guild.DailyGrowth == 65000, "Both contracts paid exactly once");
    int contractGuild = guild.Index;
    session.Save(true);
    guild = Open().GetCollection<GuildInfo>().Binding.Single(g => g.Index == contractGuild);
    guild.RecordHunt(true, 1, sunday);
    Check(guild.GetProgressView(sunday).PartyKills == 250 && guild.GuildFunds == 65000, "Contract reload");
    var monday = sunday.AddSeconds(1);
    Check(guild.GetProgressView(monday).BossKills == 0, "New week visible before first kill");
    guild.RecordHunt(true, 0, monday);
    Check(guild.WeeklyPartyKills == 0 && guild.WeeklyBossKills == 1 && guild.GuildFunds == 65000, "Monday rollover");
    Console.WriteLine("PASS: weekly group and boss goals, simultaneous completion, single payout, restart and UTC rollover.");
    Console.WriteLine("PASS: shop permissions and level gates, treasury, stacked bonuses, expiry, persistence and wire data.");
    HuntRewardChecks.Run(session);
    Console.WriteLine("PASS: registration, XP and levels, permissions, spending, caps, boss payouts and MirDB persistence.");
}
finally
{
    root.Delete(true);
}
