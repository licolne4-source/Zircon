using Client.Controls;
using Client.Envir;
using Client.UserModels;
using Library;
using Library.Network.CodexPackets;
using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace Client.Scenes.Views
{
    public sealed class MonsterCodexDialog : DXWindow
    {
        public override WindowType Type => WindowType.None;
        public override bool CustomSize => false;
        public override bool AutomaticVisibility => false;

        private const int PageSize = 25, VisibleRows = 5;
        private static int sequence;
        private readonly DXLabel balance, status, pageLabel, cooldown;
        private readonly DXButton previous, next, rankingCategory, reset;
        private readonly DXButton[] tabs = new DXButton[8];
        private readonly DXLabel[] names = new DXLabel[VisibleRows];
        private readonly DXLabel[] details = new DXLabel[VisibleRows];
        private readonly DXButton[] actions = new DXButton[VisibleRows];
        private readonly Action[] rowActions = new Action[VisibleRows];
        private readonly DXControl[] bars = new DXControl[VisibleRows];
        private readonly DXControl[] fills = new DXControl[VisibleRows];
        private static readonly string[] Categories = { "Collection Points", "Discovered", "Mastered", "Bosses", "Regions" };
        private CodexAction tab = CodexAction.Overview;
        private CodexView view;
        private int category, serverOffset, localOffset, pendingId;
        private long nextRequest, deadline;
        private bool openPreviousPage;

        public MonsterCodexDialog()
        {
            TitleLabel.Text = "Monster Codex";
            DropShadow = true;
            SetClientSize(new Size(650, 410));
            int x = ClientArea.X, y = ClientArea.Y;
            balance = Label("Collection Points: --", x + 5, y + 3, 640, 22, Color.Gold);
            string[] labels = { "Overview", "Monsters", "Bosses", "Regions", "Skill Tree", "Rewards", "Ranking", "Nemesis" };
            for (int i = 0; i < tabs.Length; i++)
            {
                CodexAction selected = i == 7 ? CodexAction.Nemesis : (CodexAction)i;
                tabs[i] = Button(labels[i], x + i * 81, y + 30, 80,
                    () => Request(selected, 0, selected == CodexAction.Ranking ? category : 0));
            }

            status = Label("", x + 5, y + 58, 640, 22, Color.LightGray);
            rankingCategory = Button(Categories[0], x + 440, y + 82, 205,
                () => Request(CodexAction.Ranking, 0, (category + 1) % Categories.Length));
            reset = Button("Free Reset", x + 440, y + 82, 205, ConfirmReset);
            cooldown = Label("", x + 5, y + 83, 430, 24, Color.Khaki);

            for (int i = 0; i < VisibleRows; i++)
            {
                int row = i;
                int top = y + 112 + i * 48;
                names[i] = Label("", x + 5, top, 480, 20, Color.Wheat);
                details[i] = Label("", x + 5, top + 20, 480, 19, Color.White);
                actions[i] = Button("", x + 495, top + 8, 150, () => rowActions[row]?.Invoke());
                bars[i] = new DXControl
                {
                    Parent = this, Location = new Point(x + 5, top + 40), Size = new Size(480, 4),
                    BackColour = Color.FromArgb(65, 53, 38), DrawTexture = true, IsControl = false
                };
                fills[i] = new DXControl
                {
                    Parent = bars[i], Location = Point.Empty, Size = new Size(0, 4),
                    BackColour = Color.SeaGreen, DrawTexture = true, IsControl = false
                };
            }

            previous = Button("Previous", x + 5, y + 365, 100, () => Move(-1));
            next = Button("Next", x + 110, y + 365, 100, () => Move(1));
            Button("Refresh", x + 545, y + 365, 100, () => Request(tab, serverOffset, category));
            pageLabel = Label("", x + 220, y + 365, 310, 25, Color.LightGray);
            Render();
        }

        private DXLabel Label(string value, int x, int y, int width, int height, Color colour) =>
            new DXLabel
            {
                Parent = this, Location = new Point(x, y), Size = new Size(width, height),
                AutoSize = false, Text = value, ForeColour = colour,
                DrawFormat = TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis
            };

        private DXButton Button(string value, int x, int y, int width, Action action)
        {
            var button = new DXButton
            {
                Parent = this, Location = new Point(x, y), Size = new Size(width, SmallButtonHeight),
                ButtonType = ButtonType.SmallButton, Label = { Text = value }
            };
            button.MouseClick += (o, e) => action();
            return button;
        }

        public void Toggle()
        {
            if (Visible) { Visible = false; return; }
            if (GameScene.Game?.User == null || GameScene.Game.Observer || CEnvir.Connection == null) return;
            Visible = true;
            BringToFront();
            Request(tab, serverOffset, category);
        }

        private bool Request(CodexAction action, int offset, int rankCategory, string id = "", int expectedRank = 0)
        {
            if (!Visible || GameScene.Game?.Observer != false || CEnvir.Connection == null) return false;
            long now = Environment.TickCount64;
            if (pendingId != 0 || now < nextRequest) return false;

            if ((int)action <= (int)CodexAction.Ranking || action == CodexAction.Nemesis)
            {
                tab = action;
                category = rankCategory;
                serverOffset = offset;
                localOffset = 0;
                view = null;
            }

            pendingId = System.Threading.Interlocked.Increment(ref sequence);
            if (pendingId == 0) pendingId = System.Threading.Interlocked.Increment(ref sequence);
            nextRequest = now + 350;
            deadline = now + 5000;
            status.Text = "Loading...";
            Render();
            CEnvir.Connection.Enqueue(new CodexRequest
            {
                Action = action, Offset = offset, Category = rankCategory,
                Id = id, ExpectedRank = expectedRank, RequestId = pendingId
            });
            return true;
        }

        public void Receive(CodexResponse response, CodexView data)
        {
            if (response.RequestId != pendingId || pendingId == 0) return;
            pendingId = 0;
            status.Text = response.Result == "Success" ? "Up to date" : response.Result ?? "Request failed";
            if (data != null)
            {
                view = data;
                serverOffset = data.Offset;
                localOffset = openPreviousPage ? Math.Max(0, (RowCount() - 1) / VisibleRows * VisibleRows)
                    : Math.Min(localOffset, Math.Max(0, (RowCount() - 1) / VisibleRows * VisibleRows));
            }
            openPreviousPage = false;
            Render();
        }

        public override void Process()
        {
            base.Process();
            if (!Visible) return;
            if (pendingId != 0 && Environment.TickCount64 >= deadline)
            {
                pendingId = 0;
                openPreviousPage = false;
                status.Text = "Request timed out. Refresh before trying again.";
                view = null;
                Render();
            }
            UpdateCooldown();
        }

        private int RowCount() => view == null ? 0 : tab switch
        {
            CodexAction.Overview => view.Titles.Count,
            CodexAction.Monsters or CodexAction.Bosses => view.Monsters.Count,
            CodexAction.Regions => view.Regions.Count,
            CodexAction.Skills => view.Skills.Count,
            CodexAction.Rewards => view.Rewards.Count,
            CodexAction.Ranking => view.Ranking.Count,
            _ => 0
        };

        private bool ServerPaged => tab != CodexAction.Overview && tab != CodexAction.Skills;

        private void Move(int direction)
        {
            if (view == null || pendingId != 0) return;
            int target = localOffset + direction * VisibleRows;
            if (target >= 0 && target < RowCount())
            {
                localOffset = target;
                Render();
                return;
            }

            if (!ServerPaged) return;
            if (direction > 0 && (long)serverOffset + PageSize < view.Total)
                Request(tab, serverOffset + PageSize, category);
            else if (direction < 0 && serverOffset > 0)
                openPreviousPage = Request(tab, Math.Max(0, serverOffset - PageSize), category);
        }

        private void ConfirmReset()
        {
            if (pendingId != 0 || view == null || !reset.Enabled) return;
            var box = new DXMessageBox("Reset all skills and refund spent CP?", "Monster Codex", DXMessageBoxButtons.YesNo);
            box.YesButton.MouseClick += (o, e) =>
            {
                if (tab == CodexAction.Skills && Visible)
                    Request(CodexAction.FreeReset, 0, category);
            };
        }

        private void UpdateCooldown()
        {
            if (tab != CodexAction.Skills || view == null)
            {
                reset.Enabled = false;
                return;
            }
            long seconds = Math.Max(0, view.NextFreeResetUnixSeconds - DateTimeOffset.UtcNow.ToUnixTimeSeconds());
            string value = !view.FreeResetEnabled ? "Free reset disabled" : seconds == 0 ? "Free reset available"
                : $"Free reset in {TimeSpan.FromSeconds(seconds):d\\d\\ hh\\h\\ mm\\m\\ ss\\s}";
            if (view.ItemResetEnabled) value += " | Scroll reset: inventory";
            if (cooldown.Text != value) cooldown.Text = value;
            reset.Enabled = pendingId == 0 && view.FreeResetEnabled && view.SpentPoints > 0 && seconds == 0;
        }

        private void Row(int index, string title, string detail, int percent = -1, string button = null, Action action = null)
        {
            names[index].Visible = details[index].Visible = true;
            names[index].Text = title;
            details[index].Text = detail;
            bars[index].Visible = percent >= 0;
            fills[index].Size = new Size(480 * Math.Clamp(percent, 0, 100) / 100, 4);
            rowActions[index] = action;
            actions[index].Visible = button != null;
            actions[index].Label.Text = button ?? "";
            actions[index].Enabled = action != null && pendingId == 0;
        }

        private static int Percent(int value, int maximum) =>
            maximum <= 0 ? 0 : (int)Math.Clamp(100L * value / maximum, 0, 100);

        private void Render()
        {
            rankingCategory.Visible = tab == CodexAction.Ranking;
            rankingCategory.Label.Text = Categories[category];
            rankingCategory.Enabled = pendingId == 0;
            reset.Visible = cooldown.Visible = tab == CodexAction.Skills;
            cooldown.Text = "";
            for (int i = 0; i < tabs.Length; i++)
                tabs[i].Enabled = pendingId == 0;
            for (int i = 0; i < VisibleRows; i++)
            {
                names[i].Visible = details[i].Visible = actions[i].Visible = bars[i].Visible = false;
                rowActions[i] = null;
            }

            previous.Enabled = next.Enabled = false;
            pageLabel.Text = "";
            if (view == null)
            {
                balance.Text = "Collection Points: --";
                UpdateCooldown();
                return;
            }
            balance.Text = $"Available: {view.AvailablePoints:N0} CP     Spent: {view.SpentPoints:N0}     Lifetime: {view.EarnedPoints:N0}";
            if (tab == CodexAction.Nemesis)
            {
                int stage = view.HuntStage;
                Row(0, "BV Nemesis hunt", view.HuntHint ?? "Refresh for a clue.", -1,
                    stage == 1 ? "Inspect camp" : stage >= 2 ? "Use bait" : null,
                    stage == 0 ? null : () => Request(stage == 1 ? CodexAction.FollowTrace : CodexAction.UseBait, 0, 0));
                Row(1, $"BV Nemesis Hunter: {view.HuntFragments}/3", "Collect three trophy fragments to unlock the Codex title.",
                    Percent(view.HuntFragments, 3));
                return;
            }
            int count = RowCount();
            int total = ServerPaged ? view.Total : count;
            previous.Enabled = pendingId == 0 && (localOffset > 0 || ServerPaged && serverOffset > 0);
            next.Enabled = pendingId == 0 && (localOffset + VisibleRows < count || ServerPaged && (long)serverOffset + PageSize < total);
            pageLabel.Text = total == 0 ? "No entries" : $"{serverOffset + localOffset + 1}-{serverOffset + Math.Min(count, localOffset + VisibleRows)} / {total}";
            if (tab == CodexAction.Ranking) pageLabel.Text += $" | Your rank: {(view.OwnRank > 0 ? view.OwnRank.ToString() : "--")}";
            if (count == 0)
                Row(0, tab == CodexAction.Overview ? "Your collection" : "No entries",
                    tab == CodexAction.Overview ? "Discover monsters and claim achievements to unlock titles." : "Nothing to display on this page.");

            for (int i = 0; i < VisibleRows && localOffset + i < count; i++)
            {
                int j = localOffset + i;
                switch (tab)
                {
                    case CodexAction.Overview:
                        Row(i, view.Titles[j], "Unlocked collection title");
                        break;
                    case CodexAction.Monsters:
                    case CodexAction.Bosses:
                        var monster = view.Monsters[j];
                        Row(i, monster.Name, $"{monster.Region} | Kills: {monster.Kills:N0}/{monster.RequiredKills:N0} | Rank {monster.Rank}/{monster.MaximumRank}",
                            Percent(monster.Kills, monster.RequiredKills));
                        break;
                    case CodexAction.Regions:
                        var region = view.Regions[j];
                        Row(i, region.Name, $"{region.Mastered}/{region.Eligible} mastered | {region.Percent}% | Rewards: {region.AwardedTier}/4", region.Percent);
                        break;
                    case CodexAction.Skills:
                        var skill = view.Skills[j];
                        Row(i, $"{skill.Branch} - {skill.Id.Replace('_', ' ')}",
                            $"Rank {skill.Rank}/{skill.MaximumRank} | Bonus +{skill.BonusPercent}% | Requires: {skill.Requires ?? "None"} {(skill.RequiredRank > 0 ? skill.RequiredRank.ToString() : "")}",
                            Percent(skill.Rank, skill.MaximumRank), skill.NextCost > 0 ? $"{skill.NextCost:N0} CP" : "MAX",
                            skill.CanPurchase ? () => Request(CodexAction.PurchaseSkill, 0, category, skill.Id, skill.Rank) : null);
                        break;
                    case CodexAction.Rewards:
                        var reward = view.Rewards[j];
                        string item = reward.ItemIndex > 0 ? $" | Item #{reward.ItemIndex} x{reward.ItemCount}" : "";
                        Row(i, reward.Name, $"{reward.Progress}/{reward.Target} {reward.Requirement} | +{reward.Points} CP | {reward.Title}{item}",
                            Percent(reward.Progress, reward.Target), reward.Claimed ? "Claimed" : "Claim",
                            !reward.Claimed && reward.Progress >= reward.Target
                                ? () => Request(CodexAction.ClaimReward, serverOffset, category, reward.Id) : null);
                        break;
                    case CodexAction.Ranking:
                        var rank = view.Ranking[j];
                        Row(i, $"#{rank.Rank}  {rank.Name}", $"{rank.Class} | Level {rank.Level} | Score: {rank.Score:N0}");
                        break;
                }
            }
            UpdateCooldown();
        }
    }
}
