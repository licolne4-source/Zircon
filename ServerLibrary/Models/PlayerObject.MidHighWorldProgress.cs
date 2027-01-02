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
        private long _worldSerial, _worldToken;
        private int _worldQuoteWeek, _worldQuoteMask;
        private DateTime _worldQuoteExpiry, _worldNextRequest;
        private Map _worldQuoteMap;
        private string _worldQuoteState;
        private bool CanClaimWorld(MidHighWorldProgressPolicy policy) => policy != null &&
            CanUseHuntContract(null, true) && !Superman && CurrentCell != null &&
            CurrentCell.SafeZone != null && Level >= policy.MinimumLevel;

        public void ProcessWorldProgress(C.ZirconWorldProgressRequest p)
        {
            if (p.Action == WorldProgressAction.Close) { _worldToken = 0; return; }
            if (p.Action != WorldProgressAction.Inspect && p.Action != WorldProgressAction.Claim) return;
            if (SEnvir.Now < _worldNextRequest) return;
            _worldNextRequest = SEnvir.Now.AddMilliseconds(200);
            var runtime = MidHighRateRuntime.WorldProgress;
            var policy = runtime?.Policy;
            var utc = DateTime.UtcNow;
            var account = Character?.Account;
            string raw = account?.WorldProgressState;
            bool validQuote = _worldToken != 0 && p.Token == _worldToken &&
                _worldQuoteMap == CurrentMap && SEnvir.Now <= _worldQuoteExpiry &&
                _worldQuoteWeek == MidHighWorldProgressPolicy.WeekKey(utc) &&
                string.Equals(raw, _worldQuoteState, StringComparison.Ordinal);
            _worldToken = 0;
            string status = "";
            if (p.Action == WorldProgressAction.Claim)
            {
                if (!CanClaimWorld(policy) || !validQuote || (_worldQuoteMask & p.Reward) == 0 ||
                    !MidHighWorldProgressPolicy.TryCurrent(raw, utc, out var saved) ||
                    !policy.Claim(saved, runtime.Total(utc), p.Reward, out int reward))
                    status = "Cannot claim this reward. Refresh in a safe zone.";
                else
                {
                    var gold = account.Currencies.Where(c => c.Info?.Type == CurrencyType.Gold).Take(2).ToArray();
                    if (gold.Length != 1 || !MidHighHuntContractPolicy.CanCreditGold(gold[0].Amount, reward))
                        status = "Invalid Gold currency or balance. Reward not consumed.";
                    else
                    {
                        // Test MirDB crash durability of claim state plus currency on a database copy.
                        account.WorldProgressState = saved.Encode();
                        gold[0].Amount += reward;
                        CurrencyChanged(gold[0]);
                        status = "World reward: " + reward.ToString("N0") + " Gold.";
                        Connection.ReceiveChat(status, MessageType.System);
                    }
                }
            }
            SendWorldProgress(p.RequestId, status, utc);
        }

        private void SendWorldProgress(int requestId, string status, DateTime utc)
        {
            var runtime = MidHighRateRuntime.WorldProgress;
            var policy = runtime?.Policy;
            var result = new S.ZirconWorldProgressState { RequestId = requestId, Enabled = policy != null,
                SecondsToReset = MidHighWorldProgressPolicy.SecondsToReset(utc), Status = status };
            if (policy == null || !EligibleHuntAccount() || Superman)
            {
                result.Status = "World Progress is unavailable.";
                Enqueue(result);
                return;
            }
            result.WorldTotal = runtime.Total(utc);
            result.MinimumLevel = policy.MinimumLevel; result.BossPoints = policy.BossPoints;
            result.WeeklyCap = policy.WeeklyCap; result.DailyCap = policy.DailyCap;
            result.Goal1 = policy.Goal(0); result.Goal2 = policy.Goal(1); result.Goal3 = policy.Goal(2); result.Goal4 = policy.Goal(3);
            result.Personal1 = policy.Personal(0); result.Personal2 = policy.Personal(1); result.Personal3 = policy.Personal(2); result.Personal4 = policy.Personal(3);
            result.Gold1 = policy.Gold(0); result.Gold2 = policy.Gold(1); result.Gold3 = policy.Gold(2); result.Gold4 = policy.Gold(3);
            string raw = Character.Account.WorldProgressState;
            if (!MidHighWorldProgressPolicy.TryCurrent(raw, utc, out var state))
            {
                result.Status = "Invalid account progress. Contact support.";
                Enqueue(result);
                return;
            }
            result.WeekPoints = state.Points; result.TodayPoints = state.Today; result.ClaimedMask = state.Claimed;
            bool canAct = CanClaimWorld(policy);
            result.ClaimableMask = canAct ? policy.Available(state, result.WorldTotal) : 0;
            if (string.IsNullOrEmpty(result.Status))
                result.Status = canAct ? "Claim unlocked stages before Monday 00:00 UTC." :
                    "Earn points from natural monsters near your level. Claim in town, level " +
                    policy.MinimumLevel + "+, no trade, 5s after combat.";
            if (result.ClaimableMask != 0)
            {
                _worldToken = ++_worldSerial;
                _worldQuoteWeek = MidHighWorldProgressPolicy.WeekKey(utc);
                _worldQuoteMap = CurrentMap;
                _worldQuoteExpiry = SEnvir.Now.AddSeconds(30);
                _worldQuoteState = raw;
                _worldQuoteMask = result.ClaimableMask;
                result.Token = _worldToken;
            }
            Enqueue(result);
        }
    }
}
