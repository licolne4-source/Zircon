using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using Library;
using Library.SystemModels;
using Server.Envir;

namespace Server.Views
{
    // System database editor. All writes require a stopped game environment.
    public sealed class MythicRiftShopManagerView : Form
    {
        private readonly MythicRiftInfo profile;
        private readonly ListBox offers = new() { Dock = DockStyle.Fill };
        private readonly ComboBox item = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 340 };
        private readonly NumericUpDown price = Number(1, MythicRiftShopRules.MaximumPrice, 10),
            quantity = Number(1, MythicRiftShopRules.MaximumQuantity, 1),
            minimum = Number(1, MythicRiftTier.MaxLevel, 1);
        private readonly CheckBox enabled = new() { Text = "Enabled", AutoSize = true };
        private readonly Button add = new() { Text = "New offer", AutoSize = true };
        private readonly Button save = new() { Text = "Save offer", AutoSize = true };
        private readonly Button reload = new() { Text = "Reload", AutoSize = true };
        private readonly Label status = new() { AutoSize = true, MaximumSize = new Size(380, 0) };
        private readonly System.Windows.Forms.Timer timer = new() { Interval = 500 };
        private MythicRiftShopOffer selected;
        private bool loading;
        private bool invalidStoredNumbers;
        private static bool Offline => SEnvir.EnvirThread == null && !SEnvir.Started;

        public MythicRiftShopManagerView(MythicRiftInfo profile)
        {
            this.profile = profile ?? throw new ArgumentNullException(nameof(profile));
            Text = $"Rift Token Shop - {profile.Name}";
            ClientSize = new Size(850, 500);
            var split = new SplitContainer { Dock = DockStyle.Fill, Size = ClientSize, SplitterDistance = 270 };
            Controls.Add(split); split.Panel1.Controls.Add(offers);
            var fields = new TableLayoutPanel { Dock = DockStyle.Fill, AutoScroll = true, ColumnCount = 2, Padding = new Padding(12) };
            fields.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 170));
            fields.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            split.Panel2.Controls.Add(fields);
            void Row(string caption, Control control)
            {
                int row = fields.RowCount++;
                fields.RowStyles.Add(new RowStyle(SizeType.AutoSize));
                fields.Controls.Add(new Label { Text = caption, AutoSize = true, Margin = new Padding(3, 8, 3, 5) }, 0, row);
                fields.Controls.Add(control, 1, row);
            }
            Row("Payment token", new Label { Text = profile.TokenItem?.ItemName ?? "(not configured)", AutoSize = true });
            Row("Reward item", item); Row("Bundle quantity", quantity); Row("Price (tokens)", price);
            Row("Minimum Rift unlock", minimum); Row("Availability", enabled);
            var actions = new FlowLayoutPanel { AutoSize = true };
            actions.Controls.AddRange(new Control[] { add, save, reload });
            Row("Actions", actions); Row("Status", status);
            offers.SelectedIndexChanged += (_, _) => LoadSelection();
            add.Click += (_, _) => { if (!Offline) return; offers.ClearSelected(); LoadSelection(); };
            save.Click += (_, _) => SaveSelected();
            reload.Click += (_, _) => { if (Offline) Reload(selected); };
            timer.Tick += (_, _) => UpdateStatus();
            Disposed += (_, _) => timer.Dispose();
            Reload(null); UpdateStatus(); timer.Start();
        }

        private sealed record Choice(ItemInfo Value, string Label)
        {
            public override string ToString() => Label;
        }
        private sealed record OfferRow(MythicRiftShopOffer Value, string Label)
        {
            public override string ToString() => Label;
        }
        private static NumericUpDown Number(int min, int max, int value) =>
            new() { Minimum = min, Maximum = max, Value = value, Width = 130 };

        private void Reload(MythicRiftShopOffer focus)
        {
            loading = true;
            item.Items.Clear();
            foreach (var definition in SMain.Session.GetCollection<ItemInfo>().Binding
                .Where(x => x != profile.TokenItem && x.StackSize > 0).OrderBy(x => x.ItemName))
                item.Items.Add(new Choice(definition, $"{definition.ItemName} (#{definition.Index})"));
            offers.Items.Clear();
            foreach (var offer in SMain.Session.GetCollection<MythicRiftShopOffer>().Binding.Where(x => x.Profile == profile).OrderBy(x => x.Index))
                offers.Items.Add(new OfferRow(offer, $"#{offer.Index} {offer.Item?.ItemName ?? "(missing)"} x{offer.Quantity} | {offer.Price} tokens{(offer.Enabled ? "" : " [off]")}"));
            offers.SelectedItem = offers.Items.Cast<OfferRow>().FirstOrDefault(x => x.Value == focus);
            loading = false;
            LoadSelection();
        }

        private void Put(NumericUpDown control, int value)
        {
            if (value < control.Minimum || value > control.Maximum) invalidStoredNumbers = true;
            control.Value = Math.Clamp((decimal)value, control.Minimum, control.Maximum);
        }

        private void LoadSelection()
        {
            if (loading) return;
            selected = (offers.SelectedItem as OfferRow)?.Value;
            invalidStoredNumbers = false;
            item.SelectedItem = item.Items.Cast<Choice>().FirstOrDefault(x => x.Value == selected?.Item);
            Put(price, selected?.Price ?? 10); Put(quantity, selected?.Quantity ?? 1);
            Put(minimum, selected?.MinimumRiftLevel ?? 1); enabled.Checked = selected?.Enabled ?? false;
            UpdateStatus();
        }

        private void UpdateStatus()
        {
            add.Enabled = save.Enabled = reload.Enabled = Offline;
            status.Text = !Offline ? "Stop the server to edit shop offers." : invalidStoredNumbers
                ? "Stored values were outside the editor bounds. Review before saving."
                : "Saved offers are available after server startup. Disable an offer to remove it from the catalog.";
        }

        private void SaveSelected()
        {
            if (!Offline) return;
            var reward = (item.SelectedItem as Choice)?.Value;
            int p = (int)price.Value, q = (int)quantity.Value, m = (int)minimum.Value;
            string error = MythicRiftShopOffer.ValidateDefinition(profile, reward, p, q, m);
            if (error == null && SMain.Session.GetCollection<CurrencyInfo>().Binding.Any(c => c.DropItem == reward || c.DropItem == profile.TokenItem))
                error = "Use ordinary items, not native currency definitions.";
            var collection = SMain.Session.GetCollection<MythicRiftShopOffer>();
            if (error == null && selected == null && collection.Binding.Count(x => x.Profile == profile) >= MythicRiftShopRules.MaximumOffers)
                error = "Maximum 100 offers per Rift profile.";
            if (error == null && enabled.Checked && collection.Binding.Any(x => x != selected && x.Profile == profile &&
                x.Enabled && x.Item == reward && x.Quantity == q && x.MinimumRiftLevel == m))
                error = "A matching enabled bundle already exists.";
            if (error != null) { MessageBox.Show(error); return; }
            if (invalidStoredNumbers && MessageBox.Show("Replace invalid stored values?", Text, MessageBoxButtons.YesNo) != DialogResult.Yes) return;
            if (!Offline) return;
            var offer = selected ?? collection.CreateNewObject();
            offer.Profile = profile; offer.Item = reward; offer.Price = p; offer.Quantity = q;
            offer.MinimumRiftLevel = m; offer.Enabled = enabled.Checked;
            SMain.Session.Save(true);
            Reload(offer);
        }
    }
}
