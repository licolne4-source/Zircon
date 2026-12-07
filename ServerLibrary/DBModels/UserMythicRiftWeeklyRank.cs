using Library.SystemModels;
using MirDB;

namespace Server.DBModels
{
    // One best result per account, profile, UTC week and mode; frozen rows retain settlement plan.
    [UserObject]
    public sealed class UserMythicRiftWeeklyRank : DBObject
    {
        [Association("MythicRiftWeeklyRanks")]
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

        public long WeekTicks
        {
            get => _WeekTicks;
            set
            {
                if (_WeekTicks == value) return;
                var old = _WeekTicks;
                _WeekTicks = value;
                OnChanged(old, value, nameof(WeekTicks));
            }
        }
        private long _WeekTicks = 0;

        public bool Party
        {
            get => _Party;
            set
            {
                if (_Party == value) return;
                var old = _Party;
                _Party = value;
                OnChanged(old, value, nameof(Party));
            }
        }
        private bool _Party = false;

        public string CharacterName
        {
            get => _CharacterName;
            set
            {
                if (_CharacterName == value) return;
                var old = _CharacterName;
                _CharacterName = value;
                OnChanged(old, value, nameof(CharacterName));
            }
        }
        private string _CharacterName = "";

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

        public long EffectiveTicks
        {
            get => _EffectiveTicks;
            set
            {
                if (_EffectiveTicks == value) return;
                var old = _EffectiveTicks;
                _EffectiveTicks = value;
                OnChanged(old, value, nameof(EffectiveTicks));
            }
        }
        private long _EffectiveTicks = 0;

        public int Deaths
        {
            get => _Deaths;
            set
            {
                if (_Deaths == value) return;
                var old = _Deaths;
                _Deaths = value;
                OnChanged(old, value, nameof(Deaths));
            }
        }
        private int _Deaths = 0;

        public int PartySize
        {
            get => _PartySize;
            set
            {
                if (_PartySize == value) return;
                var old = _PartySize;
                _PartySize = value;
                OnChanged(old, value, nameof(PartySize));
            }
        }
        private int _PartySize = 1;

        public System.DateTime CompletedAt
        {
            get => _CompletedAt;
            set
            {
                if (_CompletedAt == value) return;
                var old = _CompletedAt;
                _CompletedAt = value;
                OnChanged(old, value, nameof(CompletedAt));
            }
        }
        private System.DateTime _CompletedAt;

        public bool Frozen
        {
            get => _Frozen;
            set
            {
                if (_Frozen == value) return;
                var old = _Frozen;
                _Frozen = value;
                OnChanged(old, value, nameof(Frozen));
            }
        }
        private bool _Frozen = false;

        public int FinalRank
        {
            get => _FinalRank;
            set
            {
                if (_FinalRank == value) return;
                var old = _FinalRank;
                _FinalRank = value;
                OnChanged(old, value, nameof(FinalRank));
            }
        }
        private int _FinalRank = 0;

        public ItemInfo WeeklyTokenItem
        {
            get => _WeeklyTokenItem;
            set
            {
                if (_WeeklyTokenItem == value) return;
                var old = _WeeklyTokenItem;
                _WeeklyTokenItem = value;
                OnChanged(old, value, nameof(WeeklyTokenItem));
            }
        }
        private ItemInfo _WeeklyTokenItem;

        public int WeeklyTokens
        {
            get => _WeeklyTokens;
            set
            {
                if (_WeeklyTokens == value) return;
                var old = _WeeklyTokens;
                _WeeklyTokens = value;
                OnChanged(old, value, nameof(WeeklyTokens));
            }
        }
        private int _WeeklyTokens = 0;

        public bool AwardQueued
        {
            get => _AwardQueued;
            set
            {
                if (_AwardQueued == value) return;
                var old = _AwardQueued;
                _AwardQueued = value;
                OnChanged(old, value, nameof(AwardQueued));
            }
        }
        private bool _AwardQueued = false;

        protected override void OnDeleted()
        {
            Account = null;
            base.OnDeleted();
        }
    }
}
