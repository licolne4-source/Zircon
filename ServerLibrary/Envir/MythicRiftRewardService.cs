using System;
using System.Collections.Generic;
using System.Linq;
using Library;
using Library.SystemModels;
using Server.DBModels;
using Server.Models;
using S = Library.Network.ServerPackets;

namespace Server.Envir
{
    // Game-thread-only reward outbox. Mailbox capacity failures remain pending;
    // unexpected exceptions are quarantined rather than risking duplicate attachments.
    public static class MythicRiftRewardService
    {
        private static bool Enabled => MythicRiftService.TestEntryEnabled && Config.EnableMythicRiftTestRewards;
        private static int cursor;

        public static void QueueCompletion(MythicRiftReservation reservation, MythicRiftInfo profile, Map map)
        {
            if (!Enabled || reservation?.Run?.Status != MythicRiftStatus.Completed || profile == null ||
                map?.Instance == null || SEnvir.UserMythicRiftRewardList == null) return;

            int quantity = MythicRiftRewards.Quantity(profile.RewardCount, profile.RewardBonusPerBand, reservation.Run.Level);
            int tokens = MythicRiftRewards.TokenQuantity(profile.TokensPerLevel, reservation.Run.Level);
            if (quantity == 0 && tokens == 0) return;
            string runId = reservation.Id.ToString("N");
            var accounts = SEnvir.Players.Where(p => p.Character?.Account != null &&
                reservation.Participants.Contains(p.Character.Index) &&
                p.CurrentMap?.Instance == map.Instance && p.CurrentMap.InstanceSequence == map.InstanceSequence)
                .Select(p => p.Character.Account).Distinct().ToArray();

            foreach (var account in accounts)
            {
                try
                {
                    if (account.MythicRiftRewards.Any(r => r.RunId == runId)) continue;
                    var receipt = SEnvir.UserMythicRiftRewardList.CreateNewObject();
                    receipt.RunId = runId;
                    receipt.ProfileName = profile.Name;
                    receipt.Level = reservation.Run.Level;
                    receipt.RewardItem = profile.RewardItem;
                    receipt.RewardQuantity = quantity;
                    receipt.TokenItem = profile.TokenItem;
                    receipt.TokenQuantity = tokens;
                    receipt.EarnedAt = SEnvir.Now;
                    receipt.Account = account;
                    TryDeliver(receipt);
                }
                catch (Exception ex) { SEnvir.Log("Mythic Rift reward queue failed: " + ex); }
            }
        }

        // Stable key is scoped to the account by the existing receipt association.
        public static bool QueueWeekly(UserMythicRiftWeeklyRank rank)
        {
            if (!Enabled || !Config.EnableMythicRiftWeeklyRewards || rank?.Account == null ||
                rank.Profile == null || !rank.Frozen || rank.WeeklyTokens <= 0 ||
                SEnvir.UserMythicRiftRewardList == null) return false;
            string id = MythicRiftRanking.AwardId(new DateTime(rank.WeekTicks, DateTimeKind.Utc), rank.Profile.Index, rank.Party);
            if (rank.Account.MythicRiftRewards.Any(r => r.RunId == id)) return true;
            var receipt = SEnvir.UserMythicRiftRewardList.CreateNewObject();
            receipt.RunId = id;
            receipt.ProfileName = rank.Profile.Name;
            receipt.Level = rank.Level;
            receipt.TokenItem = rank.WeeklyTokenItem;
            receipt.TokenQuantity = rank.WeeklyTokens;
            receipt.EarnedAt = SEnvir.Now;
            receipt.Account = rank.Account;
            TryDeliver(receipt);
            return true;
        }

        public static void ProcessPending()
        {
            if (!Enabled || SEnvir.UserMythicRiftRewardList == null) return;
            var rows = SEnvir.UserMythicRiftRewardList.Binding
                .Where(r => !r.Delivered && !r.NeedsReview && r.Account != null)
                .OrderBy(r => r.Index).ToArray();
            if (rows.Length == 0) { cursor = 0; return; }
            // Round robin keeps full mailboxes from blocking other accounts.
            int start = Array.FindIndex(rows, r => r.Index > cursor);
            if (start < 0) start = 0;
            for (int i = 0; i < Math.Min(50, rows.Length); i++)
            {
                var row = rows[(start + i) % rows.Length];
                cursor = row.Index;
                TryDeliver(row);
            }
        }

        internal static bool ValidItem(ItemInfo item, int quantity) =>
            quantity == 0 || (quantity > 0 && item != null && item.StackSize > 0 &&
                item.ItemEffect != ItemEffect.Experience && !SEnvir.IsCurrencyItem(item));

        internal static void TryDeliver(UserMythicRiftReward receipt)
        {
            if (receipt == null || receipt.Delivered || receipt.NeedsReview || receipt.Account == null) return;
            var mails = new List<MailInfo>();
            var items = new List<UserItem>();
            try
            {
                if (!ValidItem(receipt.RewardItem, receipt.RewardQuantity) ||
                    !ValidItem(receipt.TokenItem, receipt.TokenQuantity) ||
                    !MythicRiftRewards.Fits(receipt.RewardQuantity, receipt.RewardItem?.StackSize ?? 0,
                        receipt.TokenQuantity, receipt.TokenItem?.StackSize ?? 0))
                {
                    receipt.NeedsReview = true;
                    SEnvir.Log($"Mythic Rift reward #{receipt.Index} needs review: invalid item or stack configuration.");
                    return;
                }
                int attachments = MythicRiftRewards.StackCount(receipt.RewardQuantity, receipt.RewardItem?.StackSize ?? 0) +
                    MythicRiftRewards.StackCount(receipt.TokenQuantity, receipt.TokenItem?.StackSize ?? 0);
                if (attachments == 0)
                {
                    receipt.NeedsReview = true;
                    return;
                }
                int occupied = receipt.Account.Mail.Sum(m => m.Items.Count);
                if (!MythicRiftRewards.CanDeliver(occupied, attachments, Globals.MaxMailStorage)) return;

                MailInfo current = null;
                void Add(ItemInfo info, int quantity)
                {
                    while (quantity > 0)
                    {
                        if (current == null || current.Items.Count >= MythicRiftRewards.AttachmentsPerMail)
                        {
                            current = SEnvir.MailInfoList.CreateNewObject();
                            mails.Add(current);
                            current.Sender = "Mythic Rift";
                            current.Subject = receipt.RunId.StartsWith("chest:", StringComparison.Ordinal) ? "Mythic Chest reward" :
                                receipt.RunId.StartsWith("shop:", StringComparison.Ordinal) ? "Rift shop purchase" :
                                receipt.RunId.StartsWith("weekly:", StringComparison.Ordinal) ? "Weekly Rift reward" : $"Rift +{receipt.Level} reward";
                            current.Message = receipt.RunId.StartsWith("chest:", StringComparison.Ordinal)
                                ? $"Mythic Chest reward: {(MythicChestRarity)receipt.ChestRarity}. Receipt: {receipt.RunId}."
                                : receipt.RunId.StartsWith("shop:", StringComparison.Ordinal)
                                ? $"Rift Token Shop purchase. Paid {receipt.ShopTokenCost} tokens. Receipt: {receipt.RunId}."
                                : receipt.RunId.StartsWith("weekly:", StringComparison.Ordinal)
                                ? $"Weekly Mythic Rift ranking prize. Period: {receipt.RunId}."
                                : $"Congratulations on completing Mythic Rift +{receipt.Level}. Run: {receipt.RunId}.";
                            current.HasItem = true;
                        }
                        var item = SEnvir.CreateFreshItem(info);
                        items.Add(item);
                        item.Count = Math.Min((long)quantity, info.StackSize);
                        quantity -= (int)item.Count;
                        item.Slot = current.Items.Count;
                        item.Mail = current;
                    }
                }
                Add(receipt.RewardItem, receipt.RewardQuantity);
                Add(receipt.TokenItem, receipt.TokenQuantity);

                // Do not publish partially constructed mail.
                foreach (var mail in mails) mail.Account = receipt.Account;
                receipt.Delivered = true;
            }
            catch (Exception ex)
            {
                // Quarantine before rollback: no automatic replay if a mutation failed unexpectedly.
                receipt.NeedsReview = true;
                SEnvir.Log($"Mythic Rift reward #{receipt.Index} quarantined: {ex}");
                foreach (var item in items)
                    try { item.Delete(); } catch (Exception cleanup) { SEnvir.Log("Rift item rollback: " + cleanup.Message); }
                foreach (var mail in mails)
                    try { mail.Delete(); } catch (Exception cleanup) { SEnvir.Log("Rift mail rollback: " + cleanup.Message); }
                return;
            }

            // Delivery is already committed to the in-memory DB; a packet failure must not replay it.
            foreach (var mail in mails)
                try
                {
                    receipt.Account.Connection?.Player?.Enqueue(new S.MailNew { Mail = mail.ToClientInfo(), ObserverPacket = false });
                }
                catch (Exception ex) { SEnvir.Log("Mythic Rift mail notification: " + ex.Message); }
        }
    }
}
