using System;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;
using Library;
using Server.Envir;

namespace Server.Views
{
    public sealed class TaoistPetManagerView : Form
    {
        private readonly DataGridView grid = new()
        {
            Dock = DockStyle.Fill, AllowUserToAddRows = false,
            AllowUserToDeleteRows = false, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
        };

        public TaoistPetManagerView()
        {
            Text = "Taoist Pet Manager";
            grid.Columns.Add("Setting", "Setting");
            grid.Columns.Add("Value", "Value");
            grid.Columns[0].ReadOnly = true;
            var toolbar = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 42 };
            var save = new Button { Text = "Save settings", AutoSize = true };
            var reload = new Button { Text = "Reload values", AutoSize = true };
            save.Click += (_, _) => SaveSettings();
            reload.Click += (_, _) => LoadSettings();
            toolbar.Controls.Add(save);
            toolbar.Controls.Add(reload);
            Controls.Add(grid);
            Controls.Add(toolbar);
            LoadSettings();
        }

        private void LoadSettings()
        {
            grid.Rows.Clear();
            foreach (var property in typeof(Config).GetProperties(BindingFlags.Public | BindingFlags.Static)
                .Where(x => x.Name.StartsWith("TaoistPet", StringComparison.Ordinal) && x.CanWrite))
            {
                int index = grid.Rows.Add(property.Name, property.GetValue(null));
                grid.Rows[index].Tag = property;
            }
        }

        private void SaveSettings()
        {
            if (!grid.EndEdit()) return;
            try
            {
                var changes = grid.Rows.Cast<DataGridViewRow>().Select(row =>
                {
                    var property = (PropertyInfo)row.Tag;
                    object value = Convert.ChangeType(row.Cells[1].Value, property.PropertyType);
                    if (value is int i && (i < 0 || (property.Name.EndsWith("Percent") && i > 1000)))
                        throw new ArgumentOutOfRangeException(property.Name);
                    if (value is long l && l < 0) throw new ArgumentOutOfRangeException(property.Name);
                    return (Property: property, Value: value, Previous: property.GetValue(null));
                }).ToArray();
                try
                {
                    foreach (var change in changes) change.Property.SetValue(null, change.Value);
                    ConfigReader.Save(typeof(Config).Assembly);
                }
                catch
                {
                    foreach (var change in changes) change.Property.SetValue(null, change.Previous);
                    throw;
                }
                MessageBox.Show("Settings saved. Restart the server before testing changes.", Text);
            }
            catch (Exception ex) { MessageBox.Show(ex.Message, Text); }
        }
    }
}
