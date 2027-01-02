using Library;
using Server.Envir;
using System;
using System.Linq;
using C = Library.Network.ClientPackets;
using S = Library.Network.ServerPackets;

namespace Server.Models
{
    public partial class PlayerObject
    {
        private bool _weeklyOpen;
        private int _weeklyRequestId, _weeklyQuoteWeek, _weeklyQuoteMask;
        private long _weeklySerial, _weeklyToken;
        private Map _weeklyQuoteMap;
        private string _weeklyQuoteState;
        private bool _weeklyQuoteJoin;
        private DateTime _weeklyQuoteExpiry, _weeklyNextRequest;

        private bool CanUseWeekly(MidHighWeeklyChallengePolicy policy) =>
            policy != null && CanUseHuntContract(null, true) && Level >= policy.MinimumLevel;

        public void ProcessWeeklyWindow(C.ZirconWeeklyRequest p)
        {
            if (p.Action == WeeklyWindowAction.Close)
            {
                _weeklyOpen = false;
                _weeklyToken = 0;
                return;
            }
            if (SEnvir.Now < _weeklyNextRequest) return;
            _weeklyNextRequest = SEnvir.Now.AddMilliseconds(200);
            _weeklyOpen = true;
            _weeklyRequestId = p.RequestId;
            var policy = MidHighRateRuntime.WeeklyChallenges;
            var utc = DateTime.UtcNow;
            var account = Character?.Account;
            string raw = account?.WeeklyChallengeState;
            bool validQuote = _weeklyToken != 0 && p.Token == _weeklyToken &&
                _weeklyQuoteMap == CurrentMap && SEnvir.Now <= _weeklyQuoteExpiry &&
                _weeklyQuoteWeek == MidHighWeeklyChallengePolicy.WeekKey(utc) &&
                string.Equals(raw, _weeklyQuoteState, StringComparison.Ordinal);
            _weeklyToken = 0; // one use even on failure
            string status = "";
            switch (p.Action)
            {
                case WeeklyWindowAction.Inspect: break;
                case WeeklyWindowAction.Join:
                    if (CanUseWeekly(policy) && validQuote && _weeklyQuoteJoin &&
                        MidHighWeeklyChallengePolicy.CanJoin(raw, utc))
                    {
                        account.WeeklyChallengeState = policy.Join(utc, Character.Index).Encode();
                        status = "Weekly challenges accepted. All goals and rewards are locked for this week.";
                    }
                    else status = "Cannot join. Refresh in a safe zone and confirm the current offer.";
                    break;
                case WeeklyWindowAction.Claim:
                    if (!CanUseWeekly(policy) || !validQuote || (_weeklyQuoteMask & p.Reward) == 0 ||
                        !MidHighWeeklyChallengePolicy.TryRead(raw, out var saved) ||
                        !MidHighWeeklyChallengePolicy.Claim(saved, utc, Character.Index, p.Reward, out int reward))
                    {
                        status = "Cannot claim this reward. Refresh in town.";
                        break;
                    }
                    var gold = account.Currencies.Where(c => c.Info?.Type == CurrencyType.Gold).Take(2).ToArray();
                    if (gold.Length != 1 || !MidHighHuntContractPolicy.CanCreditGold(gold[0].Amount, reward))
                    {
                        status = "Invalid Gold balance or currency. Reward not consumed.";
                        break;
                    }
                    // Both values persist through MirDB; verify crash durability on a DB copy.
                    account.WeeklyChallengeState = saved.Encode();
                    gold[0].Amount += reward;
                    CurrencyChanged(gold[0]);
                    status = "Weekly reward: " + reward.ToString("N0") + " Gold.";
                    Connection.ReceiveChat(status, MessageType.System);
                    break;
                default: return;
            }
            SendWeeklyState(status);
        }

        private void SendWeeklyState(string status)
        {
            _weeklyToken = 0;
            var policy = MidHighRateRuntime.WeeklyChallenges;
            var utc = DateTime.UtcNow;
            var result = new S.ZirconWeeklyState { RequestId = _weeklyRequestId,
                Enabled = policy != null, Status = status, SecondsToReset = MidHighWeeklyChallengePolicy.SecondsToReset(utc) };
            if (policy == null || !EligibleHuntAccount())
            {
                result.Status = "Weekly challenges unavailable.";
                Enqueue(result);
                return;
            }
            result.MinimumLevel = policy.MinimumLevel;
            string raw = Character.Account.WeeklyChallengeState;
            bool canJoin = MidHighWeeklyChallengePolicy.CanJoin(raw, utc);
            MidHighWeeklyChallengePolicy.State saved = null;
            bool own = MidHighWeeklyChallengePolicy.TryRead(raw, out saved) &&
                MidHighWeeklyChallengePolicy.Owns(saved, utc, Character.Index);
            bool canAct = CanUseWeekly(policy);
            if (!own && !canJoin)
            {
                result.Status = "Already assigned to another character this week, or saved data is invalid.";
                Enqueue(result);
                return;
            }
            var rules = own ? saved.Rules : policy.Offer(utc);
            result.Profile = rules.Key;
            result.HuntGoal = rules.HuntGoal; result.HuntGold = rules.HuntGold;
            result.BossGoal = rules.BossGoal; result.BossGold = rules.BossGold;
            result.DaysGoal = rules.DaysGoal; result.DailyGoal = rules.DailyGoal;
            result.DaysGold = rules.DaysGold; result.BonusGold = rules.BonusGold;
            result.Joined = own;
            result.CanJoin = canJoin && canAct;
            if (own)
            {
                result.HuntProgress = saved.HuntProgress;
                result.BossProgress = saved.BossProgress;
                result.DaysProgress = saved.ActiveDays;
                result.DailyProgress = saved.LastNormalDay == MidHighWeeklyChallengePolicy.DayKey(utc) ? saved.DailyProgress : 0;
                result.ClaimedMask = saved.Claimed;
                result.ClaimableMask = canAct ? saved.Available : 0;
            }
            if (string.IsNullOrEmpty(result.Status))
                result.Status = !canAct ? "Join/claim in a safe zone, level " + policy.MinimumLevel +
                    "+, no trade, 5s after combat." : own ? "Complete goals and claim each reward before Monday 00:00 UTC." :
                    "One character per account, no reroll. Join to start tracking progress.";
            if (result.CanJoin || result.ClaimableMask != 0)
            {
                _weeklyToken = ++_weeklySerial;
                _weeklyQuoteWeek = MidHighWeeklyChallengePolicy.WeekKey(utc);
                _weeklyQuoteMap = CurrentMap;
                _weeklyQuoteExpiry = SEnvir.Now.AddSeconds(30);
                _weeklyQuoteState = raw;
                _weeklyQuoteJoin = result.CanJoin;
                _weeklyQuoteMask = result.ClaimableMask;
                result.Token = _weeklyToken;
            }
            Enqueue(result);
        }

        internal void CreditWeeklyKill(int monsterLevel, bool boss)
        {
            var policy = MidHighRateRuntime.WeeklyChallenges;
            if (policy == null || !EligibleHuntAccount() || InSafeZone || !policy.LevelAllowed(Level, monsterLevel)) return;
            var utc = DateTime.UtcNow;
            var account = Character.Account;
            if (!MidHighWeeklyChallengePolicy.TryRead(account.WeeklyChallengeState, out var saved)) return;
            int oldDays = saved.ActiveDays, oldHunt = saved.HuntProgress, oldDaily = saved.DailyProgress;
            if (!MidHighWeeklyChallengePolicy.Credit(saved, utc, Character.Index, boss)) return;
            account.WeeklyChallengeState = saved.Encode();
            if (_weeklyOpen && (boss || oldDays != saved.ActiveDays ||
                (oldHunt != saved.HuntProgress && (saved.HuntProgress % 10 == 0 || saved.HuntProgress == saved.Rules.HuntGoal)) ||
                (oldDaily != saved.DailyProgress && saved.DailyProgress % 10 == 0)))
                SendWeeklyState("Weekly challenge progress updated.");
        }
    }
}
