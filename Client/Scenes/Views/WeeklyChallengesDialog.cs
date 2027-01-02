using Client.Controls;
using Client.Envir;
using Library;
using System;
using System.Drawing;
using C = Library.Network.ClientPackets;
using S = Library.Network.ServerPackets;

namespace Client.Scenes.Views
{
    public sealed class WeeklyChallengesDialog : ProgressionPanel
    {
        private readonly DXLabel _header, _status;
        private readonly DXLabel[] _rows = new DXLabel[4];
        private readonly DXButton[] _claims = new DXButton[4];
        private readonly DXButton _join;
        private S.ZirconWeeklyState _state;
        private int _requestId;
        private bool _opened;

        public WeeklyChallengesDialog()
        {
            TitleLabel.Text = "Weekly Challenges";
            SetClientSize(new Size(500, 300));
            DropShadow = true;
            _header = LabelAt("Weekly rotation", 10, 8, 480, 38);
            for (int i = 0; i < 4; i++)
            {
                int bit = 1 << i, y = 52 + i * 44;
                _rows[i] = LabelAt("--", 10, y, 360, 42);
                _claims[i] = ButtonAt("Claim", 380, y + 6, 105, () => Claim(bit));
            }
            _status = LabelAt("One character per account. Reset Monday 00:00 UTC.", 10, 230, 480, 38);
            _join = ButtonAt("Join week", 10, 272, 120, Join);
            ButtonAt("Refresh", 140, 272, 100, () => Request(WeeklyWindowAction.Inspect));
            DisableActions();
        }

        private void DisableActions()
        {
            _join.Enabled = false;
            foreach (var button in _claims) button.Enabled = false;
        }

        public void ToggleWindow()
        {
            if (Visible) { Visible = false; return; }
            Visible = true;
            _opened = true;
            Request(WeeklyWindowAction.Inspect);
        }

        public override void OnVisibleChanged(bool oldValue, bool newValue)
        {
            base.OnVisibleChanged(oldValue, newValue);
            if (newValue || !_opened) return;
            _opened = false;
            _state = null;
            DisableActions();
            CEnvir.Enqueue(new C.ZirconWeeklyRequest { Action = WeeklyWindowAction.Close, RequestId = ++_requestId });
        }

        private void Request(WeeklyWindowAction action, long token = 0, int reward = 0)
        {
            if (!_opened || !Visible) return;
            _state = null;
            DisableActions();
            _status.Text = "Requesting... use Refresh if needed.";
            CEnvir.Enqueue(new C.ZirconWeeklyRequest { Action = action, Token = token,
                Reward = reward, RequestId = ++_requestId });
        }

        public void ProcessState(S.ZirconWeeklyState p)
        {
            if (!Visible || !_opened || p.RequestId != _requestId) return;
            _state = p;
            var remaining = TimeSpan.FromSeconds(Math.Max(0, p.SecondsToReset));
            _header.Text = (string.IsNullOrEmpty(p.Profile) ? "Weekly rotation" : p.Profile + " | " +
                (p.Joined ? "Active" : "Available")) + " | Lvl " + p.MinimumLevel + "+\nReset in " +
                remaining.Days + "d " + remaining.Hours + "h " + remaining.Minutes + "m (Monday UTC)";
            _rows[0].Text = "Hunt: " + p.HuntProgress + "/" + p.HuntGoal + " normal monsters\n" + p.HuntGold.ToString("N0") + " Gold";
            _rows[1].Text = "Bosses: " + p.BossProgress + "/" + p.BossGoal + " world bosses\n" + p.BossGold.ToString("N0") + " Gold";
            _rows[2].Text = "Activity: " + p.DaysProgress + "/" + p.DaysGoal + " days (" + p.DailyProgress +
                "/" + p.DailyGoal + " today)\n" + p.DaysGold.ToString("N0") + " Gold";
            _rows[3].Text = "All 3 rewards claimed: completion bonus\n" + p.BonusGold.ToString("N0") + " Gold";
            _status.Text = p.Status ?? "";
            _join.Enabled = p.Enabled && p.CanJoin && p.Token != 0;
            for (int i = 0; i < 4; i++)
            {
                int bit = 1 << i;
                _claims[i].Label.Text = (p.ClaimedMask & bit) != 0 ? "Claimed" : "Claim";
                _claims[i].Enabled = p.Enabled && p.Token != 0 && (p.ClaimableMask & bit) != 0;
            }
        }

        private void Join()
        {
            var quote = _state;
            if (quote == null || !quote.CanJoin || quote.Token == 0) return;
            var box = new DXMessageBox("Join " + quote.Profile + "?\nOne character per account this week. No reroll.",
                "Confirm weekly challenges", DXMessageBoxButtons.YesNo);
            box.YesButton.MouseClick += (o, e) =>
            {
                if (_state == quote) Request(WeeklyWindowAction.Join, quote.Token);
            };
        }

        private void Claim(int bit)
        {
            if (_state != null && (_state.ClaimableMask & bit) != 0)
                Request(WeeklyWindowAction.Claim, _state.Token, bit);
        }
    }
}
