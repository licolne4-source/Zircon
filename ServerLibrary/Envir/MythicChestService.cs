using System;
using System.Linq;
using System.Security.Cryptography;
using Library;
using Library.Network;
using Library.SystemModels;
using Server.DBModels;
using Server.Models;
using C = Library.Network.ClientPackets;
using S = Library.Network.ServerPackets;

namespace Server.Envir
{
    // Weighted, single-roll chests, isolated from the native paid LootBox grid.
    public static class MythicChestService
    {
        private static bool Enabled => MythicRiftService.TestEntryEnabled && Config.EnableMythicRiftTestRewards &&
            Config.EnableMythicChestTestOpening && SEnvir.MythicChestInfoList != null && SEnvir.UserMythicRiftRewardList != null;

        public static bool IsReserved(ItemInfo item) => item != null && SEnvir.MythicChestInfoList != null &&
            SEnvir.MythicChestInfoList.Binding.Any(x => x.ChestItem == item);

        private static bool CanOpen(PlayerObject p) => p?.Character?.Account != null && p.Connection != null &&
            p.Node != null && !p.Dead && p.InSafeZone && p.CurrentMap != null && p.CurrentMap.Instance == null &&
            p.TradePartner == null && !p.Fishing && !p.Observer;

        private static UserItem GetItem(PlayerObject p, int slot) =>
            p?.Inventory != null && slot >= 0 && slot < p.Inventory.Length ? p.Inventory[slot] : null;

        private static MythicChestInfo Find(ItemInfo item)
        {
            if (item == null || SEnvir.MythicChestInfoList == null) return null;
            var definitions = SEnvir.MythicChestInfoList.Binding.Where(x => x.ChestItem == item).Take(2).ToArray();
            return definitions.Length == 1 && definitions[0].Enabled ? definitions[0] : null;
        }

        private static bool Eligible(PlayerObject player, UserItem item, int slot)
        {
            if (!CanOpen(player) || item?.Info == null || item.Count != 1 || item.Info.StackSize != 1 ||
                item.UserTask != null || !player.CanUseItem(item)) return false;
            bool blocked = (item.Flags & (UserItemFlags.Locked | UserItemFlags.Marriage | UserItemFlags.QuestItem)) != 0 ||
                player.TradeItems.ContainsKey(item);
            bool expired = (item.Flags & UserItemFlags.Expirable) != 0 && item.ExpireTime <= TimeSpan.Zero;
            return MythicRiftKeyPolicy.CanConsume(item.Info.Index, item.Info.Index, item.Count,
                blocked, expired, item.Character == player.Character && item.Slot == slot);
        }

        private static string Check(PlayerObject player, UserItem item, int slot, MythicChestInfo chest,
            out MythicChestLoot[] pool, out int misses)
        {
            pool = Array.Empty<MythicChestLoot>(); misses = 0;
            if (!Enabled) return "Mythic Chest opening is disabled.";
            if (chest == null || chest.Validate() != null || !MythicRiftRewardService.ValidItem(chest.ChestItem, 1))
                return "Invalid or disabled chest configuration.";
            if (!Eligible(player, item, slot)) return "Open an eligible chest in a safe zone outside trade and instances.";
            var receipts = player.Character.Account.MythicRiftRewards.Where(r => r.ChestDefinitionIndex == chest.Index).ToArray();
            if (receipts.Any(r => r.NeedsReview)) return "An earlier chest opening requires administrator review.";
            misses = Math.Clamp(receipts.OrderByDescending(r => r.Index).FirstOrDefault()?.ChestPityAfter ?? 0, 0, MythicChestRules.MaximumPity);
            pool = chest.Contents.Where(x => x.Enabled).OrderBy(x => x.Index).ToArray();
            if (pool.Any(x => !MythicRiftRewardService.ValidItem(x.Item, x.Quantity)))
                return "Invalid chest reward item.";
            // Check the largest possible eligible award before generating randomness.
            int minimum = MythicChestRules.IsGuaranteed(misses, chest.PityThreshold) ? chest.PityRarity : 0;
            int maximumAttachments = pool.Where(x => x.Rarity >= minimum)
                .Max(x => MythicRiftRewards.StackCount(x.Quantity, x.Item.StackSize));
            if (!MythicRiftRewards.CanDeliver(player.Character.Account.Mail.Sum(x => x.Items.Count),
                maximumAttachments, Globals.MaxMailStorage))
                return "Free mail storage before opening this chest.";
            return null;
        }

        public static void Preview(PlayerObject player, int slot)
        {
            var item = GetItem(player, slot);
            var view = new S.MythicChestPreview { ObserverPacket = false, Slot = slot, ItemIndex = item?.Index ?? 0 };
            try
            {
                var chest = Find(item?.Info);
                view.Message = Check(player, item, slot, chest, out var pool, out int misses);
                if (view.Message == null)
                {
                    view.Available = true;
                    view.DefinitionIndex = chest.Index;
                    view.Name = item.Info.ItemName;
                    view.PityThreshold = chest.PityThreshold;
                    view.PityRarity = chest.PityRarity;
                    view.PityMisses = misses;
                    view.Guaranteed = MythicChestRules.IsGuaranteed(misses, chest.PityThreshold);
                    int minimum = view.Guaranteed ? chest.PityRarity : 0;
                    long total = pool.Where(x => x.Rarity >= minimum).Sum(x => (long)x.Weight);
                    for (int rarity = 0; rarity <= 4; rarity++)
                    {
                        long weight = rarity < minimum ? 0 : pool.Where(x => x.Rarity == rarity).Sum(x => (long)x.Weight);
                        view.Odds.Add($"{(MythicChestRarity)rarity}: {100.0 * weight / total:0.####}%");
                    }
                }
            }
            catch (Exception ex) { view.Available = false; view.Message = "Chest preview failed."; SEnvir.Log("Mythic Chest preview: " + ex); }
            player.Enqueue(view);
        }

        public static void Open(PlayerObject player, C.MythicChestOpenRequest request)
        {
            if (player?.Character?.Account == null || request == null) return;
            var result = new S.MythicChestResult { ObserverPacket = false, RequestId = request.RequestId ?? "" };
            try { result.Message = OpenCore(player, request, out bool accepted); result.Accepted = accepted; }
            catch (Exception ex) { SEnvir.Log("Mythic Chest opening: " + ex); result.Message = "Opening state unknown. Contact an administrator."; }
            player.Enqueue(result);
        }

        private static string ReceiptMessage(UserMythicRiftReward receipt) =>
            receipt.NeedsReview ? "Opening requires administrator review. Do not retry with a new request." :
            $"{(MythicChestRarity)receipt.ChestRarity}: {receipt.RewardQuantity} x {receipt.RewardItem?.ItemName ?? "(missing item)"}! " +
            $"Pity: {receipt.ChestPityAfter}. " + (receipt.Delivered ? "Check your mail." : "Reward delivery pending.");

        private static string OpenCore(PlayerObject player, C.MythicChestOpenRequest request, out bool accepted)
        {
            accepted = false;
            string id = MythicChestRules.OpenId(request.RequestId);
            if (id == null) return "Invalid opening request.";
            var account = player.Character.Account;
            var prior = account.MythicRiftRewards.FirstOrDefault(r => r.RunId == id);
            if (prior != null)
            {
                if (prior.ChestDefinitionIndex != request.DefinitionIndex || prior.ChestInputItemIndex != request.ItemIndex)
                    return "Opening ID already used.";
                accepted = !prior.NeedsReview;
                return ReceiptMessage(prior);
            }
            if (request.ItemIndex <= 0 || account.MythicRiftRewards.Any(r => r.ChestDefinitionIndex > 0 && r.ChestInputItemIndex == request.ItemIndex))
                return "This chest already has an opening receipt. Contact an administrator if it is still in inventory.";
            var item = GetItem(player, request.Slot);
            if (item == null || item.Index != request.ItemIndex) return "Chest moved or already opened.";
            var chest = Find(item.Info);
            if (chest == null || chest.Index != request.DefinitionIndex) return "Chest configuration changed.";
            string error = Check(player, item, request.Slot, chest, out var pool, out int misses);
            if (error != null) return error;

            int minimum = MythicChestRules.IsGuaranteed(misses, chest.PityThreshold) ? chest.PityRarity : 0;
            var weights = pool.Select(x => x.Weight).ToArray();
            var rarities = pool.Select(x => x.Rarity).ToArray();
            int ticket = RandomNumberGenerator.GetInt32(MythicChestRules.TotalWeight(weights, rarities, minimum));
            var selected = pool[MythicChestRules.Select(weights, rarities, minimum, ticket)];

            // Persist the sampled outcome before consuming the chest; a failed mutation is quarantined.
            var receipt = SEnvir.UserMythicRiftRewardList.CreateNewObject();
            receipt.NeedsReview = true;
            receipt.RunId = id;
            receipt.ProfileName = chest.ChestItem.ItemName;
            receipt.ChestDefinitionIndex = chest.Index;
            receipt.ChestInputItemIndex = item.Index;
            receipt.ChestRarity = selected.Rarity;
            receipt.ChestPityBefore = misses;
            receipt.ChestPityAfter = MythicChestRules.NextMisses(misses, selected.Rarity, chest.PityRarity);
            receipt.RewardItem = selected.Item;
            receipt.RewardQuantity = selected.Quantity;
            receipt.EarnedAt = SEnvir.Now;
            receipt.Account = account;
            try
            {
                player.RemoveItem(item);
                player.Inventory[request.Slot] = null;
                item.Delete();
                receipt.NeedsReview = false;
                accepted = true;
            }
            catch (Exception ex) { SEnvir.Log($"Mythic Chest receipt #{receipt.Index} needs review: {ex}"); }
            if (accepted)
            {
                try
                {
                    player.Enqueue(new S.ItemChanged { Link = new CellLinkInfo {
                        GridType = GridType.Inventory, Slot = request.Slot, Count = 0 }, Success = true });
                    player.RefreshWeight();
                }
                catch (Exception ex) { SEnvir.Log("Mythic Chest inventory notification: " + ex); }
                MythicRiftRewardService.TryDeliver(receipt);
                accepted = !receipt.NeedsReview;
            }
            return ReceiptMessage(receipt);
        }
    }
}
