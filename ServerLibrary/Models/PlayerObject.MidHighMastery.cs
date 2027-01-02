using Library;
using Server.Envir;
using System;
using C = Library.Network.ClientPackets;
using S = Library.Network.ServerPackets;

namespace Server.Models
{
    public partial class PlayerObject
    {
        private bool _masteryWindowOpen;
        private int _masteryRequestId;
        private long _masterySequence, _masteryToken, _masteryQuotedBuild, _masteryQuotedCredit;
        private DateTime _masteryExpires, _masteryNextRequest;
        private Map _masteryQuoteMap;

        private bool MasteryEligibleAccount() =>
            Node != null && Connection != null && !Dead && !GameMaster && !Observer && !Superman &&
            Character?.Account != null && !Character.Account.GoldBot && !Character.Account.ItemBot;

        private bool MasteryUnlocked(MidHighMasteryPolicy policy) =>
            policy != null && MasteryEligibleAccount() && CurrentMap != null &&
            CurrentMap.Instance == null && Level >= policy.MinimumLevel;

        private bool CanEditMastery(MidHighMasteryPolicy policy) =>
            MasteryUnlocked(policy) && InSafeZone && TradePartner == null && !Crafting && !Fishing &&
            Horse == HorseType.None && ActionList.Count == 0 && (SEnvir.Now - CombatTime).TotalSeconds >= 5;

        private int MasteryPercent(MasteryBranch branch)
        {
            var policy = MidHighRateRuntime.Mastery;
            if (!MasteryUnlocked(policy) || InSafeZone ||
                !MidHighMasteryPolicy.ReadCredits(Character.MasteryCreditState, out int credits, out _, out _))
                return 0;
            return policy.Percent(Character.MasteryBuildState, policy.Earned(credits), branch);
        }

        // Separate direct-hit branches. Never multiply Offensive and Boss together.
        private int ApplyMasteryAttack(int power, MapObject target)
        {
            if (MidHighRateRuntime.Mastery == null || power <= 0 || target == null || target.InSafeZone)
                return power;
            if (target is PlayerObject player && !player.GameMaster && !player.Observer && !player.Superman)
                return MidHighMasteryPolicy.ScalePower(power, MasteryPercent(MasteryBranch.PvP));
            if (target is MonsterObject monster && monster.IsMasteryNaturalMonster())
                return MidHighMasteryPolicy.ScalePower(power, MasteryPercent(monster.MonsterInfo.IsBoss ?
                    MasteryBranch.Boss : MasteryBranch.Offensive));
            return power;
        }

        private int ApplyMasteryDefense(int power, MapObject attacker)
        {
            if (MidHighRateRuntime.Mastery == null || power <= 0 ||
                !(attacker is MonsterObject monster) || !monster.IsMasteryNaturalMonster()) return power;
            return MidHighMasteryPolicy.ScalePower(power, -MasteryPercent(MasteryBranch.Defensive));
        }

        private decimal ApplyMasteryHuntExperience(decimal experience, int monsterLevel)
        {
            var policy = MidHighRateRuntime.Mastery;
            if (policy == null || experience <= 0 || Level >= Config.MaxLevel || !policy.LevelAllowed(Level, monsterLevel))
                return experience;
            return MidHighMasteryPolicy.ScaleExperience(experience, MasteryPercent(MasteryBranch.Hunting));
        }

        // Called from the qualified, once-per-death natural spawn path, independent of character EXP.
        internal void CreditMasteryKill(int monsterLevel, bool boss)
        {
            var policy = MidHighRateRuntime.Mastery;
            if (!MasteryUnlocked(policy) || InSafeZone || !policy.LevelAllowed(Level, monsterLevel)) return;
            long oldState = Character.MasteryCreditState;
            if (!policy.TryCredit(oldState, DateTime.UtcNow, boss, out long next)) return;
            MidHighMasteryPolicy.ReadCredits(oldState, out int oldTotal, out _, out _);
            MidHighMasteryPolicy.ReadCredits(next, out int total, out _, out _);
            Character.MasteryCreditState = next;
            bool point = policy.Earned(total) > policy.Earned(oldTotal);
            if (point)
            {
                CreditMidHighAchievement(MilestoneType.MidHighMasteryPointsEarned, policy.Earned(total));
                Connection.ReceiveChat("Mastery point earned! Open your Mastery window to specialize.", MessageType.System);
            }
            if (_masteryWindowOpen && (point || boss || oldTotal == 0 || total % 5 == 0 ||
                policy.UsedToday(next, DateTime.UtcNow) >= policy.DailyCap))
                SendMasteryState(_masteryRequestId, point ? "Mastery point earned!" : "Mastery progress updated.");
        }

        private void ClearMasteryQuote()
        {
            _masteryToken = 0;
            _masteryQuoteMap = null;
        }

        public void ProcessMasteryWindow(C.ZirconMasteryRequest p)
        {
            if (p.Action == MasteryWindowAction.Close)
            {
                _masteryWindowOpen = false;
                ClearMasteryQuote();
                return;
            }
            if (SEnvir.Now < _masteryNextRequest) return;
            _masteryNextRequest = SEnvir.Now.AddMilliseconds(200);
            _masteryWindowOpen = true;
            _masteryRequestId = p.RequestId;
            var policy = MidHighRateRuntime.Mastery;
            bool validQuote = _masteryToken != 0 && p.Token == _masteryToken &&
                _masteryQuoteMap == CurrentMap && SEnvir.Now <= _masteryExpires &&
                Character != null && _masteryQuotedBuild == Character.MasteryBuildState &&
                _masteryQuotedCredit == Character.MasteryCreditState;
            ClearMasteryQuote(); // one use even on rejection
            string status;
            if (p.Action == MasteryWindowAction.Inspect)
                status = "";
            else if (!validQuote || !CanEditMastery(policy))
                status = "Preview expired or conditions changed. Refresh in a safe zone.";
            else if (!MidHighMasteryPolicy.ReadCredits(Character.MasteryCreditState, out int credits, out _, out _))
                status = "Saved Mastery progress invalid. Contact staff.";
            else if (p.Action == MasteryWindowAction.Spend)
            {
                if (policy.TrySpend(Character.MasteryBuildState, policy.Earned(credits), p.Branch, out long next))
                {
                    Character.MasteryBuildState = next;
                    status = p.Branch + " increased.";
                }
                else status = "No available point, rank capped, or invalid branch.";
            }
            else if (p.Action == MasteryWindowAction.Reset)
            {
                if (policy.TryReset(Character.MasteryBuildState, DateTime.UtcNow, out long next))
                {
                    Character.MasteryBuildState = next;
                    status = "Build reset. All earned points remain available.";
                }
                else status = "Reset unavailable or cooldown active.";
            }
            else status = "Unknown action.";
            SendMasteryState(p.RequestId, status);
        }

        private void SendMasteryState(int requestId, string message)
        {
            var policy = MidHighRateRuntime.Mastery;
            var state = new S.ZirconMasteryState { RequestId = requestId, Enabled = policy != null, Status = message ?? "" };
            ClearMasteryQuote();
            if (policy == null || !MasteryEligibleAccount())
            {
                state.Status = policy == null ? "Mastery is disabled." : "Mastery unavailable.";
                Enqueue(state);
                return;
            }
            state.MinimumLevel = policy.MinimumLevel;
            state.Goal = policy.Goal;
            state.CreditsPerPoint = policy.CreditsPerPoint;
            state.DailyCap = policy.DailyCap;
            state.OffensiveRate = policy.Rate(MasteryBranch.Offensive);
            state.DefensiveRate = policy.Rate(MasteryBranch.Defensive);
            state.HuntingRate = policy.Rate(MasteryBranch.Hunting);
            state.BossRate = policy.Rate(MasteryBranch.Boss);
            state.PvPRate = policy.Rate(MasteryBranch.PvP);
            if (!MidHighMasteryPolicy.ReadCredits(Character.MasteryCreditState, out int credits, out _, out _) ||
                !MidHighMasteryPolicy.ReadBuild(Character.MasteryBuildState, out int ranks, out _))
            {
                state.Status = "Saved Mastery state invalid. Contact staff.";
                Enqueue(state);
                return;
            }
            state.Credits = credits;
            state.TodayCredits = policy.UsedToday(Character.MasteryCreditState, DateTime.UtcNow);
            state.Ranks = ranks;
            state.Earned = policy.Earned(credits);
            int spent = MasteryRules.Spent(ranks);
            state.Available = Math.Max(0, state.Earned - spent);
            state.Active = MasteryUnlocked(policy) && spent <= state.Earned;
            state.ResetSeconds = policy.ResetSeconds(Character.MasteryBuildState, DateTime.UtcNow);
            bool canEdit = CanEditMastery(policy);
            state.CanChange = canEdit && state.Available > 0;
            state.CanReset = canEdit && spent > 0 && state.ResetSeconds == 0;
            if (state.CanChange || state.CanReset)
            {
                _masteryToken = ++_masterySequence;
                _masteryQuoteMap = CurrentMap;
                _masteryQuotedCredit = Character.MasteryCreditState;
                _masteryQuotedBuild = Character.MasteryBuildState;
                _masteryExpires = SEnvir.Now.AddSeconds(30);
                state.Token = _masteryToken;
            }
            if (string.IsNullOrEmpty(state.Status))
                state.Status = !MasteryUnlocked(policy) ? "Unlock at level " + policy.MinimumLevel + " in world maps." :
                    spent > state.Earned ? "Build exceeds earned points after configuration change. Reset to restore bonuses." :
                    !canEdit ? "View only. Allocate/reset in a safe zone, 5s after combat." :
                    "Allocate a point or reset your build. Preview valid for 30 seconds.";
            Enqueue(state);
        }
    }
}
