using Library.SystemModels;
using MirDB;
using System;

namespace Server.DBModels
{
    [UserObject]
    public sealed class UserFortuneSeasonProgress : DBObject
    {
        [Association("FountainSeasonProgress")]
        public AccountInfo Account
        {
            get => _Account;
            set
            {
                if (_Account == value) return;
                var oldValue = _Account;
                _Account = value;
                OnChanged(oldValue, value, nameof(Account));
            }
        }
        private AccountInfo _Account;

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

        public long Score
        {
            get => _Score;
            set
            {
                if (_Score == value) return;
                var oldValue = _Score;
                _Score = value;
                OnChanged(oldValue, value, nameof(Score));
            }
        }
        private long _Score;


        [Association("FountainSeasonClaims", true)]
        public DBBindingList<UserFortuneSeasonClaim> Claims { get; set; }
    }

    [UserObject]
    public sealed class UserFortuneSeasonClaim : DBObject
    {
        [Association("FountainSeasonClaims")]
        public UserFortuneSeasonProgress Progress
        {
            get => _Progress;
            set
            {
                if (_Progress == value) return;
                var oldValue = _Progress;
                _Progress = value;
                OnChanged(oldValue, value, nameof(Progress));
            }
        }
        private UserFortuneSeasonProgress _Progress;

        public FortuneSeasonRewardInfo Reward
        {
            get => _Reward;
            set
            {
                if (_Reward == value) return;
                var oldValue = _Reward;
                _Reward = value;
                OnChanged(oldValue, value, nameof(Reward));
            }
        }
        private FortuneSeasonRewardInfo _Reward;

        public DateTime ClaimedUtc
        {
            get => _ClaimedUtc;
            set
            {
                if (_ClaimedUtc == value) return;
                var oldValue = _ClaimedUtc;
                _ClaimedUtc = value;
                OnChanged(oldValue, value, nameof(ClaimedUtc));
            }
        }
        private DateTime _ClaimedUtc;


    }
}
