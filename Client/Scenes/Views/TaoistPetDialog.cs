using Client.Controls;
using Client.Envir;
using Library;
using System;
using System.Drawing;
using C = Library.Network.ClientPackets;
using S = Library.Network.ServerPackets;

namespace Client.Scenes.Views
{
    public sealed class TaoistPetDialog : DXWindow
    {
        public override WindowType Type => WindowType.None;
        public override bool CustomSize => false;
        public override bool AutomaticVisibility => false;
        private static readonly string[] Names = { "Skeleton", "Dead", "Demonic Creature", "Jin Skeleton", "Shinsu" };
        private static readonly string[] Talents = { "Destruction", "Protection", "Soul Mastery" };
        private static readonly string[] Stages = { "Normal", "Enhanced", "Ascended", "Legendary" };
        private readonly DXLabel[] selectors = new DXLabel[5], ranks = new DXLabel[3], buttons = new DXLabel[3];
        private readonly DXLabel status, experience, points, evolution;
        private DateTime nextRefresh;
        private int selected = 1, spent, earned;
        private bool ready;

        public TaoistPetDialog()
        {
            Size = new Size(440, 350);
            Movable = true; Sort = true; HasFooter = false; DropShadow = true;
            TitleLabel.Text = "Taoist Pet Mastery";
            for (int i = 0; i < Names.Length; i++)
            {
                int kind = i + 1;
                selectors[i] = Label(16, 42 + i * 26, Names[i], true);
                selectors[i].MouseClick += (_, _) => SelectPet(kind);
            }
            status = Label(170, 42, "Waiting for server...", false);
            experience = Label(170, 68, "", false);
            evolution = Label(170, 94, "", false);
            points = Label(16, 184, "", false);
            for (int i = 0; i < Talents.Length; i++)
            {
                int talent = i;
                ranks[i] = Label(16, 214 + i * 32, Talents[i] + ": --", false);
                buttons[i] = Label(365, 214 + i * 32, "+ Add", true);
                buttons[i].MouseClick += (_, _) =>
                {
                    if (!ready || spent >= earned || !CanRequest()) return;
                    ready = false;
                    CEnvir.Enqueue(new C.NativePetSpend { Kind = selected, Talent = talent, ExpectedSpent = spent });
                };
            }
            SelectPet(1);
        }

        private DXLabel Label(int x, int y, string text, bool clickable) => new DXLabel
        {
            Parent = this, Location = new Point(x, y), Text = text,
            ForeColour = clickable ? Color.Gold : Color.White, IsControl = clickable
        };

        private bool CanRequest() => GameScene.Game != null && !GameScene.Game.Observer && CEnvir.Connection != null;
        private void SelectPet(int kind)
        {
            selected = kind; ready = false; spent = earned = 0;
            for (int i = 0; i < selectors.Length; i++)
                selectors[i].ForeColour = i + 1 == selected ? Color.LimeGreen : Color.Gold;
            status.Text = Names[kind - 1] + " - loading...";
            experience.Text = evolution.Text = points.Text = "";
            for (int i = 0; i < ranks.Length; i++) ranks[i].Text = Talents[i] + ": --";
            nextRefresh = DateTime.MinValue;
            if (IsVisible) RequestStatus();
        }

        public void RequestStatus()
        {
            if (!CanRequest() || CEnvir.Now < nextRefresh) return;
            nextRefresh = CEnvir.Now.AddSeconds(2);
            CEnvir.Enqueue(new C.NativePetStatusRequest { Kind = selected });
        }

        public void ApplyStatus(S.NativePetStatus p)
        {
            if (p.Kind != selected) return;
            ready = p.Available && p.SkillTreeEnabled;
            earned = p.Earned; spent = p.Destruction + p.Protection + p.SoulMastery;
            status.Text = p.Available ? $"Level {p.Level}/100 | Active: {p.ActiveCount}" : "Progression unavailable";
            experience.Text = p.Level >= 100 ? "EXP: MAX" : $"EXP: {p.Experience:N0}/{p.RequiredExperience:N0}";
            evolution.Text = p.Level >= 100 ? "Awakening milestone" : Stages[Math.Clamp(p.Stage - 1, 0, 3)];
            points.Text = $"Skill points: {Math.Max(0, earned - spent)} / {earned}";
            int[] values = { p.Destruction, p.Protection, p.SoulMastery };
            for (int i = 0; i < ranks.Length; i++)
            {
                ranks[i].Text = $"{Talents[i]}: {values[i]}/20";
                buttons[i].ForeColour = ready && spent < earned ? Color.Gold : Color.Gray;
            }
        }

        // Legacy status is intentionally ignored by the native progression window.
        public void ApplyStatus(S.TaoistPetStatus p) { }
    }
}
