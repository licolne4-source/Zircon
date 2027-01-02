using Library;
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
        internal bool SuppressMutationRoll;
        private MidHighMutationPolicy.Profile _mutation;
        private Map _mutationMap;
        private bool _mutationRewardAttempted, _mutationBurstUsed;
        private DateTime _mutationNextChill;
        private MutationWarning _mutationWarning;

        private sealed class MutationWarning
        {
            public Map Map;
            public PlayerObject Owner;
            public Point Center;
            public HashSet<Point> Cells;
            public DateTime Due;
        }

        private bool IsOriginalMutation => _mutation != null && CurrentMap == _mutationMap &&
            PetOwner == null && Master == null;
        private bool IsEligibleMutationSpawn() => !SuppressMutationRoll && IsMasteryNaturalMonster() &&
            CurrentMap.Info.Dungeon == null &&
            CurrentCell?.SafeZone == null && CurrentCell != null &&
            GetType() == typeof(MonsterObject) && MonsterInfo.AI == 0 &&
            !MonsterInfo.IsBoss && !MonsterInfo.CanTame && MonsterInfo.MoveDelay > 0 &&
            MonsterInfo.AttackDelay > 0;

        private bool MutationActive => IsOriginalMutation && !Dead && CurrentHP > 0 &&
            IsEligibleMutationSpawn();

        private void BindMutation()
        {
            _mutation = null; _mutationMap = null;
            _mutationRewardAttempted = _mutationBurstUsed = false;
            _mutationNextChill = DateTime.MinValue;
            _mutationWarning = null;
            var runtime = MidHighRateRuntime.Mutations;
            if (runtime == null || !IsEligibleMutationSpawn() ||
                MonsterInfo.Level < runtime.Policy.MinimumMonsterLevel ||
                !runtime.Contains(CurrentMap.Info, MonsterInfo)) return;
            _mutation = runtime.Policy.Roll(SEnvir.Random);
            if (_mutation != null) _mutationMap = CurrentMap;
        }

        private void ApplyMutationHealth()
        {
            // RefreshStats resets Stats from MonsterInfo first, so this never compounds.
            if (IsOriginalMutation)
                Stats[Stat.Health] = MidHighMutationPolicy.Scale(Stats[Stat.Health], _mutation.HealthPercent);
        }

        private string MutationDisplayName => IsOriginalMutation ?
            "[" + _mutation.Kind + "] " + MonsterInfo.MonsterName : null;

        private Color MutationColour => !IsOriginalMutation ? Color.White : _mutation.Kind switch
        {
            MutationKind.Vampiric => Color.MediumPurple,
            MutationKind.Berserker => Color.OrangeRed,
            MutationKind.Frozen => Color.DeepSkyBlue,
            MutationKind.Explosive => Color.Orange,
            MutationKind.Legendary => Color.Gold,
            _ => Color.White
        };

        private bool MutationPlayerTarget(PlayerObject player) =>
            MutationActive && player?.Node != null && player.Connection != null &&
            !player.Dead && !player.GameMaster && !player.Observer && !player.Superman &&
            player.CurrentMap == CurrentMap && !player.InSafeZone &&
            player.CurrentCell != null && player.CurrentCell.SafeZone == null &&
            Functions.InRange(player.CurrentLocation, CurrentLocation, Math.Min(12, Config.MaxViewRange)) &&
            CanAttackTarget(player);

        private int MutationAttackPower(MapObject target, int power) =>
            _mutation != null && target is PlayerObject player && MutationPlayerTarget(player) ?
            MidHighMutationPolicy.Scale(power, _mutation.PowerPercent(CurrentHP, Stats[Stat.Health])) : power;

        private void MutationAfterHit(MapObject target, int hpBefore)
        {
            if (_mutation == null || target is not PlayerObject player || !MutationActive || hpBefore <= 0 ||
                player.Node == null || player.CurrentMap != CurrentMap || player.InSafeZone) return;
            int lost = (int)Math.Max(0L, Math.Min(int.MaxValue, (long)hpBefore - Math.Max(0, player.CurrentHP)));
            if (lost <= 0) return;

            if (_mutation.Kind == MutationKind.Vampiric)
            {
                int heal = MidHighMutationPolicy.Leech(lost, CurrentHP, Stats[Stat.Health]);
                if (heal > 0) ChangeHP(heal);
            }
            else if (_mutation.Kind == MutationKind.Frozen && MutationPlayerTarget(player) &&
                SEnvir.Now >= _mutationNextChill && !player.PoisonList.Any(p => p.Type == PoisonType.Slow))
            {
                _mutationNextChill = SEnvir.Now.AddSeconds(MidHighMutationPolicy.ChillCooldownSeconds);
                // Native poison resistance/expiry; no paralysis and never overwrite an existing slow.
                player.ApplyPoison(new Poison { Owner = this, Type = PoisonType.Slow, Value = 2,
                    TickFrequency = TimeSpan.FromSeconds(1), TickTime = SEnvir.Now.AddSeconds(1), TickCount = 1 });
            }
        }

        private void CancelMutationWarning() => _mutationWarning = null;

        private bool MutationEncounterOwner(PlayerObject player) =>
            MutationPlayerTarget(player) && player == EXPOwner && SEnvir.Now <= EXPOwnerTime;

        private void ProcessMutation()
        {
            if (_mutation?.Kind != MutationKind.Explosive) return;
            if (!MutationActive)
            {
                CancelMutationWarning();
                return;
            }
            if (_mutationWarning != null)
            {
                var warning = _mutationWarning;
                if (warning.Map != CurrentMap || !MutationEncounterOwner(warning.Owner))
                {
                    CancelMutationWarning();
                    return;
                }
                if (SEnvir.Now < warning.Due) return;
                CancelMutationWarning();
                // Once per spawn, never detonate after death, tag change, stale server tick or against an unwarned player.
                if (SEnvir.Now > warning.Due.AddMilliseconds(500)) return;
                var player = warning.Owner;
                player.Enqueue(new S.MapEffect { Effect = Effect.BurningFireExplode, Location = warning.Center });
                if (!warning.Cells.Contains(player.CurrentLocation) || player.CurrentCell?.SafeZone != null ||
                    player.CurrentCell?.Movements != null) return;
                int cap = MidHighMutationPolicy.BurstPower(player.Stats[Stat.Health]);
                long damage = (long)cap - player.GetMR();
                if (damage <= 0) return;
                int resistance = player.Stats.GetResistanceValue(Element.Fire);
                damage -= damage * resistance / (resistance >= 0 ? 10 : 5);
                damage = Math.Min(cap, damage);
                if (damage > 0)
                    player.Attacked(this, (int)damage, Element.Fire, canReflect: false, ignoreShield: false,
                        canCrit: false, canStruck: false);
                return;
            }
            if (_mutationBurstUsed || !MidHighMutationPolicy.InRage(CurrentHP, Stats[Stat.Health]) ||
                !MutationEncounterOwner(EXPOwner)) return;
            var owner = EXPOwner;
            Point center = owner.CurrentLocation;
            var cells = new HashSet<Point>();
            for (int x = -1; x <= 1; x++)
                for (int y = -1; y <= 1; y++)
                {
                    Point point = new Point(center.X + x, center.Y + y);
                    var cell = CurrentMap.GetCell(point);
                    if (cell != null && cell.SafeZone == null && cell.Movements == null) cells.Add(point);
                }
            if (cells.Count == 0) return;
            _mutationBurstUsed = true;
            _mutationWarning = new MutationWarning { Map = CurrentMap, Owner = owner, Center = center, Cells = cells,
                Due = SEnvir.Now.AddMilliseconds(MidHighMutationPolicy.BurstWarningMs) };
            foreach (var point in cells)
                owner.Enqueue(new S.MapEffect { Effect = Effect.FireWallSmoke, Location = point });
            owner.Connection.ReceiveChat(MutationDisplayName + ": move off the marked tiles! Burst in 2.5 seconds.",
                MessageType.System);
        }

        private bool MutationRewardOwner(PlayerObject owner) =>
            IsOriginalMutation && Dead && CurrentHP <= 0 && IsEligibleMutationSpawn() &&
            IsMasteryRecipient(owner) && owner == EXPOwner && SEnvir.Now <= EXPOwnerTime &&
            !owner.Observer && !owner.Superman && owner.CurrentCell != null && owner.CurrentCell.SafeZone == null &&
            owner.Character?.Account != null && !owner.Character.Account.GoldBot && !owner.Character.Account.ItemBot &&
            MidHighMutationPolicy.EligibleRewardLevel(owner.Level, MonsterInfo.Level);

        private MidHighMutationPolicy.Profile TakeMutationReward(PlayerObject owner)
        {
            if (_mutation == null || !Dead || CurrentHP > 0 ||
                !MidHighMutationPolicy.TakeOnce(ref _mutationRewardAttempted)) return null;
            return MutationRewardOwner(owner) ? _mutation : null;
        }

        private void PayMutationGold(PlayerObject owner, MidHighMutationPolicy.Profile reward)
        {
            if (reward == null || reward.Gold <= 0 || !MutationRewardOwner(owner)) return;
            var gold = owner.Character.Account.Currencies.Where(c => c.Info?.Type == CurrencyType.Gold).Take(2).ToArray();
            if (gold.Length != 1 || !MidHighHuntContractPolicy.CanCreditGold(gold[0].Amount, reward.Gold)) return;
            gold[0].Amount += reward.Gold;
            owner.CurrencyChanged(gold[0]);
            owner.Connection.ReceiveChat("Mutation bonus: " + reward.Kind + " — " + reward.Gold.ToString("N0") + " Gold.",
                MessageType.System);
        }
    }
}
