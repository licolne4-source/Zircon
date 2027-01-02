using Library;
using Library.SystemModels;
using Server.DBModels;
using Server.Envir;
using System;
using System.Linq;
using C = Library.Network.ClientPackets;
using S = Library.Network.ServerPackets;

namespace Server.Models
{
    public partial class PlayerObject
    {
        private sealed class DeLevelQuote
        {
            public long Token, Cost;
            public int Level, Levels, Target;
            public decimal Experience;
            public Map Map;
            public DateTime Expires;
        }

        private DeLevelQuote _deLevelQuote;
        private long _deLevelToken;
        private DateTime _deLevelNextRequest;

        private bool BlocksDeLevelExperience(decimal amount) =>
            MidHighDeLevelPolicy.BlocksExperience(MidHighRateRuntime.DeLevel != null,
                Character.DeLevelExperienceLocked, amount);

        private bool CanUseDeLevelPanel() =>
            Node != null && Connection != null && !Dead && !GameMaster && !Observer && !Superman &&
            Character?.Account != null && !Character.Account.GoldBot && !Character.Account.ItemBot &&
            CurrentMap != null && CurrentMap.Instance == null && InSafeZone &&
            TradePartner == null && !Fishing && !Crafting && Horse == HorseType.None &&
            (SEnvir.Now - CombatTime).TotalSeconds >= 5;

        // Keep existing skills, disciplines and spent Hermit points usable/legal at the target.
        // Do not wipe them, auto-unequip items or grant new skills/rewards.
        private int GetDeLevelFloor(MidHighDeLevelPolicy policy)
        {
            int floor = Math.Max(policy.MinimumLevel, MidHighDeLevelPolicy.HermitFloor(Character.SpentPoints));
            foreach (UserMagic magic in Character.Magics)
            {
                if (magic.Info == null) return int.MaxValue;
                if (magic.ItemRequired) continue;
                floor = Math.Max(floor, MidHighDeLevelPolicy.SkillFloor(magic.Level, magic.Info.NeedLevel1,
                    magic.Info.NeedLevel2, magic.Info.NeedLevel3));
            }
            if (Character.Discipline?.Level > 0)
            {
                var info = SEnvir.DisciplineInfoList.Binding.Where(x => x.Level == Character.Discipline.Level).Take(2).ToArray();
                if (info.Length != 1 || info[0].RequiredLevel < 0) return int.MaxValue;
                floor = Math.Max(floor, info[0].RequiredLevel);
            }
            if (CurrentMap?.Info != null) floor = Math.Max(floor, CurrentMap.Info.MinimumLevel);
            return floor;
        }

        private bool TryGetDeLevelGold(long cost, out UserCurrency gold)
        {
            gold = null;
            if (cost == 0) return true;
            var currencies = Character.Account.Currencies.Where(c => c.Info?.Type == CurrencyType.Gold).Take(2).ToArray();
            if (currencies.Length != 1 || currencies[0].Amount < cost) return false;
            gold = currencies[0];
            return true;
        }

        private string CheckDeLevel(MidHighDeLevelPolicy policy, int levels, out int target, out long cost)
        {
            target = Level;
            cost = 0;
            if (policy == null) return "DeLevel is disabled.";
            if (!CanUseDeLevelPanel()) return "Use a safe zone, dismount, stop crafting/fishing/trade, and wait 5s after combat.";
            if (Character.Rebirth != 0) return "DeLevel is separate from Rebirth; reborn characters cannot use it.";
            if (Character.DeLevelRecoveryTarget != 0) return "Recover your previous level before another DeLevel.";
            if (policy.CooldownSeconds(DateTime.UtcNow, Character.DeLevelLastUtc) > 0) return "DeLevel cooldown is active.";
            if (Experience < 0 || Character.DeLevelCount < 0 || Character.DeLevelRecoveredCount < 0 ||
                Character.DeLevelTotalLostLevels < 0) return "Invalid saved progression. Contact staff.";
            if (!policy.TryQuote(Level, levels, GetDeLevelFloor(policy), out target, out cost))
                return "Target is below your permitted floor or the reduction is invalid.";
            if (Equipment.Any(item => item != null)) return "Unequip all items first (nothing is automatically moved).";
            if (Pets.Any(pet => pet?.Node != null) || Companion != null)
                return "Dismiss active summoned pets and companion first.";
            if (ActionList.Count > 0 || PacketWaiting) return "Wait for pending actions to finish.";
            if (MidHighRateRuntime.HuntContracts != null &&
                Character.Account.HuntContractDay == MidHighHuntContractPolicy.UtcDay(DateTime.UtcNow) &&
                Character.Account.HuntContractCharacterIndex == Character.Index && !Character.Account.HuntContractClaimed)
                return "Finish today's active Hunt Contract first.";
            if (target >= Globals.ExperienceList.Count || Globals.ExperienceList[target] <= 0 ||
                !SEnvir.BaseStatList.Binding.Any(x => x.Class == Class && x.Level <= target))
                return "Target level has no valid EXP/base stat definition.";
            if (!TryGetDeLevelGold(cost, out _)) return "Not enough Gold or invalid Gold currency.";
            return "";
        }

        public void ProcessDeLevelWindow(C.ZirconDeLevelRequest p)
        {
            if (p.Action == DeLevelWindowAction.Close) { _deLevelQuote = null; return; }
            var old = _deLevelQuote;
            _deLevelQuote = null;
            if (SEnvir.Now < _deLevelNextRequest) return;
            _deLevelNextRequest = SEnvir.Now.AddMilliseconds(200);
            var policy = MidHighRateRuntime.DeLevel;
            string result = "";
            switch (p.Action)
            {
                case DeLevelWindowAction.Inspect:
                    break;
                case DeLevelWindowAction.SetLock:
                    if (policy == null || !CanUseDeLevelPanel() ||
                        (p.Lock && (Level < policy.MinimumLevel || Character.Rebirth != 0)))
                        result = "EXP lock unavailable in this state.";
                    else
                    {
                        Character.DeLevelExperienceLocked = p.Lock;
                        result = p.Lock ? "Positive character EXP rewards paused. No EXP is banked." : "EXP gain resumed.";
                        Connection.ReceiveChat(result, MessageType.System);
                    }
                    break;
                case DeLevelWindowAction.Confirm:
                    result = CheckDeLevel(policy, p.Levels, out int target, out long cost);
                    if (result.Length == 0)
                    {
                        if (old == null || p.Token == 0 || old.Token != p.Token || old.Level != Level ||
                            old.Levels != p.Levels || old.Target != target || old.Experience != Experience ||
                            old.Cost != cost || old.Map != CurrentMap || SEnvir.Now > old.Expires)
                            result = "Quote expired or character changed. Inspect again.";
                        else if (!TryGetDeLevelGold(cost, out var gold))
                            result = "Gold changed. Inspect again.";
                        else
                        {
                            int former = Level;
                            // All checks completed in the serialized gameplay path.
                            // This changes only the live character and its own account currency.
                            Character.DeLevelLastUtc = DateTime.UtcNow;
                            Character.DeLevelRecoveryTarget = former;
                            Character.DeLevelCount = MidHighDeLevelPolicy.AddCounter(Character.DeLevelCount, 1);
                            Character.DeLevelTotalLostLevels = MidHighDeLevelPolicy.AddCounter(Character.DeLevelTotalLostLevels, former - target);
                            if (gold != null)
                            {
                                gold.Amount -= cost;
                                CurrencyChanged(gold);
                            }
                            ProcessExperience(true);
                            int hp = CurrentHP, mp = CurrentMP;
                            Level = target;
                            Experience = 0;
                            ExperienceAccumulated = 0;
                            RefreshStats();
                            SetHP(Math.Min(hp, Stats[Stat.Health]));
                            SetMP(Math.Min(mp, Stats[Stat.Mana]));
                            SetFP(CurrentFP);
                            Enqueue(new S.LevelChanged { Level = Level, Experience = Experience, MaxExperience = MaxExperience });
                            SEnvir.RankingSort(Character);
                            ApplyGuildBuff();
                            result = "DeLevel complete: " + former + " -> " + Level + ". Recovery target: " + former + ".";
                            Connection.ReceiveChat(result, MessageType.System);
                        }
                    }
                    break;
                default: return;
            }
            SendDeLevelState(p.RequestId, p.Levels, result);
        }

        private void SendDeLevelState(int requestId, int levels, string result)
        {
            var policy = MidHighRateRuntime.DeLevel;
            string reason = CheckDeLevel(policy, levels, out int target, out long cost);
            // Show requested target/cost even when action is blocked by temporary equipment or cooldown.
            int floor = policy == null ? 0 : GetDeLevelFloor(policy);
            if (policy != null && policy.TryQuote(Level, levels, floor, out int quotedTarget, out long quotedCost))
            {
                target = quotedTarget;
                cost = quotedCost;
            }
            var state = new S.ZirconDeLevelState
            {
                RequestId = requestId, Enabled = policy != null, Level = Level, Levels = levels,
                Target = target, Floor = floor, LostExperience = Experience, GoldCost = cost,
                Locked = policy != null && Character.DeLevelExperienceLocked,
                CanSetLock = policy != null && CanUseDeLevelPanel() &&
                    (Character.DeLevelExperienceLocked || (Character.Rebirth == 0 && Level >= policy.MinimumLevel)),
                CooldownSeconds = policy?.CooldownSeconds(DateTime.UtcNow, Character.DeLevelLastUtc) ?? 0,
                RecoveryTarget = Character.DeLevelRecoveryTarget, DeLevelCount = Character.DeLevelCount,
                RecoveredCount = Character.DeLevelRecoveredCount, TotalLostLevels = Character.DeLevelTotalLostLevels,
                CanDeLevel = reason.Length == 0, Status = string.IsNullOrEmpty(result) ? reason : result
            };
            if (state.CanDeLevel)
            {
                _deLevelQuote = new DeLevelQuote { Token = ++_deLevelToken, Level = Level, Levels = levels,
                    Target = target, Cost = cost, Experience = Experience, Map = CurrentMap,
                    Expires = SEnvir.Now.AddSeconds(30) };
                state.Token = _deLevelQuote.Token;
            }
            Enqueue(state);
        }

        // Called only when normal positive experience actually advances a level;
        // no Gold/item/EXP/stat reward is created by recovering a level.
        private void RecordDeLevelRecovery()
        {
            if (Character.DeLevelRecoveryTarget <= 0 || Level < Character.DeLevelRecoveryTarget) return;
            Character.DeLevelRecoveryTarget = 0;
            Character.DeLevelRecoveredCount = MidHighDeLevelPolicy.AddCounter(Character.DeLevelRecoveredCount, 1);
            CreditMidHighAchievement(MilestoneType.MidHighDeLevelRecoveries, Character.DeLevelRecoveredCount);
            Connection?.ReceiveChat("DeLevel recovery challenge completed!", MessageType.System);
        }
    }
}
