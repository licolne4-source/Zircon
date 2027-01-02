using Client.Controls;
using Client.Envir;
using Client.UserModels;
using Library;
using System;
using System.Drawing;
using C = Library.Network.ClientPackets;
using S = Library.Network.ServerPackets;

namespace Client.Scenes.Views
{
    public sealed class MasteryDialog : ProgressionPanel
    {
        private readonly DXLabel _overview, _daily, _status, _resetTimer;
        private readonly DXLabel[] _branches = new DXLabel[MasteryRules.BranchCount];
        private readonly DXButton[] _spend = new DXButton[MasteryRules.BranchCount];
        private readonly DXButton _reset;
        private S.ZirconMasteryState _state;
        private bool _opened;
        private int _requestId;

        private static readonly string[] BranchNames = { "Offensive", "Defensive", "Hunting", "Boss", "PvP" };
        private static readonly string[] Descriptions =
        {
            "Direct damage vs ordinary wild monsters",
            "Less incoming damage from wild monsters",
            "Character EXP from eligible monster rewards",
            "Direct damage vs natural bosses",
            "Direct damage vs players (world maps)"
        };

        public MasteryDialog()
        {
            TitleLabel.Text = "Mastery Specializations";
            SetClientSize(new Size(552, 387));
            DropShadow = true;
            _overview = LabelAt("Mastery points: --", 8, 6, 536, 22);
            _daily = LabelAt("Daily credits: --", 8, 30, 536, 20);
            for (int i = 0; i < MasteryRules.BranchCount; i++)
            {
                var branch = (MasteryBranch)i;
                int y = 55 + i * 44;
                _branches[i] = LabelAt(BranchNames[i] + "  0/5\n" + Descriptions[i], 8, y, 427, 40);
                _spend[i] = ButtonAt("+ Rank", 443, y + 7, 96, () => Spend(branch));
            }
            ButtonAt("Refresh", 8, 278, 100, () => Request(MasteryWindowAction.Inspect));
            _reset = ButtonAt("Reset build", 115, 278, 125, Reset);
            _resetTimer = LabelAt("Reset cooldown: --", 248, 280, 294, 20);
            _status = LabelAt("Earn credits by hunting after unlock. Use a safe zone to allocate points.", 8, 307, 536, 72);
            DisableActions();
        }

        private void DisableActions()
        {
            _reset.Enabled = false;
            foreach (DXButton button in _spend) button.Enabled = false;
        }

        public void ToggleWindow()
        {
            if (Visible) { Visible = false; return; }
            Visible = true;
            _opened = true;
            Request(MasteryWindowAction.Inspect);
        }

        public override void OnVisibleChanged(bool oldValue, bool newValue)
        {
            base.OnVisibleChanged(oldValue, newValue);
            if (newValue || !_opened) return;
            _opened = false;
            _state = null;
            DisableActions();
            CEnvir.Enqueue(new C.ZirconMasteryRequest { Action = MasteryWindowAction.Close, RequestId = ++_requestId });
        }

        private void Request(MasteryWindowAction action, MasteryBranch branch = MasteryBranch.Offensive, long token = 0)
        {
            if (!_opened || !Visible) return;
            _state = null;
            DisableActions();
            _status.Text = "Requesting... use Refresh if needed.";
            CEnvir.Enqueue(new C.ZirconMasteryRequest { Action = action, Branch = branch,
                Token = token, RequestId = ++_requestId });
        }

        public void ProcessState(S.ZirconMasteryState p)
        {
            if (!Visible || !_opened || p.RequestId != _requestId) return;
            _state = p;
            _overview.Text = p.Enabled ? "Available: " + p.Available + " | Earned: " + p.Earned + "/10 | " +
                "Mastery credits: " + p.Credits + "/" + p.Goal + (p.Active ? "" : " (inactive)") : "Mastery disabled";
            int next = p.CreditsPerPoint > 0 && p.Earned < MasteryRules.PointBudget ?
                Math.Max(0, (p.Earned + 1) * p.CreditsPerPoint - p.Credits) : 0;
            _daily.Text = "Today: " + p.TodayCredits + "/" + p.DailyCap + " (00:00 UTC) | " +
                (p.Earned == MasteryRules.PointBudget ? "All points earned" : "Next point: " + next + " credits");
            int[] rates = { p.OffensiveRate, p.DefensiveRate, p.HuntingRate, p.BossRate, p.PvPRate };
            for (int i = 0; i < MasteryRules.BranchCount; i++)
            {
                int rank = MasteryRules.Rank(p.Ranks, (MasteryBranch)i);
                string benefit = (i == (int)MasteryBranch.Defensive ? "-" : "+") + (rank * rates[i]) + "%";
                _branches[i].Text = BranchNames[i] + "  " + rank + "/5  |  " + benefit +
                    "  (" + rates[i] + "% per rank)\n" + Descriptions[i];
                _spend[i].Enabled = p.Enabled && p.CanChange && p.Token != 0 && rank < MasteryRules.MaxRank;
            }
            _resetTimer.Text = p.ResetSeconds > 0 ? "Reset: " +
                TimeSpan.FromSeconds(p.ResetSeconds).ToString(@"d\.hh\:mm\:ss") : "Reset available when allocated";
            _status.Text = p.Status ?? "";
            _reset.Enabled = p.Enabled && p.CanReset && p.Token != 0;
        }

        private void Spend(MasteryBranch branch)
        {
            var state = _state;
            if (state == null || !state.CanChange || state.Token == 0 ||
                MasteryRules.Rank(state.Ranks, branch) >= MasteryRules.MaxRank) return;
            Request(MasteryWindowAction.Spend, branch, state.Token);
        }

        private void Reset()
        {
            var state = _state;
            if (state == null || !state.CanReset || state.Token == 0) return;
            var box = new DXMessageBox("Reset all five branches? All earned points remain available.\nThe reset cooldown will start.",
                "Confirm Mastery reset", DXMessageBoxButtons.YesNo);
            box.YesButton.MouseClick += (o, e) =>
            {
                if (_state == state) Request(MasteryWindowAction.Reset, token: state.Token);
            };
        }
    }
}
