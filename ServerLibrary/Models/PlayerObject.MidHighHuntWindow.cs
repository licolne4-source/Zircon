using Library;
using Server.Envir;
using System;
using C = Library.Network.ClientPackets;
using S = Library.Network.ServerPackets;

namespace Server.Models
{
    public partial class PlayerObject
    {
        private bool _huntWindowOpen;
        private int _huntWindowRequestId;
        private DateTime _huntNextWindowRequest;

        public void ProcessHuntContractWindow(C.ZirconHuntRequest p)
        {
            if (p.Action == HuntWindowAction.Close)
            {
                _huntWindowOpen = false;
                if (_huntOfferPreview?.Window == true) ClearHuntOfferPreview();
                return;
            }
            if (SEnvir.Now < _huntNextWindowRequest) return;
            _huntNextWindowRequest = SEnvir.Now.AddMilliseconds(200);
            _huntWindowOpen = true;
            _huntWindowRequestId = p.RequestId;
            switch (p.Action)
            {
                case HuntWindowAction.Inspect:
                    ShowHuntContract(null, true);
                    break;
                case HuntWindowAction.Accept:
                    AcceptHuntContract(null, true, p.Token);
                    break;
                case HuntWindowAction.Claim:
                    ClaimHuntContract(null, true);
                    break;
                default: return;
            }
            string message = NPCVals.TryGetValue("HUNT_CONTRACT_STATUS", out object status) ? status.ToString() : "";
            SendHuntWindowState(p.RequestId, message);
        }

        private void SendHuntWindowState(int requestId, string message)
        {
            var policy = MidHighRateRuntime.HuntContracts;
            var state = new S.ZirconHuntState { RequestId = requestId, Enabled = policy != null, Status = message ?? "" };
            if (policy == null || !EligibleHuntAccount())
            {
                Enqueue(state);
                return;
            }
            int today = MidHighHuntContractPolicy.UtcDay(DateTime.UtcNow);
            var account = Character.Account;
            bool canAct = CanUseHuntContract(null, true);
            MidHighHuntContractRule rule = null;
            if (MidHighHuntContractPolicy.CanAccept(today, account.HuntContractDay))
            {
                rule = policy.Offer(today, Level);
                if (rule != null && canAct && _huntOfferPreview?.Window == true &&
                    _huntOfferPreview.Day == today && _huntOfferPreview.Map == CurrentMap &&
                    SEnvir.Now <= _huntOfferPreview.Expires &&
                    string.Equals(rule.Key, _huntOfferPreview.Key, StringComparison.OrdinalIgnoreCase))
                {
                    state.Token = _huntOfferPreview.Token;
                    state.CanAccept = state.Token != 0;
                }
            }
            else if (account.HuntContractDay == today && account.HuntContractCharacterIndex == Character.Index)
            {
                rule = policy.FindAccepted(account.HuntContractKey);
                if (rule != null && account.HuntContractProgress >= 0 && account.HuntContractProgress <= rule.Kills)
                {
                    state.Progress = account.HuntContractProgress;
                    state.CanClaim = canAct && MidHighHuntContractPolicy.CanClaim(today, account.HuntContractDay,
                        Character.Index, account.HuntContractCharacterIndex, account.HuntContractClaimed,
                        state.Progress, rule.Kills);
                    if (account.HuntContractClaimed) state.Status = "Today's reward was already claimed. Reset 00:00 UTC.";
                    else if (!canAct) state.Status = "Active contract. Accept/claim in a safe zone, 5s after combat.";
                    else if (state.CanClaim && state.Status == "Contract progress updated.")
                        state.Status = "Complete! Claim reward in this window.";
                }
                else rule = null;
            }
            if (rule != null)
            {
                state.Monster = rule.MonsterName;
                state.Map = HuntMapName(rule);
                state.Goal = rule.Kills;
                state.Gold = rule.Gold;
            }
            Enqueue(state);
        }
    }
}
