using Client.Controls;
using Client.Envir;
using Library;
using System;
using System.Drawing;
using System.Linq;
using C = Library.Network.ClientPackets;
using S = Library.Network.ServerPackets;

namespace Client.Scenes.Views
{
    public sealed class TaoistPetDialog : DXWindow
    {
        public override WindowType Type => WindowType.None;
        public override bool CustomSize => false;
        public override bool AutomaticVisibility => false;

        private readonly DXLabel status, experience, awakening, health, damage, defence, lifeSteal;
        private DateTime nextRefresh;
        private bool available;
        private DXLabel modeLabel;
        private readonly DXLabel[] slots = new DXLabel[6];
        private static readonly string[] SlotNames = { "Weapon", "Armor", "Soul", "Skill I", "Skill II", "Skill III" };
        private static readonly string[] TierNames = { "None", "Bone Guardian", "Soul Knight", "Infernal Guardian", "Abyssal Overlord" };

        public TaoistPetDialog()
        {
            Size = new Size(400, 440);
            Movable = true;
            Sort = true;
            HasFooter = false;
            DropShadow = true;
            TitleLabel.Text = "Companion Evolution";
            status = MakeLabel(16, 40, "Waiting for server...");
            experience = MakeLabel(16, 64, "");
            awakening = MakeLabel(16, 88, "");
            for (int i = 0; i < slots.Length; i++)
                slots[i] = MakeLabel(16, 116 + i * 22, SlotNames[i] + ": --");
            health = MakeLabel(16, 252, "");
            damage = MakeLabel(16, 274, "");
            defence = MakeLabel(16, 296, "");
            lifeSteal = MakeLabel(16, 318, "");
            modeLabel = MakeLabel(16, 344, "Mode: --");
            AddMode(16, "Attack + move", PetMode.Both);
            AddMode(128, "Follow", PetMode.Move);
            AddMode(196, "Attack only", PetMode.Attack);
            AddMode(300, "Stay", PetMode.None);
            var refresh = new DXLabel { Parent = this, Location = new Point(16, 410), Text = "Refresh status", ForeColour = Color.Gold, IsControl = true };
            refresh.MouseClick += (o, e) => RequestStatus();
            var install = new DXLabel { Parent = this, Location = new Point(180, 410), Text = "Install selected Soul", ForeColour = Color.Gold, IsControl = true };
            install.MouseClick += (o, e) =>
            {
                if (!available || GameScene.Game == null || GameScene.Game.Observer || CEnvir.Connection == null) return;
                var cell = DXItemCell.SelectedCell;
                if (cell == null || cell.GridType != GridType.Inventory || cell.Item?.Info == null)
                {
                    DXMessageBox.Show("Select a Soul Stone in your inventory first.", "Companion");
                    return;
                }
                CEnvir.Enqueue(new C.TaoistSoulQuoteRequest { InventorySlot = cell.Slot, ItemIndex = cell.Item.Info.Index });
            };
        }

        private void AddMode(int x, string text, PetMode mode)
        {
            var label = new DXLabel { Parent = this, Location = new Point(x, 380), Text = text, ForeColour = Color.Gold, IsControl = true };
            label.MouseClick += (o, e) =>
            {
                if (!available || GameScene.Game == null || GameScene.Game.Observer || CEnvir.Connection == null) return;
                CEnvir.Enqueue(new C.ChangePetMode { Mode = mode });
            };
        }

        private DXLabel MakeLabel(int x, int y, string text) => new DXLabel
        {
            Parent = this, Location = new Point(x, y), Text = text, ForeColour = Color.White, IsControl = false
        };

        public void RequestStatus()
        {
            if (GameScene.Game == null || GameScene.Game.Observer || CEnvir.Connection == null) return;
            if (CEnvir.Now < nextRefresh) return;
            nextRefresh = CEnvir.Now.AddSeconds(2);
            CEnvir.Enqueue(new C.TaoistPetStatusRequest());
        }

        public void ApplyStatus(S.TaoistPetStatus p)
        {
            available = p.Available;
            modeLabel.Text = p.Available ? $"Mode: {p.Mode} (all pets)" : "Mode: --";
            health.Text = p.Active ? $"HP: {p.CurrentHP:N0} / {p.MaxHP:N0}" : "HP: --";
            damage.Text = p.Active ? $"DC: {p.MinDC:N0} - {p.MaxDC:N0}" : "DC: --";
            defence.Text = p.Active ? $"AC: {p.MinAC:N0}-{p.MaxAC:N0}   MR: {p.MinMR:N0}-{p.MaxMR:N0}" : "AC / MR: --";
            lifeSteal.Text = p.Active ? $"Life Steal (stat): {p.LifeSteal}%" : "Life Steal: --";
            string tier = p.Tier >= 0 && p.Tier < TierNames.Length ? TierNames[p.Tier] : "Unknown";
            status.Text = p.Available ? $"{tier} - Lv. {p.Level} ({(p.Active ? "Active" : "Inactive")})" : "Companion unavailable";
            experience.Text = !p.Available ? "" : p.Level >= 100 ? "EXP: MAX" : $"EXP: {p.Experience:N0} / {p.RequiredExperience:N0}";
            awakening.Text = p.Available ? (p.Awakened ? "Awakening: Active" : "Awakening: Locked / disabled") : "";
            for (int i = 0; i < slots.Length; i++)
            {
                int required = p.RequiredLevels != null && i < p.RequiredLevels.Count ? p.RequiredLevels[i] : int.MaxValue;
                int index = p.EquipmentIndices != null && i < p.EquipmentIndices.Count ? p.EquipmentIndices[i] : 0;
                slots[i].Text = SlotNames[i] + ": " + (!p.Available ? "--" : p.Level < required ? $"Locked (Lv. {required})" : index == 0 ? "Empty" : (Globals.ItemInfoList.Binding.FirstOrDefault(x => x.Index == index)?.ItemName ?? $"Item #{index}"));
                slots[i].ForeColour = p.Available && p.Level >= required ? Color.Gold : Color.Gray;
            }
        }
    }
}
