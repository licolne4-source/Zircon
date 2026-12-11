using Library;
using Server.DBModels;
using Server.Envir;
using System;
using System.Drawing;
using S = Library.Network.ServerPackets;

namespace Server.Models.Magics
{
    [MagicType(MagicType.VenomousPact)]
    public class VenomousPact : MagicObject
    {
        private DateTime nextTrainingTime;
        protected override Element Element => Element.None;

        public VenomousPact(PlayerObject player, UserMagic magic) : base(player, magic)
        {
        }

        public override bool CanUseMagic() =>
            Player.Class == MirClass.Taoist && Magic.Info.School == MagicSchool.Toggle && base.CanUseMagic();

        public override void RefreshToggle()
        {
            Player.Enqueue(new S.MagicToggle { Magic = Type, CanUse = CanUseMagic() && Player.Character.CanVenomousPact });
        }

        public override void Toggle(bool canUse)
        {
            if (!canUse)
                Player.Character.CanVenomousPact = false;
            else if (!Player.Dead && CanUseMagic())
                Player.Character.CanVenomousPact = true;

            RefreshToggle();
        }

        // This is a true toggle, not an ordinary spell cast.
        public override MagicCast MagicCast(MapObject target, Point location, MirDirection direction) =>
            new MagicCast { Return = true };

        internal int EnhanceTick(MapObject target, int damage, int maxDamage)
        {
            if (!Player.Character.CanVenomousPact || !CanUseMagic() || Player.Dead ||
                !Parasite.IsWildMonster(target) || ((MonsterObject)target).MonsterInfo.IsBoss ||
                !Player.CanAttackTarget(target) || target.CurrentMap != CurrentMap)
                return damage;

            int cost = Magic.Cost;
            if (cost < 0 || !CheckCost() || damage <= 0 || maxDamage <= damage) return damage;

            int percent = Math.Clamp(Magic.GetPower(), 0, 100);
            int enhanced = (int)Math.Min(maxDamage, (long)damage + (long)damage * percent / 100);
            if (enhanced <= damage) return damage;

            // Idle toggle has no upkeep. Pay only if a real, still-eligible tick gains damage.
            MagicConsume();

            if (SEnvir.Now >= nextTrainingTime)
            {
                nextTrainingTime = SEnvir.Now.AddSeconds(2);
                Player.LevelMagic(Magic);
            }

            return enhanced;
        }
    }
}
