using Client.Controls;
using Client.Envir;
using Client.UserModels;
using System;
using System.Drawing;
using C = Library.Network.ClientPackets;
using S = Library.Network.ServerPackets;

namespace Client.Scenes.Views
{
    public sealed class MythicChestDialog : DXWindow
    {
        public override WindowType Type => WindowType.None;
        public override bool CustomSize => false;
        public override bool AutomaticVisibility => false;

        private readonly DXLabel heading, pity, status;
        private readonly DXLabel[] odds = new DXLabel[5];
        private readonly DXButton open, retry;
        private S.MythicChestPreview preview;
        private C.MythicChestOpenRequest pending;
        private DateTime sentAt;

        public MythicChestDialog()
        {
            TitleLabel.Text = "Mythic Chest";
            DropShadow = true;
            SetClientSize(new Size(450, 300));
            var origin = ClientArea.Location;
            DXLabel Label(int y, string text, Color color, int height = 20) =>
                new DXLabel { Parent = this, Location = new Point(origin.X + 12, origin.Y + y),
                    Size = new Size(425, height), AutoSize = false, Text = text, ForeColour = color };
            heading = Label(8, "MYTHIC CHEST", Color.Gold);
            pity = Label(35, "", Color.Plum, 30);
            Color[] colors = { Color.White, Color.DeepSkyBlue, Color.Plum, Color.Gold, Color.OrangeRed };
            for (int i = 0; i < odds.Length; i++) odds[i] = Label(70 + 23 * i, "", colors[i]);
            status = Label(190, "", Color.Orange, 56);
            open = new DXButton { Parent = this, Location = new Point(origin.X + 12, origin.Y + 254),
                Size = new Size(140, SmallButtonHeight), ButtonType = ButtonType.SmallButton, Label = { Text = "Open chest" } };
            retry = new DXButton { Parent = this, Location = new Point(origin.X + 165, origin.Y + 254),
                Size = new Size(140, SmallButtonHeight), ButtonType = ButtonType.SmallButton, Label = { Text = "Retry request" } };
            open.MouseClick += (_, _) => Confirm();
            retry.MouseClick += (_, _) => { if (pending != null && CEnvir.Now >= sentAt.AddSeconds(5)) SendPending(); };
            open.Enabled = retry.Enabled = false;
        }

        public void Apply(S.MythicChestPreview view)
        {
            Visible = true;
            if (pending != null)
            {
                status.Text = "Resolve the pending opening first.";
                return;
            }
            preview = view;
            heading.Text = view.Available ? view.Name : "MYTHIC CHEST";
            pity.Text = !view.Available ? "" : view.PityThreshold == 0 ? "Pity disabled" :
                view.Guaranteed ? $"Guaranteed: {(Library.MythicChestRarity)view.PityRarity} or better" :
                $"Pity: {view.PityMisses}/{Math.Max(0, view.PityThreshold - 1)} misses | target {(Library.MythicChestRarity)view.PityRarity}+";
            for (int i = 0; i < odds.Length; i++) odds[i].Text = view.Odds != null && i < view.Odds.Count ? view.Odds[i] : "";
            status.Text = view.Available ? "One weighted reward. Delivery by mail." : view.Message;
            open.Enabled = view.Available;
            retry.Enabled = false;
        }

        private void Confirm()
        {
            if (preview?.Available != true || pending != null) return;
            var selected = preview;
            var box = new DXMessageBox("Consume one chest and roll one reward? The result will be sent by mail.",
                "Open Mythic Chest", DXMessageBoxButtons.YesNo);
            box.YesButton.MouseClick += (_, _) =>
            {
                if (pending != null || preview != selected) return;
                pending = new C.MythicChestOpenRequest { Slot = selected.Slot, ItemIndex = selected.ItemIndex,
                    DefinitionIndex = selected.DefinitionIndex, RequestId = Guid.NewGuid().ToString("N") };
                SendPending();
            };
        }

        private void SendPending()
        {
            sentAt = CEnvir.Now;
            open.Enabled = retry.Enabled = false;
            status.Text = "Opening...";
            CEnvir.Enqueue(pending);
        }

        public void Apply(S.MythicChestResult result)
        {
            if (pending == null || result.RequestId != pending.RequestId) return;
            pending = null; preview = null;
            open.Enabled = retry.Enabled = false;
            status.Text = result.Message ?? "";
            pity.Text = "Open another chest to refresh odds and pity.";
        }

        public override void Process()
        {
            base.Process();
            if (pending != null && CEnvir.Now >= sentAt.AddSeconds(5) && !retry.Enabled)
            {
                retry.Enabled = true;
                status.Text = "No response. Retry the same opening request.";
            }
        }
    }
}
