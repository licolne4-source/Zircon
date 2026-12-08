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
    Console.WriteLine("PASS: registration, XP and levels, permissions, spending, caps, boss payouts and MirDB persistence.");
}
finally
{
    root.Delete(true);
}
