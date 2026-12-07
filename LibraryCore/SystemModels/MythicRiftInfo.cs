using MirDB;
using System.Linq;

namespace Library.SystemModels
{
    // One profile per native instance. These definitions are not live run state.
    public sealed class MythicRiftInfo : DBObject
    {
        [IsIdentity]
        public string Name
        {
            get => _Name;
            set
            {
                if (_Name == value) return;
                var old = _Name;
                _Name = value;
                OnChanged(old, value, nameof(Name));
            }
        }
        private string _Name = "";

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

        public InstanceInfo Instance
        {
            get => _Instance;
            set
            {
                if (_Instance == value) return;
                var old = _Instance;
                _Instance = value;
                OnChanged(old, value, nameof(Instance));
            }
        }
        private InstanceInfo _Instance;

        public ItemInfo KeyItem
        {
            get => _KeyItem;
            set
            {
                if (_KeyItem == value) return;
                var old = _KeyItem;
                _KeyItem = value;
                OnChanged(old, value, nameof(KeyItem));
            }
        }
        private ItemInfo _KeyItem;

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

        public MonsterInfo RequiredBoss
        {
            get => _RequiredBoss;
            set
            {
                if (_RequiredBoss == value) return;
                var old = _RequiredBoss;
                _RequiredBoss = value;
                OnChanged(old, value, nameof(RequiredBoss));
            }
        }
        private MonsterInfo _RequiredBoss;

        public int MinimumCharacterLevel
        {
            get => _MinimumCharacterLevel;
            set
            {
                if (_MinimumCharacterLevel == value) return;
                var old = _MinimumCharacterLevel;
                _MinimumCharacterLevel = value;
                OnChanged(old, value, nameof(MinimumCharacterLevel));
            }
        }
        private int _MinimumCharacterLevel = 1;

        public int MaximumRiftLevel
        {
            get => _MaximumRiftLevel;
            set
            {
                if (_MaximumRiftLevel == value) return;
                var old = _MaximumRiftLevel;
                _MaximumRiftLevel = value;
                OnChanged(old, value, nameof(MaximumRiftLevel));
            }
        }
        private int _MaximumRiftLevel = 30;

        public int MonsterTarget
        {
            get => _MonsterTarget;
            set
            {
                if (_MonsterTarget == value) return;
                var old = _MonsterTarget;
                _MonsterTarget = value;
                OnChanged(old, value, nameof(MonsterTarget));
            }
        }
        private int _MonsterTarget = 120;

        public int BossTarget
        {
            get => _BossTarget;
            set
            {
                if (_BossTarget == value) return;
                var old = _BossTarget;
                _BossTarget = value;
                OnChanged(old, value, nameof(BossTarget));
            }
        }
        private int _BossTarget = 3;

        public int TimeLimitMinutes
        {
            get => _TimeLimitMinutes;
            set
            {
                if (_TimeLimitMinutes == value) return;
                var old = _TimeLimitMinutes;
                _TimeLimitMinutes = value;
                OnChanged(old, value, nameof(TimeLimitMinutes));
            }
        }
        private int _TimeLimitMinutes = 20;

        public int DeathPenaltySeconds
        {
            get => _DeathPenaltySeconds;
            set
            {
                if (_DeathPenaltySeconds == value) return;
                var old = _DeathPenaltySeconds;
                _DeathPenaltySeconds = value;
                OnChanged(old, value, nameof(DeathPenaltySeconds));
            }
        }
        private int _DeathPenaltySeconds = 15;

        public int RewardCount
        {
            get => _RewardCount;
            set
            {
                if (_RewardCount == value) return;
                var old = _RewardCount;
                _RewardCount = value;
                OnChanged(old, value, nameof(RewardCount));
            }
        }
        private int _RewardCount = 1;

        public int RewardBonusPerBand
        {
            get => _RewardBonusPerBand;
            set
            {
                if (_RewardBonusPerBand == value) return;
                var old = _RewardBonusPerBand;
                _RewardBonusPerBand = value;
                OnChanged(old, value, nameof(RewardBonusPerBand));
            }
        }
        private int _RewardBonusPerBand = 0;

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

        public int TokensPerLevel
        {
            get => _TokensPerLevel;
            set
            {
                if (_TokensPerLevel == value) return;
                var old = _TokensPerLevel;
                _TokensPerLevel = value;
                OnChanged(old, value, nameof(TokensPerLevel));
            }
        }
        private int _TokensPerLevel = 0;

        public int WeeklyFirstTokens
        {
            get => _WeeklyFirstTokens;
            set
            {
                if (_WeeklyFirstTokens == value) return;
                var old = _WeeklyFirstTokens;
                _WeeklyFirstTokens = value;
                OnChanged(old, value, nameof(WeeklyFirstTokens));
            }
        }
        private int _WeeklyFirstTokens;

        public int WeeklySecondTokens
        {
            get => _WeeklySecondTokens;
            set
            {
                if (_WeeklySecondTokens == value) return;
                var old = _WeeklySecondTokens;
                _WeeklySecondTokens = value;
                OnChanged(old, value, nameof(WeeklySecondTokens));
            }
        }
        private int _WeeklySecondTokens;

        public int WeeklyThirdTokens
        {
            get => _WeeklyThirdTokens;
            set
            {
                if (_WeeklyThirdTokens == value) return;
                var old = _WeeklyThirdTokens;
                _WeeklyThirdTokens = value;
                OnChanged(old, value, nameof(WeeklyThirdTokens));
            }
        }
        private int _WeeklyThirdTokens;

        public string TierTable
        {
            get => _TierTable;
            set
            {
                if (_TierTable == value) return;
                var old = _TierTable;
                _TierTable = value;
                OnChanged(old, value, nameof(TierTable));
            }
        }
        private string _TierTable = MythicRiftSettings.DefaultTiers;

        public string Validate() => ValidateDefinition(Name, Enabled, Instance, KeyItem, RewardItem, RequiredBoss,
            MinimumCharacterLevel, MaximumRiftLevel, MonsterTarget, BossTarget, TimeLimitMinutes, DeathPenaltySeconds, RewardCount, TierTable, RewardBonusPerBand, TokenItem, TokensPerLevel, WeeklyFirstTokens, WeeklySecondTokens, WeeklyThirdTokens);

        public static string ValidateDefinition(string Name, bool Enabled, InstanceInfo Instance, ItemInfo KeyItem,
            ItemInfo RewardItem, MonsterInfo RequiredBoss, int MinimumCharacterLevel, int MaximumRiftLevel, int MonsterTarget,
            int BossTarget, int TimeLimitMinutes, int DeathPenaltySeconds, int RewardCount, string TierTable,
            int RewardBonusPerBand = 0, ItemInfo TokenItem = null, int TokensPerLevel = 0,
            int WeeklyFirstTokens = 0, int WeeklySecondTokens = 0, int WeeklyThirdTokens = 0)
        {
            if (string.IsNullOrWhiteSpace(Name) || Name.Length > 80) return "Name must contain 1-80 characters.";
            string error = MythicRiftSettings.Validate(MinimumCharacterLevel, MaximumRiftLevel, MonsterTarget, BossTarget,
                TimeLimitMinutes, DeathPenaltySeconds, RewardCount, TierTable);
            if (error != null) return error;
            if (RequiredBoss != null && (!RequiredBoss.IsBoss || BossTarget == 0)) return "Select a boss only for a nonzero boss objective.";
            if (RewardBonusPerBand < 0 || RewardBonusPerBand > 10000 || TokensPerLevel < 0 || TokensPerLevel > 1000)
                return "Invalid reward increment or tokens per level.";
            if ((RewardCount > 0 || RewardBonusPerBand > 0) && RewardItem == null && Enabled) return "Select a reward item or set quantity to zero.";
            if (TokensPerLevel > 0 && TokenItem == null && Enabled) return "Select a token item or set tokens per level to zero.";
            if (WeeklyFirstTokens < 0 || WeeklyFirstTokens > 30000 || WeeklySecondTokens < 0 || WeeklySecondTokens > WeeklyFirstTokens ||
                WeeklyThirdTokens < 0 || WeeklyThirdTokens > WeeklySecondTokens) return "Weekly token prizes must descend from first to third (0-30000).";
            if (Enabled && WeeklyFirstTokens > 0 && (TokenItem == null || !MythicRiftRewards.Fits(0, 0, WeeklyFirstTokens, TokenItem.StackSize)))
                return "Weekly rewards require a token item and at most 50 attachments.";
            if (!Enabled) return null;
            if (Instance == null || Instance.ConnectRegion == null || Instance.Maps == null || Instance.Maps.Count == 0 ||
                !Instance.Maps.Any(x => x.Map == Instance.ConnectRegion.Map)) return "Select an instance with an entry region in its maps.";
            if (Instance.Type != InstanceType.Player && Instance.Type != InstanceType.Group)
                return "Only player or group instances are supported.";
            if (Instance.TimeLimitInMinutes > 0 && Instance.TimeLimitInMinutes < TimeLimitMinutes)
                return "Native instance time limit is shorter than the Rift limit.";
            if (Instance.RequiredItem != null) return "Use a dedicated instance without a native required item to avoid double charging.";
            if (KeyItem == null || KeyItem == RewardItem || KeyItem == TokenItem || (RewardItem != null && RewardItem == TokenItem))
                return "Key, reward and token items must be distinct.";
            int rewards = MythicRiftRewards.Quantity(RewardCount, RewardBonusPerBand, MaximumRiftLevel);
            int tokens = MythicRiftRewards.TokenQuantity(TokensPerLevel, MaximumRiftLevel);
            if (!MythicRiftRewards.Fits(rewards, RewardItem?.StackSize ?? 0, tokens, TokenItem?.StackSize ?? 0))
                return "Reward at maximum level exceeds 50 mail attachments or has an invalid stack size.";
            return null;
        }
    }
}
