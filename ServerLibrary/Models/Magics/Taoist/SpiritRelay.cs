using Library;
using Server.DBModels;
using Server.Envir;
using Server.Models.Monsters;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using S = Library.Network.ServerPackets;

namespace Server.Models.Magics
{
    [MagicType(MagicType.SpiritRelay)]
    public class SpiritRelay : MagicObject
    {
        protected override Element Element => Element.Holy;
        public SpiritRelay(PlayerObject player, UserMagic magic) : base(player, magic) { }
        public override bool CanUseMagic() => Player.Class == MirClass.Taoist && base.CanUseMagic();

        private bool CanRelayTo(MapObject target) =>
            !Player.Dead && Player.Node != null && target != null &&
            CurrentMap != null && target.CurrentMap == CurrentMap &&
            target is not Doll && target is not BlockingObject &&
            !(target is MonsterObject mob && mob.PetOwner == Player) &&
            Player.CanAttackTarget(target) &&
            Functions.InRange(CurrentLocation, target.CurrentLocation, Globals.MagicRange);

        private bool ValidPet(MonsterObject pet, MapObject target) =>
            pet != null && pet.Node != null && !pet.Dead && pet.PetOwner == Player &&
            pet != target && pet.CurrentMap == CurrentMap && pet.AttackDelay > 0 &&
            Player.Pets.Contains(pet) &&
            Functions.InRange(CurrentLocation, pet.CurrentLocation, Globals.MagicRange) &&
            Functions.InRange(pet.CurrentLocation, target.CurrentLocation, 1);

        public override MagicCast MagicCast(MapObject target, Point location, MirDirection direction)
        {
            MonsterObject pet = CanRelayTo(target)
                ? Player.Pets.Where(x => ValidPet(x, target))
                    .OrderBy(x => Functions.Distance(x.CurrentLocation, target.CurrentLocation))
                    .ThenBy(x => x.ObjectID).FirstOrDefault()
                : null;
            if (pet == null)
            {
                Player.Enqueue(new S.UserLocation { Direction = Direction, Location = CurrentLocation });
                return new MagicCast { Return = true };
            }
            var response = new MagicCast { Ob = target };
            response.Targets.Add(target.ObjectID);
            ActionList.Add(new DelayedAction(SEnvir.Now.AddMilliseconds(500), ActionType.DelayMagic,
                Type, CurrentMap, target, pet));
            return response;
        }

        public override void MagicComplete(params object[] data)
        {
            MapObject target = (MapObject)data[2];
            MonsterObject pet = (MonsterObject)data[3];
            if ((Map)data[1] != CurrentMap || !CanRelayTo(target) || !ValidPet(pet, target) || !CanUseMagic()) return;

            pet.Broadcast(new S.ObjectEffect { ObjectID = pet.ObjectID, Effect = Effect.SpiritRelayImpact });
            target.Broadcast(new S.ObjectEffect { ObjectID = target.ObjectID, Effect = Effect.SpiritRelayImpact });
            Player.MagicAttack(new List<MagicType> { Type }, target);
        }

        public override int ModifyPowerAdditionner(bool primary, int power, MapObject ob, Stats stats = null, int extra = 0)
        {
            long value = (long)Math.Max(0, Player.GetSC()) * Math.Clamp(Magic.GetPower(), 0, 230) / 100;
            if (ob is PlayerObject || ob is MonsterObject { PetOwner: not null })
                value = value * 45 / 100;
            return (int)Math.Clamp((long)power + value, 0, int.MaxValue);
        }
    }
}
