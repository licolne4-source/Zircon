using Library;
using Server.DBModels;
using Server.Envir;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using S = Library.Network.ServerPackets;

namespace Server.Models.Magics
{
    [MagicType(MagicType.RallyingCry)]
    public class RallyingCry : MagicObject
    {
        protected override Element Element => Element.None;
        public override bool UpdateCombatTime => false;

        public RallyingCry(PlayerObject player, UserMagic magic) : base(player, magic) { }

        public override bool CanUseMagic() => Player.Class == MirClass.Warrior && base.CanUseMagic();

        public override MagicCast MagicCast(MapObject target, Point location, MirDirection direction)
        {
            if (CurrentMap == null || Player.Dead || Player.Node == null)
                return new MagicCast { Return = true };

            var response = new MagicCast { Ob = Player, Direction = MirDirection.Down };
            response.Targets.Add(Player.ObjectID);
            ActionList.Add(new DelayedAction(SEnvir.Now.AddMilliseconds(250), ActionType.DelayMagic,
                Type, CurrentMap));
            return response;
        }

        public override void MagicComplete(params object[] data)
        {
            if (Player.Dead || Player.Node == null || CurrentMap != (Map)data[1] || !CanUseMagic()) return;
            int amount = Math.Clamp(Magic.GetPower(), 0, 8);
            if (amount <= 0) return;

            var recipients = new List<PlayerObject> { Player };
            if (Player.GroupMembers != null)
                recipients.AddRange(Player.GroupMembers.Where(member => member != Player &&
                    member.Node != null && !member.Dead && member.CurrentMap == CurrentMap &&
                    Functions.InRange(CurrentLocation, member.CurrentLocation, 3))
                    .OrderBy(member => Functions.Distance(CurrentLocation, member.CurrentLocation))
                    .ThenBy(member => member.ObjectID).Take(3));

            bool applied = false;
            foreach (PlayerObject recipient in recipients)
            {
                if (recipient.Dead || recipient.Node == null || recipient.CurrentMap != CurrentMap) continue;
                var existing = recipient.Buffs.FirstOrDefault(x => x.Type == BuffType.RallyingCry);
                if (existing != null && existing.RemainingTime > TimeSpan.Zero && existing.Extra > amount) continue;

                recipient.BuffAdd(BuffType.RallyingCry, TimeSpan.FromSeconds(6),
                    new Stats { [Stat.DCPercent] = amount, [Stat.MCPercent] = amount, [Stat.SCPercent] = amount },
                    true, false, TimeSpan.Zero, extra: amount);
                recipient.Broadcast(new S.ObjectEffect { ObjectID = recipient.ObjectID, Effect = Effect.RallyingCryCast });
                applied = true;
            }
            if (applied) Player.LevelMagic(Magic);
        }
    }
}
