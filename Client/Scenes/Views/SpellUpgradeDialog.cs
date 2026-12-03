using Client.Controls;
using Client.Envir;
using Client.Models;
using Library;
using System;
using System.Drawing;
using System.Collections.Generic;
using C = Library.Network.ClientPackets;
using S = Library.Network.ServerPackets;

namespace Client.Scenes.Views
{
    public sealed class SpellUpgradeDialog : DXWindow
    {
        public override WindowType Type => WindowType.None;
        public override bool CustomSize => false;
        public override bool AutomaticVisibility => false;

        public SpellUpgradeDialog(S.SpellUpgradeQuote quote, string spellName, int protection, List<string> materials)
        {
            var scene = GameScene.Game;
            var expires = CEnvir.Now.AddSeconds(30);
            bool submitted = false;
            Size = new Size(440, 300 + materials.Count * 24);
            Movable = true;
            Sort = true;
            HasFooter = false;
            DropShadow = true;
            TitleLabel.Text = "Spell Upgrade Master";
            CloseButton.MouseClick += (_, _) => Dispose();

            AddLabel(16, 40, spellName, Color.Gold);
            AddLabel(16, 66, $"Level {3 + quote.UpgradeLevel}  ->  Level {4 + quote.UpgradeLevel}", Color.LimeGreen);
            AddLabel(16, 94, $"Success chance: {quote.Chance}%", quote.Chance >= 60 ? Color.LimeGreen : Color.Orange);
            AddLabel(16, 120, $"Failure protection: {protection}", Color.Gold);
            AddLabel(16, 150, $"Gold: {quote.GoldCost:N0}", Color.Gold);
            int y = 176;
            foreach (string material in materials)
            {
                AddLabel(16, y, material, Color.White);
                y += 24;
            }
            AddLabel(16, y + 8, "Gold and materials are consumed even on failure.", Color.White);
            AddLabel(16, y + 30, "Spell level never decreases. Confirm within 30 seconds.", Color.White);

            var upgrade = new DXButton
            {
                Parent = this, Location = new Point(16, y + 60), Size = new Size(190, 28),
                LabelStyle = ButtonLabelStyle.Gold, Label = { Text = "Upgrade Spell" }
            };
            var cancel = new DXButton
            {
                Parent = this, Location = new Point(224, y + 60), Size = new Size(190, 28),
                LabelStyle = ButtonLabelStyle.Gold, Label = { Text = "Cancel" }
            };
            cancel.MouseClick += (_, _) => Dispose();
            upgrade.MouseClick += (_, _) =>
            {
                if (submitted) return;
                submitted = true;
                Dispose();
                if (GameScene.Game != scene || GameScene.Game == null ||
                    GameScene.Game.Observer || MapObject.User == null ||
                    GameScene.Game.NPCID == 0 || CEnvir.Connection == null || CEnvir.Now >= expires)
                {
                    DXMessageBox.Show("Upgrade confirmation expired. Request a new quote at the NPC.", "Spell Upgrade");
                    return;
                }
                CEnvir.Enqueue(new C.SpellUpgradeAttempt
                {
                    MagicIndex = quote.MagicIndex, ConfirmationToken = quote.ConfirmationToken
                });
            };
        }

        private void AddLabel(int x, int y, string text, Color colour)
        {
            new DXLabel { Parent = this, Location = new Point(x, y), Text = text, ForeColour = colour };
        }
    }
}
