using Library;
using Library.SystemModels;
using Server.DBModels;
using Server.Envir;
using System;
using System.Collections.Generic;
using System.Linq;
using S = Library.Network.ServerPackets;

namespace Server.Models
{
    public partial class PlayerObject
    {
        private sealed class EquipmentForgePreview
        {
            public NPCObject NPC;
            public NPCPage Page;
            public Map Map;
            public UserItem Item;
            public ItemInfo Info;
            public int Slot, Rank, Failures;
            public DateTime Expires;
        }

        private EquipmentForgePreview _forgePreview;

        public void ClearEquipmentForgePreview()
        {
            _forgePreview = null;
            NPCVals.Remove("FORGE_STATUS");
        }

        private void ForgeStatus(string text)
        {
            // Existing NPC text parser treats brackets/braces/angle brackets as markup.
            NPCVals["FORGE_STATUS"] = text.Replace("[", "(").Replace("]", ")")
                .Replace("{", "(").Replace("}", ")").Replace("<", "(").Replace(">", ")");
        }

        private bool CanUseForge(NPCObject npc)
        {
            return Node != null && !Dead && npc?.Node != null && npc.Visible && CurrentMap != null &&
                npc.CurrentMap == CurrentMap && Functions.InRange(npc.CurrentLocation, CurrentLocation, 3) &&
                TradePartner == null;
        }

        private bool TryGetForgeItem(int slot, out UserItem item, out string error, bool allowMaxRank = false)
        {
            item = null;
            error = "Choose an eligible equipped item.";
            if (slot < 0 || slot >= Equipment.Length) return false;
            item = Equipment[slot];

            const UserItemFlags excluded = UserItemFlags.Locked | UserItemFlags.Worthless | UserItemFlags.Expirable |
                UserItemFlags.QuestItem | UserItemFlags.GameMaster | UserItemFlags.Marriage | UserItemFlags.NonRefinable;
            if (item?.Info == null || item.Character != Character || item.Slot != Globals.EquipmentOffSet + slot ||
                item.Count != 1 || (item.Flags & excluded) != 0 || item.ExpireTime > TimeSpan.Zero ||
                !MidHighForgeStats.IsEligible(item.Info)) return false;

            if (item.ForgeRank < 0 || item.ForgeRank > MidHighForgePolicy.MaxRank ||
                item.ForgeFailures < 0 || item.ForgeFailures > MidHighForgePolicy.MaxFailures)
            {
                error = "Invalid Forge data; contact an administrator.";
                return false;
            }

            if (!allowMaxRank && item.ForgeRank == MidHighForgePolicy.MaxRank)
            {
                error = "This item is already at Forge +10.";
                return false;
            }

            return true;
        }

        private static bool TryGetForgeMaterial(MidHighForgePolicy policy, out ItemInfo material)
        {
            return TryFindForgeMaterial(policy.MaterialName, out material);
        }

        private static bool TryFindForgeMaterial(string name, out ItemInfo material)
        {
            material = null;
            if (string.IsNullOrEmpty(name)) return true;
            var matches = SEnvir.ItemInfoList.Binding.Where(x => string.Equals(x.ItemName, name,
                StringComparison.OrdinalIgnoreCase)).Take(2).ToList();
            if (matches.Count != 1) return false;
            var info = matches[0];
            if (info.StackSize <= 1 || info.ItemEffect != ItemEffect.None ||
                (info.ItemType != ItemType.Ore && info.ItemType != ItemType.Consumable) ||
                SEnvir.IsCurrencyItem(info)) return false;
            material = info;
            return true;
        }

        // Reserve exact inventory stacks only; never consume currency, equipment, quest items or companion storage.
        private bool TryReserveForgeMaterial(ItemInfo info, int count,
            out List<(int Slot, UserItem Item, long Count)> reservation)
        {
            reservation = new List<(int, UserItem, long)>();
            if (count == 0) return true;
            if (info == null) return false;
            const UserItemFlags excluded = UserItemFlags.Locked | UserItemFlags.QuestItem | UserItemFlags.Expirable |
                UserItemFlags.GameMaster | UserItemFlags.Marriage | UserItemFlags.Worthless;
            long remaining = count;
            for (int i = 0; i < Inventory.Length && remaining > 0; i++)
            {
                UserItem item = Inventory[i];
                if (item?.Info != info || item.Character != Character || item.Slot != i ||
                    item.Count <= 0 || (item.Flags & excluded) != 0 || item.ExpireTime > TimeSpan.Zero) continue;
                long take = Math.Min(remaining, item.Count);
                reservation.Add((i, item, take));
                remaining -= take;
            }
            return remaining == 0;
        }

        public void PreviewEquipmentForge(NPCObject npc, NPCPage page, int slot)
        {
            ClearEquipmentForgePreview();
            var policy = MidHighRateRuntime.Forge;
            if (policy == null) { ForgeStatus("Equipment Forge is disabled."); return; }
            if (!CanUseForge(npc)) { ForgeStatus("Move within 3 cells of the Forge NPC and close trade."); return; }
            if (page == null) { ForgeStatus("Invalid Forge page."); return; }
            if (!TryGetForgeItem(slot, out UserItem item, out string error))
            {
                ForgeStatus(error);
                return;
            }
            if (!TryGetForgeMaterial(policy, out ItemInfo material))
            {
                ForgeStatus("Forge material configuration is invalid. Contact an administrator.");
                return;
            }

            var quote = policy.Quote(item.ForgeRank, item.ForgeFailures);
            bool affordable = Gold != null && Gold.Amount >= quote.Gold &&
                TryReserveForgeMaterial(material, quote.MaterialCount, out _);
            Stats before = MidHighForgeStats.Bonus(item.Info, item.ForgeRank);
            Stats after = MidHighForgeStats.Bonus(item.Info, quote.Rank);
            string bonus = string.Join(", ", after.Values.Where(x => x.Value > before[x.Key])
                .Select(x => x.Key + " +" + (x.Value - before[x.Key])));
            if (bonus.Length == 0) bonus = "progress toward higher ranks (no immediate stat increase)";

            ForgeStatus(item.Info.ItemName + " +" + item.ForgeRank + " -> +" + quote.Rank +
                "\nSuccess: " + quote.Chance + "% | Gold: " + quote.Gold.ToString("N0") +
                (material == null ? "" : " | " + material.ItemName + " x" + quote.MaterialCount) +
                "\nBonus on success: " + bonus + "\nFailure keeps the rank, costs materials/gold, adds +10% chance." +
                (affordable ? "\nConfirm within 30 seconds." : "\nNot enough gold or eligible materials."));

            // Confirmation must be a separate page reached from this preview while it is active.
            if (affordable)
                _forgePreview = new EquipmentForgePreview
                {
                    NPC = npc, Page = page, Map = CurrentMap, Item = item, Info = item.Info,
                    Slot = slot, Rank = item.ForgeRank, Failures = item.ForgeFailures,
                    Expires = SEnvir.Now.AddSeconds(30)
                };
        }

        public void ConfirmEquipmentForge(NPCObject npc, NPCPage page, int slot)
        {
            EquipmentForgePreview preview = _forgePreview;
            _forgePreview = null; // Consume confirmation even if its conditions have changed.
            var policy = MidHighRateRuntime.Forge;
            if (policy == null) { ForgeStatus("Equipment Forge is disabled."); return; }
            if (!CanUseForge(npc) || preview == null || preview.NPC != npc || preview.Map != CurrentMap ||
                preview.Slot != slot || SEnvir.Now > preview.Expires ||
                NPC != npc || NPCPage != preview.Page || page == preview.Page || page == null)
            {
                ForgeStatus("Preview expired or invalid. Open the Forge preview again.");
                return;
            }

            if (!TryGetForgeItem(slot, out UserItem item, out string error))
            {
                ForgeStatus(error);
                return;
            }
            if (item != preview.Item || item.Info != preview.Info || item.ForgeRank != preview.Rank ||
                item.ForgeFailures != preview.Failures)
            {
                ForgeStatus("The equipped item changed. Preview it again.");
                return;
            }

            ForgeStatus(ExecuteEquipmentForge(item, slot, policy));
        }

        // Shared by NPC and keyboard window after each path verifies its own one-use preview.
        private string ExecuteEquipmentForge(UserItem item, int slot, MidHighForgePolicy policy)
        {
            if (item.ForgeRank >= MidHighForgePolicy.MaxRank) return "This item is already at Forge +10.";
            var quote = policy.Quote(item.ForgeRank, item.ForgeFailures);
            if (!TryGetForgeMaterial(policy, out ItemInfo material) || Gold == null || Gold.Amount < quote.Gold ||
                !TryReserveForgeMaterial(material, quote.MaterialCount, out var reservation))
                return "Not enough gold/materials or invalid material configuration. Preview again.";

            var result = policy.Resolve(item.ForgeRank, item.ForgeFailures, SEnvir.Random.Next(100));
            Stats oldStats = new Stats(item.Stats);
            ConsumeForgeMaterials(reservation);
            Gold.Amount -= quote.Gold;
            GoldChanged();

            item.ForgeRank = result.Rank;
            item.ForgeFailures = result.Failures;

            if (!result.Success)
                return "Failed. Rank +" + result.Rank + " is safe. Next attempt chance: " +
                    policy.Quote(result.Rank, result.Failures).Chance + "%.";

            item.StatsChanged();
            var delta = new Stats();
            foreach (var stat in item.Stats.Values)
                delta[stat.Key] = stat.Value - oldStats[stat.Key];
            foreach (var stat in oldStats.Values)
                if (!item.Stats.Values.ContainsKey(stat.Key))
                    delta[stat.Key] = -stat.Value;

            Enqueue(new S.ItemStatsChanged { GridType = GridType.Equipment, Slot = slot, NewStats = delta });
            RefreshStats();
            CreditMidHighAchievement(MilestoneType.MidHighForgeHighestRank, result.Rank);
            return "Success! " + item.Info.ItemName + " is now Forge +" + result.Rank + ".";
        }

        private void ConsumeForgeMaterials(List<(int Slot, UserItem Item, long Count)> reservation)
        {
            // Call only after all item/ownership/cost checks are complete in the game thread.
            foreach (var reserved in reservation)
            {
                UserItem stack = reserved.Item;
                int index = reserved.Slot;
                long remaining = stack.Count - reserved.Count;
                if (remaining == 0)
                {
                    RemoveItem(stack);
                    Inventory[index] = null;
                    stack.Delete();
                }
                else stack.Count = remaining;

                Enqueue(new S.ItemChanged
                {
                    Link = new CellLinkInfo { GridType = GridType.Inventory, Slot = index, Count = remaining },
                    Success = true
                });
            }

            if (reservation.Count > 0) RefreshWeight();
        }
    }
}
