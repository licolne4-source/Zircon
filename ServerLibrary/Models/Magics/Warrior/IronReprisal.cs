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
    [MagicType(MagicType.IronReprisal)]
    public class IronReprisal : MagicObject
    {
        protected override Element Element => Element.None;

        public IronReprisal(PlayerObject player, UserMagic magic) : base(player, magic) { }

        public override bool CanUseMagic() => Player.Class == MirClass.Warrior && base.CanUseMagic();

        private bool ValidTarget(MapObject target) =>
            !Player.Dead && Player.Node != null && target != null &&
            CurrentMap != null && target.CurrentMap == CurrentMap &&
            target is not Doll && target is not BlockingObject &&
            Player.CanAttackTarget(target) &&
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

            // Sample HP at impact, not at cast time. The bonus is capped at 60 percentage points.
            long maxHP = Math.Max(1, Player.Stats[Stat.Health]);
            long missingHP = maxHP - Math.Clamp((long)Player.CurrentHP, 0, maxHP);
            int bonus = (int)Math.Min(60, missingHP * 80 / maxHP);
            target.Broadcast(new S.ObjectEffect { ObjectID = target.ObjectID, Effect = Effect.IronReprisalImpact });
            Player.Attack(target, new List<MagicType> { Type }, true, bonus);
        }

        public override int ModifyPowerAdditionner(bool primary, int power, MapObject ob, Stats stats = null, int extra = 0)
        {
            int percent = Math.Clamp(Magic.GetPower(), 0, 240) + Math.Clamp(extra, 0, 60);
            long value = (long)Math.Max(0, power) * percent / 100;
            if (ob is PlayerObject || ob is MonsterObject { PetOwner: not null })
                value = value * 50 / 100;
            return (int)Math.Clamp(value, 0, int.MaxValue);
        }
    }
}
