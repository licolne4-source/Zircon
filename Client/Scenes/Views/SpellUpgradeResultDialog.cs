using Client.Controls;
using Client.Envir;
using Client.Models;
using C = Library.Network.ClientPackets;
using Library;
using System;
using System.Drawing;

namespace Client.Scenes.Views
{
    public sealed class SpellUpgradeResultDialog : DXWindow
    {
        public override WindowType Type => WindowType.None;
        public override bool CustomSize => false;
        public override bool AutomaticVisibility => false;
        private readonly DateTime started;
        private readonly DXLabel headline;
        private readonly DXControl glow;
        private readonly Color accent;
        private DXButton nextButton;
        private readonly GameScene scene;

        public SpellUpgradeResultDialog(string spellName, int icon, bool success, int previousLevel, int level, int protection, int magicIndex)
        {
            scene = GameScene.Game;
            started = CEnvir.Now;
            accent = success ? Color.Gold : Color.OrangeRed;
            Size = new Size(380, 240);
            Movable = true;
            Sort = true;
            HasFooter = false;
            DropShadow = true;
            TitleLabel.Text = "Spell Upgrade Result";
            CloseButton.MouseClick += (_, _) => Dispose();
            glow = new DXControl { Parent = this, Location = new Point(16, 36), Size = new Size(348, 5), BackColour = accent, DrawTexture = true, IsControl = false };
            headline = AddLabel(16, 50, success ? "UPGRADE SUCCESSFUL!" : "UPGRADE FAILED", accent);
            if (icon >= 0)
                new DXImageControl { Parent = this, LibraryFile = LibraryFile.MagicIcon, Index = icon, Location = new Point(16, 82), IsControl = false };
            AddLabel(66, 82, spellName, Color.White);
            AddLabel(66, 106, $"Level {previousLevel} -> {level}", success ? Color.LimeGreen : Color.White);
            AddLabel(16, 142, $"Failure protection: {protection}", Color.Gold);
            AddLabel(16, 164, success ? "Your spell has been enhanced." : "Your spell level has been preserved.", Color.White);
            var ok = new DXButton { Parent = this, Location = new Point(level < 6 ? 204 : 110, 195), Size = new Size(160, 28), LabelStyle = ButtonLabelStyle.Gold, Label = { Text = "OK" } };
            ok.MouseClick += (_, _) => Dispose();
            if (level < 6)
            {
                nextButton = new DXButton { Parent = this, Location = new Point(16, 195), Size = new Size(180, 28), LabelStyle = ButtonLabelStyle.Gold, Label = { Text = success ? "Next Upgrade" : "Try Again" }, Enabled = CanRequest() };
                nextButton.MouseClick += (_, _) =>
                {
                    if (!CanRequest()) return;
                    Dispose();
                    CEnvir.Enqueue(new C.SpellUpgradeQuoteRequest { MagicIndex = magicIndex });
                };
            }
        }

        private bool CanRequest() => scene != null && GameScene.Game == scene && !scene.Observer && MapObject.User != null && scene.NPCID != 0 && CEnvir.Connection != null;

        public override void Process()
        {
            base.Process();
            if (IsDisposed || glow == null || headline == null) return;
            if (nextButton != null) nextButton.Enabled = CanRequest();
            double elapsed = Math.Max(0, (CEnvir.Now - started).TotalSeconds);
            double intensity = elapsed >= 1.5 ? 1 : 0.65 + 0.35 * Math.Cos(elapsed * Math.PI * 4);
            var colour = Color.FromArgb((int)(accent.R * intensity), (int)(accent.G * intensity), (int)(accent.B * intensity));
            if (glow.BackColour != colour) glow.BackColour = colour;
            if (headline.ForeColour != colour) headline.ForeColour = colour;
        }

        private DXLabel AddLabel(int x, int y, string text, Color colour)
        {
            return new DXLabel { Parent = this, Location = new Point(x, y), Text = text, ForeColour = colour };
        }
    }
}
