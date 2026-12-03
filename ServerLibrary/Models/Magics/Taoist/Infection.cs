using Library;
using Server.DBModels;
using System.Linq;
using Server.Envir;

namespace Server.Models.Magics
{
    [MagicType(MagicType.Infection)]
    public class Infection : MagicObject
    {
        protected override Element Element => Element.None;

        public Infection(PlayerObject player, UserMagic magic) : base(player, magic)
        {

        }

        public override void MagicComplete(params object[] data)
        {
            var ob = (MapObject)data[1];

            var targets = Player.GetTargets(ob.CurrentMap, ob.CurrentLocation, 1);

            foreach (MapObject target in targets)
            {
                if (target.Race != ObjectType.Monster) continue;

                if (((MonsterObject)target).MonsterInfo.IsBoss) continue;

                if (target.PoisonList.Any(x => x.Type == PoisonType.Parasite)) continue;

                foreach (var p in ob.PoisonList)
                {
                    if (target.PoisonList.Any(x => x.Type == p.Type)) continue;

                    target.ApplyPoison(new Poison
                    {
                        Value = (int)(((long)p.Value * Magic.Level + 1) / 10),
                        DamageSpell = MagicType.Infection,
                        // Do not enhance another player's copied poison with this caster's upgrade.
                        DamageMagic = p.Owner == Player ? Magic : null,
                        CanKill = Config.SpellUpgradeInfectionCanKill && p.Type == PoisonType.Green && p.Owner == Player,
                        Owner = p.Owner,
                        TickCount = Magic.GetPower(),
                        TickFrequency = p.TickFrequency,
                        Type = p.Type
                    });
                }

                Player.LevelMagic(Magic);
                break;
            }
        }
    }
}
