using System.Linq;
using MirDB;

namespace Library.SystemModels
{
    // Registered LootBox item definitions are reserved even when disabled.
    public sealed class MythicChestInfo : DBObject
    {
        public ItemInfo ChestItem
        {
            get => _ChestItem;
            set
            {
                if (_ChestItem == value) return;
                var old = _ChestItem; _ChestItem = value;
                OnChanged(old, value, nameof(ChestItem));
            }
        }
        private ItemInfo _ChestItem;

        public bool Enabled
        {
            get => _Enabled;
            set
            {
                if (_Enabled == value) return;
                var old = _Enabled; _Enabled = value;
                OnChanged(old, value, nameof(Enabled));
            }
        }
        private bool _Enabled = false;

        public int PityThreshold
        {
            get => _PityThreshold;
            set
            {
                if (_PityThreshold == value) return;
                var old = _PityThreshold; _PityThreshold = value;
                OnChanged(old, value, nameof(PityThreshold));
            }
        }
        private int _PityThreshold = 20;

        public int PityRarity
        {
            get => _PityRarity;
            set
            {
                if (_PityRarity == value) return;
                var old = _PityRarity; _PityRarity = value;
                OnChanged(old, value, nameof(PityRarity));
            }
        }
        private int _PityRarity = 3;
        [Association("MythicChestContents", true)]
        public DBBindingList<MythicChestLoot> Contents { get; set; }

        public string Validate()
        {
            if (ChestItem == null || ChestItem.ItemType != ItemType.LootBox || ChestItem.StackSize != 1)
                return "Use a dedicated LootBox item with StackSize 1.";
            if (PityThreshold < 0 || PityThreshold > MythicChestRules.MaximumPity || PityRarity < 1 || PityRarity > 4)
                return "Invalid pity threshold or minimum rarity.";
            var rows = Contents.Where(x => x.Enabled).ToArray();
            if (rows.Length == 0 || rows.Length > MythicChestRules.MaximumEntries || rows.Any(x => x.Validate() != null))
                return "Configure 1-100 valid enabled loot entries.";
            if (PityThreshold > 0 && !rows.Any(x => x.Rarity >= PityRarity))
                return "Pity pool is empty.";
            return null;
        }
    }

    public sealed class MythicChestLoot : DBObject
    {
        [Association("MythicChestContents")]
        public MythicChestInfo Chest
        {
            get => _Chest;
            set
            {
                if (_Chest == value) return;
                var old = _Chest; _Chest = value;
                OnChanged(old, value, nameof(Chest));
            }
        }
        private MythicChestInfo _Chest;

        public ItemInfo Item
        {
            get => _Item;
            set
            {
                if (_Item == value) return;
                var old = _Item; _Item = value;
                OnChanged(old, value, nameof(Item));
            }
        }
        private ItemInfo _Item;

        public int Quantity
        {
            get => _Quantity;
            set
            {
                if (_Quantity == value) return;
                var old = _Quantity; _Quantity = value;
                OnChanged(old, value, nameof(Quantity));
            }
        }
        private int _Quantity = 1;

        public int Weight
        {
            get => _Weight;
            set
            {
                if (_Weight == value) return;
                var old = _Weight; _Weight = value;
                OnChanged(old, value, nameof(Weight));
            }
        }
        private int _Weight = 100;

        public int Rarity
        {
            get => _Rarity;
            set
            {
                if (_Rarity == value) return;
                var old = _Rarity; _Rarity = value;
                OnChanged(old, value, nameof(Rarity));
            }
        }
        private int _Rarity = 0;

        public bool Enabled
        {
            get => _Enabled;
            set
            {
                if (_Enabled == value) return;
                var old = _Enabled; _Enabled = value;
                OnChanged(old, value, nameof(Enabled));
            }
        }
        private bool _Enabled = false;
        public string Validate()
        {
            if (Chest == null || Item == null || Item == Chest.ChestItem || Item.ItemEffect == ItemEffect.Experience ||
                Item.ItemType == ItemType.LootBox) return "Select an ordinary non-LootBox reward.";
            if (Weight < 1 || Weight > MythicChestRules.MaximumWeight || Rarity < 0 || Rarity > 4 ||
                Quantity < 1 || Quantity > 10000 || !MythicRiftRewards.Fits(Quantity, Item.StackSize, 0, 0))
                return "Invalid quantity, weight, rarity or stack limit.";
            return null;
        }
    }
}
