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
    [MagicType(MagicType.SpiritSanctuary)]
    public class SpiritSanctuary : MagicObject
    {
        protected override Element Element => Element.None;
        public override bool UpdateCombatTime => false;

        public SpiritSanctuary(PlayerObject player, UserMagic magic) : base(player, magic)
        {
        }

        public override bool CanUseMagic() => Player.Class == MirClass.Taoist && base.CanUseMagic();

        public override MagicCast MagicCast(MapObject target, Point location, MirDirection direction)
        {
            var response = new MagicCast { Ob = null };
            if (CurrentMap == null) return new MagicCast { Return = true };

            response.Targets.Add(Player.ObjectID);
            ActionList.Add(new DelayedAction(SEnvir.Now.AddMilliseconds(250), ActionType.DelayMagic,
                Type, CurrentMap));
            return response;
        }

        public override void MagicComplete(params object[] data)
        {
            if (Player.Dead || Player.Node == null || (Map)data[1] != CurrentMap) return;

            int reduction = Math.Clamp(Magic.GetPower(), 0, 50);
            if (reduction <= 0) return;

            var recipients = new List<PlayerObject> { Player };
            if (Player.GroupMembers != null)
            {
                recipients.AddRange(Player.GroupMembers
                    .Where(member => member != Player && member.Node != null && !member.Dead &&
                        member.CurrentMap == CurrentMap &&
                        Functions.InRange(CurrentLocation, member.CurrentLocation, 3))
                    .OrderBy(member => Functions.Distance(CurrentLocation, member.CurrentLocation))
                    .ThenBy(member => member.ObjectID)
                    .Take(3));
            }

            bool applied = false;
            foreach (PlayerObject recipient in recipients)
            {
                if (recipient.Node == null || recipient.Dead || recipient.CurrentMap != CurrentMap) continue;
                var existing = recipient.Buffs.FirstOrDefault(x => x.Type == BuffType.SpiritSanctuary);
                if (existing != null && existing.RemainingTime > TimeSpan.Zero && existing.Extra > reduction)
                    continue;

                recipient.BuffAdd(BuffType.SpiritSanctuary, TimeSpan.FromSeconds(8), new Stats(),
                    true, false, TimeSpan.Zero, extra: reduction);
                recipient.Broadcast(new S.ObjectEffect { ObjectID = recipient.ObjectID, Effect = Effect.SpiritSanctuaryCast });
                applied = true;
            }

            if (applied) Player.LevelMagic(Magic);
        }

        internal static int ReduceDamage(int damage, int percent, bool pvp)
        {
            if (damage <= 0) return damage;
            percent = Math.Clamp(percent, 0, 50);
            if (pvp) percent /= 2;
            return damage - (int)((long)damage * percent / 100);
        }
    }
}
