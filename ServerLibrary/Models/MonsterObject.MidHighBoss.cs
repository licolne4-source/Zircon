using Library;
using Library.SystemModels;
using Server.DBModels;
using Server.Envir;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;

namespace Server.Models
{
    public partial class MonsterObject
    {
        private MidHighBossRule _midHighBoss;
        private Map _midHighBossMap;
        private int _midHighBossPhase = 1, _midHighBossPendingPhase = 1;
        private DateTime _midHighBossPhaseTime;
        private bool _midHighBossRewardAttempted;

        private MapObject _midHighBossChaseTarget;
        private Point _midHighBossChaseGoal;
        private long _midHighBossLastDistance;
        private int _midHighBossStalled;
        private DateTime _midHighBossRetry, _midHighBossTraceTime;
        private Queue<Point> _midHighBossPath;

        // Only natural, non-instance, non-event spawns intentionally listed in the profile.
        private bool IsManagedMidHighBoss =>
            _midHighBoss != null && Node != null && CurrentMap == _midHighBossMap &&
            SpawnInfo != null && SpawnInfo.CurrentMap == CurrentMap && Master == null && PetOwner == null &&
            MonsterInfo?.IsBoss == true && !MonsterInfo.CanTame && !Passive && !NeedHarvest &&
            !EasterEventMob && !HalloweenEventMob && !ChristmasEventMob;

        private void BindMidHighBoss()
        {
            _midHighBoss = null;
            _midHighBossMap = null;
            _midHighBossPhase = _midHighBossPendingPhase = 1;
            _midHighBossPhaseTime = DateTime.MinValue;
            _midHighBossRewardAttempted = false;
            _midHighBossRetry = _midHighBossTraceTime = DateTime.MinValue;
            ClearMidHighBossPursuit();

            if (MidHighRateRuntime.Boss == null || MonsterInfo?.IsBoss != true || MonsterInfo.CanTame ||
                MonsterInfo.AI < 0 || MonsterInfo.AI >= 1000 || SpawnInfo == null ||
                SpawnInfo.CurrentMap != CurrentMap || CurrentMap?.Instance != null ||
                Master != null || PetOwner != null || Passive || NeedHarvest ||
                EasterEventMob || HalloweenEventMob || ChristmasEventMob) return;

            _midHighBoss = MidHighRateRuntime.Boss.Find(MonsterInfo.MonsterName, CurrentMap.Info.FileName);
            if (_midHighBoss != null) _midHighBossMap = CurrentMap;
        }

        private void ApplyMidHighBossHealth()
        {
            if (!IsManagedMidHighBoss) return;
            Stats[Stat.Health] = MidHighBossRule.Scale(Stats[Stat.Health], _midHighBoss.HealthPercent);
        }

        private void ProcessMidHighBossPhase()
        {
            if (!IsManagedMidHighBoss || Dead) return;

            int desired = MidHighBossRule.HealthPhase(CurrentHP, Stats[Stat.Health]);
            if (desired > _midHighBossPendingPhase)
            {
                _midHighBossPendingPhase = desired;
                _midHighBossPhaseTime = SEnvir.Now.AddSeconds(2);
                // No new packets or client art: warn currently nearby players before power increases.
                foreach (PlayerObject player in SeenByPlayers.ToArray())
                    player.Connection?.ReceiveChat(MonsterInfo.MonsterName + " is entering phase " + desired +
                        " in 2 seconds. Prepare!", MessageType.System);
            }

            // Monotonic per spawn. Healing never repeats warnings or reduces the phase.
            if (_midHighBossPendingPhase > _midHighBossPhase && SEnvir.Now >= _midHighBossPhaseTime)
                _midHighBossPhase = _midHighBossPendingPhase;
        }

        private int MidHighBossAttackPower(int power) =>
            IsManagedMidHighBoss ? MidHighBossRule.Scale(power, _midHighBoss.PowerPercent(_midHighBossPhase)) : power;

        private void ClearMidHighBossPursuit()
        {
            _midHighBossPath = null;
            _midHighBossChaseTarget = null;
            _midHighBossStalled = 0;
            _midHighBossLastDistance = long.MaxValue;
        }

        private bool CanMidHighBossTraverse(Point position)
        {
            Cell cell = CurrentMap?.GetCell(position);
            return cell != null && cell.SafeZone == null && cell.Movements == null &&
                !cell.IsBlocking(this, false);
        }

        // Called from normal MoveTo, so custom AIs using that method can benefit too.
        // Never substitutes for CC, range checks, move timers, or native Walk legality.
        private bool TryMidHighBossPursuitStep(Point destination)
        {
            if (_midHighBoss == null || !MidHighRateOptions.BossPursuitEnabled) return false;
            if (!IsManagedMidHighBoss || Dead || Target?.Node == null || Target.Dead ||
                Target.CurrentMap != CurrentMap || Target.CurrentLocation != destination ||
                Target.InSafeZone || InSafeZone || AutoPathing ||
                (Poison & (PoisonType.Chain | PoisonType.Fear)) != 0 ||
                !CanAttackTarget(Target) ||
                (Target.Race != ObjectType.Player && !(Target is MonsterObject { PetOwner: not null })) ||
                InAttackRange())
            {
                ClearMidHighBossPursuit();
                return false;
            }
            if (!CanMove) return false;

            long distance = MidHighBossPursuit.Distance(CurrentLocation, destination);
            if (distance <= 1 || distance > MidHighBossPursuit.Radius)
            {
                ClearMidHighBossPursuit();
                return false;
            }
            if (_midHighBossChaseTarget != Target || _midHighBossChaseGoal != destination)
            {
                ClearMidHighBossPursuit();
                _midHighBossChaseTarget = Target;
                _midHighBossChaseGoal = destination;
            }
            else if (distance >= _midHighBossLastDistance)
                _midHighBossStalled = Math.Min(3, _midHighBossStalled + 1);
            else
                _midHighBossStalled = 0;
            _midHighBossLastDistance = distance;

            if (_midHighBossPath == null && _midHighBossStalled >= 3 && SEnvir.Now >= _midHighBossRetry)
            {
                _midHighBossRetry = SEnvir.Now.AddSeconds(4);
                var path = MidHighBossPursuit.FindPath(CurrentLocation, destination, CanMidHighBossTraverse);
                if (path != null && path.Count > 0) _midHighBossPath = new Queue<Point>(path);
                else if (MidHighRateOptions.BossPursuitTrace && SEnvir.Now >= _midHighBossTraceTime)
                {
                    _midHighBossTraceTime = SEnvir.Now.AddSeconds(30);
                    SEnvir.Log("[BossSystem] No bounded local route found for " + MonsterInfo.MonsterName +
                        " on " + CurrentMap.Info.FileName + " from " + CurrentLocation + " toward " + destination);
                }
            }

            if (_midHighBossPath == null || _midHighBossPath.Count == 0) return false;
            Point next = _midHighBossPath.Peek();
            if (MidHighBossPursuit.Distance(CurrentLocation, next) != 1 || !CanMidHighBossTraverse(next))
            {
                _midHighBossPath = null;
                return false;
            }

            if (!Walk(Functions.DirectionFromPoint(CurrentLocation, next)))
            {
                _midHighBossPath = null;
                return false;
            }
            if (CurrentLocation != next)
                _midHighBossPath = null;
            else
            {
                _midHighBossPath.Dequeue();
                if (_midHighBossPath.Count == 0) _midHighBossPath = null;
            }
            return true;
        }

        private void TryMidHighBossBonusLoot()
        {
            if (!IsManagedMidHighBoss || !Dead || CurrentHP > 0 || !CanDropRewards ||
                !MidHighRateOptions.BossBonusLootEnabled || _midHighBoss.RewardChance <= 0 ||
                !MidHighBossRule.TakeRewardAttempt(ref _midHighBossRewardAttempted)) return;

            // Roll exactly once per real death, not once per party member or legacy Drop call.
            // Legacy EXP/loot already ran; this cannot grant another legacy reward.
            PlayerObject owner = EXPOwner;
            if (owner?.Node == null || owner.Connection == null || owner.Dead || owner.GameMaster ||
                owner.CurrentMap != CurrentMap || owner.InSafeZone || SEnvir.Now > EXPOwnerTime ||
                !Functions.InRange(owner.CurrentLocation, CurrentLocation, Math.Min(12, Config.MaxViewRange)) ||
                owner.Character.Account.ItemBot || owner.Character.Account.GoldBot) return;

            var info = MidHighRateRuntime.FindBossRewardTemplate(_midHighBoss.RewardName);
            if (info == null || !_midHighBoss.RewardRoll(SEnvir.Random.Next(100))) return;

            Cell cell = GetDropLocation(Config.DropDistance, owner) ?? CurrentCell;
            if (cell == null || cell.SafeZone != null) return;
            UserItem item = SEnvir.CreateDropItem(info);
            item.Count = 1;
            item.SetTemporary(true);

            var drop = new ItemObject
            {
                Item = item,
                Account = owner.Character.Account,
                MonsterDrop = true
            };

            // Native floor ownership/group-loot/pickup rules; no new DB reward record.
            if (!drop.Spawn(CurrentMap, cell.Location))
            {
                item.Delete();
                return;
            }
            owner.Connection.ReceiveChat("Boss bonus loot: " + info.ItemName + ".", MessageType.System);
        }
    }
}
