using MirDB;

namespace Library.SystemModels
{
    // One offer is one configurable bundle paid with its profile's token item.
    public sealed class MythicRiftShopOffer : DBObject
    {
        public MythicRiftInfo Profile
        {
            get => _Profile;
            set
            {
                if (_Profile == value) return;
                var old = _Profile;
                _Profile = value;
                OnChanged(old, value, nameof(Profile));
            }
        }
        private MythicRiftInfo _Profile;

        public ItemInfo Item
        {
            get => _Item;
            set
            {
                if (_Item == value) return;
                var old = _Item;
                _Item = value;
                OnChanged(old, value, nameof(Item));
            }
        }
        private ItemInfo _Item;

        public int Price
        {
            get => _Price;
            set
            {
                if (_Price == value) return;
                var old = _Price;
                _Price = value;
                OnChanged(old, value, nameof(Price));
            }
        }
        private int _Price = 10;

        public int Quantity
        {
            get => _Quantity;
            set
            {
                if (_Quantity == value) return;
                var old = _Quantity;
                _Quantity = value;
                OnChanged(old, value, nameof(Quantity));
            }
        }
        private int _Quantity = 1;

        public int MinimumRiftLevel
        {
            get => _MinimumRiftLevel;
            set
            {
                if (_MinimumRiftLevel == value) return;
                var old = _MinimumRiftLevel;
                _MinimumRiftLevel = value;
                OnChanged(old, value, nameof(MinimumRiftLevel));
            }
        }
        private int _MinimumRiftLevel = 1;

        public bool Enabled
        {
            get => _Enabled;
            set
            {
                if (_Enabled == value) return;
                var old = _Enabled;
                _Enabled = value;
                OnChanged(old, value, nameof(Enabled));
            }
        }
        private bool _Enabled = false;

        public string Validate() => ValidateDefinition(Profile, Item, Price, Quantity, MinimumRiftLevel);
        public static string ValidateDefinition(MythicRiftInfo profile, ItemInfo item, int price, int quantity, int minimum)
        {
            if (profile == null || profile.TokenItem == null || profile.TokenItem.StackSize <= 0 ||
                profile.TokenItem.ItemEffect == ItemEffect.Experience) return "Select a Rift profile with a valid token item.";
            if (item == null || item == profile.TokenItem || item.ItemEffect == ItemEffect.Experience)
                return "Select a reward item distinct from the payment token.";
            if (!MythicRiftShopRules.ValidOffer(price, quantity, minimum, item.StackSize))
                return "Invalid price, bundle quantity, unlock level or attachment count.";
            if (minimum > profile.MaximumRiftLevel) return "Required Rift unlock exceeds profile maximum.";
            return null;
        }
    }
}
