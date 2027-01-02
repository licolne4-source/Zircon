using Client.Controls;
using Client.Envir;
using Client.UserModels;
using Library;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using C = Library.Network.ClientPackets;
using S = Library.Network.ServerPackets;

namespace Client.Scenes.Views
{
    public sealed class EquipmentForgeDialog : DXWindow
    {
        public override WindowType Type => WindowType.None;
        public override bool CustomSize => false;
        public override bool AutomaticVisibility => false;

        private readonly DXLabel _item, _quote, _bonus, _status, _rune1, _rune2, _rune3;
        private readonly DXButton _upgrade;
        private readonly Dictionary<ForgeRuneType, DXButton> _runeButtons = new Dictionary<ForgeRuneType, DXButton>();
        private S.ZirconForgeState _state;
        private int _slot = (int)EquipmentSlot.Weapon, _requestId;
        private bool _opened;

        public EquipmentForgeDialog()
        {
            TitleLabel.Text = "Equipment Forge";
            SetClientSize(new Size(536, 398));
            DropShadow = true;

            LabelAt("Choose equipped item", 6, 4, 524, 20);
            var slots = new[] { EquipmentSlot.Weapon, EquipmentSlot.Armour, EquipmentSlot.Helmet,
                EquipmentSlot.Necklace, EquipmentSlot.Shield, EquipmentSlot.BraceletL, EquipmentSlot.BraceletR,
                EquipmentSlot.RingL, EquipmentSlot.RingR, EquipmentSlot.Shoes };
            var names = new[] { "Weapon", "Armour", "Helmet", "Necklace", "Shield", "Bracelet L",
                "Bracelet R", "Ring L", "Ring R", "Shoes" };
            for (int i = 0; i < slots.Length; i++)
            {
                int slot = (int)slots[i];
                ButtonAt(names[i], 6 + (i % 5) * 105, 25 + (i / 5) * 24, 101, () => Inspect(slot));
            }

            _item = LabelAt("Choose an item", 6, 78, 524, 22);
            _quote = LabelAt("", 6, 100, 524, 38);
            _bonus = LabelAt("", 6, 139, 524, 35);
            _upgrade = ButtonAt("Upgrade", 6, 176, 120, ConfirmUpgrade);
            ButtonAt("Refresh", 132, 176, 96, () => Inspect(_slot));

            _rune1 = LabelAt("Offense (+3): Locked", 6, 204, 524, 20);
            AddRune(ForgeRuneType.Blood, 6, 225, 125);
            AddRune(ForgeRuneType.Fury, 137, 225, 125);

            _rune2 = LabelAt("Precision (+6): Locked", 6, 251, 524, 20);
            AddRune(ForgeRuneType.Precision, 6, 272, 125);
            AddRune(ForgeRuneType.Agility, 137, 272, 125);

            _rune3 = LabelAt("Defense (+9): Locked", 6, 298, 524, 20);
            AddRune(ForgeRuneType.Evasion, 6, 319, 125);
            AddRune(ForgeRuneType.Vitality, 137, 319, 125);
            AddRune(ForgeRuneType.Spirit, 268, 319, 125);
            AddRune(ForgeRuneType.Guard, 399, 319, 125);
            _status = LabelAt("", 6, 345, 524, 48);
            DisableActions();
        }

        private DXLabel LabelAt(string text, int x, int y, int width, int height) => new DXLabel
        {
            Parent = this, Location = new Point(ClientArea.X + x, ClientArea.Y + y),
            AutoSize = false, Size = new Size(width, height), Text = text,
            DrawFormat = TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix,
            IsControl = false
        };

        private DXButton ButtonAt(string text, int x, int y, int width, Action action)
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

        private void AddRune(ForgeRuneType rune, int x, int y, int width)
        {
            _runeButtons[rune] = ButtonAt(ForgeRuneRules.Label(rune), x, y, width, () => ConfirmRune(rune));
            _runeButtons[rune].Hint = ForgeRuneRules.Material(rune);
        }

        private void DisableActions()
        {
            _upgrade.Enabled = false;
            foreach (DXButton button in _runeButtons.Values) button.Enabled = false;
        }

        public void ToggleWindow()
        {
            if (Visible) { Visible = false; return; }
            Visible = true;
            _opened = true;
            Inspect(_slot);
        }

        public override void OnVisibleChanged(bool oValue, bool nValue)
        {
            base.OnVisibleChanged(oValue, nValue);
            if (nValue || !_opened) return;
            _opened = false;
            _state = null;
            DisableActions();
            CEnvir.Enqueue(new C.ZirconForgeRequest { Action = ForgeWindowAction.Close, RequestId = ++_requestId });
        }

        private void Inspect(int slot)
        {
            _slot = slot;
            _state = null;
            DisableActions();
            _item.Text = ((EquipmentSlot)slot).ToString();
            _quote.Text = "";
            _bonus.Text = "";
            _rune1.Text = "Offense (+3)";
            _rune2.Text = "Precision (+6)";
            _rune3.Text = "Defense (+9)";
            _status.Text = "Requesting preview... Use Refresh if needed.";
            CEnvir.Enqueue(new C.ZirconForgeRequest
            {
                Action = ForgeWindowAction.Inspect, Slot = slot, RequestId = ++_requestId
            });
        }

        public void ProcessState(S.ZirconForgeState p)
        {
            if (!Visible || !_opened || p.RequestId != _requestId || p.Slot != _slot) return;
            _state = p;
            DisableActions();
            _status.Text = p.Message ?? "";
            if (p.Token == 0) return;

            _item.Text = p.ItemName + " | Forge +" + p.Rank + " | Pity: " + p.Failures;
            _quote.Text = p.Rank >= 10 ? "Maximum rank" :
                "Chance: " + p.Chance + "% | Gold: " + p.GoldCost.ToString("N0") +
                (p.MaterialCount > 0 ? " | " + p.MaterialName + " x" + p.MaterialCount : "") +
                "\n" + p.UpgradeReason;
            _bonus.Text = p.Rank >= 10 ? "" : "On success: " + p.Bonus;
            _upgrade.Enabled = p.CanUpgrade;
            _upgrade.Hint = p.CanUpgrade ? "Failure retains rank and increases pity." : p.UpgradeReason;
            _rune1.Text = RuneLabel("Offense", 3, p.Rank, p.Rune1);
            _rune2.Text = RuneLabel("Precision", 6, p.Rank, p.Rune2);
            _rune3.Text = RuneLabel("Defense", 9, p.Rank, p.Rune3);
            foreach (var pair in _runeButtons)
            {
                var option = p.Options?.FirstOrDefault(x => x.Type == pair.Key);
                pair.Value.Enabled = p.RunesEnabled && option != null && option.Available;
                pair.Value.Hint = ForgeRuneRules.Material(pair.Key) + " (1) | " +
                    (option?.Reason ?? "Unavailable") + "\nReplacing destroys the old rune.";
            }
            if (string.IsNullOrEmpty(_status.Text))
                _status.Text = p.RunesEnabled ? "Rune bonuses have per-character caps. Preview valid for 30 seconds."
                    : "Rune insertion is disabled; earned runes remain active.";
        }

        private static string RuneLabel(string name, int required, int rank, ForgeRuneType type) =>
            name + " (+" + required + "): " + (rank < required ? "Locked" : ForgeRuneRules.Label(type));

        private void ConfirmUpgrade()
        {
            var quote = _state;
            if (quote == null || !quote.CanUpgrade || quote.Token == 0) return;
            var box = new DXMessageBox("Upgrade " + quote.ItemName + " to +" + (quote.Rank + 1) +
                "?\nChance: " + quote.Chance + "% | Gold: " + quote.GoldCost.ToString("N0") +
                (quote.MaterialCount > 0 ? "\n" + quote.MaterialName + " x" + quote.MaterialCount : "") +
                "\nFailure keeps rank, but costs gold/materials.", "Confirm Forge upgrade", DXMessageBoxButtons.YesNo);
            box.YesButton.MouseClick += (o, e) => Submit(quote, ForgeWindowAction.Upgrade, ForgeRuneType.None);
        }

        private void ConfirmRune(ForgeRuneType rune)
        {
            var quote = _state;
            if (quote == null || quote.Token == 0 || !quote.RunesEnabled ||
                quote.Options?.Any(x => x.Type == rune && x.Available) != true) return;
            var box = new DXMessageBox("Insert " + ForgeRuneRules.Label(rune) + " into " + quote.ItemName +
                "?\nConsumes 1 " + ForgeRuneRules.Material(rune) +
                ".\nAny rune already in this slot is permanently replaced.",
                "Confirm rune insertion", DXMessageBoxButtons.YesNo);
            box.YesButton.MouseClick += (o, e) => Submit(quote, ForgeWindowAction.InsertRune, rune);
        }

        private void Submit(S.ZirconForgeState quote, ForgeWindowAction action, ForgeRuneType rune)
        {
            if (!Visible || !_opened || quote != _state || quote.Token == 0 || quote.Slot != _slot) return;
            _state = null;
            DisableActions();
            _status.Text = "Processing... Use Refresh if needed.";
            CEnvir.Enqueue(new C.ZirconForgeRequest
            {
                Action = action, Slot = _slot, Token = quote.Token, Rune = rune, RequestId = ++_requestId
            });
        }
    }
}
