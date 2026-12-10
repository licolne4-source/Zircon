using Library;
using Library.SystemModels;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace Server.Views
{
    // Standard WinForms editor, intentionally independent of extra designer resources.
    public sealed class FortuneFountainView : Form
    {
        private readonly DataGridView _fountains;
        private readonly DataGridView _shop;

        public FortuneFountainView()
        {
            Text = "Fortune Fountain Configuration";
            Width = 1150;
            Height = 680;
            StartPosition = FormStartPosition.CenterParent;
            var tabs = new TabControl { Dock = DockStyle.Fill };
            var fTab = new TabPage("Fountains");
            var sTab = new TabPage("Fortune Shop");
            tabs.TabPages.Add(fTab);
            tabs.TabPages.Add(sTab);

            _fountains = Grid();
            _shop = Grid();

            var maps = SMain.Session.GetCollection<MapInfo>().Binding
                .Select(m => new Option<MapInfo>($"{m.Index}: {m.FileName} - {m.Description}", m)).ToList();
            var items = SMain.Session.GetCollection<ItemInfo>().Binding
                .Select(i => new Option<ItemInfo>($"{i.Index}: {i.ItemName}", i)).ToList();
            var npcs = SMain.Session.GetCollection<NPCInfo>().Binding
                .Select(n => new Option<NPCInfo>($"{n.Index}: {n.NPCName} - {n.RegionName}", n)).ToList();
            npcs.Insert(0, new Option<NPCInfo>("(command only)", null));
            maps.Insert(0, new Option<MapInfo>("(none)", null));
            items.Insert(0, new Option<ItemInfo>("(none)", null));

            AddText(_fountains, "Index", true);
            AddText(_fountains, "Name");
            AddBool(_fountains, "Enabled");
            AddCombo(_fountains, "Map", maps);
            AddCombo(_fountains, "FountainNPC", npcs);
            foreach (var name in new[] { "X", "Y", "Radius", "MinimumLevel", "DailyFreeAttempts", "DailyExtraAttempts" })
                AddText(_fountains, name);
            AddCombo(_fountains, "CoinItem", items);
            foreach (var name in new[] { "SweepMilliseconds", "TolerancePercent", "NormalPoints", "GoodPoints", "GreatPoints", "PerfectPoints" })
                AddText(_fountains, name);
            AddCombo(_fountains, "PerfectBonusItem", items);
            AddText(_fountains, "PerfectBonusCount");
            AddText(_fountains, "PerfectBonusChance");
            foreach (var name in new[] { "ComboEvery", "ComboBonusPoints", "DailyMissionTarget", "DailyMissionBonus" })
                AddText(_fountains, name);

            _fountains.DataSource = SMain.Session.GetCollection<FortuneFountainInfo>().Binding;
            fTab.Controls.Add(_fountains);

            AddText(_shop, "Index", true);
            AddBool(_shop, "Enabled");
            AddCombo(_shop, "Fountain", FountainOptions());
            AddCombo(_shop, "Item", items);
            AddText(_shop, "Count");
            AddText(_shop, "PointsCost");
            _shop.DataSource = SMain.Session.GetCollection<FortuneShopInfo>().Binding;
            sTab.Controls.Add(_shop);

            tabs.SelectedIndexChanged += (s, e) =>
            {
                if (tabs.SelectedTab == sTab)
                {
                    _fountains.EndEdit();
                    (BindingContext[_fountains.DataSource] as CurrencyManager)?.EndCurrentEdit();
                    ((DataGridViewComboBoxColumn)_shop.Columns["Fountain"]).DataSource = FountainOptions();
                }
            };

            var footer = new Panel { Dock = DockStyle.Bottom, Height = 58 };
            var help = new Label
            {
                Text = "Enable rows only after setting map, safe-zone coordinates and valid rewards. Edits are made directly in the system database.",
                Dock = DockStyle.Top, Height = 24,
            };
            var save = new Button { Text = "Validate & Save Database", Dock = DockStyle.Right, Width = 210, Height = 32 };
            save.Click += (s, e) => SaveDatabase();
            var titles = new Button { Text = "Create Default Titles", Dock = DockStyle.Right, Width = 190, Height = 32 };
            titles.Click += (s, e) => CreateDefaultTitles();
            footer.Controls.Add(titles);
            footer.Controls.Add(save);
            footer.Controls.Add(help);
            Controls.Add(tabs);
            Controls.Add(footer);
        }

        private sealed class Option<T> where T : class
        {
            public string Text { get; }
            public T Value { get; }
            public Option(string text, T value) { Text = text; Value = value; }
        }

        private List<Option<FortuneFountainInfo>> FountainOptions()
        {
            var result = SMain.Session.GetCollection<FortuneFountainInfo>().Binding
                .Select(f => new Option<FortuneFountainInfo>($"{f.Index}: {f.Name}", f)).ToList();
            result.Insert(0, new Option<FortuneFountainInfo>("(all fountains)", null));
            return result;
        }

        private static DataGridView Grid()
        {
            var grid = new DataGridView
            {
                Dock = DockStyle.Fill, AutoGenerateColumns = false, AllowUserToAddRows = true,
                AllowUserToDeleteRows = false, RowHeadersVisible = true,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.DisplayedCells,
                SelectionMode = DataGridViewSelectionMode.CellSelect,
            };
            grid.DataError += (s, e) =>
            {
                e.ThrowException = false;
                MessageBox.Show("Invalid value. Select an existing record or enter a number.", "Fortune Fountain");
            };
            return grid;
        }

        private static void AddText(DataGridView grid, string name, bool readOnly = false) =>
            grid.Columns.Add(new DataGridViewTextBoxColumn
            { Name = name, DataPropertyName = name, HeaderText = name, ReadOnly = readOnly });

        private static void AddBool(DataGridView grid, string name) =>
            grid.Columns.Add(new DataGridViewCheckBoxColumn
            { Name = name, DataPropertyName = name, HeaderText = name });

        private static void AddCombo<T>(DataGridView grid, string name, List<Option<T>> options) where T : class =>
            grid.Columns.Add(new DataGridViewComboBoxColumn
            {
                Name = name, DataPropertyName = name, HeaderText = name,
                DataSource = options, DisplayMember = "Text", ValueMember = "Value",
                DisplayStyle = DataGridViewComboBoxDisplayStyle.DropDownButton,
            });

        private static void CreateDefaultTitles()
        {
            var milestones = SMain.Session.GetCollection<MilestoneInfo>();
            var tasks = SMain.Session.GetCollection<MilestoneInfoTask>();
            int created = 0;

            void Add(string title, string description, MilestoneType type, int amount, MilestoneGrade grade)
            {
                if (milestones.Binding.Any(m => string.Equals(m.Title, title, StringComparison.OrdinalIgnoreCase))) return;
                var m = milestones.CreateNewObject();
                m.Title = title;
                m.Category = "Fortune Fountain";
                m.Grade = grade;
                m.Description = description;
                m.Task = description;
                m.RequiredClass = RequiredClass.All;
                m.ShowCount = true;

                var t = tasks.CreateNewObject();
                t.Milestone = m; // MirDB association updates m.Tasks automatically.
                t.Type = type;
                t.Amount = amount;
                t.Class = RequiredClass.None;
                created++;
            }

            Add("Coin Thrower", "Complete 10 fountain throws.", MilestoneType.FountainThrow, 10, MilestoneGrade.Low);
            Add("Fountain Adept", "Land 25 Good or better throws.", MilestoneType.FountainGood, 25, MilestoneGrade.Low);
            Add("Perfect Aim", "Land 10 Perfect throws.", MilestoneType.FountainPerfect, 10, MilestoneGrade.Medium);
            Add("Fortune Streak", "Reach a combo of 5 Good or better throws.", MilestoneType.FountainBestStreak, 5, MilestoneGrade.Medium);
            Add("Fortune Devotee", "Complete 7 daily fountain missions.", MilestoneType.FountainDailyMission, 7, MilestoneGrade.High);
            Add("Blessed by Fortune", "Earn 1,000 Fortune Points from fountain play.", MilestoneType.FountainPointsEarned, 1000, MilestoneGrade.High);

            MessageBox.Show($"Created {created} new titles. Existing titles were not changed. Click Validate & Save Database to save; edit rewards in Milestone Info.", "Fortune Fountain");
        }

        private void SaveDatabase()
        {
            if (!_fountains.EndEdit() || !_shop.EndEdit()) return;
            (BindingContext[_fountains.DataSource] as CurrencyManager)?.EndCurrentEdit();
            (BindingContext[_shop.DataSource] as CurrencyManager)?.EndCurrentEdit();
            var errors = new List<string>();
            foreach (var f in SMain.Session.GetCollection<FortuneFountainInfo>().Binding.Where(f => f.Enabled))
            {
                if (string.IsNullOrWhiteSpace(f.Name) || f.Map == null || f.X < 0 || f.Y < 0 ||
                    f.Radius < 1 || f.Radius > 15 || f.MinimumLevel < 1 ||
                    (f.FountainNPC != null && f.FountainNPC.Region?.Map != f.Map) ||
                    f.DailyFreeAttempts < 0 || f.DailyFreeAttempts > 100 ||
                    f.DailyExtraAttempts < 0 || f.DailyExtraAttempts > 100 ||
                    f.SweepMilliseconds < 1600 || f.SweepMilliseconds > 5000 ||
                    f.TolerancePercent < 50 || f.TolerancePercent > 150 ||
                    new[] { f.NormalPoints, f.GoodPoints, f.GreatPoints, f.PerfectPoints }.Any(p => p < 0 || p > 10000) ||
                    f.PerfectBonusChance < 0 || f.PerfectBonusChance > 100 ||
                    (f.ComboEvery != 0 && (f.ComboEvery < 2 || f.ComboEvery > 100)) ||
                    f.ComboBonusPoints < 0 || f.ComboBonusPoints > 10000 ||
                    f.DailyMissionTarget < 0 || f.DailyMissionTarget > 100 ||
                    f.DailyMissionBonus < 0 || f.DailyMissionBonus > 10000 ||
                    (f.PerfectBonusItem != null && (f.PerfectBonusCount < 1 || f.PerfectBonusCount > Math.Max(1, f.PerfectBonusItem.StackSize))))
                    errors.Add($"Fountain #{f.Index}: invalid configuration.");
            }
            var duplicateNpcs = SMain.Session.GetCollection<FortuneFountainInfo>().Binding
                .Where(f => f.Enabled && f.FountainNPC != null)
                .GroupBy(f => new { f.Map, f.FountainNPC }).Where(g => g.Count() > 1);
            foreach (var group in duplicateNpcs)
                errors.Add($"NPC {group.Key.FountainNPC.NPCName}: link it to only one enabled fountain on that map.");
            foreach (var row in SMain.Session.GetCollection<FortuneShopInfo>().Binding.Where(r => r.Enabled))
                if (row.Item == null || row.Count < 1 || row.Count > Math.Max(1, row.Item.StackSize) || row.PointsCost < 1)
                    errors.Add($"Shop #{row.Index}: invalid item, count or price.");
            if (errors.Count > 0)
            {
                MessageBox.Show(string.Join(Environment.NewLine, errors), "Fix these rows before saving");
                return;
            }
            SMain.Session.Save(true);
            MessageBox.Show("Saved. Start the server to use the new configuration.", "Fortune Fountain");
        }
    }
}
