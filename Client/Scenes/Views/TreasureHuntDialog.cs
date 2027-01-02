using Client.Controls;
using Client.Envir;
using Library;
using System;
using System.Drawing;
using C = Library.Network.ClientPackets;
using S = Library.Network.ServerPackets;

namespace Client.Scenes.Views
{
    public sealed class TreasureHuntDialog : ProgressionPanel
    {
        private readonly DXLabel _header, _route, _clue, _reward, _status;
        private readonly DXButton _start, _search, _claim;
        private S.ZirconTreasureState _state;
        private bool _opened;
        private int _requestId;

        public TreasureHuntDialog()
        {
            TitleLabel.Text = "Treasure Hunt";
            SetClientSize(new Size(500, 298));
            DropShadow = true;
            _header = LabelAt("Treasure Hunter", 10, 7, 480, 40);
            _route = LabelAt("No active route", 10, 48, 480, 38);
            _clue = LabelAt("Clue: --", 10, 90, 480, 76);
            _reward = LabelAt("Reward: --", 10, 170, 480, 32);
            _status = LabelAt("One route per account. Reset 00:00 UTC.", 10, 208, 480, 55);
            _start = ButtonAt("Start", 10, 270, 105, Start);
            _search = ButtonAt("Search", 125, 270, 105, () => Act(TreasureWindowAction.Search));
            _claim = ButtonAt("Claim", 240, 270, 105, () => Act(TreasureWindowAction.Claim));
            ButtonAt("Refresh", 355, 270, 130, () => Request(TreasureWindowAction.Inspect));
            DisableActions();
        }

        private void DisableActions() { _start.Enabled = _search.Enabled = _claim.Enabled = false; }

        public void ToggleWindow()
        {
            if (Visible) { Visible = false; return; }
            Visible = true;
            _opened = true;
            Request(TreasureWindowAction.Inspect);
        }

        public override void OnVisibleChanged(bool oldValue, bool newValue)
        {
            base.OnVisibleChanged(oldValue, newValue);
            if (newValue || !_opened) return;
            _opened = false;
            _state = null;
            DisableActions();
            CEnvir.Enqueue(new C.ZirconTreasureRequest { Action = TreasureWindowAction.Close, RequestId = ++_requestId });
        }

        private void Request(TreasureWindowAction action, long token = 0)
        {
            if (!_opened || !Visible) return;
            _state = null;
            DisableActions();
            _status.Text = "Requesting... use Refresh if needed.";
            CEnvir.Enqueue(new C.ZirconTreasureRequest { Action = action, Token = token, RequestId = ++_requestId });
        }

        public void ProcessState(S.ZirconTreasureState p)
        {
            if (!Visible || !_opened || p.RequestId != _requestId) return;
            _state = p;
            var remaining = TimeSpan.FromSeconds(Math.Max(0, p.SecondsToReset));
            _header.Text = "Hunter level " + p.Level + "/20 | " + (p.Level >= 20 ? "MAX" : (p.XP % 100) + "/100 Hunter XP") +
                "\nReset in " + (int)remaining.TotalHours + "h " + remaining.Minutes + "m UTC";
            _route.Text = string.IsNullOrEmpty(p.Rarity) ?
                "No active route | Best available: " + (string.IsNullOrEmpty(p.HighestRarity) ? "--" : p.HighestRarity) +
                "\nCharacter level required: " + p.MinimumLevel :
                p.Rarity + " treasure | Checkpoints: " + p.Stage + "/" + p.Goal + (p.Claimed ? " | Claimed" : "");
            _clue.Text = string.IsNullOrEmpty(p.Hint) ? "Clue: --" : "Map: " + p.MapName + "\nClue: " + p.Hint;
            _reward.Text = p.Goal > 0 ? "Reward: " + p.Gold.ToString("N0") + " Gold + " + p.RewardXP + " Hunter XP" : "Reward depends on rarity.";
            _status.Text = p.Status ?? "";
            _start.Enabled = p.Enabled && p.CanStart && p.Token != 0;
            _search.Enabled = p.Enabled && p.CanSearch && p.Token != 0;
            _claim.Enabled = p.Enabled && p.CanClaim && p.Token != 0;
        }

        private void Start()
        {
            var quote = _state;
            if (quote == null || !quote.CanStart || quote.Token == 0) return;
            var box = new DXMessageBox("Start today's random treasure route?\nOne per account, no reroll.",
                "Confirm treasure hunt", DXMessageBoxButtons.YesNo);
            box.YesButton.MouseClick += (o, e) =>
            {
                if (_state == quote) Request(TreasureWindowAction.Start, quote.Token);
            };
        }

        private void Act(TreasureWindowAction action)
        {
            var quote = _state;
            if (quote == null || quote.Token == 0 ||
                (action == TreasureWindowAction.Search && !quote.CanSearch) ||
                (action == TreasureWindowAction.Claim && !quote.CanClaim)) return;
            Request(action, quote.Token);
        }
    }
}
