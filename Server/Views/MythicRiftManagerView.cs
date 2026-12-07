using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using Library;
using Library.SystemModels;
using Server.Envir;

namespace Server.Views
{
    public sealed class MythicRiftManagerView : Form
    {
        private readonly ListBox profiles = new() { Dock = DockStyle.Fill };
        private readonly TextBox name = new() { Width = 260 };
        private readonly CheckBox enabled = new() { Text = "Enabled (configuration only)", AutoSize = true };
        private readonly ComboBox instance = Choice(), key = Choice(), reward = Choice(), boss = Choice(), token = Choice();
        private readonly NumericUpDown minLevel = Number(1, 255, 1), maxRift = Number(1, 30, 30),
            monsters = Number(0, 10000, 120), bosses = Number(0, 1000, 3),
            minutes = Number(1, 1440, 20), deathSeconds = Number(0, 86400, 15), rewardCount = Number(0, 10000, 1),
            rewardBonus = Number(0, 10000, 0), tokensPerLevel = Number(0, 1000, 0), weeklyFirst = Number(0, 30000, 0),
            weeklySecond = Number(0, 30000, 0), weeklyThird = Number(0, 30000, 0);
        private readonly TextBox tiers = new() { Width = 420 };
        private readonly DataGridView preview = new() { Width = 420, Height = 190, ReadOnly = true,
            AllowUserToAddRows = false, AllowUserToDeleteRows = false, RowHeadersVisible = false,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill };
        private readonly Button save = new() { Text = "Apply and Save", AutoSize = true };
        private readonly Button add = new() { Text = "New profile", AutoSize = true };
        private readonly Button reload = new() { Text = "Reload / discard edits", AutoSize = true };
        private readonly Button shop = new() { Text = "Rift Token Shop", AutoSize = true };
        private readonly Button chests = new() { Text = "Mythic Chest Manager", AutoSize = true };
        private readonly Label status = new() { AutoSize = true, MaximumSize = new Size(420, 0) };
        private readonly System.Windows.Forms.Timer timer = new() { Interval = 500 };
        private MythicRiftInfo selected;
        private bool loading;
        private bool invalidStoredNumbers;
        private static bool Offline => SEnvir.EnvirThread == null && !SEnvir.Started;

        public MythicRiftManagerView()
        {
            Text = "Mythic Rift Manager";
            ClientSize = new Size(1000, 700);
            var split = new SplitContainer { Dock = DockStyle.Fill, Size = ClientSize, SplitterDistance = 250 };
            Controls.Add(split);
            split.Panel1.Controls.Add(profiles);
            var fields = new TableLayoutPanel { Dock = DockStyle.Fill, AutoScroll = true, ColumnCount = 2, Padding = new Padding(12) };
            fields.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 250));
            fields.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            split.Panel2.Controls.Add(fields);
            void Row(string caption, Control control)
            {
                int row = fields.RowCount++;
                fields.RowStyles.Add(new RowStyle(SizeType.AutoSize));
                fields.Controls.Add(new Label { Text = caption, AutoSize = true, Margin = new Padding(3, 8, 3, 5) }, 0, row);
                fields.Controls.Add(control, 1, row);
            }

            Row("Profile name", name); Row("Availability", enabled);
            Row("Native instance / maps", instance); Row("Key item", key);
            Row("Minimum character level", minLevel); Row("Maximum Rift level", maxRift);
            Row("Normal monsters required", monsters); Row("Bosses required", bosses);
            Row("Specific boss (optional)", boss); Row("Time limit (minutes)", minutes);
            Row("Death penalty (seconds)", deathSeconds); Row("Reward item", reward); Row("Base reward quantity", rewardCount);
            Row("Extra reward per 5-level band", rewardBonus); Row("Rift token item", token); Row("Tokens per Rift level", tokensPerLevel);
            Row("Weekly #1 tokens", weeklyFirst); Row("Weekly #2 tokens", weeklySecond); Row("Weekly #3 tokens", weeklyThird);
            Row("Tier table: HP%, damage%, affixes", tiers);
            Row("Difficulty preview", preview);
            var defaults = new Button { Text = "Restore default tiers", AutoSize = true };
            defaults.Click += (_, _) => tiers.Text = MythicRiftSettings.DefaultTiers;
            Row("Default balance", defaults);
            var actions = new FlowLayoutPanel { AutoSize = true, WrapContents = true, Width = 420 };
            actions.Controls.AddRange(new Control[] { add, save, reload, shop, chests });
            Row("Actions", actions); Row("Status", status);
            preview.Columns.Add("Level", "Rift level"); preview.Columns.Add("HP", "HP bonus %");
            preview.Columns.Add("Damage", "Damage bonus %"); preview.Columns.Add("Affix", "Affixes");
            profiles.SelectedIndexChanged += (_, _) => LoadSelection();
            tiers.TextChanged += (_, _) => UpdatePreview();
            add.Click += (_, _) => { if (!Offline) return; profiles.ClearSelected(); LoadSelection(); };
            reload.Click += (_, _) => { if (Offline) Reload(selected); };
            save.Click += (_, _) => SaveSelected();
            chests.Click += (_, _) =>
            {
                if (!Offline) return;
                using var dialog = new MythicChestManagerView();
                dialog.ShowDialog(this);
            };
            shop.Click += (_, _) =>
            {
                if (!Offline || selected == null) return;
                using var dialog = new MythicRiftShopManagerView(selected);
                dialog.ShowDialog(this);
            };
            timer.Tick += (_, _) => UpdateStatus();
            Disposed += (_, _) => timer.Dispose();
            Reload(null);
            UpdateStatus();
            timer.Start();
        }

        private static ComboBox Choice() => new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 350 };
        private static NumericUpDown Number(int min, int max, int value) =>
            new() { Minimum = min, Maximum = max, Value = value, Width = 130 };
        private sealed record ChoiceItem(object Value, string Label)
        {
            public override string ToString() => Label;
        }
        private static T Get<T>(ComboBox box) where T : class => (box.SelectedItem as ChoiceItem)?.Value as T;
        private static void Select(ComboBox box, object value)
        {
            box.SelectedItem = box.Items.Cast<ChoiceItem>().FirstOrDefault(x => ReferenceEquals(x.Value, value));
            if (box.SelectedIndex < 0 && value != null)
            {
                box.Items.Add(new ChoiceItem(value, "(Unavailable reference - select a replacement)"));
                box.SelectedIndex = box.Items.Count - 1;
            }
        }
        private static void Fill(ComboBox box, System.Collections.Generic.IEnumerable<ChoiceItem> entries)
        {
            box.Items.Clear();
            box.Items.Add(new ChoiceItem(null, "(None)"));
            foreach (var entry in entries) box.Items.Add(entry);
            box.SelectedIndex = 0;
        }

        private void Reload(MythicRiftInfo focus)
        {
            loading = true;
            Fill(instance, SMain.Session.GetCollection<InstanceInfo>().Binding.OrderBy(x => x.Name)
                .Select(x => new ChoiceItem(x, $"{x.Name} (#{x.Index})")));
            var items = SMain.Session.GetCollection<ItemInfo>().Binding.OrderBy(x => x.ItemName)
                .Select(x => new ChoiceItem(x, $"{x.ItemName} (#{x.Index})")).ToArray();
            Fill(key, items); Fill(reward, items); Fill(token, items);
            Fill(boss, SMain.Session.GetCollection<MonsterInfo>().Binding.Where(x => x.IsBoss).OrderBy(x => x.MonsterName)
                .Select(x => new ChoiceItem(x, $"{x.MonsterName} (#{x.Index})")));
            profiles.DataSource = null;
            profiles.DisplayMember = nameof(MythicRiftInfo.Name);
            profiles.DataSource = SMain.Session.GetCollection<MythicRiftInfo>().Binding.OrderBy(x => x.Name).ToList();
            profiles.SelectedItem = focus;
            if (focus == null) profiles.ClearSelected();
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
            selected = profiles.SelectedItem as MythicRiftInfo;
            invalidStoredNumbers = false;
            name.Text = selected?.Name ?? "";
            enabled.Checked = selected?.Enabled ?? false;
            Select(instance, selected?.Instance); Select(key, selected?.KeyItem);
            Select(reward, selected?.RewardItem); Select(boss, selected?.RequiredBoss); Select(token, selected?.TokenItem);
            Put(minLevel, selected?.MinimumCharacterLevel ?? 1); Put(maxRift, selected?.MaximumRiftLevel ?? 30);
            Put(monsters, selected?.MonsterTarget ?? 120); Put(bosses, selected?.BossTarget ?? 3);
            Put(minutes, selected?.TimeLimitMinutes ?? 20); Put(deathSeconds, selected?.DeathPenaltySeconds ?? 15);
            Put(rewardCount, selected?.RewardCount ?? 1);
            Put(rewardBonus, selected?.RewardBonusPerBand ?? 0); Put(tokensPerLevel, selected?.TokensPerLevel ?? 0);
            Put(weeklyFirst, selected?.WeeklyFirstTokens ?? 0); Put(weeklySecond, selected?.WeeklySecondTokens ?? 0); Put(weeklyThird, selected?.WeeklyThirdTokens ?? 0);
            tiers.Text = selected?.TierTable ?? MythicRiftSettings.DefaultTiers;
            UpdatePreview();
            UpdateStatus();
        }
        private void UpdatePreview()
        {
            preview.Rows.Clear();
            if (!MythicRiftSettings.TryParseTiers(tiers.Text, out var values)) return;
            for (int i = 0; i < values.Length; i++)
                preview.Rows.Add($"{i * 5 + 1}-{i * 5 + 5}", values[i].HealthBonusPercent, values[i].DamageBonusPercent, values[i].AffixCount);
        }
        private void UpdateStatus()
        {
            save.Enabled = add.Enabled = reload.Enabled = Offline;
            shop.Enabled = Offline && selected != null;
            chests.Enabled = Offline;
            status.Text = !Offline ? "Stop the server to save changes." : invalidStoredNumbers
                ? "Stored values were outside editor bounds. Review displayed values before saving."
                : "Server stopped. Profiles are saved to System.db. Test entry and rewards require separate config flags.";
        }

        private void SaveSelected()
        {
            if (!Offline) return;
            string title = name.Text.Trim();
            var inst = Get<InstanceInfo>(instance);
            var k = Get<ItemInfo>(key); var r = Get<ItemInfo>(reward); var b = Get<MonsterInfo>(boss); var t = Get<ItemInfo>(token);
            int min = (int)minLevel.Value, max = (int)maxRift.Value, mob = (int)monsters.Value, bs = (int)bosses.Value,
                time = (int)minutes.Value, death = (int)deathSeconds.Value, count = (int)rewardCount.Value;
            string table = tiers.Text.Trim();
            string error = MythicRiftInfo.ValidateDefinition(title, enabled.Checked, inst, k, r, b, min, max, mob, bs, time, death, count, table, (int)rewardBonus.Value, t, (int)tokensPerLevel.Value, (int)weeklyFirst.Value, (int)weeklySecond.Value, (int)weeklyThird.Value);
            var collection = SMain.Session.GetCollection<MythicRiftInfo>();
            if (error == null && collection.Binding.Any(x => x != selected && string.Equals(x.Name, title, StringComparison.OrdinalIgnoreCase)))
                error = "Profile name must be unique.";
            if (error == null && inst != null && collection.Binding.Any(x => x != selected && x.Instance == inst))
                error = "Only one profile per native instance is allowed.";
            if (error != null) { MessageBox.Show(error); return; }
            if (invalidStoredNumbers && MessageBox.Show("Replace out-of-range stored values with the displayed values?", Text, MessageBoxButtons.YesNo) != DialogResult.Yes) return;
            if (!Offline) return;
            var profile = selected ?? collection.CreateNewObject();
            profile.Name = title; profile.Enabled = enabled.Checked; profile.Instance = inst;
            profile.KeyItem = k; profile.RewardItem = r; profile.RequiredBoss = b;
            profile.MinimumCharacterLevel = min; profile.MaximumRiftLevel = max;
            profile.MonsterTarget = mob; profile.BossTarget = bs; profile.TimeLimitMinutes = time;
            profile.DeathPenaltySeconds = death; profile.RewardCount = count; profile.TierTable = table;
            profile.RewardBonusPerBand = (int)rewardBonus.Value; profile.TokenItem = t; profile.TokensPerLevel = (int)tokensPerLevel.Value;
            profile.WeeklyFirstTokens = (int)weeklyFirst.Value; profile.WeeklySecondTokens = (int)weeklySecond.Value; profile.WeeklyThirdTokens = (int)weeklyThird.Value;
            SMain.Session.Save(true);
            Reload(profile);
            MessageBox.Show("Rift profile saved. Test entry and rewards require separate config flags.");
        }
    }
}
