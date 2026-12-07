using Library.SystemModels;
using MirDB;

namespace Server.DBModels
{
    // One persistent progression row per character and profile. Entry items remain ordinary consumables.
    [UserObject]
    public sealed class UserMythicRiftProgress : DBObject
    {
        [Association("MythicRiftProgress")]
        public CharacterInfo Character
        {
            get => _Character;
            set
            {
                if (_Character == value) return;
                var old = _Character;
                _Character = value;
                OnChanged(old, value, nameof(Character));
            }
        }
        private CharacterInfo _Character;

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

        public int UnlockedLevel
        {
            get => _UnlockedLevel;
            set
            {
                if (_UnlockedLevel == value) return;
                var old = _UnlockedLevel;
                _UnlockedLevel = value;
                OnChanged(old, value, nameof(UnlockedLevel));
            }
        }
        private int _UnlockedLevel = 1;

        public int HighestCompletedLevel
        {
            get => _HighestCompletedLevel;
            set
            {
                if (_HighestCompletedLevel == value) return;
                var old = _HighestCompletedLevel;
                _HighestCompletedLevel = value;
                OnChanged(old, value, nameof(HighestCompletedLevel));
            }
        }
        private int _HighestCompletedLevel = 0;

        public string LastCompletedRun
        {
            get => _LastCompletedRun;
            set
            {
                if (_LastCompletedRun == value) return;
                var old = _LastCompletedRun;
                _LastCompletedRun = value;
                OnChanged(old, value, nameof(LastCompletedRun));
            }
        }
        private string _LastCompletedRun = "";
    }
}
