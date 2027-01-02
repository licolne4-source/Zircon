using Client.Controls;
using Client.Envir;
using Library;
using System;
using System.Drawing;
using C = Library.Network.ClientPackets;
using S = Library.Network.ServerPackets;

namespace Client.Scenes.Views
{
    public sealed class WorldEventDialog : ProgressionPanel
    {
        private readonly DXLabel _header, _progress, _tiers, _status;
        private readonly DXButton _claim;
        private S.ZirconWorldEventState _state;
        private int _requestId;
        private bool _opened;

        public WorldEventDialog()
        {
            TitleLabel.Text = "World Events";
            SetClientSize(new Size(500, 298));
            DropShadow = true;
            _header = LabelAt("World event schedule", 10, 8, 480, 66);
            _progress = LabelAt("--", 10, 77, 480, 64);
            _tiers = LabelAt("Reward tiers", 10, 145, 480, 62);
            _status = LabelAt("", 10, 209, 480, 56);
            _claim = ButtonAt("Claim reward", 10, 271, 140, Claim);
            ButtonAt("Refresh", 160, 271, 100, () => Request(WorldEventAction.Inspect));
            _claim.Enabled = false;
        }

        public void ToggleWindow()
        {
            if (Visible) { Visible = false; return; }
            Visible = true;
            _opened = true;
            Request(WorldEventAction.Inspect);
        }

        public override void OnVisibleChanged(bool oldValue, bool newValue)
        {
            base.OnVisibleChanged(oldValue, newValue);
            if (newValue || !_opened) return;
            _opened = false;
            _state = null;
            _claim.Enabled = false;
            CEnvir.Enqueue(new C.ZirconWorldEventRequest { Action = WorldEventAction.Close, RequestId = ++_requestId });
        }

        private void Request(WorldEventAction action, long token = 0)
        {
            if (!_opened || !Visible) return;
            _state = null;
            _claim.Enabled = false;
            _status.Text = "Requesting... use Refresh if needed.";
            CEnvir.Enqueue(new C.ZirconWorldEventRequest { Action = action, Token = token, RequestId = ++_requestId });
        }

        private static string TimeLeft(int seconds) => TimeSpan.FromSeconds(Math.Max(0, seconds)).ToString(@"d\.hh\:mm\:ss");

        public void ProcessState(S.ZirconWorldEventState p)
        {
            if (!Visible || !_opened || p.RequestId != _requestId) return;
            _state = p;
            _status.Text = p.Status ?? "";
            if (!p.Enabled || p.MinimumLevel <= 0)
            {
                _header.Text = "World Events unavailable.";
                _progress.Text = _tiers.Text = "--";
                _claim.Enabled = false;
                return;
            }
            _header.Text = (string.IsNullOrEmpty(p.Name) ? "No current event" : p.Name + " | " + p.Phase) +
                "\n" + p.Map + " / " + p.Region + "\nNext event in " + TimeLeft(p.SecondsToNext);
            _progress.Text = "Wave " + p.Wave + "/3: " + p.WaveKills + "/" + p.WaveGoal +
                " | World: " + p.TotalKills + "/" + p.TotalGoal +
                "\nRemaining: " + TimeLeft(p.SecondsRemaining) + " | Your account: " + p.Personal +
                "\nLevel " + p.MinimumLevel + "+ | Event monster level " + p.MonsterLevel + " (within 15 levels)";
            _tiers.Text = "Bronze " + p.Goal1 + " kills: " + p.Gold1.ToString("N0") + " Gold\nSilver " +
                p.Goal2 + " kills: " + p.Gold2.ToString("N0") + " Gold | Gold " + p.Goal3 +
                " kills: " + p.Gold3.ToString("N0") + " Gold\nYour best reward: " + p.Reward.ToString("N0") + " Gold";
            _claim.Label.Text = p.Claimed ? "Claimed" : "Claim reward";
            _claim.Enabled = p.Token != 0 && p.Phase == WorldEventPhase.Claim && !p.Claimed;
        }

        private void Claim()
        {
            if (_state == null || _state.Token == 0 || _state.Claimed) return;
            Request(WorldEventAction.Claim, _state.Token);
        }
    }
}
