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
    [MagicType(MagicType.ManaSiphon)]
    public class ManaSiphon : MagicObject
    {
        protected override Element Element => Element.Wind;
        public ManaSiphon(PlayerObject player, UserMagic magic) : base(player, magic) { }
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
            ActionList.Add(new DelayedAction(SEnvir.Now.AddMilliseconds(500), ActionType.DelayMagic,
                Type, CurrentMap, target));
            return response;
        }

        public override void MagicComplete(params object[] data)
        {
            MapObject target = (MapObject)data[2];
            if ((Map)data[1] != CurrentMap || !ValidTarget(target) || !CanUseMagic()) return;

            bool recoveryEligible = target is MonsterObject { PetOwner: null };
            int before = Math.Max(0, target.CurrentHP);
            target.Broadcast(new S.ObjectEffect { ObjectID = target.ObjectID, Effect = Effect.ManaSiphonImpact });
            int damage = Player.MagicAttack(new List<MagicType> { Type }, target);
            if (!recoveryEligible || damage <= 0 || Player.Dead || Player.Node == null) return;

            // Credit only HP actually removed (not reported overkill or shield absorption).
            long hpLost = Math.Max(0L, (long)before - Math.Max(0, target.CurrentHP));
            long restored = Math.Min(Math.Min(hpLost, damage) * 20 / 100, (long)Math.Max(0, Player.Stats[Stat.Mana]) * 5 / 100);
            restored = Math.Min(restored, Math.Max(0L, (long)Player.Stats[Stat.Mana] - Player.CurrentMP));
            if (restored > 0) Player.ChangeMP((int)restored);
        }

        public override int ModifyPowerAdditionner(bool primary, int power, MapObject ob, Stats stats = null, int extra = 0)
        {
            long value = (long)Math.Max(0, Player.GetMC()) * Math.Clamp(Magic.GetPower(), 0, 200) / 100;
            if (ob is PlayerObject || ob is MonsterObject { PetOwner: not null })
                value = value * 45 / 100;
            return (int)Math.Clamp((long)power + value, 0, int.MaxValue);
        }
    }
}
