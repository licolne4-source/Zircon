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
        private long _treasureSerial, _treasureToken;
        private int _treasureQuoteDay;
        private TreasureWindowAction _treasureQuoteAction;
        private Map _treasureQuoteMap;
        private string _treasureQuoteState;
        private DateTime _treasureQuoteExpiry, _treasureNextRequest;

        private bool EligibleTreasure(MidHighTreasureSites runtime) =>
            runtime != null && EligibleHuntAccount() && !Superman && CurrentMap != null &&
            CurrentMap.Instance == null && Level >= runtime.Policy.MinimumLevel &&
            !Fishing && !Crafting && TradePartner == null && (SEnvir.Now - CombatTime).TotalSeconds >= 5;

        private bool CanSearchTreasure(MidHighTreasureSites runtime, MidHighTreasureSites.Site site) =>
            EligibleTreasure(runtime) && !InSafeZone && CurrentCell != null &&
            CurrentCell.SafeZone == null && runtime.Accessible(site, Level) && CurrentMap.Info == site.Map;

        public void ProcessTreasureWindow(C.ZirconTreasureRequest p)
        {
            if (p.Action == TreasureWindowAction.Close) { _treasureToken = 0; return; }
            if (SEnvir.Now < _treasureNextRequest) return;
            _treasureNextRequest = SEnvir.Now.AddMilliseconds(250);
            var runtime = MidHighRateRuntime.TreasureHunt;
            var utc = DateTime.UtcNow;
            var account = Character?.Account;
            string raw = account?.TreasureHuntState;
            bool validQuote = _treasureToken != 0 && p.Token == _treasureToken &&
                _treasureQuoteAction == p.Action && _treasureQuoteMap == CurrentMap &&
                _treasureQuoteDay == MidHighTreasurePolicy.DayKey(utc) && SEnvir.Now <= _treasureQuoteExpiry &&
                string.Equals(raw, _treasureQuoteState, StringComparison.Ordinal);
            _treasureToken = 0;
            string status = "";
            switch (p.Action)
            {
                case TreasureWindowAction.Inspect: break;
                case TreasureWindowAction.Start:
                    if (!validQuote || !EligibleTreasure(runtime) || !InSafeZone ||
                        !MidHighTreasurePolicy.CanStart(raw, utc, out _))
                    { status = "Cannot start. Refresh in town; one route per account per UTC day."; break; }
                    var newRoute = runtime.Start(raw, utc, Character.Index, Level, SEnvir.Random);
                    if (newRoute == null) { status = "No route for your level. Contact an administrator."; break; }
                    account.TreasureHuntState = newRoute.Encode();
                    status = "Route accepted. Follow the first clue.";
                    break;
                case TreasureWindowAction.Search:
                    if (!validQuote || !EligibleTreasure(runtime) ||
                        !MidHighTreasurePolicy.TryRead(raw, out var run) ||
                        !MidHighTreasurePolicy.Owns(run, utc, Character.Index) || run.Completed)
                    { status = "Search expired or unavailable. Refresh on the indicated map."; break; }
                    var site = runtime.Find(run.NextRegion);
                    // A client cannot supply a location or choose a checkpoint. Only the authoritative cell counts.
                    if (!CanSearchTreasure(runtime, site) || !CurrentCell.Regions.Contains(site.Region))
                    { status = "Nothing found here. Read the clue and explore the indicated map."; break; }
                    if (!MidHighTreasurePolicy.Search(run, utc, Character.Index, site.Region.Index))
                    { status = "Checkpoint unavailable."; break; }
                    account.TreasureHuntState = run.Encode();
                    status = run.Completed ? "Treasure discovered! Return to a safe zone to claim." : "Clue found! Follow the next clue.";
                    Connection.ReceiveChat(status, MessageType.System);
                    break;
                case TreasureWindowAction.Claim:
                    if (!validQuote || !EligibleTreasure(runtime) || !InSafeZone ||
                        !MidHighTreasurePolicy.TryRead(raw, out var completed) ||
                        !MidHighTreasurePolicy.Claim(completed, utc, Character.Index, out int reward))
                    { status = "No eligible treasure to claim. Refresh in town."; break; }
                    var gold = account.Currencies.Where(c => c.Info?.Type == CurrencyType.Gold).Take(2).ToArray();
                    if (gold.Length != 1 || !MidHighHuntContractPolicy.CanCreditGold(gold[0].Amount, reward))
                    { status = "Invalid Gold currency or balance. No reward consumed."; break; }
                    account.TreasureHuntState = completed.Encode();
                    gold[0].Amount += reward;
                    CurrencyChanged(gold[0]);
                    status = "Treasure claimed! " + reward.ToString("N0") + " Gold. Hunter level " +
                        MidHighTreasurePolicy.HunterLevel(completed.XP) + ".";
                    Connection.ReceiveChat(status, MessageType.System);
                    break;
                default: return;
            }
            SendTreasureState(p.RequestId, status);
        }

        private void SendTreasureState(int requestId, string status)
        {
            var runtime = MidHighRateRuntime.TreasureHunt;
            var utc = DateTime.UtcNow;
            var result = new S.ZirconTreasureState { RequestId = requestId, Enabled = runtime != null,
                SecondsToReset = MidHighTreasurePolicy.SecondsToReset(utc), Status = status };
            if (runtime == null || !EligibleHuntAccount() || Superman)
            {
                result.Status = "Treasure Hunt unavailable.";
                Enqueue(result);
                return;
            }
            result.MinimumLevel = runtime.Policy.MinimumLevel;
            string raw = Character.Account.TreasureHuntState;
            bool canStart = MidHighTreasurePolicy.CanStart(raw, utc, out int xp);
            bool read = MidHighTreasurePolicy.TryRead(raw, out var saved);
            if (read) xp = saved.XP;
            result.XP = xp;
            result.Level = MidHighTreasurePolicy.HunterLevel(xp);
            int high = MidHighTreasurePolicy.HighestTier(xp, runtime.MapCount(Level));
            result.HighestRarity = MidHighTreasurePolicy.TierName(high);
            bool own = read && MidHighTreasurePolicy.Owns(saved, utc, Character.Index);
            bool eligible = EligibleTreasure(runtime);
            TreasureWindowAction? action = null;
            if (canStart)
            {
                result.CanStart = eligible && InSafeZone && high >= 0;
                if (result.CanStart) action = TreasureWindowAction.Start;
                if (string.IsNullOrEmpty(result.Status)) result.Status = high < 0 ? "Not enough configured maps for your level." :
                    result.CanStart ? "Start one random route per UTC day. No reroll." :
                    "Start in a safe zone at the required level, outside combat/trade.";
            }
            else if (!own)
                result.Status = "This day's route belongs to another character or saved data is invalid.";
            else
            {
                result.Rarity = MidHighTreasurePolicy.TierName(saved.Tier);
                result.Stage = saved.Stage; result.Goal = saved.Goal;
                result.Gold = saved.Gold; result.RewardXP = saved.AwardXP;
                result.Claimed = saved.Claimed;
                if (saved.Claimed)
                    result.Status = "Today's treasure has been claimed. Come back after 00:00 UTC.";
                else if (saved.Completed)
                {
                    result.CanClaim = eligible && InSafeZone;
                    if (result.CanClaim) action = TreasureWindowAction.Claim;
                    if (string.IsNullOrEmpty(result.Status)) result.Status = "Treasure found. Claim in a safe zone, outside combat/trade.";
                }
                else
                {
                    var site = runtime.Find(saved.NextRegion);
                    if (site == null)
                        result.Status = "Saved site no longer exists in configuration. Wait for the next UTC day.";
                    else
                    {
                        result.MapName = string.IsNullOrWhiteSpace(site.Map.Description) ? site.Map.FileName : site.Map.Description;
                        result.Hint = site.Hint;
                        result.CanSearch = CanSearchTreasure(runtime, site);
                        if (result.CanSearch) action = TreasureWindowAction.Search;
                        if (string.IsNullOrEmpty(result.Status)) result.Status = !runtime.Accessible(site, Level) ?
                            "This map is outside your current level range. Restore your level or wait for reset." :
                            "Travel to this map, find the landmark and press Search. Refresh after travelling or fighting.";
                    }
                }
            }
            if (action.HasValue)
            {
                _treasureToken = ++_treasureSerial;
                _treasureQuoteDay = MidHighTreasurePolicy.DayKey(utc);
                _treasureQuoteAction = action.Value;
                _treasureQuoteMap = CurrentMap;
                _treasureQuoteState = raw;
                _treasureQuoteExpiry = SEnvir.Now.AddSeconds(30);
                result.Token = _treasureToken;
            }
            Enqueue(result);
        }
    }
}
