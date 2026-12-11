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
    [MagicType(MagicType.Parasite)]
    public class Parasite : MagicObject
    {
        protected override Element Element => Element.None;

        public Parasite(PlayerObject player, UserMagic magic) : base(player, magic)
        {
        }

        internal static bool IsWildMonster(MapObject target) =>
            target is MonsterObject monster && monster.PetOwner == null;

        internal static int ScaleDamage(int damage, int percent) =>
            (int)Math.Clamp((long)Math.Max(0, damage) * Math.Clamp(percent, 0, 1000) / 100, 0, int.MaxValue);

        public override MagicCast MagicCast(MapObject target, Point location, MirDirection direction)
        {
            var response = new MagicCast { Ob = target };

            if (!Player.CanAttackTarget(target) || target.CurrentMap != CurrentMap)
            {
                response.Locations.Add(location);
                response.Ob = null;
                return response;
            }

            response.Targets.Add(target.ObjectID);

            var delay = SEnvir.Now.AddMilliseconds(500 + Functions.Distance(CurrentLocation, location) * 48);

            ActionList.Add(new DelayedAction(delay, ActionType.DelayMagic, Type, target, CurrentMap));

            return response;
        }

        public override void MagicComplete(params object[] data)
        {
            var target = (MapObject)data[1];
            if (Player.Dead || !Player.CanAttackTarget(target) || target.CurrentMap != CurrentMap ||
                (Map)data[2] != CurrentMap ||
                !Functions.InRange(CurrentLocation, target.CurrentLocation, Config.MaxViewRange) ||
                target.PoisonList.Any(p => p.Type == PoisonType.Parasite))
                return;

            bool pve = IsWildMonster(target);
            int level = Math.Clamp(Magic.Level, 0, 3);
            int damage = (int)Math.Clamp((long)Magic.GetPower() +
                ScaleDamage(Player.GetSC(), Config.ParasiteSCDamagePercent), 0, int.MaxValue);

            if (!pve) damage = ScaleDamage(damage, Config.ParasitePvPTickPercent);

            if (!target.ApplyPoison(new Poison
            {
                Value = damage,
                Type = PoisonType.Parasite,
                Owner = Player,
                TickCount = 5 + level, // 6–9 ticks at two seconds, including the final tick.
                TickFrequency = TimeSpan.FromSeconds(2),
                TickTime = SEnvir.Now.AddSeconds(2),
                CanKill = pve,
                ParasiteSpreadBudget = pve ? 3 + level : 0
            })) return;

            Player.LevelMagic(Magic);
        }

        public override int ModifyPowerAdditionner(bool primary, int power, MapObject ob, Stats stats = null, int extra = 0)
        {
            int explosion = (int)Math.Clamp((long)Magic.GetPower() + Player.GetSC() / 2, 0, int.MaxValue);
            if (!IsWildMonster(ob)) explosion = ScaleDamage(explosion, Config.ParasitePvPExplosionPercent);

            return (int)Math.Clamp((long)power + explosion, 0, int.MaxValue);
        }

        public void Explode(MapObject target, bool pve)
        {
            if (Player.Dead || Player.Node == null || target.CurrentMap != CurrentMap ||
                !Functions.InRange(CurrentLocation, target.CurrentLocation, Config.MaxViewRange)) return;

            // The centre is the infected target, never the caster. PvE explosions cannot
            // splash players or pets, and PvP detonations only hit their original target.
            var targets = pve
                ? Player.GetTargets(target.CurrentMap, target.CurrentLocation, 1)
                    .Where(IsWildMonster).ToList()
                : new List<MapObject> { target };

            foreach (MapObject ob in targets)
            {
                if (!Player.CanAttackTarget(ob) || ob.CurrentMap != CurrentMap ||
                    !Functions.InRange(CurrentLocation, ob.CurrentLocation, Config.MaxViewRange)) continue;

                Player.MagicAttack(new List<MagicType> { MagicType.Parasite }, ob, true);
            }

            target.Broadcast(new S.ObjectEffect { ObjectID = target.ObjectID, Effect = Effect.ParasiteExplode });
        }
    }
}
