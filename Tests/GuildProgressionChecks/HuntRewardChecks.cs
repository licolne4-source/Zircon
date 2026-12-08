using System.Drawing;
using System.Runtime.CompilerServices;
using Library;
using Library.SystemModels;
using MirDB;
using Server.DBModels;
using Server.Envir;
using Server.Models;

internal static class HuntRewardChecks
{
    internal static void Run(Session session)
    {
        SEnvir.BuffInfoList = session.GetCollection<BuffInfo>();
        SEnvir.UserMilestoneLogList = session.GetCollection<UserMilestoneLog>();
        var guild = session.GetCollection<GuildInfo>().CreateNewObject();
        guild.GuildLevel = 5;
        guild.TrainingUntilUtc = DateTime.UtcNow.AddHours(1);
        var map = new Map(session.GetCollection<MapInfo>().CreateNewObject());
        var info = session.GetCollection<MonsterInfo>().CreateNewObject();
        info.Experience = 100;
        info.IsBoss = true;

        PlayerObject Member()
        {
            var account = session.GetCollection<AccountInfo>().CreateNewObject();
            var member = session.GetCollection<GuildMemberInfo>().CreateNewObject();
            member.Guild = guild;
            member.Account = account;
            var character = session.GetCollection<CharacterInfo>().CreateNewObject();
            character.Account = account;
            character.Class = MirClass.Taoist;
            character.Level = 10;
            var player = (PlayerObject)RuntimeHelpers.GetUninitializedObject(typeof(PlayerObject));
            player.Character = character;
            player.CurrentMap = map;
            player.MaxExperience = 100000;
            player.TaggedMonsters = new();
            player.Stats = new();
            player.Equipment = new UserItem[Globals.EquipmentSize];
            return player;
        }

        var owner = Member();
        var ally = Member();
        var pet = new MonsterObject { MonsterInfo = info, PetOwner = owner, CurrentMap = map };
        pet.Node = new LinkedList<MapObject>().AddLast(pet);

        void Kill()
        {
            var boss = new MonsterObject { MonsterInfo = info, CurrentMap = map, CurrentHP = 1 };
            boss.Stats[Stat.Health] = 1;
            boss.Attacked(pet, 1, Element.None);
            if (!boss.Dead) throw new Exception("Test boss survived.");
        }

        Kill();
        if (owner.Experience != 112 || guild.HuntExperience != 100 || guild.WeeklyBossKills != 1 || guild.WeeklyPartyKills != 0)
            throw new Exception("Solo pet kill did not credit the Taoist, guild XP and boss contract.");

        owner.GroupMembers = ally.GroupMembers = [owner, ally];
        Kill();
        if (ally.Experience != 62.72M || owner.Experience != 174.72M || guild.HuntExperience != 225 || guild.WeeklyPartyKills != 1)
            throw new Exception("Same-guild party reward or Training bonus was incorrect.");

        ally.CurrentLocation = new Point(Config.MaxViewRange + 10, 0);
        Kill();
        if (ally.Experience != 62.72M || guild.WeeklyPartyKills != 1 || guild.HuntExperience != 325 || guild.WeeklyBossKills != 3)
            throw new Exception("Out-of-range guildmate affected group rewards.");
        Console.WriteLine("PASS: lethal Taoist pet attacks, player and party Training XP, guild XP, boss and party contracts, distance exclusion.");
    }
}
