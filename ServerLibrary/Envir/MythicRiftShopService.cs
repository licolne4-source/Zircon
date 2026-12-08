using System;
using System.Collections.Generic;
using System.Linq;
using Library;
using Library.Network;
using Library.SystemModels;
using Server.DBModels;
using Server.Models;
using C = Library.Network.ClientPackets;
using S = Library.Network.ServerPackets;

namespace Server.Envir
{
    // Game-thread-only. A receipt is created in review state BEFORE token mutation.
    // Only a fully successful debit releases it into the existing mail outbox.
    public static class MythicRiftShopService
    {
        private static bool Enabled => MythicRiftService.TestEntryEnabled &&
            Config.EnableMythicRiftTestRewards && Config.EnableMythicRiftTestShop &&
            SEnvir.MythicRiftShopOfferList != null && SEnvir.UserMythicRiftRewardList != null;

        private static bool CanBuy(PlayerObject p) => p?.Character?.Account != null && p.Connection != null &&
            p.Node != null && !p.Dead && p.InSafeZone && p.CurrentMap != null &&
            p.CurrentMap.Instance == null && p.TradePartner == null && !p.Fishing && !p.Observer;

        private static List<(int Slot, UserItem Item)> Eligible(PlayerObject player, ItemInfo token)
        {
            var result = new List<(int, UserItem)>();
            if (player.Inventory == null || token == null) return result;
            for (int i = 0; i < player.Inventory.Length; i++)
            {
                var item = player.Inventory[i];
                if (item == null || item.Info != token || item.UserTask != null) continue;
                bool blocked = (item.Flags & (UserItemFlags.Locked | UserItemFlags.Marriage | UserItemFlags.QuestItem)) != 0 ||
                    player.TradeItems.ContainsKey(item);
                bool expired = (item.Flags & UserItemFlags.Expirable) != 0 && item.ExpireTime <= TimeSpan.Zero;
                if (MythicRiftKeyPolicy.CanConsume(token.Index, item.Info.Index, item.Count,
                    blocked, expired, item.Character == player.Character && item.Slot == i))
                    result.Add((i, item));
            }
            return result;
        }

        private static bool ValidOffer(MythicRiftShopOffer offer) => offer.Enabled && offer.Validate() == null &&
            MythicRiftRewardService.ValidItem(offer.Item, offer.Quantity) &&
            MythicRiftRewardService.ValidItem(offer.Profile.TokenItem, 1);

        private static string ReceiptMessage(UserMythicRiftReward receipt) =>
            receipt.NeedsReview ? "Purchase requires administrator review. Do not retry with a new request." :
            receipt.Delivered ? "Purchase delivered to your mail." : "Payment accepted. Delivery is pending in the reward queue.";

        public static void Handle(PlayerObject player, C.MythicRiftShopRequest request)
        {
            if (player?.Character?.Account == null || player.Connection == null || request == null) return;
            var view = new S.MythicRiftShopView { ObserverPacket = false, ProfileIndex = request.ProfileIndex,
                RequestId = request.RequestId ?? "" };
            if (!Enabled || SEnvir.MythicRiftInfoList == null)
            {
                view.Message = "Rift Token Shop is disabled.";
                player.Enqueue(view);
                return;
            }

            var profile = SEnvir.MythicRiftInfoList.Binding.FirstOrDefault(p => p.Index == request.ProfileIndex &&
                p.Enabled && p.Validate() == null && p.Instance.ShowOnDungeonFinder);
            if (profile == null || !MythicRiftRewardService.ValidItem(profile.TokenItem, 1))
            {
                view.Message = "No valid token shop for this Rift.";
                player.Enqueue(view);
                return;
            }

            var offers = SEnvir.MythicRiftShopOfferList.Binding.Where(o => o.Profile == profile && ValidOffer(o))
                .OrderBy(o => o.MinimumRiftLevel).ThenBy(o => o.Index).Take(MythicRiftShopRules.MaximumOffers).ToArray();

            int unlocked = MythicRiftService.GetEntryLevel(player.Character, profile);
            if (request.OfferIndex != 0)
            {
                try { view.Message = Purchase(player, profile, offers, unlocked, request); }
                catch (Exception ex)
                {
                    SEnvir.Log("Rift shop request failed: " + ex);
                    view.Message = "Purchase state unknown. Contact an administrator before retrying.";
                }
            }

            view.Available = true;
            view.ProfileName = profile.Name;
            view.TokenIndex = profile.TokenItem.Index;
            view.TokenName = profile.TokenItem.ItemName;
            view.UnlockedLevel = unlocked;
            view.CanBuy = CanBuy(player);
            foreach (var stack in Eligible(player, profile.TokenItem))
                view.Balance += Math.Min(long.MaxValue - view.Balance, stack.Item.Count);
            foreach (var offer in offers)
                view.Offers.Add(new S.MythicRiftShopOfferView { Index = offer.Index, ItemIndex = offer.Item.Index,
                    Name = offer.Item.ItemName, Quantity = offer.Quantity, Price = offer.Price,
                    MinimumLevel = offer.MinimumRiftLevel });
            if (string.IsNullOrEmpty(view.Message) && !view.CanBuy) view.Message = "Purchases require a safe zone outside instances and trade.";
            player.Enqueue(view);
        }

        private static string Purchase(PlayerObject player, MythicRiftInfo profile, MythicRiftShopOffer[] offers,
            int unlocked, C.MythicRiftShopRequest request)
        {
            string id = MythicRiftShopRules.PurchaseId(request.RequestId);
            if (id == null) return "Invalid purchase request.";
            var account = player.Character.Account;
            var prior = account.MythicRiftRewards.FirstOrDefault(r => r.RunId == id);
            if (prior != null)
            {
                if (prior.ShopOfferIndex != request.OfferIndex || prior.ShopTokenCost != request.ExpectedPrice ||
                    prior.RewardQuantity != request.ExpectedQuantity || prior.RewardItem?.Index != request.ExpectedItemIndex ||
                    prior.ShopPaymentItem?.Index != request.ExpectedTokenIndex) return "Purchase ID already used for a different offer.";
                return ReceiptMessage(prior);
            }
            if (account.MythicRiftRewards.Any(r => r.ShopOfferIndex > 0 && r.NeedsReview))
                return "An earlier shop purchase requires administrator review.";
            if (!CanBuy(player)) return "Purchases require a safe zone outside instances and trade.";

            var offer = offers.FirstOrDefault(o => o.Index == request.OfferIndex);
            if (offer == null || request.ExpectedPrice != offer.Price || request.ExpectedQuantity != offer.Quantity ||
                request.ExpectedItemIndex != offer.Item.Index || request.ExpectedTokenIndex != profile.TokenItem.Index)
                return "Offer changed. Review the refreshed catalog.";
            if (unlocked < offer.MinimumRiftLevel) return "Required Rift level is not unlocked.";

            int attachments = MythicRiftRewards.StackCount(offer.Quantity, offer.Item.StackSize);
            if (!MythicRiftRewards.CanDeliver(account.Mail.Sum(m => m.Items.Count), attachments, Globals.MaxMailStorage))
                return "Mail storage is full. No tokens consumed.";
            var stacks = Eligible(player, profile.TokenItem);
            if (!MythicRiftShopRules.TryPlanPayment(stacks.Select(s => s.Item.Count).ToArray(), offer.Price, out var debit))
                return "Not enough eligible tokens in your inventory.";

            var receipt = SEnvir.UserMythicRiftRewardList.CreateNewObject();
            receipt.NeedsReview = true;
            receipt.RunId = id;
            receipt.ProfileName = profile.Name;
            receipt.Level = unlocked;
            receipt.RewardItem = offer.Item;
            receipt.RewardQuantity = offer.Quantity;
            receipt.ShopOfferIndex = offer.Index;
            receipt.ShopTokenCost = offer.Price;
            receipt.ShopPaymentItem = profile.TokenItem;
            receipt.EarnedAt = SEnvir.Now;
            receipt.Account = account;

            var changed = new List<(int Slot, long Remaining)>();
            try
            {
                for (int i = 0; i < stacks.Count; i++)
                {
                    if (debit[i] == 0) continue;
                    var (slot, item) = stacks[i];
                    long remaining = item.Count - debit[i];
                    if (remaining > 0) item.Count = remaining;
                    else
                    {
                        player.RemoveItem(item);
                        player.Inventory[slot] = null;
                        item.Delete();
                    }
                    changed.Add((slot, remaining));
                }
                // Do not deliver if any debit threw. Persist review status for manual reconciliation.
                receipt.NeedsReview = false;
            }
            catch (Exception ex)
            {
                SEnvir.Log($"Rift shop receipt #{receipt.Index} debit requires review: {ex}");
            }

            foreach (var change in changed)
                try { player.Enqueue(new S.ItemChanged { Link = new CellLinkInfo {
                    GridType = GridType.Inventory, Slot = change.Slot, Count = change.Remaining }, Success = true }); }
                catch (Exception ex) { SEnvir.Log("Rift shop inventory notification: " + ex.Message); }
            try { player.RefreshWeight(); }
            catch (Exception ex) { SEnvir.Log("Rift shop weight notification: " + ex.Message); }

            if (!receipt.NeedsReview) MythicRiftRewardService.TryDeliver(receipt);
            return ReceiptMessage(receipt);
        }
    }
}
