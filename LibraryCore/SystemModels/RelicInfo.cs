using MirDB;

namespace Library.SystemModels
{
    public sealed class RelicInfo : DBObject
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
                OnChanged(oldValue, value, "Name");
            }
        }
        private string _Name = "";

        public MirClass Class
        {
            get => _Class;
            set
            {
                if (_Class == value) return;
                var oldValue = _Class;
                _Class = value;
                OnChanged(oldValue, value, "Class");
            }
        }
        private MirClass _Class;

        public bool Enabled
        {
            get => _Enabled;
            set
            {
                if (_Enabled == value) return;
                var oldValue = _Enabled;
                _Enabled = value;
                OnChanged(oldValue, value, "Enabled");
            }
        }
        private bool _Enabled;

        public int MinimumCharacterLevel
        {
            get => _MinimumCharacterLevel;
            set
            {
                if (_MinimumCharacterLevel == value) return;
                var oldValue = _MinimumCharacterLevel;
                _MinimumCharacterLevel = value;
                OnChanged(oldValue, value, "MinimumCharacterLevel");
            }
        }
        private int _MinimumCharacterLevel = 1;

        public int Icon
        {
            get => _Icon;
            set
            {
                if (_Icon == value) return;
                var oldValue = _Icon;
                _Icon = value;
                OnChanged(oldValue, value, "Icon");
            }
        }
        private int _Icon;

        public int ExperiencePerKill
        {
            get => _ExperiencePerKill;
            set
            {
                if (_ExperiencePerKill == value) return;
                var oldValue = _ExperiencePerKill;
                _ExperiencePerKill = value;
                OnChanged(oldValue, value, "ExperiencePerKill");
            }
        }
        private int _ExperiencePerKill = 10;

        public int ExperiencePerBoss
        {
            get => _ExperiencePerBoss;
            set
            {
                if (_ExperiencePerBoss == value) return;
                var oldValue = _ExperiencePerBoss;
                _ExperiencePerBoss = value;
                OnChanged(oldValue, value, "ExperiencePerBoss");
            }
        }
        private int _ExperiencePerBoss = 100;

        public int HpPerLevel
        {
            get => _HpPerLevel;
            set
            {
                if (_HpPerLevel == value) return;
                var oldValue = _HpPerLevel;
                _HpPerLevel = value;
                OnChanged(oldValue, value, "HpPerLevel");
            }
        }
        private int _HpPerLevel = 15;

        public int PvEDamageBasisPointsPerLevel
        {
            get => _PvEDamageBasisPointsPerLevel;
            set
            {
                if (_PvEDamageBasisPointsPerLevel == value) return;
                var oldValue = _PvEDamageBasisPointsPerLevel;
                _PvEDamageBasisPointsPerLevel = value;
                OnChanged(oldValue, value, "PvEDamageBasisPointsPerLevel");
            }
        }
        private int _PvEDamageBasisPointsPerLevel = 30;

        public int PvPDamageBasisPointsPerLevel
        {
            get => _PvPDamageBasisPointsPerLevel;
            set
            {
                if (_PvPDamageBasisPointsPerLevel == value) return;
                var oldValue = _PvPDamageBasisPointsPerLevel;
                _PvPDamageBasisPointsPerLevel = value;
                OnChanged(oldValue, value, "PvPDamageBasisPointsPerLevel");
            }
        }
        private int _PvPDamageBasisPointsPerLevel = 6;

        public int ExperienceRatePercent
        {
            get => _ExperienceRatePercent;
            set
            {
                if (_ExperienceRatePercent == value) return;
                var oldValue = _ExperienceRatePercent;
                _ExperienceRatePercent = value;
                OnChanged(oldValue, value, "ExperienceRatePercent");
            }
        }
        private int _ExperienceRatePercent = 100;

        public int DestructionPvEBasisPoints
        {
            get => _DestructionPvEBasisPoints;
            set
            {
                if (_DestructionPvEBasisPoints == value) return;
                var oldValue = _DestructionPvEBasisPoints;
                _DestructionPvEBasisPoints = value;
                OnChanged(oldValue, value, "DestructionPvEBasisPoints");
            }
        }
        private int _DestructionPvEBasisPoints = 50;

        public int DestructionPvPBasisPoints
        {
            get => _DestructionPvPBasisPoints;
            set
            {
                if (_DestructionPvPBasisPoints == value) return;
                var oldValue = _DestructionPvPBasisPoints;
                _DestructionPvPBasisPoints = value;
                OnChanged(oldValue, value, "DestructionPvPBasisPoints");
            }
        }
        private int _DestructionPvPBasisPoints = 10;

        public int ProtectionHpPerRank
        {
            get => _ProtectionHpPerRank;
            set
            {
                if (_ProtectionHpPerRank == value) return;
                var oldValue = _ProtectionHpPerRank;
                _ProtectionHpPerRank = value;
                OnChanged(oldValue, value, "ProtectionHpPerRank");
            }
        }
        private int _ProtectionHpPerRank = 50;

        public int MonsterUnlockBasisPoints
        {
            get => _MonsterUnlockBasisPoints;
            set
            {
                if (_MonsterUnlockBasisPoints == value) return;
                var oldValue = _MonsterUnlockBasisPoints;
                _MonsterUnlockBasisPoints = value;
                OnChanged(oldValue, value, "MonsterUnlockBasisPoints");
            }
        }
        private int _MonsterUnlockBasisPoints = 0;

        public int BossUnlockBasisPoints
        {
            get => _BossUnlockBasisPoints;
            set
            {
                if (_BossUnlockBasisPoints == value) return;
                var oldValue = _BossUnlockBasisPoints;
                _BossUnlockBasisPoints = value;
                OnChanged(oldValue, value, "BossUnlockBasisPoints");
            }
        }
        private int _BossUnlockBasisPoints = 0;

        public int MasteryBossBasisPointsPerRank
        {
            get => _MasteryBossBasisPointsPerRank;
            set
            {
                if (_MasteryBossBasisPointsPerRank == value) return;
                var oldValue = _MasteryBossBasisPointsPerRank;
                _MasteryBossBasisPointsPerRank = value;
                OnChanged(oldValue, value, "MasteryBossBasisPointsPerRank");
            }
        }
        private int _MasteryBossBasisPointsPerRank = 50;



    }
}
