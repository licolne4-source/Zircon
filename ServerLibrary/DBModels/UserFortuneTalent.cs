using Library.SystemModels;
using MirDB;

namespace Server.DBModels
{
    [UserObject]
    public sealed class UserFortuneTalent : DBObject
    {
        [Association("FountainTalents")]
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

        public FortuneTalentInfo Talent
        {
            get => _Talent;
            set
            {
                if (_Talent == value) return;
                var oldValue = _Talent;
                _Talent = value;
                OnChanged(oldValue, value, nameof(Talent));
            }
        }
        private FortuneTalentInfo _Talent;

        public int Rank
        {
            get => _Rank;
            set
            {
                if (_Rank == value) return;
                var oldValue = _Rank;
                _Rank = value;
                OnChanged(oldValue, value, nameof(Rank));
            }
        }
        private int _Rank;

        public int SpentPoints
        {
            get => _SpentPoints;
            set
            {
                if (_SpentPoints == value) return;
                var oldValue = _SpentPoints;
                _SpentPoints = value;
                OnChanged(oldValue, value, nameof(SpentPoints));
            }
        }
        private int _SpentPoints;


    }
}
