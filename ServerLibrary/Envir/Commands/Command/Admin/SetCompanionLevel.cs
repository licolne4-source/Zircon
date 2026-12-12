using Library;
using Server.Envir.Commands.Exceptions;
using Server.Models;

namespace Server.Envir.Commands.Command.Admin
{
    class SetCompanionLevel : AbstractParameterizedCommand<IAdminCommand>
    {
        public override string VALUE => "SETCOMPANIONLEVEL";
        public override int PARAMS_LENGTH => 2;

        public override void Action(PlayerObject player, string[] vals)
        {
            if (vals.Length < PARAMS_LENGTH)
                ThrowNewInvalidParametersException();

            int level;
            if (!int.TryParse(vals[1], out level) || level <= 0 || CompanionAdventures.FindLevel(SEnvir.CompanionLevelInfoList.Binding, level) == null)
                ThrowNewInvalidParametersException();

            if (player.Companion == null)
                throw new UserCommandException(string.Format("{0} does not have a companion active.", player.Name));

            player.Companion.UserCompanion.Level = level;
            player.Companion.UserCompanion.Experience = 0;
            player.Companion.RefreshStats();
            player.Companion.CheckSkills();
            player.Companion.SendLevelUpdate();
        }
    }
}
