using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using Library;
using Library.SystemModels;
using Server.Envir;

namespace Server.Views
{
    public sealed class RelicManagerView : Form
    {
        private readonly ListBox list = new ListBox { Dock = DockStyle.Fill };
        private readonly TextBox name = new TextBox { Width = 260 };
        private readonly ComboBox mirClass = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 260 };
        private readonly CheckBox enabled = new CheckBox { Text = "Enabled", AutoSize = true };
        private readonly NumericUpDown minLevel = Number(1, 100000, 1);
        private readonly NumericUpDown icon = Number(0, 100000, 0);
        private readonly NumericUpDown kill = Number(0, 1000000, 10);
        private readonly NumericUpDown boss = Number(0, 1000000, 100);
        private readonly NumericUpDown hp = Number(0, 10000, 15);
        private readonly NumericUpDown pve = Number(0, 3000, 30);
        private readonly NumericUpDown pvp = Number(0, 500, 6);
        private readonly NumericUpDown rate = Number(0, 10000, 100);
        private readonly NumericUpDown talentPve = Number(0, 3000, 50);
        private readonly NumericUpDown talentPvp = Number(0, 500, 10);
        private readonly NumericUpDown talentHp = Number(0, 10000, 50);
        private readonly NumericUpDown monsterUnlock = Number(0, 10000, 0);
        private readonly NumericUpDown bossUnlock = Number(0, 10000, 0);
        private readonly NumericUpDown masteryBoss = Number(0, 3000, 50);
        private readonly ComboBox[] evolutionItems = new ComboBox[5];
        private readonly NumericUpDown[] evolutionCounts = new NumericUpDown[5];
        private readonly NumericUpDown evolutionHp = Number(0, 10000, 100);
        private readonly NumericUpDown evolutionPve = Number(0, 3000, 50);
        private readonly NumericUpDown ability = Number(0, 600, 50);
        private readonly NumericUpDown abilityStage = Number(0, 5, 1);
        private readonly Label preview = new Label { AutoSize = true };
        private readonly Button save = new Button { Text = "Apply and Save", AutoSize = true };
        private readonly Button add = new Button { Text = "New Relic", AutoSize = true };
        private readonly Button defaults = new Button { Text = "Create missing class presets", AutoSize = true };
        private readonly Label status = new Label { AutoSize = true };
        private readonly System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer { Interval = 500 };
        private RelicInfo selected;
        private bool loading;
        private static bool Offline => SEnvir.EnvirThread == null && !SEnvir.Started;

        public RelicManagerView()
        {
            Text = "Ancient Relic Manager";
            Size = new Size(850, 620);
            var split = new SplitContainer { Dock = DockStyle.Fill, SplitterDistance = 250 };
            Controls.Add(split);
            split.Panel1.Controls.Add(list);
            var fields = new TableLayoutPanel { Dock = DockStyle.Fill, AutoScroll = true, ColumnCount = 2, Padding = new Padding(12) };
            fields.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 220));
            fields.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            split.Panel2.Controls.Add(fields);
            mirClass.DataSource = Enum.GetValues(typeof(MirClass));
            void Row(string caption, Control control)
            {
                int row = fields.RowCount++;
                fields.RowStyles.Add(new RowStyle(SizeType.AutoSize));
                fields.Controls.Add(new Label { Text = caption, AutoSize = true, Margin = new Padding(3, 8, 3, 5) }, 0, row);
                fields.Controls.Add(control, 1, row);
            }
            Row("Relic name", name); Row("Required class", mirClass); Row("Availability", enabled);
            Row("Minimum character level", minLevel); Row("Icon index", icon);
            Row("EXP per monster", kill); Row("EXP per boss", boss); Row("HP per relic level", hp);
            Row("PvE damage / level (0.01%)", pve); Row("PvP damage / level (0.01%)", pvp);
            Row("EXP rate (%)", rate);
            Row("Destruction PvE / rank (0.01%)", talentPve);
            Row("Destruction PvP / rank (0.01%)", talentPvp);
            Row("Protection HP / rank", talentHp);
            Row("Monster unlock (0.01%)", monsterUnlock);
            Row("Boss unlock (0.01%)", bossUnlock);
            Row("Mastery boss damage / rank (0.01%)", masteryBoss);
            var items = SMain.Session.GetCollection<ItemInfo>().Binding.OrderBy(x => x.ItemName).ToList();
            for (int i = 0; i < 5; i++)
            {
                evolutionItems[i] = new ComboBox { Width = 260, DropDownStyle = ComboBoxStyle.DropDownList };
                evolutionItems[i].Items.Add("(None)");
                foreach (var item in items) evolutionItems[i].Items.Add(item);
                evolutionItems[i].DisplayMember = nameof(ItemInfo.ItemName);
                evolutionItems[i].SelectedIndex = 0;
                evolutionCounts[i] = Number(0, 1000000, (i + 1) * 10);
                Row($"{(RelicStage)(i + 1)} material", evolutionItems[i]);
                Row("Required quantity", evolutionCounts[i]);
            }
            Row("Evolution HP / stage", evolutionHp);
            Row("Evolution PvE / stage (0.01%)", evolutionPve);
            Row("Class ability / rank (0.01%)", ability);
            Row("Class ability minimum stage (0-5)", abilityStage);
            Row("Divine preview (5+5 ranks)", preview);
            Row("Create", add); Row("Presets", defaults); Row("Save", save); Row("Status", status);
            list.SelectedIndexChanged += (_, _) => LoadSelection();
            add.Click += (_, _) => { if (!Offline) return; list.ClearSelected(); LoadSelection(); };
            save.Click += (_, _) => SaveSelected();
            defaults.Click += (_, _) => AddPresets();
            foreach (var n in new[] { hp, pve, pvp, talentHp, talentPve, talentPvp, evolutionHp, evolutionPve }) n.ValueChanged += (_, _) => UpdatePreview();
            timer.Tick += (_, _) => UpdateStatus();
            timer.Start();
            Disposed += (_, _) => timer.Dispose();
            Reload(null);
            UpdateStatus();
        }

        private static NumericUpDown Number(int min, int max, int value) =>
            new NumericUpDown { Minimum = min, Maximum = max, Value = value, Width = 150, ThousandsSeparator = true };

        private void UpdateStatus()
        {
            bool offline = Offline;
            save.Enabled = add.Enabled = defaults.Enabled = offline;
            status.Text = offline ? "Stopped: editing allowed." : "Stop server before applying changes.";
        }

        private void Reload(RelicInfo focus)
        {
            loading = true;
            list.DataSource = null;
            list.DisplayMember = nameof(RelicInfo.Name);
            list.DataSource = SMain.Session.GetCollection<RelicInfo>().Binding.OrderBy(x => x.Name).ToList();
            list.SelectedItem = focus;
            if (focus == null) list.ClearSelected();
            loading = false;
            LoadSelection();
        }

        private static void Put(NumericUpDown n, int value) => n.Value = Math.Clamp((decimal)value, n.Minimum, n.Maximum);

        private void LoadSelection()
        {
            if (loading) return;
            selected = list.SelectedItem as RelicInfo;
            name.Text = selected?.Name ?? "";
            mirClass.SelectedItem = selected?.Class ?? MirClass.Warrior;
            enabled.Checked = selected?.Enabled ?? false;
            Put(minLevel, selected?.MinimumCharacterLevel ?? 1);
            Put(icon, selected?.Icon ?? 0);
            Put(kill, selected?.ExperiencePerKill ?? 10);
            Put(boss, selected?.ExperiencePerBoss ?? 100);
            Put(hp, selected?.HpPerLevel ?? 15);
            Put(pve, selected?.PvEDamageBasisPointsPerLevel ?? 30);
            Put(pvp, selected?.PvPDamageBasisPointsPerLevel ?? 6);
            Put(rate, selected?.ExperienceRatePercent ?? 100);
            Put(talentPve, selected?.DestructionPvEBasisPoints ?? 50);
            Put(talentPvp, selected?.DestructionPvPBasisPoints ?? 10);
            Put(talentHp, selected?.ProtectionHpPerRank ?? 50);
            Put(monsterUnlock, selected?.MonsterUnlockBasisPoints ?? 0);
            Put(bossUnlock, selected?.BossUnlockBasisPoints ?? 0);
            Put(masteryBoss, selected?.MasteryBossBasisPointsPerRank ?? 50);
            Put(evolutionHp, selected?.EvolutionHpPerStage ?? 100);
            Put(evolutionPve, selected?.EvolutionPvEBasisPointsPerStage ?? 50);
            Put(ability, selected?.ClassAbilityBasisPointsPerRank ?? 50);
            Put(abilityStage, selected?.ClassAbilityMinimumStage ?? 1);
            for (int i = 0; i < 5; i++)
            {
                evolutionItems[i].SelectedItem = (object)selected?.GetEvolutionItem(i + 1) ?? "(None)";
                if (evolutionItems[i].SelectedIndex < 0) evolutionItems[i].SelectedIndex = 0;
                Put(evolutionCounts[i], selected?.GetEvolutionCount(i + 1) ?? (i + 1) * 10);
            }
            UpdatePreview();
        }

        private void UpdatePreview()
        {
            preview.Text = $"HP +{Math.Min(10000m, hp.Value * 50 + talentHp.Value * 5 + evolutionHp.Value * 5):N0} | PvE +{Math.Min(30m, pve.Value / 2 + talentPve.Value / 20 + evolutionPve.Value / 20):0.##}% | PvP +{Math.Min(5m, pvp.Value / 2 + talentPvp.Value / 20):0.##}%";
        }

        private void SaveSelected()
        {
            if (!Offline) return;
            var collection = SMain.Session.GetCollection<RelicInfo>();
            string title = name.Text.Trim();
            if (title.Length == 0 || title.Length > 80 || mirClass.SelectedItem is not MirClass required ||
                collection.Binding.Any(x => x != selected && string.Equals(x.Name, title, StringComparison.OrdinalIgnoreCase)))
            {
                MessageBox.Show("Enter a unique name (1-80 characters) and choose a class.");
                return;
            }
            if (selected != null && selected.Class != required)
            {
                MessageBox.Show("Class is immutable after creation. Create a new relic instead.");
                return;
            }
            for (int i = 0; i < 5; i++)
                if (evolutionCounts[i].Value > 0 && evolutionItems[i].SelectedItem is not ItemInfo)
                {
                    MessageBox.Show($"Choose material for {(RelicStage)(i + 1)} or set quantity to zero.");
                    return;
                }
            var relic = selected ?? collection.CreateNewObject();
            relic.Name = title; relic.Class = required; relic.Enabled = enabled.Checked;
            relic.MinimumCharacterLevel = (int)minLevel.Value; relic.Icon = (int)icon.Value;
            relic.ExperiencePerKill = (int)kill.Value; relic.ExperiencePerBoss = (int)boss.Value;
            relic.HpPerLevel = (int)hp.Value; relic.PvEDamageBasisPointsPerLevel = (int)pve.Value;
            relic.PvPDamageBasisPointsPerLevel = (int)pvp.Value;
            relic.ExperienceRatePercent = (int)rate.Value;
            relic.DestructionPvEBasisPoints = (int)talentPve.Value;
            relic.DestructionPvPBasisPoints = (int)talentPvp.Value;
            relic.ProtectionHpPerRank = (int)talentHp.Value;
            relic.MonsterUnlockBasisPoints = (int)monsterUnlock.Value;
            relic.BossUnlockBasisPoints = (int)bossUnlock.Value;
            relic.MasteryBossBasisPointsPerRank = (int)masteryBoss.Value;
            relic.EvolutionHpPerStage = (int)evolutionHp.Value;
            relic.EvolutionPvEBasisPointsPerStage = (int)evolutionPve.Value;
            relic.ClassAbilityBasisPointsPerRank = (int)ability.Value;
            relic.ClassAbilityMinimumStage = (int)abilityStage.Value;
            relic.EvolutionItem1 = evolutionItems[0].SelectedItem as ItemInfo;
            relic.EvolutionCount1 = (int)evolutionCounts[0].Value;
            relic.EvolutionItem2 = evolutionItems[1].SelectedItem as ItemInfo;
            relic.EvolutionCount2 = (int)evolutionCounts[1].Value;
            relic.EvolutionItem3 = evolutionItems[2].SelectedItem as ItemInfo;
            relic.EvolutionCount3 = (int)evolutionCounts[2].Value;
            relic.EvolutionItem4 = evolutionItems[3].SelectedItem as ItemInfo;
            relic.EvolutionCount4 = (int)evolutionCounts[3].Value;
            relic.EvolutionItem5 = evolutionItems[4].SelectedItem as ItemInfo;
            relic.EvolutionCount5 = (int)evolutionCounts[4].Value;
            SMain.Session.Save(true);
            Reload(relic);
            MessageBox.Show("Relic settings saved. They will be loaded when the server starts.");
        }

        private void AddPresets()
        {
            if (!Offline) return;
            var collection = SMain.Session.GetCollection<RelicInfo>();
            foreach (var pair in new[] { (MirClass.Warrior, "Heart of the Dragon"), (MirClass.Wizard, "Arcane Core"), (MirClass.Taoist, "Soul of Eternity"), (MirClass.Assassin, "Shadow Essence") })
            {
                if (collection.Binding.Any(x => string.Equals(x.Name, pair.Item2, StringComparison.OrdinalIgnoreCase))) continue;
                var relic = collection.CreateNewObject();
                relic.Class = pair.Item1; relic.Name = pair.Item2; relic.Enabled = false;
            }
            SMain.Session.Save(true);
            Reload(null);
        }
    }
}
