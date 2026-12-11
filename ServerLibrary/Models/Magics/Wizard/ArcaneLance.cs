using Library;
using Server.DBModels;
using Server.Envir;
using Server.Models.Monsters;
using System;
using System.Collections.Generic;
using System.Drawing;
using S = Library.Network.ServerPackets;

namespace Server.Models.Magics
{
    [MagicType(MagicType.ArcaneLance)]
    public class ArcaneLance : MagicObject
    {
        protected override Element Element => Element.Lightning;

        public ArcaneLance(PlayerObject player, UserMagic magic) : base(player, magic) { }

        public override bool CanUseMagic() => Player.Class == MirClass.Wizard && base.CanUseMagic();

        private bool ValidTarget(MapObject target) =>
            !Player.Dead && Player.Node != null && target != null &&
            CurrentMap != null && target.CurrentMap == CurrentMap &&
            target is not Doll && target is not BlockingObject &&
            Player.CanAttackTarget(target) &&
            Functions.InRange(CurrentLocation, target.CurrentLocation, Globals.MagicRange);

        public override MagicCast MagicCast(MapObject target, Point location, MirDirection direction)
        {
            if (!ValidTarget(target))
            {
                Player.Enqueue(new S.UserLocation { Direction = Direction, Location = CurrentLocation });
                return new MagicCast { Return = true };
            }

            var response = new MagicCast { Ob = target };
            response.Targets.Add(target.ObjectID);
            ActionList.Add(new DelayedAction(SEnvir.Now.AddMilliseconds(600), ActionType.DelayMagic,
                Type, CurrentMap, target));
            return response;
        }

        public override void MagicComplete(params object[] data)
        {
            MapObject target = (MapObject)data[2];
            if ((Map)data[1] != CurrentMap || !ValidTarget(target) || !CanUseMagic()) return;

            int distance = Functions.Distance(CurrentLocation, target.CurrentLocation);
            int rangeFactor = distance <= 3 ? 60 : distance <= 6 ? 100 : 140;
            target.Broadcast(new S.ObjectEffect { ObjectID = target.ObjectID, Effect = Effect.ArcaneLanceImpact });
            Player.MagicAttack(new List<MagicType> { Type }, target, extra: rangeFactor);
        }

        public override int ModifyPowerAdditionner(bool primary, int power, MapObject ob, Stats stats = null, int extra = 0)
        {
            long value = (long)Math.Max(0, Player.GetMC()) * Math.Clamp(Magic.GetPower(), 0, 250) / 100;
            value = value * Math.Clamp(extra, 60, 140) / 100;
            if (ob is PlayerObject || ob is MonsterObject { PetOwner: not null })
                value = value * 45 / 100;
            return (int)Math.Clamp((long)power + value, 0, int.MaxValue);
        }
    }
}
