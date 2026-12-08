using Client.Controls;
using Client.Envir;
using Library;
using System;
using System.Drawing;
using C = Library.Network.ClientPackets;

namespace Client.Scenes.Views
{
    public sealed partial class GuildDialog
    {
        private DXTab ProgressTab, ShopTab;
        private DXLabel levelLabel, xpLabel, pointsLabel, passiveLabel, treasuryLabel;
        private readonly DXLabel[] talentRanks = new DXLabel[3];
        private readonly DXButton[] talentButtons = new DXButton[3];
        private readonly DXLabel[] blessingStates = new DXLabel[2];
        private readonly DXButton[] buyButtons = new DXButton[2];
        private DateTime nextProgressSync;
        private DXLabel partyContract, bossContract;

        private void CreateProgressTabs()
        {
            ProgressTab = CreateProgressTab("Progress");
            ShopTab = CreateProgressTab("Guild Shop");
            levelLabel = ProgressLabel(ProgressTab, 22, "");
            xpLabel = ProgressLabel(ProgressTab, 51, "");
            passiveLabel = ProgressLabel(ProgressTab, 88, "");
            ProgressLabel(ProgressTab, 115, "Levels 5, 10, 15, 20: +2% hunt XP and +3% hunt gold each.");
            pointsLabel = ProgressLabel(ProgressTab, 172, "");
            string[] talents = { "Recruitment", "Warehouse", "Bounty" };
            string[] effects = { "+2 member slots", "+5 storage slots", "+100 guild gold per boss" };
            for (int i = 0; i < talents.Length; i++)
            {
                string name = talents[i];
                int y = 207 + i * 58;
                talentRanks[i] = ProgressLabel(ProgressTab, y, "");
                ProgressLabel(ProgressTab, y + 20, effects[i]);
                talentButtons[i] = ActionButton(ProgressTab, y, "Learn", name, $"Spend 1 guild talent point on {name}? This is permanent.");
            }
            treasuryLabel = ProgressLabel(ShopTab, 22, "");
            ProgressLabel(ShopTab, 309, "Weekly contracts   |   Reset Monday 00:00 UTC");
            partyContract = ProgressLabel(ShopTab, 339, "");
            bossContract = ProgressLabel(ShopTab, 368, "");
            ProgressLabel(ShopTab, 401, "Rewards go directly to the guild treasury.");
            ProgressLabel(ShopTab, 53, "Blessings apply to all guild members for one hour.");
            foreach (GuildBlessing kind in Enum.GetValues<GuildBlessing>())
            {
                int i = (int)kind, y = 108 + i * 110;
                string effect = kind == GuildBlessing.Training ? "monster XP" : "monster gold";
                ProgressLabel(ShopTab, y, $"{kind}   +{GuildBonuses.Percent(kind)}% {effect}");
                int price = GuildBonuses.Price(kind);
                ProgressLabel(ShopTab, y + 25, $"Guild level {GuildBonuses.UnlockLevel(kind)}   |   {price:N0} gold");
                blessingStates[i] = ProgressLabel(ShopTab, y + 50, "");
                buyButtons[i] = ActionButton(ShopTab, y, "Buy", kind.ToString(), $"Spend {price:N0} guild gold on {kind} for one hour?");
            }
        }

        private DXTab CreateProgressTab(string title)
        {
            var tab = new DXTab
            {
                TabButton = { Label = { Text = title } }, Parent = GuildTabs,
                BackColour = Color.Empty, Location = new Point(0, 23)
            };
            tab.TabButton.MouseClick += (o, e) =>
            {
                BackgroundImage.Index = 261;
                CreatePanel.Visible = AddMemberPanel.Visible = TreasuryPanel.Visible = false;
                StoragePanel.Visible = WarPanel.Visible = CastlePanel.Visible = false;
                nextProgressSync = DateTime.MinValue;
            };
            return tab;
        }

        private static DXLabel ProgressLabel(DXTab tab, int y, string text) =>
            new DXLabel { Parent = tab, Text = text, Location = new Point(18, y), ForeColour = Color.White, Outline = true };

        private DXButton ActionButton(DXTab tab, int y, string label, string action, string prompt)
        {
            var button = new DXButton
            {
                Parent = tab, Location = new Point(350, y), Size = new Size(72, SmallButtonHeight),
                ButtonType = ButtonType.SmallButton, Label = { Text = label }
            };
            button.MouseClick += (o, e) =>
            {
                if (GuildInfo?.Progress == null) return;
                int index = GuildInfo.Progress.GuildIndex;
                var box = new DXMessageBox(prompt, tab.TabButton.Label.Text, DXMessageBoxButtons.YesNo);
                box.YesButton.MouseClick += (sender, args) =>
                    CEnvir.Enqueue(new C.GuildProgressAction { GuildIndex = index, Action = action });
            };
            return button;
        }

        public override void Process()
        {
            base.Process();
            if (!Visible || GuildInfo?.Progress == null || (!ProgressTab.Selected && !ShopTab.Selected)) return;
            if (CEnvir.Now < nextProgressSync) return;
            nextProgressSync = CEnvir.Now.AddSeconds(10);
            CEnvir.Enqueue(new C.GuildProgressAction { GuildIndex = GuildInfo.Progress.GuildIndex, Action = "Refresh" });
        }

        private void RefreshProgressTabs()
        {
            var progress = GuildInfo?.Progress;
            if (progress == null) return;
            levelLabel.Text = $"Guild level   {progress.Level} / 20";
            xpLabel.Text = progress.Required == 0 ? "Maximum level" : $"Hunt XP   {progress.Experience:N0} / {progress.Required:N0}";
            int tier = GuildBonuses.PassiveTier(progress.Level);
            passiveLabel.Text = $"Permanent bonuses   +{tier * 2}% monster XP   |   +{tier * 3}% monster gold";
            pointsLabel.Text = $"Guild talents   |   {progress.Points} unspent";
            talentRanks[0].Text = $"Recruitment   {progress.Recruitment}/8";
            talentRanks[1].Text = $"Warehouse   {progress.Warehouse}/8";
            talentRanks[2].Text = $"Bounty   {progress.Bounty}/8";
            bool leader = GuildInfo.Permission.HasFlag(GuildPermission.Leader);
            bool canLearn = leader && progress.Points > 0;
            talentButtons[0].Enabled = canLearn && progress.Recruitment < 8 && GuildInfo.MemberLimit < 100;
            talentButtons[1].Enabled = canLearn && progress.Warehouse < 8 && GuildInfo.StorageLimit < 500;
            talentButtons[2].Enabled = canLearn && progress.Bounty < 8;
            partyContract.Text = $"Party kills (2+ guildmates): {progress.PartyKills}/{GuildContracts.PartyTarget}   |   {GuildContracts.PartyReward:N0} gold";
            bossContract.Text = $"Boss kills: {progress.BossKills}/{GuildContracts.BossTarget}   |   {GuildContracts.BossReward:N0} gold";
            treasuryLabel.Text = $"Guild treasury   {GuildInfo.GuildFunds:N0} gold";
            foreach (GuildBlessing kind in Enum.GetValues<GuildBlessing>())
            {
                int seconds = kind == GuildBlessing.Training ? progress.TrainingSeconds : progress.FortuneSeconds;
                bool unlocked = progress.Level >= GuildBonuses.UnlockLevel(kind);
                bool affordable = GuildInfo.GuildFunds >= GuildBonuses.Price(kind);
                blessingStates[(int)kind].Text = seconds > 0 ? $"Active   {(seconds + 59) / 60} min left" :
                    !unlocked ? "Locked" : !affordable ? "Insufficient guild gold" : leader ? "Available" : "Guild leader purchase";
                buyButtons[(int)kind].Enabled = leader && unlocked && affordable && seconds == 0;
            }
        }
    }
}
