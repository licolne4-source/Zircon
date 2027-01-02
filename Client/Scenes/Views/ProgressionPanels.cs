using Client.Controls;
using Client.Envir;
using Client.UserModels;
using Library;
using System;
using System.Drawing;
using System.Windows.Forms;
using C = Library.Network.ClientPackets;
using S = Library.Network.ServerPackets;

namespace Client.Scenes.Views
{
    public abstract class ProgressionPanel : DXWindow
    {
        public override WindowType Type => WindowType.None;
        public override bool CustomSize => false;
        public override bool AutomaticVisibility => false;

        protected DXLabel LabelAt(string text, int x, int y, int width, int height) => new DXLabel
        {
            Parent = this, Location = new Point(ClientArea.X + x, ClientArea.Y + y),
            AutoSize = false, Size = new Size(width, height), Text = text,
            DrawFormat = TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix,
            IsControl = false
        };

        protected DXButton ButtonAt(string text, int x, int y, int width, Action action)
        {
            var button = new DXButton
            {
                Parent = this, Location = new Point(ClientArea.X + x, ClientArea.Y + y),
                Size = new Size(width, SmallButtonHeight), ButtonType = ButtonType.SmallButton,
                Label = { Text = text }
            };
            button.MouseClick += (o, e) => action();
            return button;
        }
    }

    public sealed class HuntContractDialog : ProgressionPanel
    {
        private readonly DXLabel _target, _progress, _reward, _status;
        private readonly DXButton _accept, _claim;
        private S.ZirconHuntState _state;
        private bool _opened;
        private int _requestId;

        public HuntContractDialog()
        {
            TitleLabel.Text = "Daily Hunt Contracts";
            SetClientSize(new Size(450, 218));
            DropShadow = true;
            _target = LabelAt("Daily hunt", 8, 6, 434, 52);
            _progress = LabelAt("Progress: --", 8, 58, 434, 22);
            _reward = LabelAt("Gold: --", 8, 81, 434, 20);
            _status = LabelAt("One contract per account. Reset 00:00 UTC.", 8, 103, 434, 64);
            _accept = ButtonAt("Accept", 8, 175, 115, Accept);
            _claim = ButtonAt("Claim reward", 130, 175, 115, Claim);
            ButtonAt("Refresh", 252, 175, 90, () => Request(HuntWindowAction.Inspect));
            DisableActions();
        }

        private void DisableActions() { _accept.Enabled = _claim.Enabled = false; }

        public void ToggleWindow()
        {
            if (Visible) { Visible = false; return; }
            Visible = true;
            _opened = true;
            Request(HuntWindowAction.Inspect);
        }

        public override void OnVisibleChanged(bool oldValue, bool newValue)
        {
            base.OnVisibleChanged(oldValue, newValue);
            if (newValue || !_opened) return;
            _opened = false;
            _state = null;
            DisableActions();
            CEnvir.Enqueue(new C.ZirconHuntRequest { Action = HuntWindowAction.Close, RequestId = ++_requestId });
        }

        private void Request(HuntWindowAction action, long token = 0)
        {
            if (!_opened || !Visible) return;
            _state = null;
            DisableActions();
            _status.Text = "Requesting... use Refresh if needed.";
            CEnvir.Enqueue(new C.ZirconHuntRequest { Action = action, Token = token, RequestId = ++_requestId });
        }

        public void ProcessState(S.ZirconHuntState p)
        {
            if (!Visible || !_opened || p.RequestId != _requestId) return;
            _state = p;
            _target.Text = string.IsNullOrEmpty(p.Monster) ? "No current hunt" : p.Monster + "\nMap: " + p.Map;
            _progress.Text = p.Goal > 0 ? "Progress: " + p.Progress + "/" + p.Goal +
                " (" + (100L * p.Progress / p.Goal) + "%)" : "Progress: --";
            _reward.Text = p.Goal > 0 ? "Reward: " + p.Gold.ToString("N0") + " Gold" : "Reward: --";
            _status.Text = p.Status ?? "";
            _accept.Enabled = p.Enabled && p.CanAccept && p.Token != 0;
            _claim.Enabled = p.Enabled && p.CanClaim;
        }

        private void Accept()
        {
            var quote = _state;
            if (quote == null || !quote.CanAccept || quote.Token == 0) return;
            var box = new DXMessageBox("Accept the hunt for " + quote.Monster +
                "?\nOne contract per account until 00:00 UTC. No reroll.",
                "Confirm hunt", DXMessageBoxButtons.YesNo);
            box.YesButton.MouseClick += (o, e) =>
            {
                if (_state == quote) Request(HuntWindowAction.Accept, quote.Token);
            };
        }

        private void Claim()
        {
            if (_state?.CanClaim == true) Request(HuntWindowAction.Claim);
        }
    }

    public sealed class DeLevelDialog : ProgressionPanel
    {
        private readonly DXLabel _levels, _quote, _recovery, _history, _status, _lockState;
        private readonly DXButton _delevel, _lock;
        private S.ZirconDeLevelState _state;
        private bool _opened;
        private int _levelsToLose = 1, _requestId;

        public DeLevelDialog()
        {
            TitleLabel.Text = "DeLevel & Recovery";
            SetClientSize(new Size(470, 320));
            DropShadow = true;
            LabelAt("Select levels to surrender", 8, 5, 454, 18);
            int[] amounts = { 1, 3, 5, 10, 20 };
            for (int i = 0; i < amounts.Length; i++)
            {
                int amount = amounts[i];
                ButtonAt("-" + amount, 8 + i * 75, 25, 70, () => Inspect(amount));
            }
            ButtonAt("Refresh", 383, 25, 76, () => Inspect(_levelsToLose));
            _levels = LabelAt("Level: -- | Selected: -1", 8, 55, 454, 22);
            _quote = LabelAt("Preview cost and lost EXP", 8, 80, 454, 42);
            _delevel = ButtonAt("Confirm DeLevel", 8, 125, 154, ConfirmDeLevel);
            _lock = ButtonAt("EXP lock", 169, 125, 138, ConfirmLock);
            _lockState = LabelAt("EXP lock: --", 8, 153, 454, 22);
            _recovery = LabelAt("Recovery target: --", 8, 177, 454, 26);
            _history = LabelAt("History: --", 8, 205, 454, 38);
            _status = LabelAt("", 8, 245, 454, 68);
            DisableActions();
        }

        private void DisableActions() { _delevel.Enabled = _lock.Enabled = false; }

        public void ToggleWindow()
        {
            if (Visible) { Visible = false; return; }
            Visible = true;
            _opened = true;
            Inspect(_levelsToLose);
        }

        public override void OnVisibleChanged(bool oldValue, bool newValue)
        {
            base.OnVisibleChanged(oldValue, newValue);
            if (newValue || !_opened) return;
            _opened = false;
            _state = null;
            DisableActions();
            CEnvir.Enqueue(new C.ZirconDeLevelRequest { Action = DeLevelWindowAction.Close, RequestId = ++_requestId });
        }

        private void Inspect(int levels)
        {
            _levelsToLose = levels;
            Submit(DeLevelWindowAction.Inspect);
        }

        private void Submit(DeLevelWindowAction action, long token = 0, bool lockExperience = false)
        {
            if (!_opened || !Visible) return;
            _state = null;
            DisableActions();
            _status.Text = "Requesting... use Refresh if needed.";
            CEnvir.Enqueue(new C.ZirconDeLevelRequest { RequestId = ++_requestId, Action = action,
                Levels = _levelsToLose, Token = token, Lock = lockExperience });
        }

        public void ProcessState(S.ZirconDeLevelState p)
        {
            if (!Visible || !_opened || p.RequestId != _requestId || p.Levels != _levelsToLose) return;
            _state = p;
            _levels.Text = "Level: " + p.Level + " | Selected: -" + p.Levels + " | Target: " + p.Target;
            _quote.Text = "Cost: " + p.GoldCost.ToString("N0") + " Gold | Current EXP lost: " +
                p.LostExperience.ToString("N0") + "\nSafe floor: " + (p.Floor > 100 ? "Unavailable" : p.Floor.ToString());
            _lockState.Text = "EXP lock: " + (p.Locked ? "ON (no banking)" : "OFF");
            _lock.Label.Text = p.Locked ? "Resume EXP" : "Pause EXP";
            _recovery.Text = p.RecoveryTarget > 0 ? "Recovery challenge: " + p.Level + "/" + p.RecoveryTarget :
                "No active recovery challenge.";
            _history.Text = "DeLevels: " + p.DeLevelCount + " | Recovered: " + p.RecoveredCount +
                " | Total surrendered: " + p.TotalLostLevels;
            _status.Text = (p.Status ?? "") + (p.CooldownSeconds > 0 ?
                "\nCooldown: " + TimeSpan.FromSeconds(p.CooldownSeconds).ToString(@"d\.hh\:mm\:ss") :
                "\nSafe zone only. Preview valid for 30 seconds.");
            _delevel.Enabled = p.Enabled && p.CanDeLevel && p.Token != 0;
            _lock.Enabled = p.Enabled && p.CanSetLock;
        }

        private void ConfirmDeLevel()
        {
            var quote = _state;
            if (quote == null || !quote.CanDeLevel || quote.Token == 0) return;
            var box = new DXMessageBox("Permanently reduce level " + quote.Level + " to " + quote.Target +
                "?\nCost " + quote.GoldCost.ToString("N0") + " Gold. Current EXP is reset to zero." +
                "\nYou must level back normally. No item or stat reward.", "Confirm DeLevel", DXMessageBoxButtons.YesNo);
            box.YesButton.MouseClick += (o, e) =>
            {
                if (_state == quote) Submit(DeLevelWindowAction.Confirm, quote.Token);
            };
        }

        private void ConfirmLock()
        {
            var state = _state;
            if (state == null || !state.CanSetLock) return;
            if (state.Locked) { Submit(DeLevelWindowAction.SetLock, lockExperience: false); return; }
            var box = new DXMessageBox("Pause positive EXP rewards? EXP is not banked.\nWeapon EXP and HuntGold from the same reward path also stop.",
                "Confirm EXP lock", DXMessageBoxButtons.YesNo);
            box.YesButton.MouseClick += (o, e) =>
            {
                if (_state == state) Submit(DeLevelWindowAction.SetLock, lockExperience: true);
            };
        }
    }
}
