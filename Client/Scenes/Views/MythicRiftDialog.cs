using Client.Controls;
using Client.Envir;
using Client.UserModels;
using System;
using System.Collections.Generic;
using System.Drawing;
using C = Library.Network.ClientPackets;
using S = Library.Network.ServerPackets;

namespace Client.Scenes.Views
{
    // Native DX window, opened from Dungeon Finder. No external images or dependencies.
    public sealed class MythicRiftDialog : DXWindow
    {
        public override WindowType Type => WindowType.None;
        public override bool CustomSize => false;
        public override bool AutomaticVisibility => false;

        private readonly DXLabel profileLabel, levelLabel, scalingLabel, affixLabel, objectiveLabel,
            rewardLabel, tokenLabel, keyLabel, messageLabel, rankingTitle, progressTitle, timeLabel,
            monsterLabel, bossLabel, deathsLabel, activeAffixes;
        private readonly DXLabel[] rankingRows = new DXLabel[11];
        private readonly DXControl monsterBar, bossBar;
        private readonly DXButton previousProfile, nextProfile, lowerLevel, higherLevel, join,
            solo, party, week, refresh;
        private List<int> profileIds = new();
        private List<string> profileNames = new();
        private int profile, level, unlocked;
        private bool rankParty, rankPrevious, active, requested, refreshAfterRun;
        private DateTime nextRequest, nextPoll, deadline;
        private string activeRun = "";

        public MythicRiftDialog()
        {
            TitleLabel.Text = "Mythic Rift";
            DropShadow = true;
            SetClientSize(new Size(580, 565));
            var origin = ClientArea.Location;
            DXLabel Label(int x, int y, int width, string text, Color color, int height = 20)
                => new DXLabel { Parent = this, Location = new Point(origin.X + x, origin.Y + y),
                    Size = new Size(width, height), AutoSize = false, Text = text, ForeColour = color };
            DXButton Button(int x, int y, int width, string text, Action click)
            {
                var button = new DXButton { Parent = this, Location = new Point(origin.X + x, origin.Y + y),
                    Size = new Size(width, SmallButtonHeight), ButtonType = ButtonType.SmallButton, Label = { Text = text } };
                button.MouseClick += (_, _) => click();
                return button;
            }
            Color gold = Color.Gold, light = Color.White, purple = Color.Plum;
            Label(12, 8, 320, "MYTHIC RIFT | DIFFICULTY", gold);
            Button(415, 5, 139, "Token Shop", () => { if (profile > 0) GameScene.Game?.MythicRiftShopBox?.Open(profile); });
            previousProfile = Button(12, 30, 30, "<", () => ChangeProfile(-1));
            profileLabel = Label(49, 30, 445, "Loading profiles...", light);
            nextProfile = Button(524, 30, 30, ">", () => ChangeProfile(1));
            lowerLevel = Button(12, 58, 30, "-", () => ChangeLevel(-1));
            levelLabel = Label(49, 58, 440, "Rift level", purple);
            higherLevel = Button(524, 58, 30, "+", () => ChangeLevel(1));
            scalingLabel = Label(12, 85, 550, "", light);
            affixLabel = Label(12, 106, 550, "", purple, 35);
            objectiveLabel = Label(12, 142, 550, "", light);
            keyLabel = Label(12, 163, 550, "", light);
            rewardLabel = Label(12, 184, 550, "", gold);
            tokenLabel = Label(12, 205, 550, "", gold);
            join = Button(12, 230, 135, "Start Rift", Start);
            refresh = Button(155, 230, 95, "Refresh", () => Request(0));
            messageLabel = Label(260, 230, 305, "", Color.Orange, 35);

            progressTitle = Label(12, 270, 550, "ACTIVE RIFT", gold);
            timeLabel = Label(12, 292, 550, "No active run", light);
            monsterLabel = Label(12, 312, 270, "Monsters: -", light);
            bossLabel = Label(305, 312, 250, "Bosses: -", light);
            DXControl Bar(int x)
            {
                var track = new DXControl { Parent = this, Location = new Point(origin.X + x, origin.Y + 333),
                    Size = new Size(250, 7), DrawTexture = true, BackColour = Color.FromArgb(50, 45, 65) };
                return new DXControl { Parent = track, Location = Point.Empty, Size = new Size(1, 7),
                    DrawTexture = true, BackColour = purple };
            }
            monsterBar = Bar(12); bossBar = Bar(305);
            deathsLabel = Label(12, 343, 550, "", light);
            activeAffixes = Label(12, 363, 550, "", purple, 30);

            solo = Button(12, 398, 85, "Solo", () => ChangeRank(false, rankPrevious));
            party = Button(103, 398, 85, "Party", () => ChangeRank(true, rankPrevious));
            week = Button(194, 398, 125, "Current week", () => ChangeRank(rankParty, !rankPrevious));
            rankingTitle = Label(330, 398, 235, "Weekly ranking", gold);
            for (int i = 0; i < rankingRows.Length; i++)
                rankingRows[i] = Label(12 + (i >= 6 ? 285 : 0), 424 + (i % 6) * 20, 275, "", i == 0 ? gold : light);
            join.Enabled = false;
            lowerLevel.Enabled = higherLevel.Enabled = previousProfile.Enabled = nextProfile.Enabled = false;
        }

        public override void OnVisibleChanged(bool oValue, bool nValue)
        {
            base.OnVisibleChanged(oValue, nValue);
            if (nValue && profileLabel != null)
            {
                Request(0);
                nextPoll = DateTime.MinValue;
            }
        }

        private bool Request(int action)
        {
            if (CEnvir.Now < nextRequest) return false;
            nextRequest = CEnvir.Now.AddMilliseconds(action == 1 ? 3000 : 600);
            CEnvir.Enqueue(new C.MythicRiftRequest { Action = action, ProfileIndex = profile, Level = level,
                Party = rankParty, PreviousWeek = rankPrevious });
            if (action != 3) { requested = true; join.Enabled = false; }
            return true;
        }

        private void ChangeProfile(int delta)
        {
            if (profileIds.Count < 2 || CEnvir.Now < nextRequest) return;
            int index = Math.Max(0, profileIds.IndexOf(profile));
            profile = profileIds[(index + delta + profileIds.Count) % profileIds.Count];
            level = 0;
            ClearRanking();
            Request(0);
        }

        private void ChangeLevel(int delta)
        {
            int value = Math.Clamp(level + delta, 1, Math.Max(1, unlocked));
            if (value == level || CEnvir.Now < nextRequest) return;
            level = value;
            Request(0);
        }

        private void ChangeRank(bool isParty, bool previous)
        {
            if (profile <= 0 || CEnvir.Now < nextRequest) return;
            rankParty = isParty; rankPrevious = previous;
            week.Label.Text = previous ? "Previous week" : "Current week";
            ClearRanking();
            Request(2);
        }

        private void Start()
        {
            if (active || profile <= 0 || level <= 0 || requested) return;
            int chosenProfile = profile, chosenLevel = level;
            var box = new DXMessageBox($"Start Mythic Rift +{chosenLevel}? One key will be consumed on successful entry.",
                "Mythic Rift", DXMessageBoxButtons.YesNo);
            box.YesButton.MouseClick += (_, _) =>
            {
                if (profile != chosenProfile || level != chosenLevel || active || requested) return;
                Request(1);
            };
        }

        private void ClearRanking()
        {
            foreach (var row in rankingRows) row.Text = "";
            rankingTitle.Text = "Weekly ranking";
        }

        public void Apply(S.MythicRiftView p)
        {
            requested = false;
            profileIds = p.ProfileIds ?? new List<int>();
            profileNames = p.ProfileNames ?? new List<string>();
            previousProfile.Enabled = nextProfile.Enabled = profileIds.Count > 1;
            messageLabel.Text = p.Message ?? "";
            if (!p.Available)
            {
                profileLabel.Text = "No available Rift";
                levelLabel.Text = scalingLabel.Text = affixLabel.Text = objectiveLabel.Text = keyLabel.Text = rewardLabel.Text = tokenLabel.Text = "";
                lowerLevel.Enabled = higherLevel.Enabled = join.Enabled = false;
                return;
            }
            profile = p.ProfileIndex; level = p.Level; unlocked = p.UnlockedLevel;
            int index = profileIds.IndexOf(profile);
            profileLabel.Text = index >= 0 && index < profileNames.Count ? profileNames[index] : "Mythic Rift";
            levelLabel.Text = $"Difficulty +{level}   |   Unlocked +{unlocked}   |   {(p.PartyRequired ? "Party" : "Solo")}";
            scalingLabel.Text = $"Monster HP +{p.HealthBonus}%   |   DC / MC / SC +{p.DamageBonus}%";
            affixLabel.Text = "Affixes: " + p.Affixes;
            objectiveLabel.Text = $"Targets: {p.MonsterTarget} monsters / {p.BossTarget} bosses | {p.Minutes} min | death -{p.DeathPenalty}s";
            keyLabel.Text = $"Key: {p.KeyName} ({(p.HasKey ? "available" : "missing")})";
            keyLabel.ForeColour = p.HasKey ? Color.LightGreen : Color.OrangeRed;
            rewardLabel.Text = $"Reward: {p.RewardQuantity} x {p.RewardName}" + (p.RewardsEnabled ? "" : " (test payout off)");
            tokenLabel.Text = $"Tokens: {p.TokenQuantity} x {p.TokenName}";
            lowerLevel.Enabled = level > 1; higherLevel.Enabled = level < unlocked;
            join.Enabled = p.CanStart && !active;
            if (p.RankingIncluded)
            {
                ClearRanking();
                rankingTitle.Text = p.RankingTitle;
                for (int i = 0; i < Math.Min(rankingRows.Length, p.Rankings?.Count ?? 0); i++)
                    rankingRows[i].Text = p.Rankings[i];
                if (p.Rankings?.Count == 0) rankingRows[0].Text = "No completed runs.";
            }
        }

        public void Apply(S.MythicRiftState p)
        {
            if (!p.HasRun)
            {
                bool hadRun = !string.IsNullOrEmpty(activeRun);
                bool wasActive = active;
                active = false; activeRun = "";
                if (hadRun)
                {
                    if (wasActive) timeLabel.Text = "Run ended";
                    nextRequest = CEnvir.Now.AddMilliseconds(600);
                    refreshAfterRun = true;
                }
                return;
            }
            requested = false;
            bool newRun = activeRun != p.RunId;
            activeRun = p.RunId;
            active = p.Status == "Active";
            if (newRun && active) Visible = true;
            join.Enabled = false;
            progressTitle.Text = $"{p.ProfileName} +{p.Level} | {p.Status}";
            deadline = CEnvir.Now.AddSeconds(Math.Max(0, p.RemainingSeconds));
            timeLabel.Text = active ? FormatTime(p.RemainingSeconds) :
                (p.Status == "Completed" ? $"Completed! Unlock +{p.NextLevel}" : p.Status);
            monsterLabel.Text = $"Monsters: {p.MonstersKilled}/{p.MonsterTarget}";
            bossLabel.Text = $"Bosses: {p.BossesKilled}/{p.BossTarget}";
            monsterBar.Size = new Size(WidthFor(p.MonstersKilled, p.MonsterTarget), 7);
            bossBar.Size = new Size(WidthFor(p.BossesKilled, p.BossTarget), 7);
            deathsLabel.Text = $"Deaths: {p.Deaths}";
            activeAffixes.Text = "Active: " + p.Affixes;
        }

        private static int WidthFor(int value, int target) => target <= 0 ? 250 :
            Math.Max(1, (int)(250L * Math.Clamp(value, 0, target) / target));
        private static string FormatTime(int seconds)
        {
            var time = TimeSpan.FromSeconds(Math.Max(0, seconds));
            return $"Time remaining: {(int)time.TotalMinutes:00}:{time.Seconds:00}";
        }

        public override void Process()
        {
            base.Process();
            if (active)
                timeLabel.Text = FormatTime((int)Math.Max(0, Math.Ceiling((deadline - CEnvir.Now).TotalSeconds)));
            if (requested && CEnvir.Now >= nextRequest.AddSeconds(5))
            {
                requested = false;
                messageLabel.Text = "Request timed out. Refresh.";
            }
            if (refreshAfterRun && !requested && CEnvir.Now >= nextRequest)
            {
                refreshAfterRun = false;
                level = 0;
                Request(0);
                return;
            }
            if (CEnvir.Now >= nextPoll && !requested && CEnvir.Now >= nextRequest)
            {
                nextPoll = CEnvir.Now.AddSeconds(2);
                Request(3);
            }
        }
    }
}
