using Server.Models;

namespace Server.Envir.Commands.Command.Player
{
    class Arena : AbstractCommand<IPlayerCommand>
    {
        public override string VALUE => "ARENA";
        public override void Action(PlayerObject player) => HuntArena.Join(player);
    }
}
