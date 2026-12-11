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
        private readonly DataGridView _seasons;
        private readonly DataGridView _seasonRewards;
        private readonly DataGridView _talents;

        public FortuneFountainView()
        {
            Text = "Fortune Fountain Configuration";
            Width = 1150;
            Height = 680;
            StartPosition = FormStartPosition.CenterParent;
            var tabs = new TabControl { Dock = DockStyle.Fill };
            var fTab = new TabPage("Fountains");
            var sTab = new TabPage("Fortune Shop");
            var seasonsTab = new TabPage("Seasons (UTC)");
            var rewardsTab = new TabPage("Season Rewards");
            var talentsTab = new TabPage("Talents");
            tabs.TabPages.Add(fTab);
            tabs.TabPages.Add(sTab);
            tabs.TabPages.Add(seasonsTab);
            tabs.TabPages.Add(rewardsTab);
            tabs.TabPages.Add(talentsTab);

            _fountains = Grid();
            _shop = Grid();
            _seasons = Grid();
            _seasonRewards = Grid();
            _talents = Grid();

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
            foreach (var name in new[] { "X", "Y", "Radius", "MinimumLevel", "RequiredFortuneLevel", "DailyFreeAttempts", "DailyExtraAttempts" })
                AddText(_fountains, name);
            AddCombo(_fountains, "CoinItem", items);
            AddCombo(_fountains, "TalentResetItem", items);
            foreach (var name in new[] { "SweepMilliseconds", "TolerancePercent", "NormalPoints", "GoodPoints", "GreatPoints", "PerfectPoints" })
                AddText(_fountains, name);
            foreach (var name in new[] { "NormalXP", "GoodXP", "GreatXP", "PerfectXP" })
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
            AddText(_shop, "RequiredFortuneLevel");
            _shop.DataSource = SMain.Session.GetCollection<FortuneShopInfo>().Binding;
            sTab.Controls.Add(_shop);

            AddText(_seasons, "Index", true);
            AddText(_seasons, "Name");
            AddBool(_seasons, "Enabled");
            foreach (var name in new[] { "StartUtc", "EndUtc", "ClaimUntilUtc" })
            {
                AddText(_seasons, name);
                _seasons.Columns[name].DefaultCellStyle.Format = "yyyy-MM-dd HH:mm";
            }
            AddText(_seasons, "ScorePercent");
            _seasons.DataSource = SMain.Session.GetCollection<FortuneSeasonInfo>().Binding;
            seasonsTab.Controls.Add(_seasons);

            AddText(_seasonRewards, "Index", true);
            AddBool(_seasonRewards, "Enabled");
            AddCombo(_seasonRewards, "Season", SeasonOptions());
            AddText(_seasonRewards, "Name");
            AddText(_seasonRewards, "RequiredScore");
            AddText(_seasonRewards, "RequiredFortuneLevel");
            AddCombo(_seasonRewards, "Item", items);
            AddText(_seasonRewards, "ItemCount");
            AddText(_seasonRewards, "FortunePoints");
            _seasonRewards.DataSource = SMain.Session.GetCollection<FortuneSeasonRewardInfo>().Binding;
            rewardsTab.Controls.Add(_seasonRewards);

            AddText(_talents, "Index", true);
            AddText(_talents, "Name");
            AddBool(_talents, "Enabled");
            _talents.Columns.Add(new DataGridViewComboBoxColumn { Name = "Branch", HeaderText = "Branch", DataPropertyName = "Branch", DataSource = Enum.GetValues(typeof(FountainTalentBranch)) });
            _talents.Columns.Add(new DataGridViewComboBoxColumn { Name = "Effect", HeaderText = "Effect", DataPropertyName = "Effect", DataSource = Enum.GetValues(typeof(FountainTalentEffect)) });
            foreach (var name in new[] { "Order", "RequiredFortuneLevel", "MaxRank", "CostPerRank", "ValuePerRank" })
                AddText(_talents, name);
            AddCombo(_talents, "Prerequisite", TalentOptions());
            AddText(_talents, "PrerequisiteRank");
            _talents.DataSource = SMain.Session.GetCollection<FortuneTalentInfo>().Binding;
            talentsTab.Controls.Add(_talents);

            tabs.SelectedIndexChanged += (s, e) =>
            {
                if (tabs.SelectedTab == talentsTab)
                    ((DataGridViewComboBoxColumn)_talents.Columns["Prerequisite"]).DataSource = TalentOptions();
                else if (tabs.SelectedTab == sTab)
                {
                    _fountains.EndEdit();
                    (BindingContext[_fountains.DataSource] as CurrencyManager)?.EndCurrentEdit();
                    ((DataGridViewComboBoxColumn)_shop.Columns["Fountain"]).DataSource = FountainOptions();
                }
                else if (tabs.SelectedTab == rewardsTab)
                {
                    _seasons.EndEdit();
                    (BindingContext[_seasons.DataSource] as CurrencyManager)?.EndCurrentEdit();
                    ((DataGridViewComboBoxColumn)_seasonRewards.Columns["Season"]).DataSource = SeasonOptions();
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
            var seasonPreset = new Button { Text = "Create Example Season", Dock = DockStyle.Right, Width = 190, Height = 32 };
            seasonPreset.Click += (s, e) =>
            {
                CreateExampleSeason();
                ((DataGridViewComboBoxColumn)_seasonRewards.Columns["Season"]).DataSource = SeasonOptions();
            };
            var talentPreset = new Button { Text = "Create Default Talent Tree", Dock = DockStyle.Right, Width = 190, Height = 32 };
            talentPreset.Click += (s, e) =>
            {
                _talents.EndEdit();
                (BindingContext[_talents.DataSource] as CurrencyManager)?.EndCurrentEdit();
                CreateDefaultTalentTree();
                ((DataGridViewComboBoxColumn)_talents.Columns["Prerequisite"]).DataSource = TalentOptions();
            };
            footer.Controls.Add(talentPreset);
            footer.Controls.Add(seasonPreset);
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

        private static List<Option<FortuneSeasonInfo>> SeasonOptions()
        {
            var result = SMain.Session.GetCollection<FortuneSeasonInfo>().Binding
                .Select(s => new Option<FortuneSeasonInfo>($"{s.Index}: {s.Name}", s)).ToList();
            result.Insert(0, new Option<FortuneSeasonInfo>("(select a season)", null));
            return result;
        }

        private static List<Option<FortuneTalentInfo>> TalentOptions()
        {
            var result = SMain.Session.GetCollection<FortuneTalentInfo>().Binding
                .Select(t => new Option<FortuneTalentInfo>($"{t.Index}: {t.Name}", t)).ToList();
            result.Insert(0, new Option<FortuneTalentInfo>("(none)", null));
            return result;
        }

        private static void CreateDefaultTalentTree()
        {
            var collection = SMain.Session.GetCollection<FortuneTalentInfo>();
            int created = 0;
            FortuneTalentInfo Add(string name, FountainTalentBranch branch, FountainTalentEffect effect, int order, int level, int value, FortuneTalentInfo prerequisite = null)
            {
                var old = collection.Binding.FirstOrDefault(t => string.Equals(t.Name, name, StringComparison.OrdinalIgnoreCase));
                if (old != null) return old;
                var row = collection.CreateNewObject();
                row.Name = name;
                row.Enabled = true;
                row.Branch = branch;
                row.Effect = effect;
                row.Order = order;
                row.RequiredFortuneLevel = level;
                row.MaxRank = 5;
                row.CostPerRank = 1;
                row.ValuePerRank = value;
                row.Prerequisite = prerequisite;
                row.PrerequisiteRank = prerequisite == null ? 0 : 3;
                created++;
                return row;
            }
            var p = Add("Steady Hand", FountainTalentBranch.Precision, FountainTalentEffect.Tolerance, 1, 2, 3);
            p = Add("Patient Aim", FountainTalentBranch.Precision, FountainTalentEffect.SweepTime, 2, 10, 120, p);
            Add("Wind Reader", FountainTalentBranch.Precision, FountainTalentEffect.AngleForgiveness, 3, 20, 4, p);
            var r = Add("Lucky Pocket", FountainTalentBranch.Rewards, FountainTalentEffect.PointBonus, 1, 2, 10);
            r = Add("Treasure Sense", FountainTalentBranch.Rewards, FountainTalentEffect.PerfectBonusChance, 2, 10, 2, r);
            Add("Combo Master", FountainTalentBranch.Rewards, FountainTalentEffect.ComboBonus, 3, 20, 2, r);
            var g = Add("Fast Learner", FountainTalentBranch.Growth, FountainTalentEffect.XPBonus, 1, 2, 10);
            g = Add("Daily Devotion", FountainTalentBranch.Growth, FountainTalentEffect.DailyMissionBonus, 2, 10, 2, g);
            Add("Season Scholar", FountainTalentBranch.Growth, FountainTalentEffect.SeasonScoreBonus, 3, 20, 8, g);
            MessageBox.Show($"Created {created} talents. Existing rows were not changed. Validate and save the database.", "Fortune Fountain");
        }

        private static void CreateExampleSeason()
        {
            const string seasonName = "Example Fortune Season";
            var seasons = SMain.Session.GetCollection<FortuneSeasonInfo>();
            var rewards = SMain.Session.GetCollection<FortuneSeasonRewardInfo>();
            if (seasons.Binding.Any(s => string.Equals(s.Name, seasonName, StringComparison.OrdinalIgnoreCase)))
            {
                MessageBox.Show("The example season already exists. Existing data was not modified.", "Fortune Fountain");
                return;
            }

            var season = seasons.CreateNewObject();
            season.Name = seasonName;
            season.Enabled = false; // Must be explicitly enabled by an administrator.
            season.StartUtc = DateTime.UtcNow.Date.AddDays(1);
            season.EndUtc = season.StartUtc.AddDays(30);
            season.ClaimUntilUtc = season.EndUtc.AddDays(7);
            season.ScorePercent = 100;
            var tiers = new[]
            {
                (Name: "Bronze Blessing", Score: 100, Level: 1, Points: 25),
                (Name: "Silver Blessing", Score: 300, Level: 5, Points: 50),
                (Name: "Golden Blessing", Score: 600, Level: 10, Points: 100),
                (Name: "Mystic Blessing", Score: 1000, Level: 15, Points: 175),
                (Name: "Dragon Blessing", Score: 1800, Level: 20, Points: 250),
                (Name: "Celestial Blessing", Score: 3000, Level: 25, Points: 400),
            };
            foreach (var tier in tiers)
            {
                var reward = rewards.CreateNewObject();
                reward.Season = season;
                reward.Name = tier.Name;
                reward.Enabled = true;
                reward.RequiredScore = tier.Score;
                reward.RequiredFortuneLevel = tier.Level;
                reward.FortunePoints = tier.Points;
            }
            MessageBox.Show("Created a DISABLED example season with six point reward tiers. Review UTC dates, adjust rewards and enable explicitly, then save.", "Fortune Fountain");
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

            Add("Fortune Apprentice", "Reach Fortune Level 10.", MilestoneType.FountainLevelReached, 10, MilestoneGrade.Low);
            Add("Fortune Master", "Reach Fortune Level 25.", MilestoneType.FountainLevelReached, 25, MilestoneGrade.Medium);
            Add("Fortune Legend", "Reach Fortune Level 50.", MilestoneType.FountainLevelReached, 50, MilestoneGrade.High);
            Add("Season Collector", "Claim 5 Fortune Season rewards.", MilestoneType.FountainSeasonReward, 5, MilestoneGrade.High);

            MessageBox.Show($"Created {created} new titles. Existing titles were not changed. Click Validate & Save Database to save; edit rewards in Milestone Info.", "Fortune Fountain");
        }

        private void SaveDatabase()
        {
            foreach (var grid in new[] { _fountains, _shop, _seasons, _seasonRewards, _talents })
            {
                if (!grid.EndEdit()) return;
                (BindingContext[grid.DataSource] as CurrencyManager)?.EndCurrentEdit();
            }
            var errors = new List<string>();
            foreach (var f in SMain.Session.GetCollection<FortuneFountainInfo>().Binding.Where(f => f.Enabled))
            {
                if (string.IsNullOrWhiteSpace(f.Name) || f.Map == null || f.X < 0 || f.Y < 0 ||
                    f.Radius < 1 || f.Radius > 15 || f.MinimumLevel < 1 ||
                    f.RequiredFortuneLevel < 1 || f.RequiredFortuneLevel > FortuneFountainMath.MaximumFortuneLevel ||
                    new[] { f.NormalXP, f.GoodXP, f.GreatXP, f.PerfectXP }.Any(xp => xp < 0 || xp > 1000) ||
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
                if (row.Item == null || row.Count < 1 || row.Count > Math.Max(1, row.Item.StackSize) || row.PointsCost < 1 ||
                    row.RequiredFortuneLevel < 1 || row.RequiredFortuneLevel > FortuneFountainMath.MaximumFortuneLevel)
                    errors.Add($"Shop #{row.Index}: invalid item, count, level or price.");

            var activeSeasons = SMain.Session.GetCollection<FortuneSeasonInfo>().Binding.Where(s => s.Enabled).ToArray();
            foreach (var season in activeSeasons)
            {
                if (string.IsNullOrWhiteSpace(season.Name) ||
                    !FortuneFountainMath.ValidSeasonWindow(season.StartUtc, season.EndUtc, season.ClaimUntilUtc) ||
                    season.ScorePercent < 1 || season.ScorePercent > 500)
                    errors.Add($"Season #{season.Index}: invalid name, UTC dates or score percentage.");
            }
            for (int i = 0; i < activeSeasons.Length; i++)
                for (int j = i + 1; j < activeSeasons.Length; j++)
                    if (FortuneFountainMath.SeasonWindowsOverlap(activeSeasons[i].StartUtc, activeSeasons[i].ClaimUntilUtc,
                        activeSeasons[j].StartUtc, activeSeasons[j].ClaimUntilUtc))
                        errors.Add($"Season #{activeSeasons[i].Index} overlaps #{activeSeasons[j].Index}, including claim grace.");
            foreach (var reward in SMain.Session.GetCollection<FortuneSeasonRewardInfo>().Binding.Where(r => r.Enabled))
                if (reward.Season == null || string.IsNullOrWhiteSpace(reward.Name) || reward.RequiredScore < 1 ||
                    reward.RequiredScore > FortuneFountainMath.MaximumSeasonScore || reward.RequiredFortuneLevel < 1 ||
                    reward.RequiredFortuneLevel > FortuneFountainMath.MaximumFortuneLevel ||
                    reward.FortunePoints < 0 || reward.FortunePoints > 10000 ||
                    (reward.Item == null ? reward.FortunePoints == 0 :
                        reward.ItemCount < 1 || reward.ItemCount > Math.Max(1, reward.Item.StackSize)))
                    errors.Add($"Season reward #{reward.Index}: invalid season, score, level or reward.");
            foreach (var talent in SMain.Session.GetCollection<FortuneTalentInfo>().Binding.Where(t => t.Enabled))
            {
                if (!FortuneTalentInfo.ValidDefinition(talent))
                {
                    errors.Add($"Talent #{talent.Index}: invalid name, effect, rank, level, price or prerequisite.");
                    continue;
                }
                var visited = new HashSet<FortuneTalentInfo>();
                for (var node = talent; node != null; node = node.Prerequisite)
                {
                    if (!visited.Add(node) || !node.Enabled || !FortuneTalentInfo.ValidDefinition(node))
                    {
                        errors.Add($"Talent #{talent.Index}: cyclic, disabled or invalid prerequisite chain.");
                        break;
                    }
                }
            }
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
