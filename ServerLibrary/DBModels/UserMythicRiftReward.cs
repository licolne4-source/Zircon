using Library.SystemModels;
using MirDB;

namespace Server.DBModels
{
    // Persistent outbox. Delivered receipts survive mail deletion and prevent repeat delivery.
    [UserObject]
    public sealed class UserMythicRiftReward : DBObject
    {
        [Association("MythicRiftRewards")]
        public AccountInfo Account
        {
            get => _Account;
            set
            {
                if (_Account == value) return;
                var old = _Account;
                _Account = value;
                OnChanged(old, value, nameof(Account));
            }
        }
        private AccountInfo _Account;

        public string RunId
        {
            get => _RunId;
            set
            {
                if (_RunId == value) return;
                var old = _RunId;
                _RunId = value;
                OnChanged(old, value, nameof(RunId));
            }
        }
        private string _RunId = "";

        public string ProfileName
        {
            get => _ProfileName;
            set
            {
                if (_ProfileName == value) return;
                var old = _ProfileName;
                _ProfileName = value;
                OnChanged(old, value, nameof(ProfileName));
            }
        }
        private string _ProfileName = "";

        public int Level
        {
            get => _Level;
            set
            {
                if (_Level == value) return;
                var old = _Level;
                _Level = value;
                OnChanged(old, value, nameof(Level));
            }
        }
        private int _Level = 1;

        public ItemInfo RewardItem
        {
            get => _RewardItem;
            set
            {
                if (_RewardItem == value) return;
                var old = _RewardItem;
                _RewardItem = value;
                OnChanged(old, value, nameof(RewardItem));
            }
        }
        private ItemInfo _RewardItem;

        public int RewardQuantity
        {
            get => _RewardQuantity;
            set
            {
                if (_RewardQuantity == value) return;
                var old = _RewardQuantity;
                _RewardQuantity = value;
                OnChanged(old, value, nameof(RewardQuantity));
            }
        }
        private int _RewardQuantity = 0;

        public ItemInfo TokenItem
        {
            get => _TokenItem;
            set
            {
                if (_TokenItem == value) return;
                var old = _TokenItem;
                _TokenItem = value;
                OnChanged(old, value, nameof(TokenItem));
            }
        }
        private ItemInfo _TokenItem;

        public int TokenQuantity
        {
            get => _TokenQuantity;
            set
            {
                if (_TokenQuantity == value) return;
                var old = _TokenQuantity;
                _TokenQuantity = value;
                OnChanged(old, value, nameof(TokenQuantity));
            }
        }
        private int _TokenQuantity = 0;

        public bool Delivered
        {
            get => _Delivered;
            set
            {
                if (_Delivered == value) return;
                var old = _Delivered;
                _Delivered = value;
                OnChanged(old, value, nameof(Delivered));
            }
        }
        private bool _Delivered = false;

        public bool NeedsReview
        {
            get => _NeedsReview;
            set
            {
                if (_NeedsReview == value) return;
                var old = _NeedsReview;
                _NeedsReview = value;
                OnChanged(old, value, nameof(NeedsReview));
            }
        }
        private bool _NeedsReview = false;

        public System.DateTime EarnedAt
        {
            get => _EarnedAt;
            set
            {
                if (_EarnedAt == value) return;
                var old = _EarnedAt;
                _EarnedAt = value;
                OnChanged(old, value, nameof(EarnedAt));
            }
        }
        private System.DateTime _EarnedAt;

        public int ShopOfferIndex
        {
            get => _ShopOfferIndex;
            set
            {
                if (_ShopOfferIndex == value) return;
                int old = _ShopOfferIndex; _ShopOfferIndex = value;
                OnChanged(old, value, nameof(ShopOfferIndex));
            }
        }
        private int _ShopOfferIndex;

        public int ShopTokenCost
        {
            get => _ShopTokenCost;
            set
            {
                if (_ShopTokenCost == value) return;
                int old = _ShopTokenCost; _ShopTokenCost = value;
                OnChanged(old, value, nameof(ShopTokenCost));
            }
        }
        private int _ShopTokenCost;

        public ItemInfo ShopPaymentItem
        {
            get => _ShopPaymentItem;
            set
            {
                if (_ShopPaymentItem == value) return;
                var old = _ShopPaymentItem; _ShopPaymentItem = value;
                OnChanged(old, value, nameof(ShopPaymentItem));
            }
        }
        private ItemInfo _ShopPaymentItem;

        public int ChestDefinitionIndex
        {
            get => _ChestDefinitionIndex;
            set
            {
                if (_ChestDefinitionIndex == value) return;
                var old = _ChestDefinitionIndex; _ChestDefinitionIndex = value;
                OnChanged(old, value, nameof(ChestDefinitionIndex));
            }
        }
        private int _ChestDefinitionIndex;

        public int ChestInputItemIndex
        {
            get => _ChestInputItemIndex;
            set
            {
                if (_ChestInputItemIndex == value) return;
                var old = _ChestInputItemIndex; _ChestInputItemIndex = value;
                OnChanged(old, value, nameof(ChestInputItemIndex));
            }
        }
        private int _ChestInputItemIndex;

        public int ChestRarity
        {
            get => _ChestRarity;
            set
            {
                if (_ChestRarity == value) return;
                var old = _ChestRarity; _ChestRarity = value;
                OnChanged(old, value, nameof(ChestRarity));
            }
        }
        private int _ChestRarity;

        public int ChestPityBefore
        {
            get => _ChestPityBefore;
            set
            {
                if (_ChestPityBefore == value) return;
                var old = _ChestPityBefore; _ChestPityBefore = value;
                OnChanged(old, value, nameof(ChestPityBefore));
            }
        }
        private int _ChestPityBefore;

        public int ChestPityAfter
        {
            get => _ChestPityAfter;
            set
            {
                if (_ChestPityAfter == value) return;
                var old = _ChestPityAfter; _ChestPityAfter = value;
                OnChanged(old, value, nameof(ChestPityAfter));
            }
        }
        private int _ChestPityAfter;

        protected override void OnDeleted()
        {
            Account = null;
            base.OnDeleted();
        }
    }
}
