using MirDB;

namespace Library.SystemModels
{
    public sealed class FortuneFountainInfo : DBObject
    {
        public ItemInfo TalentResetItem
        {
            get => _TalentResetItem;
            set
            {
                if (_TalentResetItem == value) return;
                var oldValue = _TalentResetItem;
                _TalentResetItem = value;
                OnChanged(oldValue, value, nameof(TalentResetItem));
            }
        }
        private ItemInfo _TalentResetItem;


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

        public int NormalXP
        {
            get => _NormalXP;
            set
            {
                if (_NormalXP == value) return;
                var oldValue = _NormalXP;
                _NormalXP = value;
                OnChanged(oldValue, value, nameof(NormalXP));
            }
        }
        private int _NormalXP = 2;

        public int GoodXP
        {
            get => _GoodXP;
            set
            {
                if (_GoodXP == value) return;
                var oldValue = _GoodXP;
                _GoodXP = value;
                OnChanged(oldValue, value, nameof(GoodXP));
            }
        }
        private int _GoodXP = 5;

        public int GreatXP
        {
            get => _GreatXP;
            set
            {
                if (_GreatXP == value) return;
                var oldValue = _GreatXP;
                _GreatXP = value;
                OnChanged(oldValue, value, nameof(GreatXP));
            }
        }
        private int _GreatXP = 8;

        public int PerfectXP
        {
            get => _PerfectXP;
            set
            {
                if (_PerfectXP == value) return;
                var oldValue = _PerfectXP;
                _PerfectXP = value;
                OnChanged(oldValue, value, nameof(PerfectXP));
            }
        }
        private int _PerfectXP = 12;


        public NPCInfo FountainNPC
        {
            get => _FountainNPC;
            set
            {
                if (_FountainNPC == value) return;
                var oldValue = _FountainNPC;
                _FountainNPC = value;
                OnChanged(oldValue, value, nameof(FountainNPC));
            }
        }
        private NPCInfo _FountainNPC;

        public int ComboEvery
        {
            get => _ComboEvery;
            set
            {
                if (_ComboEvery == value) return;
                var oldValue = _ComboEvery;
                _ComboEvery = value;
                OnChanged(oldValue, value, nameof(ComboEvery));
            }
        }
        private int _ComboEvery = 3;

        public int ComboBonusPoints
        {
            get => _ComboBonusPoints;
            set
            {
                if (_ComboBonusPoints == value) return;
                var oldValue = _ComboBonusPoints;
                _ComboBonusPoints = value;
                OnChanged(oldValue, value, nameof(ComboBonusPoints));
            }
        }
        private int _ComboBonusPoints = 5;

        public int DailyMissionTarget
        {
            get => _DailyMissionTarget;
            set
            {
                if (_DailyMissionTarget == value) return;
                var oldValue = _DailyMissionTarget;
                _DailyMissionTarget = value;
                OnChanged(oldValue, value, nameof(DailyMissionTarget));
            }
        }
        private int _DailyMissionTarget = 3;

        public int DailyMissionBonus
        {
            get => _DailyMissionBonus;
            set
            {
                if (_DailyMissionBonus == value) return;
                var oldValue = _DailyMissionBonus;
                _DailyMissionBonus = value;
                OnChanged(oldValue, value, nameof(DailyMissionBonus));
            }
        }
        private int _DailyMissionBonus = 10;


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
        private string _Name = "Town Fountain";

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

        public MapInfo Map
        {
            get => _Map;
            set
            {
                if (_Map == value) return;
                var oldValue = _Map;
                _Map = value;
                OnChanged(oldValue, value, nameof(Map));
            }
        }
        private MapInfo _Map;

        public int X
        {
            get => _X;
            set
            {
                if (_X == value) return;
                var oldValue = _X;
                _X = value;
                OnChanged(oldValue, value, nameof(X));
            }
        }
        private int _X;

        public int Y
        {
            get => _Y;
            set
            {
                if (_Y == value) return;
                var oldValue = _Y;
                _Y = value;
                OnChanged(oldValue, value, nameof(Y));
            }
        }
        private int _Y;

        public int Radius
        {
            get => _Radius;
            set
            {
                if (_Radius == value) return;
                var oldValue = _Radius;
                _Radius = value;
                OnChanged(oldValue, value, nameof(Radius));
            }
        }
        private int _Radius = 3;

        public int MinimumLevel
        {
            get => _MinimumLevel;
            set
            {
                if (_MinimumLevel == value) return;
                var oldValue = _MinimumLevel;
                _MinimumLevel = value;
                OnChanged(oldValue, value, nameof(MinimumLevel));
            }
        }
        private int _MinimumLevel = 1;

        public int DailyFreeAttempts
        {
            get => _DailyFreeAttempts;
            set
            {
                if (_DailyFreeAttempts == value) return;
                var oldValue = _DailyFreeAttempts;
                _DailyFreeAttempts = value;
                OnChanged(oldValue, value, nameof(DailyFreeAttempts));
            }
        }
        private int _DailyFreeAttempts = 3;

        public int DailyExtraAttempts
        {
            get => _DailyExtraAttempts;
            set
            {
                if (_DailyExtraAttempts == value) return;
                var oldValue = _DailyExtraAttempts;
                _DailyExtraAttempts = value;
                OnChanged(oldValue, value, nameof(DailyExtraAttempts));
            }
        }
        private int _DailyExtraAttempts = 7;

        public ItemInfo CoinItem
        {
            get => _CoinItem;
            set
            {
                if (_CoinItem == value) return;
                var oldValue = _CoinItem;
                _CoinItem = value;
                OnChanged(oldValue, value, nameof(CoinItem));
            }
        }
        private ItemInfo _CoinItem;

        public int SweepMilliseconds
        {
            get => _SweepMilliseconds;
            set
            {
                if (_SweepMilliseconds == value) return;
                var oldValue = _SweepMilliseconds;
                _SweepMilliseconds = value;
                OnChanged(oldValue, value, nameof(SweepMilliseconds));
            }
        }
        private int _SweepMilliseconds = 2400;

        public int TolerancePercent
        {
            get => _TolerancePercent;
            set
            {
                if (_TolerancePercent == value) return;
                var oldValue = _TolerancePercent;
                _TolerancePercent = value;
                OnChanged(oldValue, value, nameof(TolerancePercent));
            }
        }
        private int _TolerancePercent = 100;

        public int NormalPoints
        {
            get => _NormalPoints;
            set
            {
                if (_NormalPoints == value) return;
                var oldValue = _NormalPoints;
                _NormalPoints = value;
                OnChanged(oldValue, value, nameof(NormalPoints));
            }
        }
        private int _NormalPoints = 1;

        public int GoodPoints
        {
            get => _GoodPoints;
            set
            {
                if (_GoodPoints == value) return;
                var oldValue = _GoodPoints;
                _GoodPoints = value;
                OnChanged(oldValue, value, nameof(GoodPoints));
            }
        }
        private int _GoodPoints = 3;

        public int GreatPoints
        {
            get => _GreatPoints;
            set
            {
                if (_GreatPoints == value) return;
                var oldValue = _GreatPoints;
                _GreatPoints = value;
                OnChanged(oldValue, value, nameof(GreatPoints));
            }
        }
        private int _GreatPoints = 5;

        public int PerfectPoints
        {
            get => _PerfectPoints;
            set
            {
                if (_PerfectPoints == value) return;
                var oldValue = _PerfectPoints;
                _PerfectPoints = value;
                OnChanged(oldValue, value, nameof(PerfectPoints));
            }
        }
        private int _PerfectPoints = 10;

        public ItemInfo PerfectBonusItem
        {
            get => _PerfectBonusItem;
            set
            {
                if (_PerfectBonusItem == value) return;
                var oldValue = _PerfectBonusItem;
                _PerfectBonusItem = value;
                OnChanged(oldValue, value, nameof(PerfectBonusItem));
            }
        }
        private ItemInfo _PerfectBonusItem;

        public int PerfectBonusCount
        {
            get => _PerfectBonusCount;
            set
            {
                if (_PerfectBonusCount == value) return;
                var oldValue = _PerfectBonusCount;
                _PerfectBonusCount = value;
                OnChanged(oldValue, value, nameof(PerfectBonusCount));
            }
        }
        private int _PerfectBonusCount = 1;

        public int PerfectBonusChance
        {
            get => _PerfectBonusChance;
            set
            {
                if (_PerfectBonusChance == value) return;
                var oldValue = _PerfectBonusChance;
                _PerfectBonusChance = value;
                OnChanged(oldValue, value, nameof(PerfectBonusChance));
            }
        }
        private int _PerfectBonusChance = 5;

    }

    public sealed class FortuneShopInfo : DBObject
    {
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

        public FortuneFountainInfo Fountain
        {
            get => _Fountain;
            set
            {
                if (_Fountain == value) return;
                var oldValue = _Fountain;
                _Fountain = value;
                OnChanged(oldValue, value, nameof(Fountain));
            }
        }
        private FortuneFountainInfo _Fountain;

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

        public int Count
        {
            get => _Count;
            set
            {
                if (_Count == value) return;
                var oldValue = _Count;
                _Count = value;
                OnChanged(oldValue, value, nameof(Count));
            }
        }
        private int _Count = 1;

        public int PointsCost
        {
            get => _PointsCost;
            set
            {
                if (_PointsCost == value) return;
                var oldValue = _PointsCost;
                _PointsCost = value;
                OnChanged(oldValue, value, nameof(PointsCost));
            }
        }
        private int _PointsCost = 30;

    }
}
