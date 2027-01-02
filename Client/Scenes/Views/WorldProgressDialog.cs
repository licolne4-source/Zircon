using Client.Controls;
using Client.Envir;
using Library;
using System;
using System.Drawing;
using C = Library.Network.ClientPackets;
using S = Library.Network.ServerPackets;

namespace Client.Scenes.Views
{
    public sealed class WorldProgressDialog : ProgressionPanel
    {
        private readonly DXLabel _header, _status;
        private readonly DXLabel[] _rows = new DXLabel[4];
        private readonly DXButton[] _claims = new DXButton[4];
        private S.ZirconWorldProgressState _state;
        private bool _opened;
        private int _requestId;
        private static readonly string[] Names = { "Vanguard", "Defender", "Champion", "Guardian" };

        public WorldProgressDialog()
        {
            TitleLabel.Text = "World Progress";
            SetClientSize(new Size(500, 324));
            DropShadow = true;
            _header = LabelAt("Community progress", 10, 8, 480, 72);
            for (int i = 0; i < 4; i++)
            {
                int bit = 1 << i, y = 82 + i * 44;
                _rows[i] = LabelAt("--", 10, y, 360, 42);
                _claims[i] = ButtonAt("Claim", 380, y + 6, 105, () => Claim(bit));
            }
            _status = LabelAt("Reset Monday 00:00 UTC.", 10, 260, 480, 40);
            ButtonAt("Refresh", 10, 300, 100, () => Request(WorldProgressAction.Inspect));
            DisableActions();
        }

        private void DisableActions()
        {
            foreach (var button in _claims) button.Enabled = false;
        }

        public void ToggleWindow()
        {
            if (Visible) { Visible = false; return; }
            Visible = true;
            _opened = true;
            Request(WorldProgressAction.Inspect);
        }

        public override void OnVisibleChanged(bool oldValue, bool newValue)
        {
            base.OnVisibleChanged(oldValue, newValue);
            if (newValue || !_opened) return;
            _opened = false;
            _state = null;
            DisableActions();
            CEnvir.Enqueue(new C.ZirconWorldProgressRequest { Action = WorldProgressAction.Close, RequestId = ++_requestId });
        }

        private void Request(WorldProgressAction action, long token = 0, int reward = 0)
        {
            if (!_opened || !Visible) return;
            _state = null;
            DisableActions();
            _status.Text = "Requesting... use Refresh if needed.";
            CEnvir.Enqueue(new C.ZirconWorldProgressRequest { Action = action, Token = token,
                Reward = reward, RequestId = ++_requestId });
        }

        public void ProcessState(S.ZirconWorldProgressState p)
        {
            if (!Visible || !_opened || p.RequestId != _requestId) return;
            _state = p;
            _status.Text = p.Status ?? "";
            if (!p.Enabled || p.Goal4 <= 0)
            {
                _header.Text = "World Progress unavailable.";
                foreach (var row in _rows) row.Text = "--";
                DisableActions();
                return;
            }
            _header.Text = "World: " + p.WorldTotal.ToString("N0") + " / " + p.Goal4.ToString("N0") +
                "\nYour account: " + p.WeekPoints + "/" + p.WeeklyCap + " this week | " + p.TodayPoints + "/" + p.DailyCap + " today" +
                "\nKill +1 | Boss +" + p.BossPoints + " | Level " + p.MinimumLevel + "+ | Reset " +
                TimeSpan.FromSeconds(Math.Max(0, p.SecondsToReset)).ToString(@"d\.hh\:mm\:ss");
            int[] goals = { p.Goal1, p.Goal2, p.Goal3, p.Goal4 };
            int[] personal = { p.Personal1, p.Personal2, p.Personal3, p.Personal4 };
            int[] gold = { p.Gold1, p.Gold2, p.Gold3, p.Gold4 };
            for (int i = 0; i < 4; i++)
            {
                int bit = 1 << i;
                bool claimed = (p.ClaimedMask & bit) != 0;
                string stage = claimed ? "Claimed" : p.WorldTotal < goals[i] ? "Locked" :
                    p.WeekPoints < personal[i] ? "Need contribution" : "Unlocked";
                _rows[i].Text = Names[i] + " - " + stage + " | World " + goals[i].ToString("N0") +
                    "\nYour goal: " + personal[i] + " | " + gold[i].ToString("N0") + " Gold";
                _claims[i].Label.Text = claimed ? "Claimed" : "Claim";
                _claims[i].Enabled = p.Token != 0 && (p.ClaimableMask & bit) != 0 && !claimed;
            }
        }

        private void Claim(int bit)
        {
            var quote = _state;
            if (quote == null || quote.Token == 0 || (quote.ClaimableMask & bit) == 0) return;
            Request(WorldProgressAction.Claim, quote.Token, bit);
        }
    }
}
