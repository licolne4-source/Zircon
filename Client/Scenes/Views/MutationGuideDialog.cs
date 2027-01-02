using Client.Controls;
using Client.Envir;
using System.Drawing;
using C = Library.Network.ClientPackets;
using S = Library.Network.ServerPackets;

namespace Client.Scenes.Views
{
    public sealed class MutationGuideDialog : ProgressionPanel
    {
        private readonly DXLabel _header, _status;
        private readonly DXLabel[] _rows = new DXLabel[5];
        private int _requestId;
        private bool _opened;

        public MutationGuideDialog()
        {
            TitleLabel.Text = "Monster Mutations";
            SetClientSize(new Size(580, 420));
            DropShadow = true;
            _header = LabelAt("Mutation guide", 10, 8, 560, 44);
            string[] names = { "Vampiric", "Berserker", "Frozen", "Explosive", "Legendary" };
            Color[] colours = { Color.MediumPurple, Color.OrangeRed, Color.DeepSkyBlue, Color.Orange, Color.Gold };
            for (int i = 0; i < names.Length; i++)
            {
                var label = LabelAt(names[i], 10, 58 + i * 58, 105, 50);
                label.ForeColour = colours[i];
                _rows[i] = LabelAt("--", 119, 58 + i * 58, 449, 55);
            }
            _status = LabelAt("Mutations apply to natural configured spawns only.", 10, 353, 560, 41);
            ButtonAt("Refresh", 10, 395, 100, Refresh);
        }

        public void ToggleWindow()
        {
            if (Visible) { Visible = false; return; }
            Visible = true;
            _opened = true;
            Refresh();
        }

        public override void OnVisibleChanged(bool oldValue, bool newValue)
        {
            base.OnVisibleChanged(oldValue, newValue);
            if (!newValue) _opened = false;
        }

        private void Refresh()
        {
            if (!_opened || !Visible) return;
            _status.Text = "Requesting... use Refresh if needed.";
            CEnvir.Enqueue(new C.ZirconMutationGuideRequest { RequestId = ++_requestId });
        }

        public void ProcessState(S.ZirconMutationGuideState p)
        {
            if (!_opened || !Visible || p.RequestId != _requestId) return;
            _header.Text = p.Enabled ? "Chance per eligible spawn: " + (p.ChanceBasisPoints / 100M).ToString("0.##") +
                "% | Min monster level: " + p.MinimumMonsterLevel + "\n" + p.Rules + " configured pairs on " + p.Maps + " maps" :
                "Monster Mutations: disabled";
            string[] descriptions = { p.Vampiric, p.Berserker, p.Frozen, p.Explosive, p.Legendary };
            for (int i = 0; i < _rows.Length; i++) _rows[i].Text = p.Enabled ? descriptions[i] : "--";
            _status.Text = p.Status ?? "";
        }
    }
}
