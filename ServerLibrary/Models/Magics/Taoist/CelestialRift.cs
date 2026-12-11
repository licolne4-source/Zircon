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
    [MagicType(MagicType.CelestialRift)]
    public class CelestialRift : MagicObject
    {
        protected override Element Element => Element.Holy;

        public CelestialRift(PlayerObject player, UserMagic magic) : base(player, magic)
        {
        }

        public override bool CanUseMagic() => Player.Class == MirClass.Taoist && base.CanUseMagic();

        public override MagicCast MagicCast(MapObject target, Point location, MirDirection direction)
        {
            Map map = CurrentMap;
            if (map == null || map.GetCell(location) == null ||
                !Functions.InRange(CurrentLocation, location, Globals.MagicRange))
            {
                Player.Enqueue(new S.UserLocation { Direction = Direction, Location = CurrentLocation });
                return new MagicCast { Return = true };
            }

            var response = new MagicCast();
            response.Locations.Add(location);

            int percent = Math.Clamp(Magic.GetPower(), 0, 300);
            int basePower = (int)Math.Min(int.MaxValue, (long)Math.Max(0, Player.GetSC()) * percent / 100);

            map.Broadcast(location, new S.MapEffect { Location = location, Effect = Effect.CelestialRiftMark });
            ActionList.Add(new DelayedAction(SEnvir.Now.AddSeconds(1), ActionType.DelayMagic,
                Type, map, location, basePower));

            return response;
        }

        public override void MagicComplete(params object[] data)
        {
            var map = (Map)data[1];
            var location = (Point)data[2];
            int basePower = (int)data[3];

            if (Player.Dead || Player.Node == null || map != CurrentMap ||
                !Functions.InRange(CurrentLocation, location, Globals.MagicRange))
                return;

            map.Broadcast(location, new S.MapEffect { Location = location, Effect = Effect.CelestialRiftBurst });

            var targets = Player.GetTargets(map, location, 2)
                .OrderBy(x => Functions.Distance(location, x.CurrentLocation))
                .ThenBy(x => x.ObjectID).ToList();

            int attempted = 0, pvpTargets = 0;
            bool hit = false;
            var types = new List<MagicType> { Type };

            foreach (MapObject ob in targets)
            {
                if (attempted >= 5 || Player.Dead || Player.CurrentMap != map) break;
                if (ob.CurrentMap != map || !Player.CanAttackTarget(ob) ||
                    !Functions.InRange(CurrentLocation, ob.CurrentLocation, Globals.MagicRange)) continue;

                bool pvp = IsPvP(ob);
                if (pvp && pvpTargets >= 2) continue;
                if (pvp) pvpTargets++;
                attempted++;

                bool central = Functions.InRange(location, ob.CurrentLocation, 1);
                if (Player.MagicAttack(types, ob, central, extra: basePower) > 0)
                    hit = true;
            }

            if (hit && !Player.Dead) Player.LevelMagic(Magic);
        }

        private static bool IsPvP(MapObject target) =>
            target is PlayerObject || target is MonsterObject { PetOwner: not null };

        public override int ModifyPowerAdditionner(bool primary, int power, MapObject ob, Stats stats = null, int extra = 0)
        {
            long value = Math.Max(0, extra);
            if (!primary) value = value * 65 / 100;
            if (IsPvP(ob)) value = value * 45 / 100;
            return (int)Math.Clamp((long)power + value, 0, int.MaxValue);
        }

        // Train only once per cast, not once for every target in the rift.
        public override void MagicAttackSuccess(MapObject ob, int damageDealt) { }
    }
}
