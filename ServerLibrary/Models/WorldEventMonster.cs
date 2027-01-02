using Library;
using Library.SystemModels;
using Server.Envir;
using System;

namespace Server.Models
{
    // A temporary combat actor with a dedicated, reward-free AI 0 template.
    internal sealed class WorldEventMonster : MonsterObject
    {
        private readonly MidHighWorldEventRuntime _event;
        internal WorldEventMonster(MidHighWorldEventRuntime worldEvent, MonsterInfo template)
        {
            _event = worldEvent;
            MonsterInfo = template;
            SuppressMutationRoll = true;
        }

        protected override bool CanDropRewards => false;
        public override decimal Experience => 0;

        public override bool CanAttackTarget(MapObject ob) => _event.CanFight(this, ob) && base.CanAttackTarget(ob);
        public override bool ShouldAttackTarget(MapObject ob) => _event.CanFight(this, ob) && base.ShouldAttackTarget(ob);
        public override int Attack(MapObject ob, int power, Element element) =>
            !Dead && CanAttackTarget(ob) ? base.Attack(ob, power, element) : 0;

        private void ReleaseInvalidTag()
        {
            if (EXPOwner != null && (!_event.Eligible(EXPOwner) || SEnvir.Now > EXPOwnerTime))
                EXPOwner = null;
        }

        public override int Attacked(MapObject attacker, int power, Element element, bool canReflect = true,
            bool ignoreShield = false, bool canCrit = true, bool canStruck = true)
        {
            if (Dead || power <= 0 || !_event.CanFight(this, attacker)) return 0;
            ReleaseInvalidTag();
            return base.Attacked(attacker, power, element, canReflect, ignoreShield, canCrit, canStruck);
        }

        public override bool ApplyPoison(Poison p)
        {
            if (Dead || p == null || !_event.CanFight(this, p.Owner)) return false;
            ReleaseInvalidTag();
            bool accepted = base.ApplyPoison(p);
            if (accepted)
            {
                var owner = _event.Owner(p.Owner);
                if (EXPOwner == null) EXPOwner = owner;
                if (EXPOwner == owner) EXPOwnerTime = SEnvir.Now.AddSeconds(20);
            }
            return accepted;
        }

        public override bool Walk(MirDirection direction) =>
            _event.Active(this) && _event.CanMoveTo(Functions.Move(CurrentLocation, direction)) && base.Walk(direction);

        public override void Process()
        {
            if (!Dead && !_event.Active(this)) return;
            base.Process();
        }

        internal void CreditEventDeath() => _event.RecordDeath(this, EXPOwner, EXPOwnerTime);
    }
}
