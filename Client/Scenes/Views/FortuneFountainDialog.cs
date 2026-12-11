using Client.Controls;
using Client.Envir;
using Library;
using System;
using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;
using C = Library.Network.ClientPackets;
using S = Library.Network.ServerPackets;

namespace Client.Scenes.Views
{
    // Original UI built with the existing Zircon controls; no external game art is required.
    public sealed class FortuneFountainDialog : DXWindow
    {
        public override WindowType Type => WindowType.None;
        public override bool CustomSize => false;
        public override bool AutomaticVisibility => false;

        private readonly DXLabel _balance, _level, _attempts, _stats, _mission, _combo, _seasonText, _message, _target, _angleText, _coin, _pageText;
        private readonly DXControl _playPanel, _bar, _targetBand, _marker, _flightPanel, _xpBar, _xpFill;
        private readonly DXButton _free, _extra, _minus, _plus, _start, _throw, _back, _shop, _ranking, _season, _journey, _prevPage, _nextPage, _talents, _precision, _rewards, _growth, _resetFree, _resetScroll;
        private int _resetConfirmation;
        private readonly DXButton[] _rows = new DXButton[5];
        private S.FortuneFountainState _state;
        private int _angle = 45;
        private long _powerStarted, _flightStarted, _requestSent;
        private bool _waiting;
        private long _closedViewId;

        public FortuneFountainDialog()
        {
            TitleLabel.Text = "Fortune Fountain";
            DropShadow = true;
            SetClientSize(new Size(430, 481));

            int x = ClientArea.X + 10, y = ClientArea.Y + 8;
            _balance = Label(this, x, y, 405, 20, Color.Gold);
            _level = Label(this, x, y + 23, 405, 20, Color.Gold);
            _xpBar = Solid(this, x, y + 44, 405, 7, Color.FromArgb(30, 42, 48));
            _xpFill = Solid(_xpBar, 0, 0, 1, 7, Color.FromArgb(222, 169, 55));
            _xpFill.Visible = false;
            _attempts = Label(this, x, y + 56, 405, 20, Color.LightSkyBlue);
            _stats = Label(this, x, y + 77, 405, 20, Color.Wheat);
            _mission = Label(this, x, y + 98, 405, 22, Color.LightGreen);
            _combo = Label(this, x, y + 119, 405, 22, Color.Goldenrod);
            _seasonText = Label(this, x, y + 141, 405, 22, Color.Plum);
            _message = Label(this, x, y + 163, 405, 55, Color.WhiteSmoke);

            _playPanel = new DXControl
            {
                Parent = this, Location = new Point(x, y + 220), Size = new Size(405, 156),
                Border = true, BorderColour = Color.DarkGoldenrod
            };
            _target = Label(_playPanel, 7, 5, 391, 24, Color.Gold);
            _angleText = Label(_playPanel, 90, 32, 225, 22, Color.WhiteSmoke);
            _minus = Button(_playPanel, 7, 30, 75, "- 5 deg", () => ChangeAngle(-5));
            _plus = Button(_playPanel, 321, 30, 77, "+ 5 deg", () => ChangeAngle(5));

            _flightPanel = Solid(_playPanel, 7, 58, 391, 40, Color.FromArgb(30, 46, 56));
            _coin = Label(_flightPanel, 5, 12, 25, 23, Color.Gold);
            _coin.Text = "*";
            Label(_flightPanel, 347, 8, 42, 25, Color.Gold).Text = "GOAL";

            _bar = Solid(_playPanel, 7, 106, 391, 18, Color.FromArgb(18, 30, 36));
            _targetBand = Solid(_bar, 0, 0, 26, 18, Color.FromArgb(60, 130, 93));
            _marker = Solid(_bar, 0, 0, 4, 18, Color.Gold);
            _start = Button(_playPanel, 7, 129, 190, "START SWEEP", () => Request(FountainAction.BeginPower));
            _throw = Button(_playPanel, 208, 129, 190, "THROW COIN", () => Request(FountainAction.Throw));

            _free = Button(this, x, y + 384, 198, "Free attempt", () => Request(FountainAction.Prepare));
            _extra = Button(this, x + 207, y + 384, 198, "Coin attempt", () => Request(FountainAction.Prepare, extra: true));

            _back = Button(this, x, y + 441, 63, "Play", () => Request(FountainAction.Open));
            _shop = Button(this, x + 68, y + 441, 63, "Shop", () => Request(FountainAction.Shop));
            _ranking = Button(this, x + 136, y + 441, 63, "Ranking", () => Request(FountainAction.Ranking));
            _season = Button(this, x + 204, y + 441, 63, "Season", () => Request(FountainAction.Season));
            _journey = Button(this, x + 272, y + 441, 63, "Journey", () => Request(FountainAction.Progression));
            _talents = Button(this, x + 340, y + 441, 63, "Talents", () => Request(FountainAction.Talents));
            _precision = Button(this, x, y + 220, 128, "Precision", () => Request(FountainAction.Talents, branch: FountainTalentBranch.Precision));
            _rewards = Button(this, x + 138, y + 220, 128, "Rewards", () => Request(FountainAction.Talents, branch: FountainTalentBranch.Rewards));
            _growth = Button(this, x + 276, y + 220, 128, "Growth", () => Request(FountainAction.Talents, branch: FountainTalentBranch.Growth));
            _resetFree = Button(this, x, y + 414, 198, "Free reset", () => ConfirmReset(false));
            _resetScroll = Button(this, x + 207, y + 414, 198, "Scroll reset", () => ConfirmReset(true));
            _precision.Visible = _rewards.Visible = _growth.Visible = _resetFree.Visible = _resetScroll.Visible = false;

            for (int i = 0; i < _rows.Length; i++)
            {
                int row = i;
                _rows[i] = Button(this, x, y + 220 + i * 27, 405, "", () => Buy(row));
                _rows[i].Visible = false;
            }
            _prevPage = Button(this, x, y + 360, 100, "Previous", () => ChangePage(-1));
            _nextPage = Button(this, x + 305, y + 360, 100, "Next", () => ChangePage(1));
            _pageText = Label(this, x + 128, y + 360, 155, 22, Color.Wheat);
            _prevPage.Visible = _nextPage.Visible = _pageText.Visible = false;

            CloseButton.MouseClick += (o, e) => CloseRound();
            RefreshControls();
        }

        private static DXLabel Label(DXControl parent, int x, int y, int w, int h, Color colour) =>
            new DXLabel
            {
                Parent = parent, Location = new Point(x, y), Size = new Size(w, h),
                AutoSize = false, ForeColour = colour,
                DrawFormat = TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix,
            };

        private static DXButton Button(DXControl parent, int x, int y, int w, string text, Action action)
        {
            var b = new DXButton
            {
                Parent = parent, Location = new Point(x, y), Size = new Size(w, 24),
                Label = { Text = text }, LabelStyle = ButtonLabelStyle.Gold,
            };
            b.MouseClick += (o, e) => action();
            return b;
        }

        private static DXControl Solid(DXControl parent, int x, int y, int w, int h, Color color) =>
            new DXControl
            {
                Parent = parent, Location = new Point(x, y), Size = new Size(w, h),
                DrawTexture = true, BackColour = color, IsControl = false,
            };

        public void CloseRound()
        {
            if (_state != null && _state.ViewId > _closedViewId)
            {
                _closedViewId = _state.ViewId;
                CEnvir.Enqueue(new C.FortuneFountainRequest
                {
                    Action = FountainAction.Cancel, ViewId = _state.ViewId, RoundId = _state.RoundId
                });
            }
            _waiting = false;
            Visible = false;
        }

        private void Request(FountainAction action, bool extra = false, int page = 0, int shopIndex = 0, FountainTalentBranch? branch = null)
        {
            if (_waiting || !Visible) return;
            _resetConfirmation = 0;
            _waiting = true;
            _requestSent = Stopwatch.GetTimestamp();
            CEnvir.Enqueue(new C.FortuneFountainRequest
            {
                Action = action, Extra = extra, ViewId = _state?.ViewId ?? 0, RoundId = _state?.RoundId ?? 0,
                Angle = _angle, Page = page, ShopIndex = shopIndex,
                SeasonIndex = _state?.SeasonIndex ?? 0,
                TalentBranch = branch ?? _state?.TalentBranch ?? FountainTalentBranch.Precision,
            });
            RefreshControls();
        }

        private void ConfirmReset(bool scroll)
        {
            if (_waiting || _state?.Phase != FountainPhase.Talents) return;
            int choice = scroll ? 2 : 1;
            if (_resetConfirmation != choice)
            {
                _resetConfirmation = choice;
                RefreshControls();
                return;
            }
            Request(FountainAction.ResetTalents, extra: scroll, page: _state.Page);
        }

        private void ChangePage(int delta)
        {
            if (_state == null) return;
            if (_state.Phase == FountainPhase.Season)
                Request(FountainAction.Season, page: _state.Page + delta);
            else if (_state.Phase == FountainPhase.Shop)
                Request(FountainAction.Shop, page: _state.Page + delta);
            else if (_state.Phase == FountainPhase.Progression)
                Request(FountainAction.Progression, page: _state.Page + delta);
            else if (_state.Phase == FountainPhase.Talents)
                Request(FountainAction.Talents, page: _state.Page + delta);
        }

        private void Buy(int row)
        {
            if (_state == null || row < 0 || row >= _state.ShopIds.Count || row >= _state.RowEnabled.Count ||
                !_state.RowEnabled[row]) return;
            if (_state.Phase == FountainPhase.Shop)
                Request(FountainAction.Buy, page: _state.Page, shopIndex: _state.ShopIds[row]);
            else if (_state.Phase == FountainPhase.Season)
                Request(FountainAction.ClaimSeasonReward, page: _state.Page, shopIndex: _state.ShopIds[row]);
            else if (_state.Phase == FountainPhase.Talents)
                Request(FountainAction.LearnTalent, page: _state.Page, shopIndex: _state.ShopIds[row]);
        }

        private void ChangeAngle(int delta)
        {
            if (_state?.Phase != FountainPhase.Aim || _waiting) return;
            _angle = Math.Clamp(_angle + delta, FortuneFountainMath.MinimumAngle, FortuneFountainMath.MaximumAngle);
            UpdateTarget();
        }

        public void Apply(S.FortuneFountainState state)
        {
            // A closed or superseded view can never be reopened by a delayed response.
            if (state.ViewId <= _closedViewId || (_state != null && state.ViewId < _state.ViewId)) return;
            if (state.Phase == FountainPhase.Closed)
            {
                _closedViewId = state.ViewId;
                _waiting = false;
                Visible = false;
                return;
            }
            _waiting = false;
            _state = state;
            TitleLabel.Text = state.Name;
            _balance.Text = $"Fortune Points: {state.Points:N0}   |   Weekly: {state.WeeklyScore:N0}";
            bool maxLevel = state.FortuneLevel >= FortuneFountainMath.MaximumFortuneLevel;
            long levelXP = Math.Max(0, state.FortuneXP - state.LevelStartXP);
            long requiredXP = Math.Max(1, state.LevelNextXP - state.LevelStartXP);
            _level.Text = maxLevel ? $"Fortune Level {state.FortuneLevel}  |  MAX LEVEL"
                : $"Fortune Level {state.FortuneLevel}  |  XP {levelXP:N0}/{requiredXP:N0}";
            double fraction = maxLevel ? 1 : Math.Clamp((double)levelXP / requiredXP, 0, 1);
            _xpFill.Size = new Size(Math.Max(1, (int)Math.Round(_xpBar.Size.Width * fraction)), _xpBar.Size.Height);
            _xpFill.Visible = fraction > 0;
            _attempts.Text = $"Free: {state.FreeLeft}   |   Extra: {state.ExtraLeft}   |   Coins: {state.Coins}";
            _extra.Hint = $"Consumes one {state.CoinName} from your main inventory.";
            _seasonText.Text = state.SeasonIndex == 0 ? "Season: not active"
                : $"Season: {state.SeasonName} | {state.SeasonScore:N0} score" + (state.SeasonEarning ? "" : " (claim only)");
            _stats.Text = $"Throws: {state.TotalThrows}   Perfect: {state.Perfects}   Best combo: {state.BestStreak}";
            _mission.Text = state.DailyMissionClaimed ? "Daily mission: COMPLETED"
                : state.DailyMissionTarget > 0
                    ? $"Daily mission: {Math.Min(state.DailyGood, state.DailyMissionTarget)}/{state.DailyMissionTarget} Good+ (+{state.DailyMissionBonus} FP)"
                    : "Daily mission: Disabled";
            _combo.Text = state.ComboEvery >= 2 && state.ComboBonusPoints > 0
                ? $"Combo: {state.Streak}   |   Next bonus in {state.ComboEvery - state.Streak % state.ComboEvery} hits (+{state.ComboBonusPoints} FP)"
                : $"Combo: {state.Streak}   |   Best: {state.BestStreak}";
            _message.Text = state.Message;
            if (state.Phase == FountainPhase.Talents)
            {
                _seasonText.Text = $"Talent Points: {state.TalentPointsAvailable}/{state.TalentPointsTotal} available | {state.TalentBranch}";
                _combo.Text = state.TalentSummary;
            }
            _message.ForeColour = state.Phase == FountainPhase.Result && state.Grade == FountainGrade.Perfect ? Color.Gold : Color.WhiteSmoke;
            _angle = FortuneFountainMath.ValidAngle(state.Angle) ? state.Angle : 45;
            _powerStarted = state.Phase == FountainPhase.Power ? Stopwatch.GetTimestamp() : 0;
            _flightStarted = state.Phase == FountainPhase.Result ? Stopwatch.GetTimestamp() : 0;

            if (!Visible)
            {
                Location = new Point(Math.Max(0, (GameScene.Game.UISize.Width - Size.Width) / 2),
                    Math.Max(0, (GameScene.Game.UISize.Height - Size.Height) / 2));
                Visible = true;
            }
            RefreshControls();
            UpdateTarget();
        }

        private void UpdateTarget()
        {
            if (_state == null || _state.Distance == 0)
            {
                _target.Text = "Prepare a round to see the target.";
                _angleText.Text = "Angle: --";
                _targetBand.Visible = _marker.Visible = false;
                return;
            }
            _target.Text = $"Distance: {_state.Distance / 10.0:F1} m   |   Recommended angle: {_state.IdealAngle} deg";
            _angleText.Text = $"Your angle: {_angle} deg";
            int target = FortuneFountainMath.TargetPower(_state.Distance, _angle, _state.IdealAngle);
            int position = target * (_bar.Size.Width - 4) / 100;
            int radius = FortuneFountainMath.PerfectPowerRadius(_angle, _state.IdealAngle, _state.TolerancePercent, _state.AnglePenaltyPercent);
            int halfWidth = Math.Max(2, Math.Max(0, radius) * (_bar.Size.Width - 4) / 100);
            int left = Math.Max(0, position - halfWidth);
            int right = Math.Min(_bar.Size.Width, position + halfWidth + 4);
            _targetBand.Size = new Size(Math.Max(4, right - left), _bar.Size.Height);
            _targetBand.Location = new Point(left, 0);
            _targetBand.BackColour = radius < 0 ? Color.Firebrick : Color.SeaGreen;
            if (radius < 0) _angleText.Text += " (adjust angle!)";
            _targetBand.Visible = true;
            _marker.Visible = true;
            _marker.Location = new Point((_state.Phase == FountainPhase.Result ? _state.ActualPower : 0) * (_bar.Size.Width - 4) / 100, 0);
        }

        private void RefreshControls()
        {
            var phase = _state?.Phase ?? FountainPhase.Ready;
            bool playing = phase == FountainPhase.Aim || phase == FountainPhase.Power;
            bool talentMode = phase == FountainPhase.Talents;
            bool listMode = talentMode || phase == FountainPhase.Shop || phase == FountainPhase.Ranking || phase == FountainPhase.Season || phase == FountainPhase.Progression;
            bool rewardList = talentMode || phase == FountainPhase.Shop || phase == FountainPhase.Season;
            bool paged = rewardList || phase == FountainPhase.Progression;
            _playPanel.Visible = !listMode;
            _free.Visible = _extra.Visible = !listMode;
            _free.Enabled = !_waiting && !playing && (_state?.FreeLeft ?? 0) > 0;
            _extra.Enabled = !_waiting && !playing && (_state?.ExtraLeft ?? 0) > 0 && (_state?.Coins ?? 0) > 0;
            _minus.Enabled = _plus.Enabled = phase == FountainPhase.Aim && !_waiting;
            _start.Enabled = phase == FountainPhase.Aim && !_waiting;
            _throw.Enabled = phase == FountainPhase.Power && !_waiting;
            _back.Enabled = !_waiting;
            _shop.Enabled = _ranking.Enabled = _season.Enabled = _journey.Enabled = _talents.Enabled = !playing && !_waiting;
            _back.Label.Text = playing ? "Abandon" : "Play";
            _precision.Visible = _rewards.Visible = _growth.Visible = _resetFree.Visible = _resetScroll.Visible = talentMode;
            _precision.Enabled = talentMode && !_waiting && _state.TalentBranch != FountainTalentBranch.Precision;
            _rewards.Enabled = talentMode && !_waiting && _state.TalentBranch != FountainTalentBranch.Rewards;
            _growth.Enabled = talentMode && !_waiting && _state.TalentBranch != FountainTalentBranch.Growth;
            _resetFree.Enabled = talentMode && !_waiting && _state.TalentCanFreeReset;
            _resetScroll.Enabled = talentMode && !_waiting && _state.TalentCanScrollReset;
            _resetFree.Label.Text = _resetConfirmation == 1 ? "Confirm free reset" : "Free reset (72h)";
            _resetScroll.Label.Text = _resetConfirmation == 2 ? "Confirm scroll reset" : "Scroll reset";
            if (talentMode)
            {
                _resetFree.Hint = $"Next free reset: {_state.TalentNextResetUtc:yyyy-MM-dd HH:mm} UTC";
                _resetScroll.Hint = $"Consumes one {_state.TalentResetItemName}";
            }
            int top = ClientArea.Y + 8;
            _prevPage.Location = new Point(_prevPage.Location.X, top + (talentMode ? 387 : 360));
            _nextPage.Location = new Point(_nextPage.Location.X, top + (talentMode ? 387 : 360));
            _pageText.Location = new Point(_pageText.Location.X, top + (talentMode ? 387 : 360));
            for (int i = 0; i < _rows.Length; i++)
            {
                _rows[i].Location = new Point(_rows[i].Location.X, top + (talentMode ? 247 : 220) + i * 27);
                _rows[i].Hint = talentMode && i < _state.RowHints.Count ? _state.RowHints[i] : "";
                bool hasRow = listMode && i < (_state?.Rows?.Count ?? 0);
                _rows[i].Visible = hasRow;
                _rows[i].Enabled = hasRow && rewardList && !_waiting && i < _state.RowEnabled.Count && _state.RowEnabled[i];
                if (hasRow) _rows[i].Label.Text = _state.Rows[i];
            }
            if (listMode && (_state?.Rows?.Count ?? 0) == 0)
            {
                _rows[0].Visible = true;
                _rows[0].Enabled = false;
                _rows[0].Label.Text = talentMode ? "No talents configured" : rewardList ? "No rewards configured" : "No results yet";
            }
            _prevPage.Visible = _nextPage.Visible = _pageText.Visible = paged;
            if (paged)
            {
                _prevPage.Enabled = !_waiting && _state.Page > 0;
                _nextPage.Enabled = !_waiting && _state.Page + 1 < _state.PageCount;
                _pageText.Text = $"Page {_state.Page + 1} / {_state.PageCount}";
            }
        }

        private static double Elapsed(long start) => (Stopwatch.GetTimestamp() - start) * 1000.0 / Stopwatch.Frequency;

        public override void Process()
        {
            base.Process();
            if (_state == null || !Visible) return;
            if (_waiting && Elapsed(_requestSent) > 3000)
            {
                _waiting = false;
                RefreshControls();
                _message.Text = "No response yet. Refresh or try again.";
            }
            if (_state.Phase == FountainPhase.Power && _powerStarted != 0)
            {
                var elapsed = Elapsed(_powerStarted);
                int power = FortuneFountainMath.PowerAt(elapsed, _state.PeriodMs);
                _marker.Location = new Point(power * (_bar.Size.Width - 4) / 100, 0);
                // The authoritative timeout is reported by the server; do not abandon
                // the attempt early because of local animation timing.
                if (elapsed > FortuneFountainMath.RoundTimeoutMs && !_waiting)
                {
                    _throw.Enabled = false;
                    _message.Text = "Waiting for server timeout...";
                }
            }
            if (_flightStarted != 0)
            {
                double t = Math.Clamp(Elapsed(_flightStarted) / 700, 0, 1);
                int end = _state.Grade == FountainGrade.Miss ? 250 : 350;
                _coin.Location = new Point((int)(5 + end * t), (int)(15 - 14 * Math.Sin(t * Math.PI)));
                if (t >= 1) _flightStarted = 0;
            }
            else if (_state.Phase != FountainPhase.Result) _coin.Location = new Point(5, 12);
        }
    }
}
