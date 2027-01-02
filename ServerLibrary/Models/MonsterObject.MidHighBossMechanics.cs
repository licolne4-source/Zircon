using Library;
using Library.SystemModels;
using Server.Envir;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using S = Library.Network.ServerPackets;

namespace Server.Models
{
    public partial class MonsterObject
    {
        private MidHighBossMechanicRule _bossMechanics;
        private bool _bossBarrierUsed, _bossAddsUsed;
        private DateTime _bossBarrierUntil, _bossNextGroundStrike;
        private GroundWarning _bossGroundWarning;
        private List<EncounterHelper> _bossMechanicAdds;

        internal bool IsMidHighBossHelper => this is EncounterHelper;

        private sealed class GroundWarning
        {
            public Map Map;
            public PlayerObject Owner;
            public Point Center;
            public HashSet<Point> Cells;
            public PlayerObject[] Warned;
            public DateTime Due;
        }

        private void BindMidHighBossMechanics()
        {
            EndMidHighBossMechanics();
            _bossBarrierUsed = _bossAddsUsed = false;
            _bossNextGroundStrike = DateTime.MinValue;
            _bossMechanics = _midHighBoss == null ? null :
                MidHighRateRuntime.BossMechanics?.Find(_midHighBoss.MonsterName, _midHighBoss.MapFileName);
        }

        private bool HasActiveBossEncounter()
        {
            PlayerObject owner = EXPOwner;
            return _bossMechanics != null && IsManagedMidHighBoss && !Dead && !InSafeZone &&
                owner?.Node != null && owner.Connection != null && !owner.Dead && !owner.GameMaster &&
                owner.CurrentMap == CurrentMap && !owner.InSafeZone && SEnvir.Now <= EXPOwnerTime &&
                Functions.InRange(owner.CurrentLocation, CurrentLocation, Math.Min(12, Config.MaxViewRange));
        }

        private bool IsBossMechanicParticipant(PlayerObject player) =>
            HasActiveBossEncounter() && player?.Node != null && player.Connection != null &&
            !player.Dead && !player.GameMaster && player.CurrentMap == CurrentMap && !player.InSafeZone &&
            (player == EXPOwner || EXPOwner.GroupMembers?.Contains(player) == true) &&
            Functions.InRange(player.CurrentLocation, CurrentLocation, Math.Min(12, Config.MaxViewRange)) &&
            CanAttackTarget(player);

        private PlayerObject[] GetBossParticipants()
        {
            if (!HasActiveBossEncounter()) return Array.Empty<PlayerObject>();
            return (EXPOwner.GroupMembers?.ToArray() ?? new[] { EXPOwner })
                .Append(EXPOwner).Distinct().Where(IsBossMechanicParticipant).ToArray();
        }

        private void EndMidHighBossMechanics()
        {
            _bossGroundWarning = null; // native floor marker expires; never resolve a cancelled warning
            _bossBarrierUntil = DateTime.MinValue;
            if (_bossMechanicAdds == null) return;
            var adds = _bossMechanicAdds;
            _bossMechanicAdds = null;
            foreach (var helper in adds)
                if (helper.Node != null) helper.Despawn();
        }

        private void ProcessMidHighBossMechanics()
        {
            if (_bossMechanics == null) return;
            if (!HasActiveBossEncounter())
            {
                EndMidHighBossMechanics();
                return;
            }

            var now = SEnvir.Now;
            if (_bossGroundWarning != null && now >= _bossGroundWarning.Due)
                ResolveBossGroundStrike(now);
            if (!HasActiveBossEncounter()) return;

            if (_bossMechanics.Has(MidHighBossMechanic.Barrier) &&
                MidHighBossMechanicPolicy.TakePhaseAction(ref _bossBarrierUsed, _midHighBossPhase, 2))
            {
                _bossBarrierUntil = now.AddSeconds(MidHighBossMechanicPolicy.BarrierSeconds);
                foreach (var player in GetBossParticipants())
                    player.Connection.ReceiveChat(MonsterInfo.MonsterName +
                        " raised a barrier: direct damage reduced by 40% for 7 seconds.", MessageType.System);
            }

            if (_bossMechanics.Has(MidHighBossMechanic.Adds) &&
                MidHighBossMechanicPolicy.TakePhaseAction(ref _bossAddsUsed, _midHighBossPhase, 3))
                SpawnBossMechanicAdds();

            if (_bossMechanics.Has(MidHighBossMechanic.GroundStrike) && _midHighBossPhase >= 2 &&
                _bossGroundWarning == null && now >= _bossNextGroundStrike)
            {
                _bossNextGroundStrike = now.AddSeconds(MidHighBossMechanicPolicy.CooldownSeconds(_midHighBoss.Tier));
                WarnBossGroundStrike(now);
            }
        }

        private int ApplyMidHighBossBarrier(int power) =>
            power > 0 && _bossBarrierUntil > SEnvir.Now && HasActiveBossEncounter() ?
                MidHighBossMechanicPolicy.BarrierDamage(power) : power;

        private void WarnBossGroundStrike(DateTime now)
        {
            var participants = GetBossParticipants();
            // Warn only the active encounter group. Prefer the actual target when it is eligible.
            var targetPlayer = Target as PlayerObject ?? (Target as MonsterObject)?.PetOwner;
            var candidates = participants.Where(x => Functions.InRange(x.CurrentLocation, CurrentLocation,
                Math.Min(MidHighBossMechanicPolicy.CastRange, Config.MaxViewRange))).ToArray();
            if (!candidates.Contains(targetPlayer))
                targetPlayer = candidates.OrderBy(x => Functions.Distance(x.CurrentLocation, CurrentLocation)).FirstOrDefault();
            if (targetPlayer == null) return;

            Point center = targetPlayer.CurrentLocation;
            var cells = new HashSet<Point>();
            for (int x = -1; x <= 1; x++)
                for (int y = -1; y <= 1; y++)
                {
                    Point point = new Point(center.X + x, center.Y + y);
                    var cell = CurrentMap.GetCell(point);
                    if (cell != null && cell.SafeZone == null && cell.Movements == null &&
                        MidHighBossMechanicPolicy.IsMarked(center, point))
                        cells.Add(point);
                }
            if (cells.Count == 0) return;

            _bossGroundWarning = new GroundWarning
            {
                Map = CurrentMap, Owner = EXPOwner, Center = center, Cells = cells, Warned = participants,
                Due = now.AddMilliseconds(MidHighBossMechanicPolicy.WarningMilliseconds)
            };

            foreach (var player in participants)
            {
                foreach (var point in cells)
                    player.Enqueue(new S.MapEffect { Effect = Effect.FireWallSmoke, Location = point });
                player.Connection.ReceiveChat(MonsterInfo.MonsterName +
                    ": move off the marked tiles! Impact in 3.5 seconds.", MessageType.System);
            }
        }

        private void ResolveBossGroundStrike(DateTime now)
        {
            var warning = _bossGroundWarning;
            _bossGroundWarning = null;
            if (warning == null || !HasActiveBossEncounter() || warning.Owner != EXPOwner ||
                warning.Map != CurrentMap || !MidHighBossMechanicPolicy.CanResolve(now, warning.Due)) return;

            foreach (var player in warning.Warned)
            {
                if (!IsBossMechanicParticipant(player) || warning.Owner != EXPOwner) continue;
                player.Enqueue(new S.MapEffect { Effect = Effect.BurningFireExplode, Location = warning.Center });
                if (!warning.Cells.Contains(player.CurrentLocation) ||
                    player.CurrentCell?.SafeZone != null || player.CurrentCell?.Movements != null) continue;
                // Player maximum HP, not boss HP; use native magical defence and fire resistance.
                long damage = (long)MidHighBossMechanicPolicy.GroundPower(player.Stats[Stat.Health], _midHighBoss.Tier) - player.GetMR();
                if (damage <= 0) continue;
                int resistance = player.Stats.GetResistanceValue(Element.Fire);
                damage -= damage * resistance / (resistance >= 0 ? 10 : 5);
                if (damage <= 0) continue;
                player.Attacked(this, (int)Math.Min(int.MaxValue, damage), Element.Fire,
                    canReflect: false, ignoreShield: false, canCrit: false, canStruck: false);
            }
        }

        private void SpawnBossMechanicAdds()
        {
            var template = MidHighRateRuntime.FindBossHelperTemplate(_bossMechanics.HelperName);
            if (template == null || !HasActiveBossEncounter()) return;
            var participants = GetBossParticipants();
            if (participants.Length == 0) return;
            int remaining = MidHighBossMechanicPolicy.HelperCount(_midHighBoss.Tier);
            _bossMechanicAdds = new List<EncounterHelper>();
            var allowed = new HashSet<PlayerObject>(participants);
            for (int radius = 2; radius <= 3 && remaining > 0; radius++)
                for (int x = -radius; x <= radius && remaining > 0; x++)
                    for (int y = -radius; y <= radius && remaining > 0; y++)
                    {
                        if (Math.Max(Math.Abs(x), Math.Abs(y)) != radius) continue;
                        var point = new Point(CurrentLocation.X + x, CurrentLocation.Y + y);
                        var cell = CurrentMap.GetCell(point);
                        if (cell == null || cell.SafeZone != null || cell.Movements != null) continue;
                        var helper = new EncounterHelper(this, template, allowed);
                        if (cell.IsBlocking(helper, false) || !helper.Spawn(CurrentMap, point)) continue;
                        _bossMechanicAdds.Add(helper);
                        remaining--;
                    }
            if (_bossMechanicAdds.Count > 0)
                foreach (var player in participants)
                    player.Connection.ReceiveChat(MonsterInfo.MonsterName + " summoned " +
                        _bossMechanicAdds.Count + " temporary guardians!", MessageType.System);
        }

        // Separate from the boss's native MinionList and never instantiated by normal respawns.
        // No reward-bearing template, no custom AI, no persistent population.
        private sealed class EncounterHelper : MonsterObject
        {
            private readonly MonsterObject _boss;
            private readonly PlayerObject _owner;
            private readonly Map _map;
            private readonly HashSet<PlayerObject> _allowed;
            private readonly DateTime _expires;

            public EncounterHelper(MonsterObject boss, MonsterInfo template, HashSet<PlayerObject> allowed)
            {
                _boss = boss;
                _owner = boss.EXPOwner;
                _map = boss.CurrentMap;
                _allowed = allowed;
                _expires = SEnvir.Now.AddSeconds(MidHighBossMechanicPolicy.HelperLifetimeSeconds);
                MonsterInfo = template;
                Master = boss;
            }

            protected override bool CanDropRewards => false;
            public override decimal Experience => 0;

            private bool EncounterActive() => SEnvir.Now < _expires && CurrentMap == _map &&
                _boss.CurrentMap == _map && _boss.EXPOwner == _owner && _boss.HasActiveBossEncounter();

            private bool AllowedTarget(MapObject target)
            {
                var player = target as PlayerObject ?? (target as MonsterObject)?.PetOwner;
                return EncounterActive() && target?.CurrentMap == CurrentMap && !target.InSafeZone &&
                    !InSafeZone && player != null && _allowed.Contains(player) && _boss.IsBossMechanicParticipant(player);
            }

            public override bool CanAttackTarget(MapObject ob) => AllowedTarget(ob) && base.CanAttackTarget(ob);
            public override bool ShouldAttackTarget(MapObject ob) => AllowedTarget(ob) && base.ShouldAttackTarget(ob);

            public override int Attack(MapObject ob, int power, Element element) =>
                !Dead && CanAttackTarget(ob) ? base.Attack(ob, power, element) : 0;

            public override void Process()
            {
                if (!EncounterActive())
                {
                    if (Node != null) Despawn();
                    return;
                }
                base.Process();
            }
        }
    }
}
