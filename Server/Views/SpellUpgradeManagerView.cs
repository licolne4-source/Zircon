using Library;
using Server.Envir;
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Windows.Forms;

namespace Server.Views
{
    public sealed class SpellUpgradeManagerView : Form
    {
        private readonly DataGridView grid = new() { Dock = DockStyle.Fill, AllowUserToAddRows = false, AllowUserToDeleteRows = false, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill };
        private readonly CheckBox enabled = new() { Text = "Enabled", AutoSize = true };
        private readonly CheckBox infection = new() { Text = "Infection can kill", AutoSize = true };

        public SpellUpgradeManagerView()
        {
            Text = "Spell Upgrade Manager";
            Width = 850; Height = 700;
            var toolbar = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true };
            var save = new Button { Text = "Save settings (server stopped)", AutoSize = true };
            var reload = new Button { Text = "Reload values", AutoSize = true };
            toolbar.Controls.AddRange(new Control[] { enabled, infection, save, reload });
            grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Setting", ReadOnly = true });
            grid.Columns.Add("Value", "Value");
            Controls.Add(grid);
            Controls.Add(toolbar);
            foreach (string key in new[] {
                "NPCPageIndex", "ArcaneCrystalIndex", "MysticEssenceIndex", "AncientScrollIndex",
                "Chance34", "Chance45", "Chance56", "Gold34", "Gold45", "Gold56",
                "ArcaneCrystal34", "ArcaneCrystal45", "ArcaneCrystal56", "MysticEssence45", "MysticEssence56", "AncientScroll56",
                "ProtectionFailuresPerBonus", "ProtectionChanceBonus",
                "PvELevel1", "PvELevel2", "PvELevel3", "PvPLevel1", "PvPLevel2", "PvPLevel3" })
            {
                var property = typeof(Config).GetProperty("SpellUpgrade" + key);
                int row = grid.Rows.Add(key, property.GetValue(null));
                grid.Rows[row].Tag = property;
            }
            Reload();
            reload.Click += (_, _) => Reload();
            save.Click += (_, _) => Save();
        }

        private void Reload()
        {
            grid.CancelEdit();
            enabled.Checked = Config.SpellUpgradeEnabled;
            infection.Checked = Config.SpellUpgradeInfectionCanKill;
            foreach (DataGridViewRow row in grid.Rows)
                row.Cells[1].Value = ((PropertyInfo)row.Tag).GetValue(null);
        }

        private void Save()
        {
            if (!grid.EndEdit()) return;
            try
            {
                var values = new Dictionary<PropertyInfo, object>();
                var old = new Dictionary<PropertyInfo, object>();
                var numbers = new Dictionary<string, long>();
                foreach (DataGridViewRow row in grid.Rows)
                {
                    var p = (PropertyInfo)row.Tag;
                    string key = Convert.ToString(row.Cells[0].Value);
                    if (!long.TryParse(Convert.ToString(row.Cells[1].Value), out long n) || n < 0 ||
                        (p.PropertyType == typeof(int) && n > int.MaxValue) ||
                        ((key.StartsWith("Chance") || key == "ProtectionChanceBonus") && n > 100))
                        throw new InvalidOperationException("Invalid value: " + key);
                    numbers[key] = n;
                    values[p] = p.PropertyType == typeof(long) ? (object)n : (int)n;
                    old[p] = p.GetValue(null);
                }
                if (enabled.Checked && (numbers["NPCPageIndex"] == 0 ||
                    (numbers["ArcaneCrystalIndex"] == 0 && (numbers["ArcaneCrystal34"] > 0 || numbers["ArcaneCrystal45"] > 0 || numbers["ArcaneCrystal56"] > 0)) ||
                    (numbers["MysticEssenceIndex"] == 0 && (numbers["MysticEssence45"] > 0 || numbers["MysticEssence56"] > 0)) ||
                    (numbers["AncientScrollIndex"] == 0 && numbers["AncientScroll56"] > 0)))
                    throw new InvalidOperationException("Configure the NPC page and all required material indices before enabling.");
                if (MessageBox.Show("Confirm the game server is stopped before saving. Continue?", Text, MessageBoxButtons.YesNo) != DialogResult.Yes) return;
                bool oldEnabled = Config.SpellUpgradeEnabled, oldInfection = Config.SpellUpgradeInfectionCanKill;
                try
                {
                    foreach (var pair in values) pair.Key.SetValue(null, pair.Value);
                    Config.SpellUpgradeEnabled = enabled.Checked;
                    Config.SpellUpgradeInfectionCanKill = infection.Checked;
                    ConfigReader.Save(typeof(Config).Assembly);
                }
                catch
                {
                    foreach (var pair in old) pair.Key.SetValue(null, pair.Value);
                    Config.SpellUpgradeEnabled = oldEnabled;
                    Config.SpellUpgradeInfectionCanKill = oldInfection;
                    throw;
                }
                MessageBox.Show("Spell upgrade settings saved.", Text);
            }
            catch (Exception ex) { MessageBox.Show(ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Error); }
        }
    }
}
