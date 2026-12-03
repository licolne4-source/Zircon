using Server.Envir;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Windows.Forms;

namespace Server.Views
{
    public sealed class SpellUpgradeAnalyticsView : Form
    {
        private readonly DataGridView grid = new() { Dock = DockStyle.Fill, ReadOnly = true, AllowUserToAddRows = false, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.DisplayedCells };
        private readonly TextBox player = new() { Width = 140 };
        private readonly TextBox spell = new() { Width = 140 };
        private readonly Label summary = new() { AutoSize = true };
        private readonly List<SpellUpgradeAuditEntry> entries = new();
        private int skipped;

        public SpellUpgradeAnalyticsView()
        {
            Text = "Spell Upgrade Analytics";
            Width = 1100; Height = 650;
            var toolbar = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true };
            var refresh = new Button { Text = "Refresh", AutoSize = true };
            toolbar.Controls.AddRange(new Control[] { new Label { Text = "Player", AutoSize = true }, player, new Label { Text = "Spell", AutoSize = true }, spell, refresh, summary });
            Controls.Add(grid);
            Controls.Add(toolbar);
            player.TextChanged += (_, _) => Filter();
            spell.TextChanged += (_, _) => Filter();
            refresh.Click += (_, _) => Reload();
            Reload();
        }

        private void Reload()
        {
            try
            {
                var loaded = new List<SpellUpgradeAuditEntry>();
                int invalid = 0;
                if (File.Exists(SpellUpgradeAudit.FilePath))
                {
                    using var stream = new FileStream(SpellUpgradeAudit.FilePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
                    using var reader = new StreamReader(stream);
                    string line;
                    while ((line = reader.ReadLine()) != null)
                    {
                        try
                        {
                            var entry = JsonSerializer.Deserialize<SpellUpgradeAuditEntry>(line);
                            if (entry != null) loaded.Add(entry); else invalid++;
                        }
                        catch (JsonException) { invalid++; }
                    }
                }
                entries.Clear();
                entries.AddRange(loaded);
                skipped = invalid;
                Filter();
            }
            catch (Exception ex) { MessageBox.Show(ex.Message, Text); }
        }

        private void Filter()
        {
            var rows = entries.Where(x => (x.CharacterName ?? "").Contains(player.Text, StringComparison.OrdinalIgnoreCase) && (x.Spell ?? "").Contains(spell.Text, StringComparison.OrdinalIgnoreCase)).ToList();
            int successes = rows.Count(x => x.Success);
            decimal gold = rows.Sum(x => (decimal)x.Gold);
            summary.Text = $"Attempts: {rows.Count:N0} | Success: {(rows.Count == 0 ? 0 : 100.0 * successes / rows.Count):F1}% | Gold: {gold:N0} | Skipped lines: {skipped}";
            grid.DataSource = rows.OrderByDescending(x => x.Utc).Take(5000).ToList();
            if (rows.Count > 5000) summary.Text += " | Latest 5,000 shown";
        }
    }
}
