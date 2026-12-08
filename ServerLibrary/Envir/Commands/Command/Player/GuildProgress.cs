using Library;
using Server.DBModels;
using Server.Models;
using System;

namespace Server.Envir.Commands.Command.Player
{
    class GuildProgress : AbstractParameterizedCommand<IPlayerCommand>
    {
        public override string VALUE => "GUILDPROGRESS";
        public override int PARAMS_LENGTH => 1;

        public override void Action(PlayerObject player, string[] vals)
        {
            var member = player.Character.Account.GuildMember;
            var guild = member?.Guild;
            void Reply(string text) => player.Connection.ReceiveChat(text, MessageType.System);

            if (guild == null || guild.StarterGuild)
            {
                Reply("Join a player guild to unlock guild progression.");
                return;
            }

            if (vals.Length == 3 && vals[1].Equals("learn", StringComparison.OrdinalIgnoreCase))
            {
                string error = guild.LearnGuildTalent(vals[2], member.Permission);
                if (error != null) Reply(error);
                return;
            }

            int level = Math.Max(1, guild.GuildLevel);
            string xp = level >= GuildInfo.MaximumLevel ? "MAX" : $"{guild.HuntExperience}/{GuildInfo.ExperienceRequired(level)} XP";
            Reply($"{guild.GuildName} | Level {level}/{GuildInfo.MaximumLevel} | {xp} | Points: {guild.TalentPoints}");
            Reply($"Recruitment {guild.RecruitmentRank}/8 (+2 members), Warehouse {guild.WarehouseRank}/8 (+5 slots), Bounty {guild.BountyRank}/8 (+100 guild gold per boss per rank).");
            Reply("Leader: @GuildProgress learn Recruitment | Warehouse | Bounty (1 point, permanent).");
        }
    }
}
