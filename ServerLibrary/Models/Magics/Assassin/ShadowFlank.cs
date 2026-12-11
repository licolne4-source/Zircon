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
    [MagicType(MagicType.ShadowFlank)]
    public class ShadowFlank : MagicObject
    {
        protected override Element Element => Element.None;
        public ShadowFlank(PlayerObject player, UserMagic magic) : base(player, magic) { }
        public override bool CanUseMagic() => Player.Class == MirClass.Assassin && base.CanUseMagic();

        private bool ValidTarget(MapObject target) =>
            !Player.Dead && Player.Node != null && target != null &&
            CurrentMap != null && target.CurrentMap == CurrentMap &&
            target is not Doll && target is not BlockingObject &&
            Player.CanAttackTarget(target) && target.CurrentLocation != CurrentLocation &&
            Functions.InRange(CurrentLocation, target.CurrentLocation, 1);

        public override MagicCast MagicCast(MapObject target, Point location, MirDirection direction)
        {
            if (!ValidTarget(target))
            {
                Player.Enqueue(new S.UserLocation { Direction = Direction, Location = CurrentLocation });
                return new MagicCast { Return = true };
            }
            var response = new MagicCast { Ob = target };
            response.Targets.Add(target.ObjectID);
            ActionList.Add(new DelayedAction(SEnvir.Now.AddMilliseconds(350), ActionType.DelayMagic,
                Type, CurrentMap, target));
            return response;
        }

        public override void MagicComplete(params object[] data)
        {
            MapObject target = (MapObject)data[2];
            if ((Map)data[1] != CurrentMap || !ValidTarget(target) || !CanUseMagic()) return;

            // Rear three directions relative to the victim's current facing.
            int fromTarget = (int)Functions.DirectionFromPoint(target.CurrentLocation, CurrentLocation);
            int relative = (fromTarget - (int)target.Direction + 8) % 8;
            bool rear = relative >= 3 && relative <= 5;
            target.Broadcast(new S.ObjectEffect { ObjectID = target.ObjectID, Effect = Effect.ShadowFlankImpact });
            Player.Attack(target, new List<MagicType> { Type }, true, rear ? 80 : 0);
        }

        public override int ModifyPowerAdditionner(bool primary, int power, MapObject ob, Stats stats = null, int extra = 0)
        {
            int percent = Math.Clamp(Magic.GetPower(), 0, 180) + Math.Clamp(extra, 0, 80);
            long value = (long)Math.Max(0, power) * percent / 100;
            if (ob is PlayerObject || ob is MonsterObject { PetOwner: not null })
                value = value * 50 / 100;
            return (int)Math.Clamp(value, 0, int.MaxValue);
        }
    }
}
