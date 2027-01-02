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
        private long _worldEventSerial, _worldEventToken, _worldEventQuoteSlot;
        private int _worldEventQuoteReward;
        private DateTime _worldEventQuoteExpiry, _worldEventNextRequest;
        private Map _worldEventQuoteMap;
        private bool CanClaimWorldEvent(MidHighWorldEventRuntime runtime, DateTime utc) =>
            runtime != null && CanUseHuntContract(null, true) && !Superman &&
            Level >= runtime.Policy.MinimumLevel && CurrentCell != null && CurrentCell.SafeZone != null &&
            runtime.CanClaim(Character.Account, utc);

        public void ProcessWorldEvent(C.ZirconWorldEventRequest p)
        {
            if (p.Action == WorldEventAction.Close) { _worldEventToken = 0; return; }
            if (p.Action != WorldEventAction.Inspect && p.Action != WorldEventAction.Claim) return;
            if (SEnvir.Now < _worldEventNextRequest) return;
            _worldEventNextRequest = SEnvir.Now.AddMilliseconds(200);
            var utc = DateTime.UtcNow;
            var runtime = MidHighRateRuntime.WorldEvents;
            var account = Character?.Account;
            bool valid = _worldEventToken != 0 && p.Token == _worldEventToken && runtime != null &&
                _worldEventQuoteSlot == runtime.Slot && _worldEventQuoteMap == CurrentMap &&
                SEnvir.Now <= _worldEventQuoteExpiry;
            _worldEventToken = 0;
            string status = "";
            if (p.Action == WorldEventAction.Claim)
            {
                if (!valid || !CanClaimWorldEvent(runtime, utc) ||
                    _worldEventQuoteReward != runtime.Policy.RewardFor(runtime.Contribution(account)))
                    status = "Cannot claim. Refresh in town before the claim deadline.";
                else
                {
                    int reward = _worldEventQuoteReward;
                    var gold = account.Currencies.Where(c => c.Info?.Type == CurrencyType.Gold).Take(2).ToArray();
                    if (gold.Length != 1 || !MidHighHuntContractPolicy.CanCreditGold(gold[0].Amount, reward))
                        status = "Invalid Gold currency or balance. Reward not consumed.";
                    else
                    {
                        // Test cross-object crash durability on a database copy before enabling.
                        account.WorldEventLastClaimSlot = runtime.Slot;
                        gold[0].Amount += reward;
                        CurrencyChanged(gold[0]);
                        status = "World event reward: " + reward.ToString("N0") + " Gold.";
                        Connection.ReceiveChat(status, MessageType.System);
                    }
                }
            }
            SendWorldEvent(p.RequestId, status, utc);
        }

        private void SendWorldEvent(int requestId, string status, DateTime utc)
        {
            var runtime = MidHighRateRuntime.WorldEvents;
            var result = new S.ZirconWorldEventState { RequestId = requestId, Enabled = runtime != null, Status = status };
            if (runtime == null || !EligibleHuntAccount() || Superman)
            {
                result.Status = "World Events unavailable.";
                Enqueue(result);
                return;
            }
            var account = Character.Account;
            var policy = runtime.Policy;
            result.Slot = runtime.Slot; result.Phase = runtime.Phase;
            result.Name = runtime.Name; result.Map = runtime.MapName; result.Region = runtime.RegionName;
            result.Wave = runtime.Wave; result.WaveKills = runtime.WaveKills; result.WaveGoal = runtime.WaveGoal;
            result.TotalKills = runtime.TotalKills; result.TotalGoal = runtime.TotalGoal;
            result.Personal = runtime.Contribution(account); result.Reward = policy.RewardFor(result.Personal);
            result.Goal1 = policy.Goal(0); result.Goal2 = policy.Goal(1); result.Goal3 = policy.Goal(2);
            result.Gold1 = policy.Gold(0); result.Gold2 = policy.Gold(1); result.Gold3 = policy.Gold(2);
            result.MinimumLevel = policy.MinimumLevel; result.MonsterLevel = runtime.MonsterLevel;
            result.SecondsRemaining = runtime.SecondsRemaining(utc); result.SecondsToNext = policy.SecondsToNext(utc);
            result.Claimed = runtime.Slot > 0 && account.WorldEventLastClaimSlot >= runtime.Slot;
            if (string.IsNullOrEmpty(result.Status))
                result.Status = result.Phase == WorldEventPhase.Claim ?
                    (result.Claimed ? "Already claimed." : "One best tier per account. Claim in town, no trade, 5s after combat.") :
                    "Defeat event monsters in the indicated Area. Account contribution; no native EXP/drop.";
            if (CanClaimWorldEvent(runtime, utc))
            {
                _worldEventToken = ++_worldEventSerial;
                _worldEventQuoteSlot = runtime.Slot;
                _worldEventQuoteMap = CurrentMap;
                _worldEventQuoteExpiry = SEnvir.Now.AddSeconds(30);
                _worldEventQuoteReward = result.Reward;
                result.Token = _worldEventToken;
            }
            Enqueue(result);
        }
    }
}
