using Library;
using Library.SystemModels;
using MirDB;

namespace Server.DBModels
{
    [UserObject]
    public sealed class UserRelic : DBObject
    {
        [Association("Relics")]
        public CharacterInfo Character
        {
            get => _Character;
            set
            {
                if (_Character == value) return;
                var oldValue = _Character;
                _Character = value;
                OnChanged(oldValue, value, "Character");
            }
        }
        private CharacterInfo _Character;

        public RelicInfo Info
        {
            get => _Info;
            set
            {
                if (_Info == value) return;
                var oldValue = _Info;
                _Info = value;
                OnChanged(oldValue, value, "Info");
            }
        }
        private RelicInfo _Info;

        public int Level
        {
            get => _Level;
            set
            {
                if (_Level == value) return;
                var oldValue = _Level;
                _Level = value;
                OnChanged(oldValue, value, "Level");
            }
        }
        private int _Level = 1;

        public long Experience
        {
            get => _Experience;
            set
            {
                if (_Experience == value) return;
                var oldValue = _Experience;
                _Experience = value;
                OnChanged(oldValue, value, "Experience");
            }
        }
        private long _Experience;

        public bool Active
        {
            get => _Active;
            set
            {
                if (_Active == value) return;
                var oldValue = _Active;
                _Active = value;
                OnChanged(oldValue, value, "Active");
            }
        }
        private bool _Active;

        public int OffenseRank
        {
            get => _OffenseRank;
            set
            {
                if (_OffenseRank == value) return;
                var oldValue = _OffenseRank;
                _OffenseRank = value;
                OnChanged(oldValue, value, "OffenseRank");
            }
        }
        private int _OffenseRank;

        public int DefenseRank
        {
            get => _DefenseRank;
            set
            {
                if (_DefenseRank == value) return;
                var oldValue = _DefenseRank;
                _DefenseRank = value;
                OnChanged(oldValue, value, "DefenseRank");
            }
        }
        private int _DefenseRank;

        public int MasteryRank
        {
            get => _MasteryRank;
            set
            {
                if (_MasteryRank == value) return;
                var oldValue = _MasteryRank;
                _MasteryRank = value;
                OnChanged(oldValue, value, "MasteryRank");
            }
        }
        private int _MasteryRank;

        public int EvolutionStage
        {
            get => _EvolutionStage;
            set
            {
                if (_EvolutionStage == value) return;
                var oldValue = _EvolutionStage;
                _EvolutionStage = value;
                OnChanged(oldValue, value, "EvolutionStage");
            }
        }
        private int _EvolutionStage = 0;



    }
}
