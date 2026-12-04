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

        public int EvolutionHpPerStage
        {
            get => _EvolutionHpPerStage;
            set
            {
                if (_EvolutionHpPerStage == value) return;
                var oldValue = _EvolutionHpPerStage;
                _EvolutionHpPerStage = value;
                OnChanged(oldValue, value, "EvolutionHpPerStage");
            }
        }
        private int _EvolutionHpPerStage = 100;

        public int EvolutionPvEBasisPointsPerStage
        {
            get => _EvolutionPvEBasisPointsPerStage;
            set
            {
                if (_EvolutionPvEBasisPointsPerStage == value) return;
                var oldValue = _EvolutionPvEBasisPointsPerStage;
                _EvolutionPvEBasisPointsPerStage = value;
                OnChanged(oldValue, value, "EvolutionPvEBasisPointsPerStage");
            }
        }
        private int _EvolutionPvEBasisPointsPerStage = 50;

        public int ClassAbilityBasisPointsPerRank
        {
            get => _ClassAbilityBasisPointsPerRank;
            set
            {
                if (_ClassAbilityBasisPointsPerRank == value) return;
                var oldValue = _ClassAbilityBasisPointsPerRank;
                _ClassAbilityBasisPointsPerRank = value;
                OnChanged(oldValue, value, "ClassAbilityBasisPointsPerRank");
            }
        }
        private int _ClassAbilityBasisPointsPerRank = 50;

        public int ClassAbilityMinimumStage
        {
            get => _ClassAbilityMinimumStage;
            set
            {
                if (_ClassAbilityMinimumStage == value) return;
                var oldValue = _ClassAbilityMinimumStage;
                _ClassAbilityMinimumStage = value;
                OnChanged(oldValue, value, "ClassAbilityMinimumStage");
            }
        }
        private int _ClassAbilityMinimumStage = 1;


        public ItemInfo EvolutionItem1
        {
            get => _EvolutionItem1;
            set
            {
                if (_EvolutionItem1 == value) return;
                var oldValue = _EvolutionItem1;
                _EvolutionItem1 = value;
                OnChanged(oldValue, value, "EvolutionItem1");
            }
        }
        private ItemInfo _EvolutionItem1;

        public int EvolutionCount1
        {
            get => _EvolutionCount1;
            set
            {
                if (_EvolutionCount1 == value) return;
                var oldValue = _EvolutionCount1;
                _EvolutionCount1 = value;
                OnChanged(oldValue, value, "EvolutionCount1");
            }
        }
        private int _EvolutionCount1 = 10;

        public ItemInfo EvolutionItem2
        {
            get => _EvolutionItem2;
            set
            {
                if (_EvolutionItem2 == value) return;
                var oldValue = _EvolutionItem2;
                _EvolutionItem2 = value;
                OnChanged(oldValue, value, "EvolutionItem2");
            }
        }
        private ItemInfo _EvolutionItem2;

        public int EvolutionCount2
        {
            get => _EvolutionCount2;
            set
            {
                if (_EvolutionCount2 == value) return;
                var oldValue = _EvolutionCount2;
                _EvolutionCount2 = value;
                OnChanged(oldValue, value, "EvolutionCount2");
            }
        }
        private int _EvolutionCount2 = 20;

        public ItemInfo EvolutionItem3
        {
            get => _EvolutionItem3;
            set
            {
                if (_EvolutionItem3 == value) return;
                var oldValue = _EvolutionItem3;
                _EvolutionItem3 = value;
                OnChanged(oldValue, value, "EvolutionItem3");
            }
        }
        private ItemInfo _EvolutionItem3;

        public int EvolutionCount3
        {
            get => _EvolutionCount3;
            set
            {
                if (_EvolutionCount3 == value) return;
                var oldValue = _EvolutionCount3;
                _EvolutionCount3 = value;
                OnChanged(oldValue, value, "EvolutionCount3");
            }
        }
        private int _EvolutionCount3 = 30;

        public ItemInfo EvolutionItem4
        {
            get => _EvolutionItem4;
            set
            {
                if (_EvolutionItem4 == value) return;
                var oldValue = _EvolutionItem4;
                _EvolutionItem4 = value;
                OnChanged(oldValue, value, "EvolutionItem4");
            }
        }
        private ItemInfo _EvolutionItem4;

        public int EvolutionCount4
        {
            get => _EvolutionCount4;
            set
            {
                if (_EvolutionCount4 == value) return;
                var oldValue = _EvolutionCount4;
                _EvolutionCount4 = value;
                OnChanged(oldValue, value, "EvolutionCount4");
            }
        }
        private int _EvolutionCount4 = 40;

        public ItemInfo EvolutionItem5
        {
            get => _EvolutionItem5;
            set
            {
                if (_EvolutionItem5 == value) return;
                var oldValue = _EvolutionItem5;
                _EvolutionItem5 = value;
                OnChanged(oldValue, value, "EvolutionItem5");
            }
        }
        private ItemInfo _EvolutionItem5;

        public int EvolutionCount5
        {
            get => _EvolutionCount5;
            set
            {
                if (_EvolutionCount5 == value) return;
                var oldValue = _EvolutionCount5;
                _EvolutionCount5 = value;
                OnChanged(oldValue, value, "EvolutionCount5");
            }
        }
        private int _EvolutionCount5 = 50;

        public ItemInfo GetEvolutionItem(int stage) => stage switch
        { 1 => EvolutionItem1, 2 => EvolutionItem2, 3 => EvolutionItem3, 4 => EvolutionItem4, 5 => EvolutionItem5, _ => null };

        public int GetEvolutionCount(int stage) => stage switch
        { 1 => EvolutionCount1, 2 => EvolutionCount2, 3 => EvolutionCount3, 4 => EvolutionCount4, 5 => EvolutionCount5, _ => 0 };




    }
}
