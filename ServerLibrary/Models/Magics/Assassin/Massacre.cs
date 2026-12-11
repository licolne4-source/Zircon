using Library;
using Server.DBModels;
using Server.Envir;
using Server.Models.Monsters;
using System;
using System.Drawing;
using System.Linq;

namespace Server.Models.Magics
{
    [MagicType(MagicType.Massacre)]
    public class Massacre : MagicObject
    {
        private DateTime nextProcTime;

        protected override Element Element => Element.None;

        public Massacre(PlayerObject player, UserMagic magic) : base(player, magic)
        {
        }

        public override bool CanUseMagic() => Player.Class == MirClass.Assassin && base.CanUseMagic();

        internal bool CanTriggerFrom(MapObject target) =>
            !Player.Dead && Player.Node != null && SEnvir.Now >= nextProcTime &&
            IsEligibleMonster(target) && Player.CanAttackTarget(target) &&
            target.CurrentMap == CurrentMap &&
            Functions.InRange(CurrentLocation, target.CurrentLocation, 2);

        private static bool IsEligibleMonster(MapObject target) =>
            target is MonsterObject monster && target is not Doll && target is not BlockingObject &&
            monster.PetOwner == null && monster.MonsterInfo != null &&
            !monster.MonsterInfo.IsBoss && monster.Stats[Stat.Invincibility] == 0;

        internal void TryTrigger(Map map, Point location, long overkill)
        {
            if (!CanUseMagic() || Player.Dead || Player.Node == null || map == null || map != CurrentMap ||
                !Functions.InRange(CurrentLocation, location, 2) ||
                SEnvir.Now < nextProcTime || overkill <= 0)
                return;

            // Preserve the existing MagicInfo overkill percentage while bounding
            // it independently of huge critical/overkill values.
            int rate = Math.Clamp(Magic.GetPower(), 0, 100);
            int dcCapPercent = Math.Clamp(Config.MassacreMaxDamagePercentOfDC, 0, 300);
            long dcLimit = (long)Math.Max(0, Player.GetDC()) * dcCapPercent / 100;
            int power = (int)Math.Clamp(Math.Min(overkill * rate / 100, dcLimit), 0L, int.MaxValue);

            if (power <= 0) return;

            int cooldown = Math.Clamp(Config.MassacreCooldownMs, 500, 30000);
            nextProcTime = SEnvir.Now.AddMilliseconds(cooldown);

            // One non-recursive delayed wave. Never share/mutate a normal attack's spell list.
            ActionList.Add(new DelayedAction(SEnvir.Now.AddMilliseconds(600), ActionType.DelayMagic,
                Type, map, location, power));
        }

        public override MagicCast MagicCast(MapObject target, Point location, MirDirection direction) =>
            new MagicCast { Return = true };

        public override void MagicComplete(params object[] data)
        {
            var map = (Map)data[1];
            var location = (Point)data[2];
            int rawPower = (int)data[3];

            if (Player.Dead || Player.Node == null || map != CurrentMap ||
                !Functions.InRange(CurrentLocation, location, 2))
                return;

            int radius = Math.Clamp(Config.MassacreRadius, 1, 2);
            int maxTargets = Math.Clamp(Config.MassacreMaxTargets, 1, 5);
            int hpPercent = Math.Clamp(Config.MassacreMaxTargetHPPercent, 1, 50);

            var targets = Player.GetTargets(map, location, radius)
                .Where(IsEligibleMonster)
                .OrderBy(target => Functions.Distance(location, target.CurrentLocation))
                .ThenBy(target => target.ObjectID)
                .Take(maxTargets)
                .ToList();

            bool hit = false;
            foreach (MonsterObject target in targets.Cast<MonsterObject>())
            {
                if (Player.Dead || Player.CurrentMap != map) break;
                if (!IsEligibleMonster(target) || !Player.CanAttackTarget(target) ||
                    target.CurrentMap != map ||
                    !Functions.InRange(location, target.CurrentLocation, radius) ||
                    !Functions.InRange(CurrentLocation, target.CurrentLocation, radius + 2)) continue;

                // Unlike the old Massacre path, apply normal physical AC and resistance.
                long damage = Math.Clamp((long)rawPower - target.GetAC(), 0L, int.MaxValue);
                int resistance = target.Stats.GetResistanceValue(Element.None);
                damage -= damage * resistance / (resistance < 0 ? 5 : 10);

                int cap = (int)((long)Math.Max(0, target.Stats[Stat.Health]) * hpPercent / 100);
                int finalPower = (int)Math.Clamp(damage, 0L, cap);
                if (finalPower <= 0)
                {
                    target.Blocked();
                    continue;
                }

                // Normal monster ownership/death/reward flow but no Player.Attack,
                // no second Massacre proc, no additional crit/lifesteal/status rolls.
                if (target.AttackedByMassacre(Player, finalPower, cap) > 0) hit = true;
            }

            if (hit && !Player.Dead) Player.LevelMagic(Magic);
        }
    }
}
