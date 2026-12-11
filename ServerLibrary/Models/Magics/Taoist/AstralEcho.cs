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
    [MagicType(MagicType.AstralEcho)]
    public class AstralEcho : MagicObject
    {
        private const byte RequiredCharges = 3;
        private byte charges;
        private DateTime nextChargeTime, chargeExpiry;
        private Map chargeMap;

        protected override Element Element => Element.Holy;

        public AstralEcho(PlayerObject player, UserMagic magic) : base(player, magic)
        {
        }

        public override bool CanUseMagic() =>
            Player.Class == MirClass.Taoist && Magic.Info.School == MagicSchool.Toggle && base.CanUseMagic();

        private bool Enabled => Player.Character.CanAstralEcho && CanUseMagic();

        public override void RefreshToggle()
        {
            Player.Enqueue(new S.MagicToggle { Magic = Type, CanUse = Enabled });
            SendCharges();
        }

        public override void Toggle(bool canUse)
        {
            bool old = Player.Character.CanAstralEcho;
            if (!canUse)
                Player.Character.CanAstralEcho = false;
            else if (!Player.Dead && CanUseMagic())
                Player.Character.CanAstralEcho = true;

            if (old != Player.Character.CanAstralEcho)
                ResetCharges(false);

            RefreshToggle();
        }

        public override MagicCast MagicCast(MapObject target, Point location, MirDirection direction) =>
            new MagicCast { Return = true };

        internal static bool IsSourceSpell(List<MagicType> types) =>
            types.Count > 0 && types[0] is MagicType.EvilSlayer or MagicType.GreaterEvilSlayer
                or MagicType.ExplosiveTalisman or MagicType.ImprovedExplosiveTalisman
                or MagicType.SearingLight or MagicType.BrainStorm or MagicType.HeavenlySky;

        private bool IsValidTarget(MapObject target) =>
            target is MonsterObject monster && monster.PetOwner == null &&
            Player.CanAttackTarget(target) && target.CurrentMap == CurrentMap &&
            Functions.InRange(CurrentLocation, target.CurrentLocation, Globals.MagicRange) &&
            target.Stats[Stat.Invincibility] == 0;

        internal bool CanChargeFrom(MapObject target) =>
            Enabled && !Player.Dead && Player.Node != null && IsValidTarget(target);

        public override void Process()
        {
            if (charges > 0 && (!Enabled || Player.Dead || chargeMap != CurrentMap || SEnvir.Now >= chargeExpiry))
                ResetCharges();
        }

        internal void RecordHit(Map map, Point location)
        {
            if (!Enabled || Player.Dead || Player.Node == null || map == null || map != CurrentMap ||
                !Functions.InRange(CurrentLocation, location, Globals.MagicRange))
                return;

            if (chargeMap != map || SEnvir.Now >= chargeExpiry) ResetCharges(false);
            if (SEnvir.Now < nextChargeTime) return;

            // Multiple impacts from the same AoE or delayed projectiles must not fill the meter in one frame.
            nextChargeTime = SEnvir.Now.AddMilliseconds(750);
            chargeMap = map;
            chargeExpiry = SEnvir.Now.AddSeconds(12);
            if (charges < RequiredCharges) charges++;

            if (charges < RequiredCharges || SEnvir.Now < Magic.Cooldown || Magic.Cost < 0 || !CheckCost())
            {
                SendCharges();
                return;
            }

            var targets = Player.GetTargets(map, location, 2)
                .Where(IsValidTarget)
                .OrderBy(target => Functions.Distance(location, target.CurrentLocation))
                .ThenBy(target => target.ObjectID)
                .Take(3)
                .ToList();

            // Keep a fully charged meter if the triggering hit killed the only target.
            if (targets.Count == 0)
            {
                SendCharges();
                return;
            }

            // SC-based fresh holy damage; it is not a copy of the previous (possibly critical) hit.
            int percent = Math.Clamp(Magic.GetPower(), 0, 300);
            int basePower = (int)Math.Min(int.MaxValue, (long)Math.Max(0, Player.GetSC()) * percent / 100);
            if (basePower <= 0)
            {
                SendCharges();
                return;
            }

            MagicConsume();
            charges = 0;
            SendCharges();
            MagicCooldown(delayInMilliseconds: Math.Clamp(Magic.Info.Delay, 0, 60000));

            map.Broadcast(location, new S.MapEffect { Location = location, Effect = Effect.AstralEchoBurst });

            bool hit = false;
            foreach (MapObject target in targets)
            {
                if (Player.Dead || Player.CurrentMap != map || !IsValidTarget(target)) continue;

                // Standard monster Attacked handles shields, EXP/drop ownership and death.
                // Bypass MagicAttack's generic status-effect and passive rolls; Echo never recharges itself.
                int targetPower = ((MonsterObject)target).MonsterInfo.IsBoss ? basePower / 2 : basePower;
                long damage = Math.Clamp((long)targetPower - target.GetMR(), 0L, int.MaxValue);
                damage -= damage * target.Stats[Stat.HolyResistance] / 10;
                int finalPower = (int)Math.Clamp(damage, 0L, int.MaxValue);

                if (finalPower <= 0)
                {
                    target.Blocked();
                    continue;
                }

                if (target.Attacked(Player, finalPower, Element.Holy, false, false, false, true) > 0)
                    hit = true;
            }

            if (hit && !Player.Dead) Player.LevelMagic(Magic);
        }

        private void SendCharges() => Player.Enqueue(new S.AstralEchoCharges { Charges = Enabled ? charges : (byte)0 });

        private void ResetCharges(bool notify = true)
        {
            charges = 0;
            chargeMap = null;
            chargeExpiry = DateTime.MinValue;
            nextChargeTime = DateTime.MinValue;
            if (notify) SendCharges();
        }
    }
}
