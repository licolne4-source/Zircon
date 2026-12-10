using Library;
using Library.Network.ClientPackets;
using Server.Models;

namespace Server.Envir.Commands.Command.Player
{
    class Fortune : AbstractCommand<IPlayerCommand>
    {
        public override string VALUE => "FORTUNE";

        public override void Action(PlayerObject player)
        {
            player.HandleFountainRequest(new FortuneFountainRequest { Action = FountainAction.Open });
        }
    }
}
