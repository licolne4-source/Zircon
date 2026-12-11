using MirDB;
using System;

namespace Library.SystemModels
{
    public sealed class FortuneTalentInfo : DBObject
    {
        public static bool ValidDefinition(FortuneTalentInfo row)
        {
            if (row == null || string.IsNullOrWhiteSpace(row.Name) ||
                !Enum.IsDefined(typeof(FountainTalentBranch), row.Branch) ||
                !Enum.IsDefined(typeof(FountainTalentEffect), row.Effect) ||
                row.RequiredFortuneLevel < 1 || row.RequiredFortuneLevel > FortuneFountainMath.MaximumFortuneLevel ||
                row.MaxRank < 1 || row.MaxRank > 5 || row.CostPerRank < 1 || row.CostPerRank > 25 ||
                row.ValuePerRank < 1 || row.ValuePerRank > FortuneFountainMath.TalentEffectCap(row.Effect))
                return false;
            return row.Prerequisite == null ? row.PrerequisiteRank == 0 :
                row.Prerequisite != row && row.Prerequisite.Branch == row.Branch &&
                row.PrerequisiteRank >= 1 && row.PrerequisiteRank <= row.Prerequisite.MaxRank;
        }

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
        private string _Name = "New Talent";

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

        public FountainTalentBranch Branch
        {
            get => _Branch;
            set
            {
                if (_Branch == value) return;
                var oldValue = _Branch;
                _Branch = value;
                OnChanged(oldValue, value, nameof(Branch));
            }
        }
        private FountainTalentBranch _Branch;

        public FountainTalentEffect Effect
        {
            get => _Effect;
            set
            {
                if (_Effect == value) return;
                var oldValue = _Effect;
                _Effect = value;
                OnChanged(oldValue, value, nameof(Effect));
            }
        }
        private FountainTalentEffect _Effect;

        public int Order
        {
            get => _Order;
            set
            {
                if (_Order == value) return;
                var oldValue = _Order;
                _Order = value;
                OnChanged(oldValue, value, nameof(Order));
            }
        }
        private int _Order = 1;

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
        private int _RequiredFortuneLevel = 2;

        public int MaxRank
        {
            get => _MaxRank;
            set
            {
                if (_MaxRank == value) return;
                var oldValue = _MaxRank;
                _MaxRank = value;
                OnChanged(oldValue, value, nameof(MaxRank));
            }
        }
        private int _MaxRank = 5;

        public int CostPerRank
        {
            get => _CostPerRank;
            set
            {
                if (_CostPerRank == value) return;
                var oldValue = _CostPerRank;
                _CostPerRank = value;
                OnChanged(oldValue, value, nameof(CostPerRank));
            }
        }
        private int _CostPerRank = 1;

        public int ValuePerRank
        {
            get => _ValuePerRank;
            set
            {
                if (_ValuePerRank == value) return;
                var oldValue = _ValuePerRank;
                _ValuePerRank = value;
                OnChanged(oldValue, value, nameof(ValuePerRank));
            }
        }
        private int _ValuePerRank = 1;

        public FortuneTalentInfo Prerequisite
        {
            get => _Prerequisite;
            set
            {
                if (_Prerequisite == value) return;
                var oldValue = _Prerequisite;
                _Prerequisite = value;
                OnChanged(oldValue, value, nameof(Prerequisite));
            }
        }
        private FortuneTalentInfo _Prerequisite;

        public int PrerequisiteRank
        {
            get => _PrerequisiteRank;
            set
            {
                if (_PrerequisiteRank == value) return;
                var oldValue = _PrerequisiteRank;
                _PrerequisiteRank = value;
                OnChanged(oldValue, value, nameof(PrerequisiteRank));
            }
        }
        private int _PrerequisiteRank;


    }
}
