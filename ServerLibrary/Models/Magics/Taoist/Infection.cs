using Library;
using Server.DBModels;
using Server.Envir;
using System;
using System.Linq;

namespace Server.Models.Magics
{
    [MagicType(MagicType.Infection)]
    public class Infection : MagicObject
    {
        protected override Element Element => Element.None;

        public Infection(PlayerObject player, UserMagic magic) : base(player, magic)
        {
        }

        // Passive: only a primary Parasite cast can spread. Copies cannot create more copies.
        public override void MagicComplete(params object[] data)
        {
            var source = (MapObject)data[1];
            if (!Parasite.IsWildMonster(source) || source.Dead || source.CurrentMap != CurrentMap ||
                !Player.CanAttackTarget(source))
                return;

            var parasite = source.PoisonList.FirstOrDefault(p =>
                p.Type == PoisonType.Parasite && p.Owner == Player && !p.IsInfectionCopy);

            if (parasite == null || parasite.ParasiteSpreadBudget <= 0) return;

            int level = Math.Clamp(Magic.Level, 0, 3);
            int perTick = 1 + level / 2;
            int spread = 0;
            var targets = Player.GetTargets(source.CurrentMap, source.CurrentLocation, 2)
                .Where(target => target != source && Parasite.IsWildMonster(target) &&
                    !((MonsterObject)target).MonsterInfo.IsBoss &&
                    Functions.InRange(Player.CurrentLocation, target.CurrentLocation, Config.MaxViewRange))
                .OrderBy(target => Functions.Distance(source.CurrentLocation, target.CurrentLocation))
                .ThenBy(target => target.ObjectID);

            foreach (MapObject target in targets)
            {
                if (spread >= perTick || parasite.ParasiteSpreadBudget <= 0) break;
                if (target.PoisonList.Any(p => p.Type == PoisonType.Parasite)) continue;

                var copy = new Poison
                {
                    Type = PoisonType.Parasite,
                    Owner = Player,
                    Value = Parasite.ScaleDamage(parasite.Value, Config.InfectionDamagePercent),
                    TickCount = 3 + level / 2, // Existing poison counter includes zero: 4–5 ticks.
                    TickFrequency = parasite.TickFrequency,
                    TickTime = SEnvir.Now + parasite.TickFrequency,
                    CanKill = true,
                    IsInfectionCopy = true
                };

                if (!target.ApplyPoison(copy)) continue;

                parasite.ParasiteSpreadBudget--;
                spread++;

                // Preserve the Taoist's own Poison Dust synergy, not unrelated debuffs or
                // another player's poison ownership. Leave existing poison on targets intact.
                foreach (Poison poison in source.PoisonList)
                {
                    if (poison.Owner != Player || (poison.Type != PoisonType.Green && poison.Type != PoisonType.Red))
                        continue;
                    if (target.PoisonList.Any(p => p.Type == poison.Type)) continue;

                    target.ApplyPoison(new Poison
                    {
                        Type = poison.Type,
                        Owner = Player,
                        Value = poison.Type == PoisonType.Green
                            ? Parasite.ScaleDamage(poison.Value, Config.InfectionDamagePercent)
                            : poison.Value,
                        TickCount = Math.Min(poison.TickCount, copy.TickCount),
                        TickFrequency = poison.TickFrequency,
                        TickTime = SEnvir.Now + poison.TickFrequency,
                        CanKill = poison.Type == PoisonType.Green,
                        IsInfectionCopy = true
                    });
                }
            }

            if (spread > 0) Player.LevelMagic(Magic);
        }
    }
}
