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

        private DateTime expires;
        private DXLabel countdown;
        private DXButton upgradeButton;
        private bool hasResources;

        public SpellUpgradeDialog(S.SpellUpgradeQuote quote, string spellName, int protection, List<string> materials, int spellIcon, List<int> materialIcons)
        {
            var scene = GameScene.Game;
            expires = CEnvir.Now.AddSeconds(30);
            bool submitted = false;
            hasResources = quote.AvailableGold >= quote.GoldCost && quote.AvailableMaterials != null && quote.MaterialCounts != null && quote.AvailableMaterials.Count == quote.MaterialCounts.Count;
            if (hasResources)
                for (int i = 0; i < quote.MaterialCounts.Count; i++)
                    if (quote.AvailableMaterials[i] < quote.MaterialCounts[i]) hasResources = false;
            Size = new Size(440, 396 + materials.Count * 40);
            Movable = true;
            Sort = true;
            HasFooter = false;
            DropShadow = true;
            TitleLabel.Text = "Spell Upgrade Master";
            CloseButton.MouseClick += (_, _) => Dispose();

            AddIcon(16, 40, LibraryFile.MagicIcon, spellIcon);
            AddLabel(66, 40, spellName, Color.Gold);
            AddLabel(66, 66, $"Level {3 + quote.UpgradeLevel}  ->  Level {4 + quote.UpgradeLevel}", Color.LimeGreen);
            AddLabel(16, 94, $"Success chance: {quote.Chance}%", quote.Chance >= 60 ? Color.LimeGreen : Color.Orange);
            AddBar(16, 115, 400, quote.Chance);
            int interval = quote.ProtectionFailuresPerBonus;
            bool pityEnabled = interval > 0 && quote.ProtectionChanceBonus > 0;
            int progress = pityEnabled ? Math.Max(0, protection) % interval : 0;
            AddLabel(16, 136, pityEnabled ? $"Protection: {protection} | Next +{quote.ProtectionChanceBonus}% in {interval - progress} failures" : "Failure protection bonus disabled", Color.Gold);
            if (pityEnabled) AddBar(16, 156, 400, (int)(100L * progress / interval));
            AddLabel(16, 178, $"PvE damage bonus: +{quote.CurrentPvEBonus}% -> +{quote.NextPvEBonus}%", Color.LimeGreen);
            AddLabel(16, 202, $"PvP damage bonus: +{quote.CurrentPvPBonus}% -> +{quote.NextPvPBonus}%", Color.LightSkyBlue);
            AddLabel(16, 232, $"Gold: {quote.AvailableGold:N0} / {quote.GoldCost:N0}", quote.AvailableGold >= quote.GoldCost ? Color.LimeGreen : Color.OrangeRed);
            int y = 258;
            for (int i = 0; i < materials.Count; i++)
            {
                bool enough = quote.AvailableMaterials != null && i < quote.AvailableMaterials.Count && i < quote.MaterialCounts.Count && quote.AvailableMaterials[i] >= quote.MaterialCounts[i];
                if (i < materialIcons.Count) AddIcon(16, y, LibraryFile.StoreItem, materialIcons[i]);
                AddLabel(66, y + 8, materials[i], enough ? Color.LimeGreen : Color.OrangeRed);
                y += 40;
            }
            AddLabel(16, y + 8, "Gold and materials are consumed even on failure.", Color.White);
            AddLabel(16, y + 30, "Spell level never decreases.", Color.White);
            countdown = AddLabel(16, y + 52, "Confirmation expires in 30s", Color.Gold);

            var upgrade = upgradeButton = new DXButton
            {
                Parent = this, Location = new Point(16, y + 80), Size = new Size(190, 28),
                LabelStyle = ButtonLabelStyle.Gold, Enabled = hasResources, Label = { Text = hasResources ? "Upgrade Spell" : "Missing resources" }
            };
            var cancel = new DXButton
            {
                Parent = this, Location = new Point(224, y + 80), Size = new Size(190, 28),
                LabelStyle = ButtonLabelStyle.Gold, Label = { Text = "Cancel" }
            };
            cancel.MouseClick += (_, _) => Dispose();
            upgrade.MouseClick += (_, _) =>
            {
                if (submitted || !hasResources) return;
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

        public override void Process()
        {
            base.Process();
            if (IsDisposed || countdown == null || upgradeButton == null) return;
            int seconds = (int)Math.Max(0, Math.Ceiling((expires - CEnvir.Now).TotalSeconds));
            countdown.Text = seconds == 0 ? "Confirmation expired. Request a new quote." : $"Confirmation expires in {seconds}s";
            countdown.ForeColour = seconds <= 5 ? Color.OrangeRed : Color.Gold;
            upgradeButton.Enabled = hasResources && seconds > 0 && GameScene.Game != null && !GameScene.Game.Observer && GameScene.Game.NPCID != 0 && CEnvir.Connection != null;
        }

        private void AddBar(int x, int y, int width, int chance)
        {
            var background = new DXControl { Parent = this, Location = new Point(x, y), Size = new Size(width, 8), BackColour = Color.FromArgb(65, 55, 40), DrawTexture = true, IsControl = false };
            int fill = width * Math.Clamp(chance, 0, 100) / 100;
            if (fill > 0)
                new DXControl { Parent = background, Location = Point.Empty, Size = new Size(fill, 8), BackColour = chance >= 60 ? Color.ForestGreen : Color.DarkOrange, DrawTexture = true, IsControl = false };
        }

        private void AddIcon(int x, int y, LibraryFile library, int index)
        {
            if (index < 0) return;
            new DXImageControl { Parent = this, LibraryFile = library, Index = index, Location = new Point(x, y), IsControl = false };
        }

        private DXLabel AddLabel(int x, int y, string text, Color colour)
        {
            return new DXLabel { Parent = this, Location = new Point(x, y), Text = text, ForeColour = colour };
        }
    }
}
