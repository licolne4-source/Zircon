using Client.Controls;
using Client.Envir;
using Client.UserModels;
using System;
using System.Collections.Generic;
using System.Drawing;
using C = Library.Network.ClientPackets;
using S = Library.Network.ServerPackets;

namespace Client.Scenes.Views
{
    // One bundle per confirmed purchase. A timed-out request retains its original ID.
    public sealed class MythicRiftShopDialog : DXWindow
    {
        public override WindowType Type => WindowType.None;
        public override bool CustomSize => false;
        public override bool AutomaticVisibility => false;

        private const int PageSize = 6;
        private readonly DXLabel heading, balanceLabel, pageLabel, status;
        private readonly DXLabel[] rows = new DXLabel[PageSize];
        private readonly DXButton[] buys = new DXButton[PageSize];
        private readonly DXButton previous, next, refresh, retry;
        private List<S.MythicRiftShopOfferView> offers = new();
        private int profile, token, unlocked, page;
        private string tokenName = "";
        private long balance;
        private bool canBuy, available;
        private DateTime nextRequest, sentAt;
        private C.MythicRiftShopRequest pending;

        public MythicRiftShopDialog()
        {
            TitleLabel.Text = "Rift Token Shop";
            DropShadow = true;
            SetClientSize(new Size(560, 390));
            var origin = ClientArea.Location;
            DXLabel Label(int x, int y, int width, string text, Color color, int height = 20) =>
                new DXLabel { Parent = this, Location = new Point(origin.X + x, origin.Y + y),
                    Size = new Size(width, height), AutoSize = false, Text = text, ForeColour = color };
            DXButton Button(int x, int y, int width, string text, Action click)
            {
                var button = new DXButton { Parent = this, Location = new Point(origin.X + x, origin.Y + y),
                    Size = new Size(width, SmallButtonHeight), ButtonType = ButtonType.SmallButton, Label = { Text = text } };
                button.MouseClick += (_, _) => click();
                return button;
            }
            heading = Label(12, 8, 530, "RIFT TOKEN SHOP", Color.Gold);
            balanceLabel = Label(12, 32, 530, "Loading...", Color.Plum);
            for (int i = 0; i < PageSize; i++)
            {
                int row = i;
                int y = 62 + i * 36;
                rows[i] = Label(12, y, 420, "", Color.White, 30);
                buys[i] = Button(440, y, 105, "Buy", () => Confirm(row));
                buys[i].Enabled = false;
            }
            previous = Button(12, 285, 75, "Previous", () => { if (page > 0) { page--; RenderRows(); } });
            next = Button(92, 285, 75, "Next", () => { if ((page + 1) * PageSize < offers.Count) { page++; RenderRows(); } });
            pageLabel = Label(180, 285, 130, "", Color.White);
            refresh = Button(320, 285, 105, "Refresh", RequestCatalog);
            retry = Button(435, 285, 110, "Retry request", Retry);
            retry.Enabled = false;
            status = Label(12, 318, 530, "", Color.Orange, 60);
        }

        public void Open(int profileIndex)
        {
            if (pending != null && profileIndex != profile)
            {
                Visible = true;
                status.Text = "Resolve the pending purchase before switching profiles.";
                return;
            }
            if (profile != profileIndex)
            {
                profile = profileIndex;
                page = 0; offers.Clear(); available = false; canBuy = false;
                heading.Text = "RIFT TOKEN SHOP"; balanceLabel.Text = "Loading...";
                RenderRows();
            }
            Visible = true;
            if (pending == null) RequestCatalog();
        }

        private void RequestCatalog()
        {
            if (profile <= 0 || pending != null || CEnvir.Now < nextRequest) return;
            nextRequest = CEnvir.Now.AddMilliseconds(600);
            CEnvir.Enqueue(new C.MythicRiftShopRequest { ProfileIndex = profile, OfferIndex = 0 });
        }

        private void Confirm(int row)
        {
            int index = page * PageSize + row;
            if (!available || !canBuy || pending != null || index >= offers.Count || CEnvir.Now < nextRequest) return;
            var offer = offers[index];
            if (unlocked < offer.MinimumLevel || balance < offer.Price) return;
            int chosenProfile = profile, chosenToken = token;
            var box = new DXMessageBox($"Buy {offer.Quantity} x {offer.Name} for {offer.Price} {tokenName}? Delivery by mail.",
                "Confirm purchase", DXMessageBoxButtons.YesNo);
            box.YesButton.MouseClick += (_, _) =>
            {
                if (pending != null || !available || !canBuy || profile != chosenProfile || token != chosenToken ||
                    CEnvir.Now < nextRequest) return;
                pending = new C.MythicRiftShopRequest { ProfileIndex = chosenProfile, OfferIndex = offer.Index,
                    ExpectedPrice = offer.Price, ExpectedQuantity = offer.Quantity, ExpectedItemIndex = offer.ItemIndex,
                    ExpectedTokenIndex = chosenToken, RequestId = Guid.NewGuid().ToString("N") };
                SendPending();
            };
        }

        private void SendPending()
        {
            if (pending == null) return;
            nextRequest = CEnvir.Now.AddMilliseconds(1200);
            sentAt = CEnvir.Now;
            status.Text = "Processing purchase...";
            CEnvir.Enqueue(pending);
            RenderRows();
        }

        private void Retry()
        {
            if (pending != null && CEnvir.Now >= sentAt.AddSeconds(5) && CEnvir.Now >= nextRequest)
                SendPending();
        }

        public void Apply(S.MythicRiftShopView view)
        {
            if (view.ProfileIndex != profile) return;
            // Do not release a pending purchase on an unrelated catalog response.
            if (pending != null && view.RequestId != pending.RequestId) return;
            if (pending != null) pending = null;
            available = view.Available; canBuy = view.CanBuy; token = view.TokenIndex;
            tokenName = view.TokenName ?? ""; unlocked = view.UnlockedLevel; balance = view.Balance;
            offers = view.Offers ?? new List<S.MythicRiftShopOfferView>();
            page = Math.Clamp(page, 0, Math.Max(0, (offers.Count - 1) / PageSize));
            heading.Text = available ? "RIFT TOKEN SHOP | " + view.ProfileName : "RIFT TOKEN SHOP";
            balanceLabel.Text = available ? $"Inventory: {balance} {tokenName} | Unlocked +{unlocked}" : "Unavailable";
            status.Text = view.Message ?? "";
            RenderRows();
        }

        private void RenderRows()
        {
            for (int i = 0; i < PageSize; i++)
            {
                int index = page * PageSize + i;
                bool exists = index < offers.Count;
                buys[i].Visible = exists;
                if (!exists) { rows[i].Text = ""; continue; }
                var offer = offers[index];
                bool locked = unlocked < offer.MinimumLevel;
                rows[i].Text = $"{offer.Quantity} x {offer.Name} | {offer.Price} tokens | +{offer.MinimumLevel}";
                rows[i].ForeColour = locked ? Color.Gray : Color.White;
                buys[i].Label.Text = locked ? "Locked" : "Buy";
                buys[i].Enabled = available && canBuy && !locked && balance >= offer.Price && pending == null;
            }
            pageLabel.Text = $"Page {page + 1}/{Math.Max(1, (offers.Count + PageSize - 1) / PageSize)}";
            previous.Enabled = page > 0 && pending == null;
            next.Enabled = (page + 1) * PageSize < offers.Count && pending == null;
            refresh.Enabled = pending == null;
            retry.Enabled = pending != null && CEnvir.Now >= sentAt.AddSeconds(5);
        }

        public override void Process()
        {
            base.Process();
            if (pending != null && CEnvir.Now >= sentAt.AddSeconds(5) && !retry.Enabled)
            {
                status.Text = "No response. Retry the SAME request, not a new purchase.";
                retry.Enabled = true;
            }
        }
    }
}
