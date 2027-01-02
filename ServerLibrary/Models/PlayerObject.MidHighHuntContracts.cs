using Library;
using Library.SystemModels;
using Server.DBModels;
using Server.Envir;
using System;
using System.Linq;

namespace Server.Models
{
    public partial class PlayerObject
    {
        private sealed class HuntOfferPreview
        {
            public NPCObject NPC;
            public bool Window;
            public long Token;
            public Map Map;
            public int Day;
            public string Key;
            public DateTime Expires;
        }

        private HuntOfferPreview _huntOfferPreview;
        private long _huntOfferToken;

        private void ClearHuntOfferPreview()
        {
            _huntOfferPreview = null;
            NPCVals.Remove("HUNT_CONTRACT_STATUS");
        }

        private bool EligibleHuntAccount() =>
            Node != null && Connection != null && !Dead && !GameMaster && !Observer &&
            Character?.Account != null && !Character.Account.GoldBot && !Character.Account.ItemBot;

        // Like Forge, validate the NPC proximity server-side for every action.
        private bool CanUseHuntContract(NPCObject npc, bool window = false) =>
            EligibleHuntAccount() && InSafeZone && TradePartner == null && CurrentMap != null &&
            CurrentMap.Instance == null && (window ? (SEnvir.Now - CombatTime).TotalSeconds >= 5 :
                npc?.Node != null && npc.Visible && npc.CurrentMap == CurrentMap &&
                Functions.InRange(CurrentLocation, npc.CurrentLocation, 3));

        private void HuntStatus(string value)
        {
            // The NPC dialog's value substitution treats these characters as markup.
            NPCVals["HUNT_CONTRACT_STATUS"] = value.Replace("[", "(").Replace("]", ")")
                .Replace("{", "(").Replace("}", ")").Replace("<", "(").Replace(">", ")");
        }

        private static string HuntMapName(MidHighHuntContractRule rule)
        {
            var map = SEnvir.MapInfoList.Binding.FirstOrDefault(x =>
                string.Equals(x.FileName, rule.MapFileName, StringComparison.OrdinalIgnoreCase));
            return string.IsNullOrWhiteSpace(map?.Description) ? rule.MapFileName :
                map.Description + " (" + rule.MapFileName + ")";
        }

        private static string DescribeHunt(MidHighHuntContractRule rule, int progress) =>
            "Hunt " + rule.MonsterName + " in " + HuntMapName(rule) + ": " + progress + "/" +
            rule.Kills + ". Reward: " + rule.Gold.ToString("N0") + " Gold.";

        public void ShowHuntContract(NPCObject npc, bool window = false)
        {
            ClearHuntOfferPreview();
            var policy = MidHighRateRuntime.HuntContracts;
            if (policy == null) { HuntStatus("Hunt Contracts are disabled."); return; }
            if (!CanUseHuntContract(npc, window)) { HuntStatus(window ? "Accept or claim in a safe zone, outside combat/trade." : "Visit the contract NPC within 3 cells in a safe zone and close trade."); return; }

            int today = MidHighHuntContractPolicy.UtcDay(DateTime.UtcNow);
            var account = Character.Account;
            if (account.HuntContractDay > today || account.HuntContractDay < 0)
            {
                HuntStatus("Contract date is invalid; contact an administrator.");
                return;
            }

            if (account.HuntContractDay == today)
            {
                if (account.HuntContractClaimed) { HuntStatus("Today's account reward was already claimed. Reset at 00:00 UTC."); return; }
                if (account.HuntContractCharacterIndex != Character.Index)
                {
                    HuntStatus("Today's contract is assigned to another character on your account.");
                    return;
                }
                var accepted = policy.FindAccepted(account.HuntContractKey);
                if (accepted == null || account.HuntContractProgress < 0 || account.HuntContractProgress > accepted.Kills)
                {
                    HuntStatus("Today's contract is no longer valid. Contact an administrator or wait until 00:00 UTC.");
                    return;
                }
                HuntStatus(DescribeHunt(accepted, account.HuntContractProgress) +
                    (account.HuntContractProgress == accepted.Kills ? " Ready to claim!" : " Contract active."));
                return;
            }

            var offer = policy.Offer(today, Level);
            if (offer == null) { HuntStatus("No hunt for your level today."); return; }
            _huntOfferPreview = new HuntOfferPreview
            {
                NPC = npc, Window = window, Token = window ? ++_huntOfferToken : 0,
                Map = CurrentMap, Day = today, Key = offer.Key, Expires = SEnvir.Now.AddSeconds(60)
            };
            HuntStatus(DescribeHunt(offer, 0) + " Accept to begin. One contract per account until 00:00 UTC.");
        }

        public void AcceptHuntContract(NPCObject npc, bool window = false, long token = 0)
        {
            var quote = _huntOfferPreview;
            ClearHuntOfferPreview(); // a quote is one-use, even on failure
            var policy = MidHighRateRuntime.HuntContracts;
            if (policy == null || !CanUseHuntContract(npc, window)) { HuntStatus("Contracts unavailable."); return; }

            int today = MidHighHuntContractPolicy.UtcDay(DateTime.UtcNow);
            AccountInfo account = Character.Account;
            if (!MidHighHuntContractPolicy.CanAccept(today, account.HuntContractDay))
            {
                HuntStatus("An account contract already exists today or the saved date is invalid.");
                return;
            }

            var offer = policy.Offer(today, Level);
            if (quote == null || quote.Window != window || (window && (token == 0 || quote.Token != token)) ||
                quote.NPC != npc || quote.Map != CurrentMap || quote.Day != today ||
                SEnvir.Now > quote.Expires || offer == null ||
                !string.Equals(quote.Key, offer.Key, StringComparison.OrdinalIgnoreCase))
            {
                HuntStatus("Offer expired or changed. View the contract again.");
                return;
            }

            account.HuntContractKey = offer.Key;
            account.HuntContractCharacterIndex = Character.Index;
            account.HuntContractProgress = 0;
            account.HuntContractClaimed = false;
            account.HuntContractDay = today;
            HuntStatus(DescribeHunt(offer, 0) + (window ? " Accepted. Claim in a safe zone when complete." : " Accepted. Return to this NPC after completing the hunt."));
        }

        // Called only by the qualifying monster's once-per-death hook.
        internal void CreditHuntContractKill(string mapName, string monsterName, int monsterLevel)
        {
            var policy = MidHighRateRuntime.HuntContracts;
            if (policy == null || !EligibleHuntAccount() || InSafeZone ||
                !MidHighHuntContractPolicy.LevelAllowed(Level, monsterLevel)) return;
            var account = Character.Account;
            var rule = policy.FindAccepted(account.HuntContractKey);
            if (rule == null || !rule.Matches(mapName, monsterName) ||
                !MidHighHuntContractPolicy.CanProgress(MidHighHuntContractPolicy.UtcDay(DateTime.UtcNow),
                    account.HuntContractDay, Character.Index, account.HuntContractCharacterIndex,
                    account.HuntContractClaimed, account.HuntContractProgress, rule.Kills)) return;

            account.HuntContractProgress++;
            int progress = account.HuntContractProgress;
            if (progress == rule.Kills || progress == 1 || progress % 10 == 0)
                Connection.ReceiveChat("Hunt Contract: " + rule.MonsterName + " " + progress + "/" + rule.Kills +
                    (progress == rule.Kills ? ". Complete! Claim your reward in town." : "."), MessageType.System);
            if (_huntWindowOpen && (progress == 1 || progress % 5 == 0 || progress == rule.Kills))
                SendHuntWindowState(_huntWindowRequestId, "Contract progress updated.");
        }

        public void ClaimHuntContract(NPCObject npc, bool window = false)
        {
            ClearHuntOfferPreview();
            var policy = MidHighRateRuntime.HuntContracts;
            if (policy == null || !CanUseHuntContract(npc, window)) { HuntStatus("Contracts unavailable."); return; }
            var account = Character.Account;
            var rule = policy.FindAccepted(account.HuntContractKey);
            int today = MidHighHuntContractPolicy.UtcDay(DateTime.UtcNow);
            if (rule == null || !MidHighHuntContractPolicy.CanClaim(today, account.HuntContractDay,
                Character.Index, account.HuntContractCharacterIndex, account.HuntContractClaimed,
                account.HuntContractProgress, rule.Kills))
            {
                HuntStatus("No completed, unclaimed contract for this character today.");
                return;
            }

            var gold = account.Currencies.Where(c => c.Info?.Type == CurrencyType.Gold).Take(2).ToArray();
            if (gold.Length != 1 || !MidHighHuntContractPolicy.CanCreditGold(gold[0].Amount, rule.Gold))
            {
                HuntStatus("Gold balance or currency is invalid. No reward consumed.");
                return;
            }

            // Gameplay is serialized by the server environment loop. Mark claimed before
            // notifying the client; repeated/replayed clicks cannot credit a second reward.
            // Crash/save durability of both persisted objects requires a DB-copy test.
            account.HuntContractClaimed = true;
            gold[0].Amount += rule.Gold;
            CurrencyChanged(gold[0]);
            CreditMidHighAchievement(MilestoneType.MidHighHuntContractsClaimed, 1);
            HuntStatus("Contract completed! Received " + rule.Gold.ToString("N0") + " Gold. Next hunt at 00:00 UTC.");
            Connection.ReceiveChat("Hunt Contract reward: " + rule.Gold.ToString("N0") + " Gold.", MessageType.System);
        }
    }
}
