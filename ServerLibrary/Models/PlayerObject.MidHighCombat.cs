using Library;
using Server.Envir;
using System.Collections.Generic;

namespace Server.Models
{
    public partial class PlayerObject
    {
        private int ApplyMidHighSkillDamage(int power, List<MagicType> types, MapObject target)
        {
            var policy = MidHighRateRuntime.SkillDamage;
            if (policy == null || power <= 0 || types.Count != 1 || !GetMagic(types[0], out MagicObject _))
                return power;

            // Only player -> player and player -> wild monster. All summon/pet power is unchanged.
            if (target is PlayerObject)
                return policy.Scale(power, types, true);
            if (target is MonsterObject monster && monster.PetOwner == null)
                return policy.Scale(power, types, false);

            return power;
        }
    }
}
