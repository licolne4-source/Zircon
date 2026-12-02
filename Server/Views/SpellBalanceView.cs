using Library;
using Library.SystemModels;
using Server.Envir;
using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Text.Json;
using System.Windows.Forms;

namespace Server.Views
{
    public sealed class SpellBalanceView : Form
    {
        private readonly DataGridView grid = new() { Dock = DockStyle.Fill, AllowUserToAddRows = false, AllowUserToDeleteRows = false, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill };
        private readonly TextBox search = new() { Width = 180 };
        private readonly ComboBox classes = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 130 };
        private readonly CheckBox enabled = new() { Text = "Enabled", AutoSize = true };
        private readonly string[] keys = { "PvE %", "PvP %", "vs Warrior", "vs Wizard", "vs Taoist", "vs Assassin" };
        public SpellBalanceView()
        {
            Text = "Spell Balance";
            var toolbar = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true };
            classes.Items.AddRange(new object[] { "All", "Warrior", "Wizard", "Taoist", "Assassin" });
            classes.SelectedIndex = 0;
            enabled.Checked = SpellDamageBalance.Enabled;
            toolbar.Controls.AddRange(new Control[] { enabled, new Label { Text = "Search", AutoSize = true }, search, classes });
            AddButton("Reset selected", () => Reset(false));
            AddButton("Reset all", () => Reset(true));
            AddButton("Save / Apply", Save);
            AddButton("Export", Export);
            AddButton("Import", Import);
            AddButton("Damage Preview", Preview);
            Controls.Add(grid);
            Controls.Add(toolbar);
            grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Spell", ReadOnly = true });
            grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Class", ReadOnly = true });
            foreach (string key in keys) grid.Columns.Add(key, key);
            var infos = SMain.Session.GetCollection<MagicInfo>().Binding.ToList();
            foreach (var spell in SpellDamageBalance.Spells)
            {
                var row = SpellDamageBalance.Get(spell);
                string cls = string.Join(", ", infos.Where(x => x.Magic == spell).Select(x => x.RequiredClass.ToString()).Distinct());
                int i = grid.Rows.Add(spell.ToString(), cls, row.PvEDamage, row.PvPDamage, row.PvPvsWarrior, row.PvPvsWizard, row.PvPvsTaoist, row.PvPvsAssassin);
                grid.Rows[i].Tag = spell;
            }
            search.TextChanged += (_, _) => Filter();
            classes.SelectedIndexChanged += (_, _) => Filter();
            grid.CellValidating += (_, e) =>
            {
                if (e.ColumnIndex >= 2 && (!int.TryParse(Convert.ToString(e.FormattedValue), out int n) || n < 0 || n > 1000))
                {
                    e.Cancel = true;
                    grid.Rows[e.RowIndex].ErrorText = "Enter an integer from 0 to 1000.";
                }
                else grid.Rows[e.RowIndex].ErrorText = "";
            };
            void AddButton(string label, Action action)
            {
                var button = new Button { Text = label, AutoSize = true };
                button.Click += (_, _) => action();
                toolbar.Controls.Add(button);
            }
        }

        private void Filter()
        {
            if (!grid.EndEdit()) return;
            grid.CurrentCell = null;
            foreach (DataGridViewRow row in grid.Rows)
            {
                string cls = Convert.ToString(row.Cells[1].Value) ?? "";
                row.Visible = (Convert.ToString(row.Cells[0].Value) ?? "").Contains(search.Text, StringComparison.OrdinalIgnoreCase)
                    && (classes.SelectedIndex == 0 || cls.Contains("All") || cls.Contains(classes.Text));
            }
        }

        private void Reset(bool all)
        {
            if (!grid.EndEdit()) return;
            if (all && MessageBox.Show("Reset every spell to 100%?", Text, MessageBoxButtons.YesNo) != DialogResult.Yes) return;
            foreach (DataGridViewRow row in grid.Rows)
                if (all || row.Selected || row.Cells.Cast<DataGridViewCell>().Any(c => c.Selected))
                    for (int i = 2; i < 8; i++) row.Cells[i].Value = 100;
        }

        private sealed record BalanceFile(bool Enabled, Dictionary<MagicType, SpellDamageSettings> Spells);

        private Dictionary<MagicType, SpellDamageSettings> ReadRows()
        {
            var rows = new Dictionary<MagicType, SpellDamageSettings>();
            foreach (DataGridViewRow row in grid.Rows)
            {
                int Read(int i) => int.Parse(Convert.ToString(row.Cells[i].Value));
                rows[(MagicType)row.Tag] = new(Read(2), Read(3), Read(4), Read(5), Read(6), Read(7));
            }
            return rows;
        }

        private void Export()
        {
            if (!grid.EndEdit()) return;
            try
            {
                using var dialog = new SaveFileDialog { Filter = "Balance JSON|*.json", FileName = "SpellBalance.json" };
                if (dialog.ShowDialog() != DialogResult.OK) return;
                File.WriteAllText(dialog.FileName, JsonSerializer.Serialize(new BalanceFile(enabled.Checked, ReadRows()), new JsonSerializerOptions { WriteIndented = true }));
            }
            catch (Exception ex) { MessageBox.Show(ex.Message, Text); }
        }

        private void Import()
        {
            if (!grid.EndEdit()) return;
            try
            {
                using var dialog = new OpenFileDialog { Filter = "Balance JSON|*.json" };
                if (dialog.ShowDialog() != DialogResult.OK) return;
                var file = JsonSerializer.Deserialize<BalanceFile>(File.ReadAllText(dialog.FileName));
                if (file?.Spells == null || file.Spells.Count != SpellDamageBalance.Spells.Length ||
                    SpellDamageBalance.Spells.Any(spell => !file.Spells.ContainsKey(spell)))
                    throw new InvalidDataException("Profile must contain every supported spell.");
                foreach (var row in file.Spells.Values)
                    if (row == null || new[] { row.PvEDamage, row.PvPDamage, row.PvPvsWarrior, row.PvPvsWizard, row.PvPvsTaoist, row.PvPvsAssassin }.Any(v => v < 0 || v > 1000))
                        throw new InvalidDataException("Invalid damage multiplier.");
                foreach (DataGridViewRow row in grid.Rows)
                {
                    var v = file.Spells[(MagicType)row.Tag];
                    int[] values = { v.PvEDamage, v.PvPDamage, v.PvPvsWarrior, v.PvPvsWizard, v.PvPvsTaoist, v.PvPvsAssassin };
                    for (int i = 0; i < values.Length; i++) row.Cells[i + 2].Value = values[i];
                }
                enabled.Checked = file.Enabled;
                MessageBox.Show("Profile imported. Use Save / Apply to activate.", Text);
            }
            catch (Exception ex) { MessageBox.Show(ex.Message, Text); }
        }

        private void Preview()
        {
            if (!grid.EndEdit() || grid.CurrentRow == null) return;
            try
            {
                var spell = (MagicType)grid.CurrentRow.Tag;
                var v = ReadRows()[spell];
                using var dialog = new Form { Text = spell + " damage preview", Width = 440, Height = 300, StartPosition = FormStartPosition.CenterParent };
                var input = new NumericUpDown { Minimum = 0, Maximum = int.MaxValue, Value = 10000, Dock = DockStyle.Top };
                var result = new Label { Dock = DockStyle.Fill };
                void RefreshPreview()
                {
                    long Damage(int general, int matchup = 100) => enabled.Checked ? Math.Min(int.MaxValue, (long)input.Value * general * matchup / 10000) : (long)input.Value;
                    result.Text = $"PvE: {Damage(v.PvEDamage):N0}\nPvP vs Warrior: {Damage(v.PvPDamage, v.PvPvsWarrior):N0}\nPvP vs Wizard: {Damage(v.PvPDamage, v.PvPvsWizard):N0}\nPvP vs Taoist: {Damage(v.PvPDamage, v.PvPvsTaoist):N0}\nPvP vs Assassin: {Damage(v.PvPDamage, v.PvPvsAssassin):N0}\nBalance only; excludes upgrades and defenses.";
                }
                input.ValueChanged += (_, _) => RefreshPreview();
                dialog.Controls.Add(result);
                dialog.Controls.Add(input);
                RefreshPreview();
                dialog.ShowDialog(this);
            }
            catch (Exception ex) { MessageBox.Show(ex.Message, Text); }
        }

        private void Save()
        {
            if (!grid.EndEdit()) return;
            try
            {
                var rows = new Dictionary<MagicType, SpellDamageSettings>();
                foreach (DataGridViewRow row in grid.Rows)
                {
                    int Read(int i) => int.Parse(Convert.ToString(row.Cells[i].Value));
                    rows[(MagicType)row.Tag] = new(Read(2), Read(3), Read(4), Read(5), Read(6), Read(7));
                }
                SpellDamageBalance.Save(enabled.Checked, rows);
                MessageBox.Show("Spell balance saved.", Text);
            }
            catch (Exception ex) { MessageBox.Show(ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Error); }
        }
    }
}
