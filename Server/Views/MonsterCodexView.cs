using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Text.Json;
using System.Windows.Forms;
using Library;
using Library.SystemModels;
using Server.Envir;
using Server.Models;

namespace Server.Views
{
    public sealed class MonsterCodexView : DevExpress.XtraBars.Ribbon.RibbonForm
    {
        private readonly NumericUpDown[] region = new NumericUpDown[4];
        private readonly NumericUpDown resetHours = Number(0, 8760);
        private readonly NumericUpDown refreshSeconds = Number(60, 3600);
        private readonly CheckBox itemReset = new() { Text = "Enable reset scroll", AutoSize = true };
        private readonly CheckBox ranking = new() { Text = "Enable ranking", AutoSize = true };
        private readonly DataGridView skills = Grid(false);
        private readonly DataGridView rewards = Grid(true);
        private readonly Label status = new() { AutoSize = true, Padding = new Padding(6) };
        private readonly Button save = new() { Text = "Save settings", AutoSize = true };

        private static readonly string[] SkillProperties =
        {
            nameof(Config.CodexSkillDamage), nameof(Config.CodexSkillBossDamage),
            nameof(Config.CodexSkillResistance), nameof(Config.CodexSkillBossResistance),
            nameof(Config.CodexSkillExperience), nameof(Config.CodexSkillDropRate)
        };

        public MonsterCodexView()
        {
            Text = "Monster Codex";
            ClientSize = new Size(950, 570);
            var tabs = new TabControl { Dock = DockStyle.Fill };
            var general = new TabPage("General / Regions");
            var skillPage = new TabPage("Skill Tree");
            var rewardPage = new TabPage("Rewards");
            tabs.TabPages.AddRange(new[] { general, skillPage, rewardPage });

            var layout = new TableLayoutPanel { Dock = DockStyle.Top, AutoSize = true, ColumnCount = 2, Padding = new Padding(16) };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 290));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            general.Controls.Add(layout);
            for (int i = 0; i < region.Length; i++)
            {
                region[i] = Number(0, int.MaxValue);
                AddField(layout, $"Region reward {(i + 1) * 25}% (CP)", region[i]);
            }
            AddField(layout, "Free reset cooldown (hours; 0 = off)", resetHours);
            AddField(layout, "Scroll reset", itemReset);
            AddField(layout, "Leaderboard", ranking);
            AddField(layout, "Ranking refresh (seconds)", refreshSeconds);
            AddField(layout, "Monster / boss settings", new Label { AutoSize = true, Text = "Use Monsters > Monster Info: Codex Enabled, Region, Milestones." });

            skills.Columns.Add("Skill", "Skill");
            skills.Columns.Add("MaxRank", "Max rank (0-20)");
            skills.Columns.Add("BaseCost", "Base cost (CP)");
            skills.Columns.Add("Bonus", "Bonus / rank (%)");
            skills.Columns.Add("Requirement", "Requirement");
            skills.Columns[0].ReadOnly = skills.Columns[4].ReadOnly = true;
            // The six rows map to fixed configuration properties; never reorder them.
            foreach (DataGridViewColumn column in skills.Columns)
                column.SortMode = DataGridViewColumnSortMode.NotSortable;
            skillPage.Controls.Add(skills);
            skillPage.Controls.Add(new Label { Dock = DockStyle.Top, Height = 32, Text = "Rank 0 disables a skill. Cost = base cost x next rank. Maximum combined combat bonus: 50%." });

            rewards.Columns.Add("Id", "Stable ID");
            rewards.Columns.Add("Name", "Name");
            var requirement = new DataGridViewComboBoxColumn { Name = "Requirement", HeaderText = "Requirement" };
            requirement.Items.AddRange("discovered", "mastered", "bosses", "regions");
            rewards.Columns.Add(requirement);
            rewards.Columns.Add("Target", "Target");
            rewards.Columns.Add("Points", "CP");
            rewards.Columns.Add("Title", "Title");
            var item = new DataGridViewComboBoxColumn { Name = "Item", HeaderText = "Reward item" };
            var choices = new List<ItemChoice> { new ItemChoice(0, "(None)") };
            if (SMain.Session != null)
                choices.AddRange(SMain.Session.GetCollection<ItemInfo>().Binding
                    .Where(x => x.Index > 0).OrderBy(x => x.ItemName)
                    .Select(x => new ItemChoice(x.Index, $"{x.ItemName} (#{x.Index})")));
            item.DataSource = choices;
            item.DisplayMember = nameof(ItemChoice.Name);
            item.ValueMember = nameof(ItemChoice.Index);
            rewards.Columns.Add(item);
            rewards.Columns.Add("Count", "Count");
            rewardPage.Controls.Add(rewards);
            var rewardBar = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 36 };
            var defaults = new Button { Text = "Load default rewards", AutoSize = true };
            defaults.Click += (s, e) => LoadRewards(MonsterCodexRewards.Defaults);
            rewardBar.Controls.Add(defaults);
            rewardBar.Controls.Add(new Label { AutoSize = true, Padding = new Padding(4), Text = "Keep reward IDs unchanged after release. Delete a row to remove a reward." });
            rewardPage.Controls.Add(rewardBar);

            var footer = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 44 };
            var reload = new Button { Text = "Reload", AutoSize = true };
            reload.Click += (s, e) => LoadSettings();
            save.Click += (s, e) => SaveSettings();
            footer.Controls.AddRange(new Control[] { save, reload, status });
            Controls.Add(tabs);
            Controls.Add(footer);
            LoadSettings();
        }

        private sealed record ItemChoice(int Index, string Name);

        private static NumericUpDown Number(int min, int max) =>
            new NumericUpDown { Minimum = min, Maximum = max, Width = 135 };

        private static DataGridView Grid(bool editableRows) => new DataGridView
        {
            Dock = DockStyle.Fill, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            AllowUserToAddRows = editableRows, AllowUserToDeleteRows = editableRows,
            RowHeadersVisible = editableRows, EditMode = DataGridViewEditMode.EditOnEnter
        };

        private static void AddField(TableLayoutPanel panel, string name, Control input)
        {
            int row = panel.RowCount++;
            panel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            panel.Controls.Add(new Label { Text = name, AutoSize = true, Padding = new Padding(0, 5, 0, 5) }, 0, row);
            panel.Controls.Add(input, 1, row);
        }

        private static int IntCell(DataGridViewRow row, int column) =>
            int.Parse(Convert.ToString(row.Cells[column].Value, CultureInfo.InvariantCulture), CultureInfo.InvariantCulture);

        private static string TextCell(DataGridViewRow row, int column) =>
            Convert.ToString(row.Cells[column].Value, CultureInfo.InvariantCulture)?.Trim() ?? "";

        private void LoadRewards(IEnumerable<CodexReward> definitions)
        {
            rewards.Rows.Clear();
            foreach (var r in definitions)
            {
                var column = (DataGridViewComboBoxColumn)rewards.Columns["Item"];
                var choices = (List<ItemChoice>)column.DataSource;
                if (!choices.Any(x => x.Index == r.ItemIndex))
                {
                    choices.Add(new ItemChoice(r.ItemIndex, $"Missing item #{r.ItemIndex}"));
                    column.DataSource = null;
                    column.DataSource = choices;
                    column.DisplayMember = nameof(ItemChoice.Name);
                    column.ValueMember = nameof(ItemChoice.Index);
                }
                rewards.Rows.Add(r.Id, r.Name, r.Requirement, r.Target, r.Points, r.Title, r.ItemIndex, r.ItemCount);
            }
        }

        private void LoadSettings()
        {
            int[] amounts = { Config.CodexRegionReward25, Config.CodexRegionReward50, Config.CodexRegionReward75, Config.CodexRegionReward100 };
            for (int i = 0; i < region.Length; i++) region[i].Value = Math.Clamp(amounts[i], 0, int.MaxValue);
            resetHours.Value = Math.Clamp(Config.CodexSkillResetHours, 0, 8760);
            refreshSeconds.Value = Math.Clamp(Config.CodexRankingRefreshSeconds, 60, 3600);
            itemReset.Checked = Config.CodexItemResetEnabled;
            ranking.Checked = Config.CodexRankingEnabled;
            skills.Rows.Clear();
            bool invalid = false;
            foreach (var node in MonsterCodexSkillTree.Nodes)
            {
                bool valid = MonsterCodexSkillTree.TryParse(node.Settings, out var settings);
                invalid |= !valid;
                skills.Rows.Add(node.Id, valid ? (object)settings.MaximumRank : "",
                    valid ? (object)settings.BaseCost : "", valid ? (object)settings.BonusPerRank : "",
                    node.Requires == null ? "-" : $"{node.Requires} rank {node.RequiredRank}");
            }
            if (MonsterCodexRewards.TryGetDefinitions(Config.CodexRewardDefinitions, out var definitions))
                LoadRewards(definitions);
            else { rewards.Rows.Clear(); invalid = true; }
            status.Text = invalid ? "Invalid saved configuration; correct before saving." : "Settings loaded. Stop the server before saving.";
        }

        private void SaveSettings()
        {
            if (SEnvir.Started || SEnvir.EnvirThread != null)
            {
                MessageBox.Show(this, "Stop the game server before changing Codex configuration.", Text);
                return;
            }

            try
            {
                if (!skills.EndEdit() || !rewards.EndEdit()) throw new InvalidOperationException("Finish editing all cells.");
                var values = new Dictionary<string, object>
                {
                    [nameof(Config.CodexRegionReward25)] = (int)region[0].Value,
                    [nameof(Config.CodexRegionReward50)] = (int)region[1].Value,
                    [nameof(Config.CodexRegionReward75)] = (int)region[2].Value,
                    [nameof(Config.CodexRegionReward100)] = (int)region[3].Value,
                    [nameof(Config.CodexSkillResetHours)] = (int)resetHours.Value,
                    [nameof(Config.CodexRankingRefreshSeconds)] = (int)refreshSeconds.Value,
                    [nameof(Config.CodexItemResetEnabled)] = itemReset.Checked,
                    [nameof(Config.CodexRankingEnabled)] = ranking.Checked
                };

                for (int i = 0; i < SkillProperties.Length; i++)
                {
                    var row = skills.Rows[i];
                    if (TextCell(row, 0) != MonsterCodexSkillTree.Nodes[i].Id)
                        throw new InvalidOperationException("Unexpected skill row.");
                    string setting = $"{IntCell(row, 1)}:{IntCell(row, 2)}:{IntCell(row, 3)}";
                    if (!MonsterCodexSkillTree.TryParse(setting, out _))
                        throw new InvalidOperationException($"Invalid skill: {TextCell(row, 0)}");
                    values.Add(SkillProperties[i], setting);
                }

                var definitions = new List<CodexReward>();
                var items = SMain.Session.GetCollection<ItemInfo>().Binding;
                var currencies = SMain.Session.GetCollection<CurrencyInfo>().Binding;
                foreach (DataGridViewRow row in rewards.Rows)
                {
                    if (row.IsNewRow) continue;
                    int itemIndex = row.Cells[6].Value == null ? 0 : IntCell(row, 6);
                    int count = string.IsNullOrWhiteSpace(TextCell(row, 7)) ? 0 : IntCell(row, 7);
                    if (itemIndex > 0)
                    {
                        var info = items.FirstOrDefault(x => x.Index == itemIndex);
                        if (info == null || count <= 0 || count > info.StackSize ||
                            info.ItemEffect == ItemEffect.Experience || currencies.Any(x => x.DropItem == info))
                            throw new InvalidOperationException($"Invalid reward item or stack size: {TextCell(row, 0)}");
                    }
                    definitions.Add(new CodexReward(TextCell(row, 0), TextCell(row, 1), TextCell(row, 2),
                        IntCell(row, 3), IntCell(row, 4), TextCell(row, 5), itemIndex, count));
                }
                string json = JsonSerializer.Serialize(definitions);
                if (!MonsterCodexRewards.TryGetDefinitions(json, out _))
                    throw new InvalidOperationException("Invalid reward definitions. Check IDs, requirements, points and counts.");
                values.Add(nameof(Config.CodexRewardDefinitions), json);

                var old = values.Keys.ToDictionary(key => key, key => typeof(Config).GetProperty(key).GetValue(null));
                try
                {
                    foreach (var pair in values) typeof(Config).GetProperty(pair.Key).SetValue(null, pair.Value);
                    ConfigReader.Save(typeof(Config).Assembly);
                }
                catch
                {
                    foreach (var pair in old) typeof(Config).GetProperty(pair.Key).SetValue(null, pair.Value);
                    throw;
                }
                status.Text = "Saved to Server.ini. Start server to apply.";
            }
            catch (Exception ex)
            {
                status.Text = "Save failed.";
                MessageBox.Show(this, ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }
    }
}
