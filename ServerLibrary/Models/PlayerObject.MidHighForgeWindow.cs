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
        private sealed class ForgeWindowPreview
        {
            public long Token;
            public int Slot, Rank, Failures;
            public Map Map;
            public UserItem Item;
            public ItemInfo Info;
            public ForgeRuneType Rune1, Rune2, Rune3;
            public DateTime Expires;
        }

        private ForgeWindowPreview _forgeWindowPreview;
        private long _forgeWindowToken;
        private DateTime _forgeNextWindowRequest;

        private bool CanUseForgeWindow() => Node != null && !Dead && CurrentMap != null &&
            InSafeZone && TradePartner == null && (SEnvir.Now - CombatTime).TotalSeconds >= 5;

        public void ProcessEquipmentForgeWindow(C.ZirconForgeRequest p)
        {
            if (p.Action == ForgeWindowAction.Close)
            {
                _forgeWindowPreview = null;
                return;
            }

            var previous = _forgeWindowPreview;
            _forgeWindowPreview = null; // Every request consumes the previous quote.
            if (SEnvir.Now < _forgeNextWindowRequest) return;
            _forgeNextWindowRequest = SEnvir.Now.AddMilliseconds(200);

            if (p.Action == ForgeWindowAction.Inspect)
            {
                SendForgeWindowState(p.RequestId, p.Slot, "");
                return;
            }

            if (p.Action != ForgeWindowAction.Upgrade && p.Action != ForgeWindowAction.InsertRune) return;

            var policy = MidHighRateRuntime.Forge;
            if (policy == null || !MidHighRateOptions.ForgeWindowEnabled || !CanUseForgeWindow() ||
                previous == null || p.Token == 0 || p.Token != previous.Token ||
                previous.Slot != p.Slot || previous.Map != CurrentMap || SEnvir.Now > previous.Expires ||
                !TryGetForgeItem(p.Slot, out UserItem item, out _, true) ||
                item != previous.Item || item.Info != previous.Info || item.ForgeRank != previous.Rank ||
                item.ForgeFailures != previous.Failures || item.ForgeRune1 != previous.Rune1 ||
                item.ForgeRune2 != previous.Rune2 || item.ForgeRune3 != previous.Rune3)
            {
                SendForgeWindowState(p.RequestId, p.Slot, "Quote expired or equipment changed. Inspect again.");
                return;
            }

            string message = p.Action == ForgeWindowAction.Upgrade
                ? ExecuteEquipmentForge(item, p.Slot, policy)
                : ExecuteForgeRune(item, p.Rune);
            SendForgeWindowState(p.RequestId, p.Slot, message);
        }

        private static ForgeRuneType GetForgeRune(UserItem item, int slot) => slot switch
        {
            1 => item.ForgeRune1, 2 => item.ForgeRune2, 3 => item.ForgeRune3,
            _ => ForgeRuneType.None
        };

        private string CheckForgeRune(UserItem item, ForgeRuneType rune)
        {
            if (!MidHighRateOptions.ForgeRunesEnabled) return "Forge runes are disabled.";
            int slot = ForgeRuneRules.Slot(rune);
            if (slot == 0) return "Invalid rune.";
            if (!ForgeRuneRules.CanInsert(rune, slot, item.ForgeRank))
                return "Unlocks at Forge +" + ForgeRuneRules.RequiredRank(slot) + ".";
            if (GetForgeRune(item, slot) == rune) return "Already socketed.";
            string name = ForgeRuneRules.Material(rune);
            if (!TryFindForgeMaterial(name, out ItemInfo info) || info == null)
                return "Stone template not configured: " + name;
            if (!TryReserveForgeMaterial(info, 1, out _)) return "Requires 1 " + name + ".";
            return "";
        }

        private string ExecuteForgeRune(UserItem item, ForgeRuneType rune)
        {
            string reason = CheckForgeRune(item, rune);
            if (reason.Length != 0) return reason;
            if (!TryFindForgeMaterial(ForgeRuneRules.Material(rune), out ItemInfo info) || info == null ||
                !TryReserveForgeMaterial(info, 1, out var reservation))
                return "Stone missing; inspect again.";

            // Check every condition before mutating; the game thread owns both item and stack.
            ConsumeForgeMaterials(reservation);
            switch (ForgeRuneRules.Slot(rune))
            {
                case 1: item.ForgeRune1 = rune; break;
                case 2: item.ForgeRune2 = rune; break;
                case 3: item.ForgeRune3 = rune; break;
            }
            RefreshStats();
            return "Inserted " + ForgeRuneRules.Label(rune) + ".";
        }

        private void SendForgeWindowState(int requestId, int slot, string message)
        {
            _forgeWindowPreview = null;
            var state = new S.ZirconForgeState { RequestId = requestId, Slot = slot, Message = message, ObserverPacket = false };
            var policy = MidHighRateRuntime.Forge;
            if (policy == null || !MidHighRateOptions.ForgeWindowEnabled)
                state.Message = "Equipment Forge window is disabled.";
            else if (!CanUseForgeWindow())
                state.Message = "Use Forge in a safe zone, alive, outside trade and 5 seconds after combat.";
            else if (!TryGetForgeItem(slot, out UserItem item, out string error, true))
                state.Message = error;
            else
            {
                state.ItemName = item.Info.ItemName;
                state.Rank = item.ForgeRank;
                state.Failures = item.ForgeFailures;
                state.Rune1 = item.ForgeRune1;
                state.Rune2 = item.ForgeRune2;
                state.Rune3 = item.ForgeRune3;
                state.RunesEnabled = MidHighRateOptions.ForgeRunesEnabled;
                if (item.ForgeRank < MidHighForgePolicy.MaxRank)
                {
                    var quote = policy.Quote(item.ForgeRank, item.ForgeFailures);
                    state.Chance = quote.Chance;
                    state.GoldCost = quote.Gold;
                    state.MaterialName = policy.MaterialName;
                    state.MaterialCount = quote.MaterialCount;
                    var before = MidHighForgeStats.Bonus(item.Info, item.ForgeRank);
                    var after = MidHighForgeStats.Bonus(item.Info, quote.Rank);
                    state.Bonus = string.Join(", ", after.Values.Where(x => x.Value > before[x.Key])
                        .Select(x => x.Key + " +" + (x.Value - before[x.Key])));
                    if (state.Bonus.Length == 0) state.Bonus = "Progress toward higher ranks";
                    if (!TryGetForgeMaterial(policy, out ItemInfo info))
                        state.UpgradeReason = "Invalid Forge material configuration.";
                    else if (Gold == null || Gold.Amount < quote.Gold || !TryReserveForgeMaterial(info, quote.MaterialCount, out _))
                        state.UpgradeReason = "Not enough gold or materials.";
                    else state.CanUpgrade = true;
                }
                else state.UpgradeReason = "Maximum rank +10.";

                foreach (ForgeRuneType rune in Enum.GetValues<ForgeRuneType>())
                {
                    if (rune == ForgeRuneType.None) continue;
                    string reason = CheckForgeRune(item, rune);
                    state.Options.Add(new ForgeRuneOptionInfo { Type = rune, Available = reason.Length == 0, Reason = reason });
                }

                _forgeWindowToken = unchecked(_forgeWindowToken + 1);
                if (_forgeWindowToken == 0) _forgeWindowToken = 1;
                state.Token = _forgeWindowToken;
                _forgeWindowPreview = new ForgeWindowPreview
                {
                    Token = state.Token, Slot = slot, Map = CurrentMap, Item = item, Info = item.Info,
                    Rank = item.ForgeRank, Failures = item.ForgeFailures, Rune1 = item.ForgeRune1,
                    Rune2 = item.ForgeRune2, Rune3 = item.ForgeRune3, Expires = SEnvir.Now.AddSeconds(30)
                };
            }
            Enqueue(state);
        }

        // Earned runes still work when new acquisition is disabled. Caps are Forge-only.
        private void ApplyForgeRuneStats()
        {
            int[] counts = null;
            foreach (UserItem item in Equipment)
            {
                if (item?.Info == null || item.Character != Character || item.Count != 1 ||
                    item.ForgeRank < 3 || item.ForgeRank > 10 ||
                    (item.CurrentDurability == 0 && item.Info.Durability > 0) ||
                    (item.ForgeRune1 == ForgeRuneType.None && item.ForgeRune2 == ForgeRuneType.None && item.ForgeRune3 == ForgeRuneType.None) ||
                    !MidHighForgeStats.IsEligible(item.Info)) continue;

                counts ??= new int[9];
                for (int slot = 1; slot <= 3; slot++)
                {
                    ForgeRuneType rune = GetForgeRune(item, slot);
                    if (ForgeRuneRules.CanInsert(rune, slot, item.ForgeRank)) counts[(int)rune]++;
                }
            }
            if (counts == null) return;
            Stats[Stat.LifeSteal] += ForgeRuneRules.Total(ForgeRuneType.Blood, counts[(int)ForgeRuneType.Blood]);
            Stats[Stat.CriticalChance] += ForgeRuneRules.Total(ForgeRuneType.Fury, counts[(int)ForgeRuneType.Fury]);
            Stats[Stat.Accuracy] += ForgeRuneRules.Total(ForgeRuneType.Precision, counts[(int)ForgeRuneType.Precision]);
            Stats[Stat.Agility] += ForgeRuneRules.Total(ForgeRuneType.Agility, counts[(int)ForgeRuneType.Agility]);
            Stats[Stat.EvasionChance] += ForgeRuneRules.Total(ForgeRuneType.Evasion, counts[(int)ForgeRuneType.Evasion]);
            Stats[Stat.Health] += ForgeRuneRules.Total(ForgeRuneType.Vitality, counts[(int)ForgeRuneType.Vitality]);
            Stats[Stat.Mana] += ForgeRuneRules.Total(ForgeRuneType.Spirit, counts[(int)ForgeRuneType.Spirit]);
            Stats[Stat.BlockChance] += ForgeRuneRules.Total(ForgeRuneType.Guard, counts[(int)ForgeRuneType.Guard]);
        }
    }
}
