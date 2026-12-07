using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using Library;
using Library.SystemModels;
using Server.Envir;

namespace Server.Views
{
    // Chest definitions are never deleted or reassigned in this editor; disabled items remain reserved.
    public sealed class MythicChestManagerView : Form
    {
        private readonly ListBox chests = new() { Dock = DockStyle.Fill };
        private readonly ListBox entries = new() { Dock = DockStyle.Fill };
        private readonly ComboBox chestItem = Choice(), reward = Choice();
        private readonly ComboBox pityRarity = RarityChoice(), rarity = RarityChoice();
        private readonly NumericUpDown threshold = Number(0, MythicChestRules.MaximumPity, 20),
            quantity = Number(1, 10000, 1), weight = Number(1, MythicChestRules.MaximumWeight, 100);
        private readonly CheckBox chestEnabled = new() { Text = "Enabled", AutoSize = true },
            entryEnabled = new() { Text = "Enabled", AutoSize = true };
        private readonly Button newChest = new() { Text = "New chest", AutoSize = true },
            saveChest = new() { Text = "Save chest", AutoSize = true },
            newEntry = new() { Text = "New entry", AutoSize = true },
            saveEntry = new() { Text = "Save entry", AutoSize = true };
        private readonly Label status = new() { AutoSize = true, MaximumSize = new Size(420, 0) };
        private readonly System.Windows.Forms.Timer timer = new() { Interval = 500 };
        private MythicChestInfo selected;
        private MythicChestLoot selectedEntry;
        private bool loading;
        private static bool Offline => SEnvir.EnvirThread == null && !SEnvir.Started;

        public MythicChestManagerView()
        {
            Text = "Mythic Chest Manager";
            ClientSize = new Size(1050, 700);
            var split = new SplitContainer { Dock = DockStyle.Fill, Size = ClientSize, SplitterDistance = 270 };
            Controls.Add(split); split.Panel1.Controls.Add(chests);
            var fields = new TableLayoutPanel { Dock = DockStyle.Fill, AutoScroll = true, ColumnCount = 2, Padding = new Padding(12) };
            fields.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 180));
            fields.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            split.Panel2.Controls.Add(fields);
            void Row(string caption, Control control)
            {
                int row = fields.RowCount++;
                fields.RowStyles.Add(new RowStyle(SizeType.AutoSize));
                fields.Controls.Add(new Label { Text = caption, AutoSize = true, Margin = new Padding(3, 8, 3, 5) }, 0, row);
                fields.Controls.Add(control, 1, row);
            }
            FlowLayoutPanel Actions(params Control[] controls)
            {
                var panel = new FlowLayoutPanel { AutoSize = true }; panel.Controls.AddRange(controls); return panel;
            }
            Row("Chest item (LootBox x1)", chestItem);
            Row("Pity threshold (0 = off)", threshold);
            Row("Guaranteed rarity", pityRarity);
            Row("Chest availability", chestEnabled);
            Row("Chest actions", Actions(newChest, saveChest));
            entries.Height = 170; entries.Dock = DockStyle.None; entries.Width = 500;
            Row("Loot pool", entries);
            Row("Reward item", reward); Row("Quantity", quantity); Row("Weight", weight); Row("Rarity", rarity);
            Row("Entry availability", entryEnabled);
            Row("Loot actions", Actions(newEntry, saveEntry));
            Row("Status", status);
            chests.SelectedIndexChanged += (_, _) => LoadChest();
            entries.SelectedIndexChanged += (_, _) => LoadEntry();
            newChest.Click += (_, _) => { if (!Offline) return; chests.ClearSelected(); LoadChest(); };
            saveChest.Click += (_, _) => SaveChest();
            newEntry.Click += (_, _) => { if (!Offline || selected == null || selected.Enabled) return; entries.ClearSelected(); LoadEntry(); };
            saveEntry.Click += (_, _) => SaveEntry();
            timer.Tick += (_, _) => UpdateStatus();
            Disposed += (_, _) => timer.Dispose();
            Reload(null); timer.Start();
        }

        private sealed record ChoiceItem(ItemInfo Value, string Label)
        {
            public override string ToString() => Label;
        }
        private sealed record ChestRow(MythicChestInfo Value)
        {
            public override string ToString() => $"#{Value.Index} {Value.ChestItem?.ItemName ?? "(missing)"}{(Value.Enabled ? "" : " [off]")}";
        }
        private sealed record LootRow(MythicChestLoot Value, string Odds)
        {
            public override string ToString() => $"{(MythicChestRarity)Value.Rarity} | {Value.Item?.ItemName ?? "(missing)"} x{Value.Quantity} | weight {Value.Weight} | {Odds}";
        }
        private static ComboBox Choice() => new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 380 };
        private static ComboBox RarityChoice()
        {
            var box = Choice();
            foreach (var value in Enum.GetValues<MythicChestRarity>()) box.Items.Add(value);
            return box;
        }
        private static NumericUpDown Number(int min, int max, int value) =>
            new() { Minimum = min, Maximum = max, Value = value, Width = 130 };
        private static void Put(NumericUpDown field, int value) => field.Value = Math.Clamp((decimal)value, field.Minimum, field.Maximum);
        private static void Pick(ComboBox box, ItemInfo item) =>
            box.SelectedItem = box.Items.Cast<ChoiceItem>().FirstOrDefault(x => x.Value == item);
        private static bool IsCurrency(ItemInfo item) => item != null &&
            SMain.Session.GetCollection<CurrencyInfo>().Binding.Any(c => c.DropItem == item);

        private void Reload(MythicChestInfo focus, MythicChestLoot entry = null)
        {
            loading = true;
            var items = SMain.Session.GetCollection<ItemInfo>().Binding.OrderBy(x => x.ItemName).ToArray();
            chestItem.Items.Clear(); reward.Items.Clear();
            foreach (var item in items)
            {
                var choice = new ChoiceItem(item, $"{item.ItemName} (#{item.Index})");
                if (item.ItemType == ItemType.LootBox && item.StackSize == 1) chestItem.Items.Add(choice);
                if (item.ItemType != ItemType.LootBox && item.StackSize > 0) reward.Items.Add(choice);
            }
            chests.Items.Clear();
            foreach (var row in SMain.Session.GetCollection<MythicChestInfo>().Binding.OrderBy(x => x.Index))
                chests.Items.Add(new ChestRow(row));
            chests.SelectedItem = chests.Items.Cast<ChestRow>().FirstOrDefault(x => x.Value == focus);
            loading = false;
            LoadChest(entry);
        }

        private void LoadChest(MythicChestLoot entry = null)
        {
            if (loading) return;
            loading = true;
            selected = (chests.SelectedItem as ChestRow)?.Value;
            Pick(chestItem, selected?.ChestItem);
            Put(threshold, selected?.PityThreshold ?? 20);
            pityRarity.SelectedIndex = Math.Clamp(selected?.PityRarity ?? 3, 1, 4);
            chestEnabled.Checked = selected?.Enabled ?? false;
            entries.Items.Clear();
            if (selected != null)
            {
                long total = selected.Contents.Where(x => x.Enabled && x.Weight > 0).Sum(x => (long)x.Weight);
                foreach (var row in selected.Contents.OrderBy(x => x.Index))
                    entries.Items.Add(new LootRow(row, row.Enabled && total > 0 ? $"{100.0 * row.Weight / total:0.####}%" : "off"));
            }
            entries.SelectedItem = entries.Items.Cast<LootRow>().FirstOrDefault(x => x.Value == entry);
            loading = false;
            LoadEntry();
        }

        private void LoadEntry()
        {
            if (loading) return;
            selectedEntry = (entries.SelectedItem as LootRow)?.Value;
            Pick(reward, selectedEntry?.Item);
            Put(quantity, selectedEntry?.Quantity ?? 1);
            Put(weight, selectedEntry?.Weight ?? 100);
            rarity.SelectedIndex = Math.Clamp(selectedEntry?.Rarity ?? 0, 0, 4);
            entryEnabled.Checked = selectedEntry?.Enabled ?? false;
            UpdateStatus();
        }

        private void UpdateStatus()
        {
            newChest.Enabled = saveChest.Enabled = Offline;
            chestItem.Enabled = Offline && selected == null;
            newEntry.Enabled = saveEntry.Enabled = Offline && selected != null && !selected.Enabled;
            status.Text = !Offline ? "Stop the server to edit." : selected?.Enabled == true
                ? "Disable and save the chest before changing its pool. Existing chests remain reserved."
                : "Save a disabled chest, add loot entries, then enable it. Percentages are normal-roll weights.";
        }

        private void SaveChest()
        {
            if (!Offline) return;
            var item = selected == null ? (chestItem.SelectedItem as ChoiceItem)?.Value : selected.ChestItem;
            int limit = (int)threshold.Value, target = pityRarity.SelectedIndex;
            var collection = SMain.Session.GetCollection<MythicChestInfo>();
            string error = null;
            if (item == null || item.ItemType != ItemType.LootBox || item.StackSize != 1 || IsCurrency(item) ||
                item.ItemEffect == ItemEffect.Experience) error = "Choose a dedicated LootBox item with StackSize 1.";
            else if (collection.Binding.Any(x => x != selected && x.ChestItem == item)) error = "This item is already reserved.";
            else if (target < 1 || target > 4) error = "Pity rarity must be Rare or higher.";
            else if (chestEnabled.Checked)
            {
                var rows = selected?.Contents.Where(x => x.Enabled).ToArray() ?? Array.Empty<MythicChestLoot>();
                if (rows.Length == 0 || rows.Length > MythicChestRules.MaximumEntries ||
                    rows.Any(x => x.Validate() != null || IsCurrency(x.Item))) error = "Configure valid enabled loot entries first.";
                else if (limit > 0 && !rows.Any(x => x.Rarity >= target)) error = "Pity pool is empty.";
            }
            if (error != null) { MessageBox.Show(error); return; }
            var chest = selected ?? collection.CreateNewObject();
            chest.ChestItem = item; chest.PityThreshold = limit; chest.PityRarity = target; chest.Enabled = chestEnabled.Checked;
            SMain.Session.Save(true); Reload(chest);
        }

        private void SaveEntry()
        {
            if (!Offline || selected == null || selected.Enabled) return;
            var item = (reward.SelectedItem as ChoiceItem)?.Value;
            int count = (int)quantity.Value, chanceWeight = (int)weight.Value, rank = rarity.SelectedIndex;
            if (item == null || item.ItemType == ItemType.LootBox || item.ItemEffect == ItemEffect.Experience ||
                IsCurrency(item) || !MythicRiftRewards.Fits(count, item.StackSize, 0, 0) || rank < 0 || rank > 4)
            { MessageBox.Show("Select a valid non-LootBox item, amount and rarity."); return; }
            if (selectedEntry == null && selected.Contents.Count >= MythicChestRules.MaximumEntries)
            { MessageBox.Show("Maximum 100 loot entries per chest."); return; }
            var entry = selectedEntry ?? SMain.Session.GetCollection<MythicChestLoot>().CreateNewObject();
            entry.Chest = selected; entry.Item = item; entry.Quantity = count; entry.Weight = chanceWeight;
            entry.Rarity = rank; entry.Enabled = entryEnabled.Checked;
            SMain.Session.Save(true); Reload(selected, entry);
        }
    }
}
