using MirDB;
using System;

namespace Library.SystemModels
{
    public sealed class FortuneSeasonInfo : DBObject
    {
        [IsIdentity]
        public string Name
        {
            get => _Name;
            set
            {
                if (_Name == value) return;
                var oldValue = _Name;
                _Name = value;
                OnChanged(oldValue, value, nameof(Name));
            }
        }
        private string _Name = "New Fortune Season";

        public bool Enabled
        {
            get => _Enabled;
            set
            {
                if (_Enabled == value) return;
                var oldValue = _Enabled;
                _Enabled = value;
                OnChanged(oldValue, value, nameof(Enabled));
            }
        }
        private bool _Enabled;

        public DateTime StartUtc
        {
            get => _StartUtc;
            set
            {
                if (_StartUtc == value) return;
                var oldValue = _StartUtc;
                _StartUtc = value;
                OnChanged(oldValue, value, nameof(StartUtc));
            }
        }
        private DateTime _StartUtc = DateTime.UtcNow.Date;

        public DateTime EndUtc
        {
            get => _EndUtc;
            set
            {
                if (_EndUtc == value) return;
                var oldValue = _EndUtc;
                _EndUtc = value;
                OnChanged(oldValue, value, nameof(EndUtc));
            }
        }
        private DateTime _EndUtc = DateTime.UtcNow.Date.AddDays(30);

        public DateTime ClaimUntilUtc
        {
            get => _ClaimUntilUtc;
            set
            {
                if (_ClaimUntilUtc == value) return;
                var oldValue = _ClaimUntilUtc;
                _ClaimUntilUtc = value;
                OnChanged(oldValue, value, nameof(ClaimUntilUtc));
            }
        }
        private DateTime _ClaimUntilUtc = DateTime.UtcNow.Date.AddDays(37);

        public int ScorePercent
        {
            get => _ScorePercent;
            set
            {
                if (_ScorePercent == value) return;
                var oldValue = _ScorePercent;
                _ScorePercent = value;
                OnChanged(oldValue, value, nameof(ScorePercent));
            }
        }
        private int _ScorePercent = 100;


    }

    public sealed class FortuneSeasonRewardInfo : DBObject
    {
        public bool Enabled
        {
            get => _Enabled;
            set
            {
                if (_Enabled == value) return;
                var oldValue = _Enabled;
                _Enabled = value;
                OnChanged(oldValue, value, nameof(Enabled));
            }
        }
        private bool _Enabled;

        public FortuneSeasonInfo Season
        {
            get => _Season;
            set
            {
                if (_Season == value) return;
                var oldValue = _Season;
                _Season = value;
                OnChanged(oldValue, value, nameof(Season));
            }
        }
        private FortuneSeasonInfo _Season;

        public string Name
        {
            get => _Name;
            set
            {
                if (_Name == value) return;
                var oldValue = _Name;
                _Name = value;
                OnChanged(oldValue, value, nameof(Name));
            }
        }
        private string _Name = "Season Reward";

        public int RequiredScore
        {
            get => _RequiredScore;
            set
            {
                if (_RequiredScore == value) return;
                var oldValue = _RequiredScore;
                _RequiredScore = value;
                OnChanged(oldValue, value, nameof(RequiredScore));
            }
        }
        private int _RequiredScore = 100;

        public int RequiredFortuneLevel
        {
            get => _RequiredFortuneLevel;
            set
            {
                if (_RequiredFortuneLevel == value) return;
                var oldValue = _RequiredFortuneLevel;
                _RequiredFortuneLevel = value;
                OnChanged(oldValue, value, nameof(RequiredFortuneLevel));
            }
        }
        private int _RequiredFortuneLevel = 1;

        public ItemInfo Item
        {
            get => _Item;
            set
            {
                if (_Item == value) return;
                var oldValue = _Item;
                _Item = value;
                OnChanged(oldValue, value, nameof(Item));
            }
        }
        private ItemInfo _Item;

        public int ItemCount
        {
            get => _ItemCount;
            set
            {
                if (_ItemCount == value) return;
                var oldValue = _ItemCount;
                _ItemCount = value;
                OnChanged(oldValue, value, nameof(ItemCount));
            }
        }
        private int _ItemCount = 1;

        public int FortunePoints
        {
            get => _FortunePoints;
            set
            {
                if (_FortunePoints == value) return;
                var oldValue = _FortunePoints;
                _FortunePoints = value;
                OnChanged(oldValue, value, nameof(FortunePoints));
            }
        }
        private int _FortunePoints = 25;


    }
}
