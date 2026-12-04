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
    public sealed class RelicDialog : DXWindow
    {
        public override WindowType Type => WindowType.None;
        public override bool CustomSize => false;
        public override bool AutomaticVisibility => false;
        private readonly DXLabel heading, details, experience, bonuses, points, activation, page, evolution, evolve;
        private readonly DXLabel[] talents = new DXLabel[3], buttons = new DXLabel[3];
        private readonly string[] names = { "Destruction", "Protection", "Mastery" };
        private S.RelicStatus status;
        private int selected;
        private DateTime nextRequest;

        public RelicDialog()
        {
            Size = new Size(460, 390);
            Movable = true; Sort = true; HasFooter = false; DropShadow = true;
            TitleLabel.Text = "Ancient Relics";
            var previous = Label(16, 40, "< Previous", true);
            page = Label(160, 40, "0 / 0", false);
            var next = Label(330, 40, "Next >", true);
            previous.MouseClick += (_, _) => Select(-1);
            next.MouseClick += (_, _) => Select(1);
            heading = Label(16, 68, "Waiting for server...", false);
            heading.ForeColour = Color.Gold;
            details = Label(16, 94, "", false);
            experience = Label(16, 120, "", false);
            bonuses = Label(16, 146, "", false);
            activation = Label(16, 172, "Activate", true);
            activation.MouseClick += (_, _) =>
            {
                if (HasSelection && !status.Active[selected] && CanRequest())
                    CEnvir.Enqueue(new C.RelicActivate { Index = status.Indices[selected] });
            };
            var refresh = Label(330, 172, "Refresh", true);
            refresh.MouseClick += (_, _) => RequestStatus();
            evolution = Label(16, 202, "", false);
            evolve = Label(365, 202, "Evolve", true);
            evolve.MouseClick += (_, _) =>
            {
                if (HasSelection && status.Evolution[selected] < 5 &&
                    status.Levels[selected] >= (status.Evolution[selected] + 1) * 10 && CanRequest())
                    CEnvir.Enqueue(new C.RelicEvolve { Index = status.Indices[selected], ExpectedStage = status.Evolution[selected] });
            };
            points = Label(16, 258, "", false);
            for (int i = 0; i < 3; i++)
            {
                int talent = i;
                talents[i] = Label(16, 285 + i * 27, names[i], false);
                buttons[i] = Label(365, 285 + i * 27, "+ Add", true);
                buttons[i].MouseClick += (_, _) =>
                {
                    if (!HasSelection || Rank(talent) >= 5 ||
                        Spent >= RelicProgression.TalentPoints(status.Levels[selected]) || !CanRequest()) return;
                    CEnvir.Enqueue(new C.RelicSpend { Index = status.Indices[selected], Talent = talent, ExpectedSpent = Spent });
                };
            }
            RenderStatus();
        }

        private DXLabel Label(int x, int y, string text, bool clickable) => new DXLabel
        {
            Parent = this, Location = new Point(x, y), Text = text,
            ForeColour = clickable ? Color.Gold : Color.White, IsControl = clickable
        };

        private bool HasSelection => status?.Indices != null && selected >= 0 && selected < status.Indices.Count;
        private int Rank(int i) => i == 0 ? status.Destruction[selected] : i == 1 ? status.Protection[selected] : status.Mastery[selected];
        private int Spent => Rank(0) + Rank(1) + Rank(2);
        private bool CanRequest()
        {
            if (GameScene.Game == null || GameScene.Game.Observer || CEnvir.Connection == null || CEnvir.Now < nextRequest) return false;
            nextRequest = CEnvir.Now.AddMilliseconds(500);
            return true;
        }

        private DateTime nextPoll;

        public void PollStatus()
        {
            if (CEnvir.Now < nextPoll || CEnvir.Now < nextRequest) return;
            nextPoll = CEnvir.Now.AddSeconds(3);
            RequestStatus();
        }

        public void RequestStatus()
        {
            if (CanRequest()) CEnvir.Enqueue(new C.RelicStatusRequest());
        }

        private void Select(int offset)
        {
            if (!HasSelection) return;
            selected = Math.Clamp(selected + offset, 0, status.Indices.Count - 1);
            RenderStatus();
        }

        public void ApplyStatus(S.RelicStatus packet)
        {
            int count = packet.Indices?.Count ?? -1;
            if (count < 0 || packet.Names?.Count != count || packet.Levels?.Count != count ||
                packet.Experience?.Count != count || packet.Active?.Count != count ||
                packet.Destruction?.Count != count || packet.Protection?.Count != count ||
                packet.Mastery?.Count != count || packet.Evolution?.Count != count ||
                packet.EvolutionMaterial?.Count != count || packet.EvolutionCount?.Count != count || packet.Hp?.Count != count ||
                packet.PvE?.Count != count || packet.PvP?.Count != count) return;
            int oldIndex = HasSelection ? status.Indices[selected] : -1;
            status = packet;
            selected = Math.Max(0, packet.Indices.IndexOf(oldIndex));
            RenderStatus();
        }

        private void RenderStatus()
        {
            bool available = HasSelection;
            page.Text = available ? $"{selected + 1} / {status.Indices.Count}" : "0 / 0";
            heading.Text = available ? status.Names[selected] : "No available relics";
            details.Text = available ? $"Level {status.Levels[selected]}/50 | {(RelicStage)Math.Clamp(status.Evolution[selected], 0, 5)}" : "";
            experience.Text = available ? (status.Levels[selected] == 50 ? "EXP: MAX" : $"EXP: {status.Experience[selected]:N0} / {RelicProgression.RequiredExperience(status.Levels[selected]):N0}") : "";
            bonuses.Text = available ? $"HP +{status.Hp[selected]} | PvE +{status.PvE[selected]/100m:0.##}% | PvP +{status.PvP[selected]/100m:0.##}%" : "";
            activation.Text = available && status.Active[selected] ? "Active" : "Activate";
            activation.ForeColour = available && !status.Active[selected] ? Color.Gold : Color.Gray;
            evolution.Text = !available ? "" : status.Evolution[selected] >= 5 ? "Final evolution achieved" :
                $"Next: {(RelicStage)(status.Evolution[selected] + 1)} at Lv.{(status.Evolution[selected] + 1) * 10}\n" +
                (status.EvolutionCount[selected] == 0 ? "No material required" :
                    $"{status.EvolutionMaterial[selected]} x{status.EvolutionCount[selected]}");
            evolve.ForeColour = available && status.Evolution[selected] < 5 &&
                status.Levels[selected] >= (status.Evolution[selected] + 1) * 10 ? Color.Gold : Color.Gray;
            int remaining = available ? Math.Max(0, RelicProgression.TalentPoints(status.Levels[selected]) - Spent) : 0;
            points.Text = $"Available talent points: {remaining}";
            for (int i = 0; i < 3; i++)
            {
                talents[i].Text = available ? $"{names[i]}: {Rank(i)}/5" : names[i] + ": --";
                buttons[i].ForeColour = available && remaining > 0 && Rank(i) < 5 ? Color.Gold : Color.Gray;
            }
        }
    }
}
