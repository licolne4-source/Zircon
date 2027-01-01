using Library;
using Server.DBModels;
using Server.Envir;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;

namespace Server.Models.Magics
{
    [MagicType(MagicType.Massacre)]
    public class Massacre : MagicObject
    {
        protected override Element Element => Element.None;
        public override bool HasMassacre => true;

        public Massacre(PlayerObject player, UserMagic magic) : base(player, magic)
        {
            //Custom Skill
        }

        public override void AttackCompletePassive(MapObject target, List<MagicType> types)
        {
            var guard = MidHighRateRuntime.Massacre;
            if (guard != null)
            {
                QueueGuardedWave(target, types, guard);
                return;
            }

            // Legacy path, retained for A/B testing.
            if (target?.Node != null && target.Dead && target.Race == ObjectType.Monster && target.CurrentHP < 0)
            {
                if (CanUseMagic())
                {
                    types.Add(MagicType.Massacre);

                    var power = Math.Abs(target.CurrentHP) * Magic.GetPower() / 100;

                    foreach (MapObject t in Player.GetTargets(CurrentMap, target.CurrentLocation, 1))
                    {
                        if (t.Race != ObjectType.Monster) continue;

                        MonsterObject mob = (MonsterObject)t;

                        if (mob.MonsterInfo.IsBoss) continue;

                        var delay = SEnvir.Now.AddMilliseconds(600);

                        ActionList.Add(new DelayedAction(delay, ActionType.DelayAttack, t, types, false, power));
                    }
                }
            }
        }

        private void QueueGuardedWave(MapObject target, List<MagicType> types, MidHighMassacrePolicy guard)
        {
            if (Player.Node == null || Player.Dead || CurrentMap == null ||
                target is not MonsterObject source || source.Node == null || source.CurrentMap != CurrentMap ||
                !MidHighMassacrePolicy.CanTrigger(types.Contains(Type), source.Dead, source.CurrentHP) ||
                !CanUseMagic()) return;

            int power = MidHighMassacrePolicy.OverkillPower(source.CurrentHP, Magic.GetPower());
            if (power <= 0) return;

            Map map = CurrentMap;
            Point center = source.CurrentLocation;
            var eligible = Player.GetTargets(map, center, MidHighMassacrePolicy.Radius)
                .OfType<MonsterObject>()
                .Where(mob => !mob.MonsterInfo.IsBoss && mob.CurrentMap == map)
                .OrderBy(mob => Functions.Distance(center, mob.CurrentLocation))
                .ThenBy(mob => mob.ObjectID);

            DateTime delay = SEnvir.Now.AddMilliseconds(MidHighMassacrePolicy.DelayMilliseconds);
            foreach (MonsterObject mob in guard.LimitDistinct(eligible))
            {
                // Capture the original map and death cell, not a mutable attack-skill list.
                ActionList.Add(new DelayedAction(delay, ActionType.DelayMagic, Type, mob, map, center, power));
            }
        }

        public override void MagicComplete(params object[] data)
        {
            if (MidHighRateRuntime.Massacre == null || data.Length != 5 ||
                data[1] is not MonsterObject mob || data[2] is not Map map ||
                data[3] is not Point center || data[4] is not int power ||
                power <= 0 || Player.Node == null || Player.Dead || CurrentMap != map ||
                mob.CurrentMap != map || mob.MonsterInfo.IsBoss ||
                !Player.CanAttackTarget(mob) || !CanUseMagic() ||
                !MidHighMassacrePolicy.InRadius(mob.CurrentLocation.X, mob.CurrentLocation.Y, center.X, center.Y))
                return;

            // This hit is explicitly Massacre-only; its own kills cannot queue another wave.
            Player.Attack(mob, new List<MagicType> { Type }, false, power);
        }
    }
}
