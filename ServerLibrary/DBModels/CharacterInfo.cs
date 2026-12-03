using Library;
using Library.SystemModels;
using MirDB;
using Server.Models;
using System;
using System.Collections.Generic;
using System.Drawing;

namespace Server.DBModels
{
    [UserObject]
    public sealed class CharacterInfo : DBObject
    {
        [Association("Characters")]
        public AccountInfo Account
        {
            get { return _Account; }
            set
            {
                if (_Account == value) return;

                var oldValue = _Account;
                _Account = value;

                OnChanged(oldValue, value, "Account");
            }
        }
        private AccountInfo _Account;

        public string CharacterName
        {
            get { return _CharacterName; }
            set
            {
                if (_CharacterName == value) return;

                var oldValue = _CharacterName;
                _CharacterName = value;

                OnChanged(oldValue, value, "CharacterName");
            }
        }
        private string _CharacterName;


        public MirClass Class
        {
            get { return _Class; }
            set
            {
                if (_Class == value) return;

                var oldValue = _Class;
                _Class = value;

                OnChanged(oldValue, value, "Class");
            }
        }
        private MirClass _Class;

        public MirGender Gender
        {
            get { return _Gender; }
            set
            {
                if (_Gender == value) return;

                var oldValue = _Gender;
                _Gender = value;

                OnChanged(oldValue, value, "Gender");
            }
        }
        private MirGender _Gender;

        public int Level
        {
            get { return _Level; }
            set
            {
                if (_Level == value) return;

                var oldValue = _Level;
                _Level = value;

                OnChanged(oldValue, value, "Level");
            }
        }
        private int _Level;

        public int TaoistPetLevel
        {
            get => _TaoistPetLevel;
            set
            {
                value = Math.Clamp(value, 1, 100);
                if (_TaoistPetLevel == value) return;
                var oldValue = _TaoistPetLevel;
                _TaoistPetLevel = value;
                OnChanged(oldValue, value, "TaoistPetLevel");
            }
        }
        private int _TaoistPetLevel = 1;

        public int NativePetSkeletonLevel
        {
            get => _NativePetSkeletonLevel;
            set
            {
                value = Math.Clamp(value, 1, 100);
                if (_NativePetSkeletonLevel == value) return;
                var oldValue = _NativePetSkeletonLevel;
                _NativePetSkeletonLevel = value;
                OnChanged(oldValue, value, "NativePetSkeletonLevel");
            }
        }
        private int _NativePetSkeletonLevel = 1;

        public long NativePetSkeletonExperience
        {
            get => _NativePetSkeletonExperience;
            set
            {
                value = Math.Max(0L, value);
                if (_NativePetSkeletonExperience == value) return;
                var oldValue = _NativePetSkeletonExperience;
                _NativePetSkeletonExperience = value;
                OnChanged(oldValue, value, "NativePetSkeletonExperience");
            }
        }
        private long _NativePetSkeletonExperience;

        public int NativePetSkeletonDestructionRank
        {
            get => _NativePetSkeletonDestructionRank;
            set
            {
                value = Math.Clamp(value, 0, 20);
                if (_NativePetSkeletonDestructionRank == value) return;
                var oldValue = _NativePetSkeletonDestructionRank;
                _NativePetSkeletonDestructionRank = value;
                OnChanged(oldValue, value, "NativePetSkeletonDestructionRank");
            }
        }
        private int _NativePetSkeletonDestructionRank;

        public int NativePetSkeletonProtectionRank
        {
            get => _NativePetSkeletonProtectionRank;
            set
            {
                value = Math.Clamp(value, 0, 20);
                if (_NativePetSkeletonProtectionRank == value) return;
                var oldValue = _NativePetSkeletonProtectionRank;
                _NativePetSkeletonProtectionRank = value;
                OnChanged(oldValue, value, "NativePetSkeletonProtectionRank");
            }
        }
        private int _NativePetSkeletonProtectionRank;

        public int NativePetSkeletonSoulMasteryRank
        {
            get => _NativePetSkeletonSoulMasteryRank;
            set
            {
                value = Math.Clamp(value, 0, 20);
                if (_NativePetSkeletonSoulMasteryRank == value) return;
                var oldValue = _NativePetSkeletonSoulMasteryRank;
                _NativePetSkeletonSoulMasteryRank = value;
                OnChanged(oldValue, value, "NativePetSkeletonSoulMasteryRank");
            }
        }
        private int _NativePetSkeletonSoulMasteryRank;

        public int NativePetDeadLevel
        {
            get => _NativePetDeadLevel;
            set
            {
                value = Math.Clamp(value, 1, 100);
                if (_NativePetDeadLevel == value) return;
                var oldValue = _NativePetDeadLevel;
                _NativePetDeadLevel = value;
                OnChanged(oldValue, value, "NativePetDeadLevel");
            }
        }
        private int _NativePetDeadLevel = 1;

        public long NativePetDeadExperience
        {
            get => _NativePetDeadExperience;
            set
            {
                value = Math.Max(0L, value);
                if (_NativePetDeadExperience == value) return;
                var oldValue = _NativePetDeadExperience;
                _NativePetDeadExperience = value;
                OnChanged(oldValue, value, "NativePetDeadExperience");
            }
        }
        private long _NativePetDeadExperience;

        public int NativePetDeadDestructionRank
        {
            get => _NativePetDeadDestructionRank;
            set
            {
                value = Math.Clamp(value, 0, 20);
                if (_NativePetDeadDestructionRank == value) return;
                var oldValue = _NativePetDeadDestructionRank;
                _NativePetDeadDestructionRank = value;
                OnChanged(oldValue, value, "NativePetDeadDestructionRank");
            }
        }
        private int _NativePetDeadDestructionRank;

        public int NativePetDeadProtectionRank
        {
            get => _NativePetDeadProtectionRank;
            set
            {
                value = Math.Clamp(value, 0, 20);
                if (_NativePetDeadProtectionRank == value) return;
                var oldValue = _NativePetDeadProtectionRank;
                _NativePetDeadProtectionRank = value;
                OnChanged(oldValue, value, "NativePetDeadProtectionRank");
            }
        }
        private int _NativePetDeadProtectionRank;

        public int NativePetDeadSoulMasteryRank
        {
            get => _NativePetDeadSoulMasteryRank;
            set
            {
                value = Math.Clamp(value, 0, 20);
                if (_NativePetDeadSoulMasteryRank == value) return;
                var oldValue = _NativePetDeadSoulMasteryRank;
                _NativePetDeadSoulMasteryRank = value;
                OnChanged(oldValue, value, "NativePetDeadSoulMasteryRank");
            }
        }
        private int _NativePetDeadSoulMasteryRank;

        public int NativePetDemonicCreatureLevel
        {
            get => _NativePetDemonicCreatureLevel;
            set
            {
                value = Math.Clamp(value, 1, 100);
                if (_NativePetDemonicCreatureLevel == value) return;
                var oldValue = _NativePetDemonicCreatureLevel;
                _NativePetDemonicCreatureLevel = value;
                OnChanged(oldValue, value, "NativePetDemonicCreatureLevel");
            }
        }
        private int _NativePetDemonicCreatureLevel = 1;

        public long NativePetDemonicCreatureExperience
        {
            get => _NativePetDemonicCreatureExperience;
            set
            {
                value = Math.Max(0L, value);
                if (_NativePetDemonicCreatureExperience == value) return;
                var oldValue = _NativePetDemonicCreatureExperience;
                _NativePetDemonicCreatureExperience = value;
                OnChanged(oldValue, value, "NativePetDemonicCreatureExperience");
            }
        }
        private long _NativePetDemonicCreatureExperience;

        public int NativePetDemonicCreatureDestructionRank
        {
            get => _NativePetDemonicCreatureDestructionRank;
            set
            {
                value = Math.Clamp(value, 0, 20);
                if (_NativePetDemonicCreatureDestructionRank == value) return;
                var oldValue = _NativePetDemonicCreatureDestructionRank;
                _NativePetDemonicCreatureDestructionRank = value;
                OnChanged(oldValue, value, "NativePetDemonicCreatureDestructionRank");
            }
        }
        private int _NativePetDemonicCreatureDestructionRank;

        public int NativePetDemonicCreatureProtectionRank
        {
            get => _NativePetDemonicCreatureProtectionRank;
            set
            {
                value = Math.Clamp(value, 0, 20);
                if (_NativePetDemonicCreatureProtectionRank == value) return;
                var oldValue = _NativePetDemonicCreatureProtectionRank;
                _NativePetDemonicCreatureProtectionRank = value;
                OnChanged(oldValue, value, "NativePetDemonicCreatureProtectionRank");
            }
        }
        private int _NativePetDemonicCreatureProtectionRank;

        public int NativePetDemonicCreatureSoulMasteryRank
        {
            get => _NativePetDemonicCreatureSoulMasteryRank;
            set
            {
                value = Math.Clamp(value, 0, 20);
                if (_NativePetDemonicCreatureSoulMasteryRank == value) return;
                var oldValue = _NativePetDemonicCreatureSoulMasteryRank;
                _NativePetDemonicCreatureSoulMasteryRank = value;
                OnChanged(oldValue, value, "NativePetDemonicCreatureSoulMasteryRank");
            }
        }
        private int _NativePetDemonicCreatureSoulMasteryRank;

        public int NativePetJinSkeletonLevel
        {
            get => _NativePetJinSkeletonLevel;
            set
            {
                value = Math.Clamp(value, 1, 100);
                if (_NativePetJinSkeletonLevel == value) return;
                var oldValue = _NativePetJinSkeletonLevel;
                _NativePetJinSkeletonLevel = value;
                OnChanged(oldValue, value, "NativePetJinSkeletonLevel");
            }
        }
        private int _NativePetJinSkeletonLevel = 1;

        public long NativePetJinSkeletonExperience
        {
            get => _NativePetJinSkeletonExperience;
            set
            {
                value = Math.Max(0L, value);
                if (_NativePetJinSkeletonExperience == value) return;
                var oldValue = _NativePetJinSkeletonExperience;
                _NativePetJinSkeletonExperience = value;
                OnChanged(oldValue, value, "NativePetJinSkeletonExperience");
            }
        }
        private long _NativePetJinSkeletonExperience;

        public int NativePetJinSkeletonDestructionRank
        {
            get => _NativePetJinSkeletonDestructionRank;
            set
            {
                value = Math.Clamp(value, 0, 20);
                if (_NativePetJinSkeletonDestructionRank == value) return;
                var oldValue = _NativePetJinSkeletonDestructionRank;
                _NativePetJinSkeletonDestructionRank = value;
                OnChanged(oldValue, value, "NativePetJinSkeletonDestructionRank");
            }
        }
        private int _NativePetJinSkeletonDestructionRank;

        public int NativePetJinSkeletonProtectionRank
        {
            get => _NativePetJinSkeletonProtectionRank;
            set
            {
                value = Math.Clamp(value, 0, 20);
                if (_NativePetJinSkeletonProtectionRank == value) return;
                var oldValue = _NativePetJinSkeletonProtectionRank;
                _NativePetJinSkeletonProtectionRank = value;
                OnChanged(oldValue, value, "NativePetJinSkeletonProtectionRank");
            }
        }
        private int _NativePetJinSkeletonProtectionRank;

        public int NativePetJinSkeletonSoulMasteryRank
        {
            get => _NativePetJinSkeletonSoulMasteryRank;
            set
            {
                value = Math.Clamp(value, 0, 20);
                if (_NativePetJinSkeletonSoulMasteryRank == value) return;
                var oldValue = _NativePetJinSkeletonSoulMasteryRank;
                _NativePetJinSkeletonSoulMasteryRank = value;
                OnChanged(oldValue, value, "NativePetJinSkeletonSoulMasteryRank");
            }
        }
        private int _NativePetJinSkeletonSoulMasteryRank;

        public int NativePetShinsuLevel
        {
            get => _NativePetShinsuLevel;
            set
            {
                value = Math.Clamp(value, 1, 100);
                if (_NativePetShinsuLevel == value) return;
                var oldValue = _NativePetShinsuLevel;
                _NativePetShinsuLevel = value;
                OnChanged(oldValue, value, "NativePetShinsuLevel");
            }
        }
        private int _NativePetShinsuLevel = 1;

        public long NativePetShinsuExperience
        {
            get => _NativePetShinsuExperience;
            set
            {
                value = Math.Max(0L, value);
                if (_NativePetShinsuExperience == value) return;
                var oldValue = _NativePetShinsuExperience;
                _NativePetShinsuExperience = value;
                OnChanged(oldValue, value, "NativePetShinsuExperience");
            }
        }
        private long _NativePetShinsuExperience;

        public int NativePetShinsuDestructionRank
        {
            get => _NativePetShinsuDestructionRank;
            set
            {
                value = Math.Clamp(value, 0, 20);
                if (_NativePetShinsuDestructionRank == value) return;
                var oldValue = _NativePetShinsuDestructionRank;
                _NativePetShinsuDestructionRank = value;
                OnChanged(oldValue, value, "NativePetShinsuDestructionRank");
            }
        }
        private int _NativePetShinsuDestructionRank;

        public int NativePetShinsuProtectionRank
        {
            get => _NativePetShinsuProtectionRank;
            set
            {
                value = Math.Clamp(value, 0, 20);
                if (_NativePetShinsuProtectionRank == value) return;
                var oldValue = _NativePetShinsuProtectionRank;
                _NativePetShinsuProtectionRank = value;
                OnChanged(oldValue, value, "NativePetShinsuProtectionRank");
            }
        }
        private int _NativePetShinsuProtectionRank;

        public int NativePetShinsuSoulMasteryRank
        {
            get => _NativePetShinsuSoulMasteryRank;
            set
            {
                value = Math.Clamp(value, 0, 20);
                if (_NativePetShinsuSoulMasteryRank == value) return;
                var oldValue = _NativePetShinsuSoulMasteryRank;
                _NativePetShinsuSoulMasteryRank = value;
                OnChanged(oldValue, value, "NativePetShinsuSoulMasteryRank");
            }
        }
        private int _NativePetShinsuSoulMasteryRank;


        public long TaoistPetExperience
        {
            get => _TaoistPetExperience;
            set
            {
                value = Math.Max(0L, value);
                if (_TaoistPetExperience == value) return;
                var oldValue = _TaoistPetExperience;
                _TaoistPetExperience = value;
                OnChanged(oldValue, value, "TaoistPetExperience");
            }
        }
        private long _TaoistPetExperience;

        public int TaoistPetUnlockedTier
        {
            get => _TaoistPetUnlockedTier;
            set
            {
                value = Math.Clamp(value, 0, 4);
                if (_TaoistPetUnlockedTier == value) return;
                var oldValue = _TaoistPetUnlockedTier;
                _TaoistPetUnlockedTier = value;
                OnChanged(oldValue, value, "TaoistPetUnlockedTier");
            }
        }
        private int _TaoistPetUnlockedTier;

        public int TaoistPetDestructionRank
        {
            get => _TaoistPetDestructionRank;
            set
            {
                value = Math.Clamp(value, 0, 20);
                if (_TaoistPetDestructionRank == value) return;
                var oldValue = _TaoistPetDestructionRank;
                _TaoistPetDestructionRank = value;
                OnChanged(oldValue, value, "TaoistPetDestructionRank");
            }
        }
        private int _TaoistPetDestructionRank;

        public int TaoistPetProtectionRank
        {
            get => _TaoistPetProtectionRank;
            set
            {
                value = Math.Clamp(value, 0, 20);
                if (_TaoistPetProtectionRank == value) return;
                var oldValue = _TaoistPetProtectionRank;
                _TaoistPetProtectionRank = value;
                OnChanged(oldValue, value, "TaoistPetProtectionRank");
            }
        }
        private int _TaoistPetProtectionRank;

        public int TaoistPetSoulMasteryRank
        {
            get => _TaoistPetSoulMasteryRank;
            set
            {
                value = Math.Clamp(value, 0, 20);
                if (_TaoistPetSoulMasteryRank == value) return;
                var oldValue = _TaoistPetSoulMasteryRank;
                _TaoistPetSoulMasteryRank = value;
                OnChanged(oldValue, value, "TaoistPetSoulMasteryRank");
            }
        }
        private int _TaoistPetSoulMasteryRank;


        public int TaoistPetWeaponIndex
        {
            get => _TaoistPetWeaponIndex;
            set
            {
                value = Math.Max(0, value);
                if (_TaoistPetWeaponIndex == value) return;
                var oldValue = _TaoistPetWeaponIndex;
                _TaoistPetWeaponIndex = value;
                OnChanged(oldValue, value, "TaoistPetWeaponIndex");
            }
        }
        private int _TaoistPetWeaponIndex;

        public int TaoistPetArmorIndex
        {
            get => _TaoistPetArmorIndex;
            set
            {
                value = Math.Max(0, value);
                if (_TaoistPetArmorIndex == value) return;
                var oldValue = _TaoistPetArmorIndex;
                _TaoistPetArmorIndex = value;
                OnChanged(oldValue, value, "TaoistPetArmorIndex");
            }
        }
        private int _TaoistPetArmorIndex;

        public int TaoistPetSoulIndex
        {
            get => _TaoistPetSoulIndex;
            set
            {
                value = Math.Max(0, value);
                if (_TaoistPetSoulIndex == value) return;
                var oldValue = _TaoistPetSoulIndex;
                _TaoistPetSoulIndex = value;
                OnChanged(oldValue, value, "TaoistPetSoulIndex");
            }
        }
        private int _TaoistPetSoulIndex;

        public int TaoistPetSkill1Index
        {
            get => _TaoistPetSkill1Index;
            set
            {
                value = Math.Max(0, value);
                if (_TaoistPetSkill1Index == value) return;
                var oldValue = _TaoistPetSkill1Index;
                _TaoistPetSkill1Index = value;
                OnChanged(oldValue, value, "TaoistPetSkill1Index");
            }
        }
        private int _TaoistPetSkill1Index;

        public int TaoistPetSkill2Index
        {
            get => _TaoistPetSkill2Index;
            set
            {
                value = Math.Max(0, value);
                if (_TaoistPetSkill2Index == value) return;
                var oldValue = _TaoistPetSkill2Index;
                _TaoistPetSkill2Index = value;
                OnChanged(oldValue, value, "TaoistPetSkill2Index");
            }
        }
        private int _TaoistPetSkill2Index;

        public int TaoistPetSkill3Index
        {
            get => _TaoistPetSkill3Index;
            set
            {
                value = Math.Max(0, value);
                if (_TaoistPetSkill3Index == value) return;
                var oldValue = _TaoistPetSkill3Index;
                _TaoistPetSkill3Index = value;
                OnChanged(oldValue, value, "TaoistPetSkill3Index");
            }
        }
        private int _TaoistPetSkill3Index;


        public string Caption
        {
            get { return _Caption; }
            set
            {
                if (_Caption == value) return;

                var oldValue = _Caption;
                _Caption = value;

                OnChanged(oldValue, value, "Caption");
            }
        }
        private string _Caption;

        public int HairType
        {
            get { return _HairType; }
            set
            {
                if (_HairType == value) return;

                var oldValue = _HairType;
                _HairType = value;

                OnChanged(oldValue, value, "HairType");
            }
        }
        private int _HairType;

        public Color HairColour
        {
            get { return _HairColour; }
            set
            {
                if (_HairColour == value) return;

                var oldValue = _HairColour;
                _HairColour = value;

                OnChanged(oldValue, value, "HairColour");
            }
        }
        private Color _HairColour;

        public Color ArmourColour
        {
            get { return _ArmourColour; }
            set
            {
                if (_ArmourColour == value) return;

                var oldValue = _ArmourColour;
                _ArmourColour = value;

                OnChanged(oldValue, value, "ArmourColour");
            }
        }
        private Color _ArmourColour;

        public DateTime LastLogin
        {
            get { return _LastLogin; }
            set
            {
                if (_LastLogin == value) return;

                var oldValue = _LastLogin;
                _LastLogin = value;

                OnChanged(oldValue, value, "LastLogin");
            }
        }
        private DateTime _LastLogin;

        public bool Deleted
        {
            get { return _Deleted; }
            set
            {
                if (_Deleted == value) return;

                var oldValue = _Deleted;
                _Deleted = value;

                OnChanged(oldValue, value, "Deleted");
            }
        }
        private bool _Deleted;

        public DateTime CreationDate
        {
            get { return _CreationDate; }
            set
            {
                if (_CreationDate == value) return;

                var oldValue = _CreationDate;
                _CreationDate = value;

                OnChanged(oldValue, value, "CreationDate");
            }
        }
        private DateTime _CreationDate;

        public string CreationIP
        {
            get { return _CreationIP; }
            set
            {
                if (_CreationIP == value) return;

                var oldValue = _CreationIP;
                _CreationIP = value;

                OnChanged(oldValue, value, "CreationIP");
            }
        }
        private string _CreationIP;

        public Point CurrentLocation
        {
            get { return _CurrentLocation; }
            set
            {
                if (_CurrentLocation == value) return;

                var oldValue = _CurrentLocation;
                _CurrentLocation = value;

                OnChanged(oldValue, value, "CurrentLocation");
            }
        }
        private Point _CurrentLocation;

        public MapInfo CurrentMap
        {
            get { return _CurrentMap; }
            set
            {
                if (_CurrentMap == value) return;

                var oldValue = _CurrentMap;
                _CurrentMap = value;

                OnChanged(oldValue, value, "CurrentMap");
            }
        }
        private MapInfo _CurrentMap;

        public InstanceInfo CurrentInstance
        {
            get { return _CurrentInstance; }
            set
            {
                if (_CurrentInstance == value) return;

                var oldValue = _CurrentInstance;
                _CurrentInstance = value;

                OnChanged(oldValue, value, "CurrentInstance");
            }
        }
        private InstanceInfo _CurrentInstance;

        public MirDirection Direction
        {
            get { return _Direction; }
            set
            {
                if (_Direction == value) return;

                var oldValue = _Direction;
                _Direction = value;

                OnChanged(oldValue, value, "Direction");
            }
        }
        private MirDirection _Direction;

        public SafeZoneInfo BindPoint
        {
            get { return _BindPoint; }
            set
            {
                if (_BindPoint == value) return;

                var oldValue = _BindPoint;
                _BindPoint = value;

                OnChanged(oldValue, value, "BindPoint");
            }
        }
        private SafeZoneInfo _BindPoint;

        public int CurrentHP
        {
            get { return _CurrentHP; }
            set
            {
                if (_CurrentHP == value) return;

                var oldValue = _CurrentHP;
                _CurrentHP = value;

                OnChanged(oldValue, value, "CurrentHP");
            }
        }
        private int _CurrentHP;

        public int CurrentMP
        {
            get { return _CurrentMP; }
            set
            {
                if (_CurrentMP == value) return;

                var oldValue = _CurrentMP;
                _CurrentMP = value;

                OnChanged(oldValue, value, "CurrentMP");
            }
        }
        private int _CurrentMP;

        public decimal Experience
        {
            get { return _Experience; }
            set
            {
                if (_Experience == value) return;

                var oldValue = _Experience;
                _Experience = value;

                OnChanged(oldValue, value, "Experience");
            }
        }
        private decimal _Experience;

        public bool CanThrusting
        {
            get { return _canThrusting; }
            set
            {
                if (_canThrusting == value) return;

                var oldValue = _canThrusting;
                _canThrusting = value;

                OnChanged(oldValue, value, "CanThrusting");
            }
        }
        private bool _canThrusting;

        public bool CanHalfMoon
        {
            get { return _CanHalfMoon; }
            set
            {
                if (_CanHalfMoon == value) return;

                var oldValue = _CanHalfMoon;
                _CanHalfMoon = value;

                OnChanged(oldValue, value, "CanHalfMoon");
            }
        }
        private bool _CanHalfMoon;

        public bool CanDestructiveSurge
        {
            get { return _canDestructiveSurge; }
            set
            {
                if (_canDestructiveSurge == value) return;

                var oldValue = _canDestructiveSurge;
                _canDestructiveSurge = value;

                OnChanged(oldValue, value, "CanDestructiveSurge");
            }
        }
        private bool _canDestructiveSurge;

        public bool CanFlameSplash
        {
            get { return _CanFlameSplash; }
            set
            {
                if (_CanFlameSplash == value) return;

                var oldValue = _CanFlameSplash;
                _CanFlameSplash = value;

                OnChanged(oldValue, value, "CanFlameSplash");
            }
        }
        private bool _CanFlameSplash;

        public Stats LastStats
        {
            get { return _LastStats; }
            set
            {
                if (_LastStats == value) return;

                var oldValue = _LastStats;
                _LastStats = value;

                OnChanged(oldValue, value, "LastStats");
            }
        }
        private Stats _LastStats;

        public Stats HermitStats
        {
            get { return _HermitStats; }
            set
            {
                if (_HermitStats == value) return;

                var oldValue = _HermitStats;
                _HermitStats = value;

                OnChanged(oldValue, value, "HermitStats");
            }
        }
        private Stats _HermitStats;

        public int SpentPoints
        {
            get { return _SpentPoints; }
            set
            {
                if (_SpentPoints == value) return;

                var oldValue = _SpentPoints;
                _SpentPoints = value;

                OnChanged(oldValue, value, "SpentPoints");
            }
        }
        private int _SpentPoints;

        public AttackMode AttackMode
        {
            get { return _AttackMode; }
            set
            {
                if (_AttackMode == value) return;

                var oldValue = _AttackMode;
                _AttackMode = value;

                OnChanged(oldValue, value, "AttackMode");
            }
        }
        private AttackMode _AttackMode;

        public PetMode PetMode
        {
            get { return _PetMode; }
            set
            {
                if (_PetMode == value) return;

                var oldValue = _PetMode;
                _PetMode = value;

                OnChanged(oldValue, value, "PetMode");
            }
        }
        private PetMode _PetMode;

        public bool Observable
        {
            get { return _Observable; }
            set
            {
                if (_Observable == value) return;

                var oldValue = _Observable;
                _Observable = value;

                OnChanged(oldValue, value, "Observable");
            }
        }
        private bool _Observable;

        public DateTime ItemReviveTime
        {
            get { return _ItemReviveTime; }
            set
            {
                if (_ItemReviveTime == value) return;

                var oldValue = _ItemReviveTime;
                _ItemReviveTime = value;

                OnChanged(oldValue, value, "ItemReviveTime");
            }
        }
        private DateTime _ItemReviveTime;

        public DateTime ReincarnationPillTime
        {
            get { return _ReincarnationPillTime; }
            set
            {
                if (_ReincarnationPillTime == value) return;

                var oldValue = _ReincarnationPillTime;
                _ReincarnationPillTime = value;

                OnChanged(oldValue, value, "ReincarnationPillTime");
            }
        }
        private DateTime _ReincarnationPillTime;

        public DateTime MarriageTeleportTime
        {
            get { return _MarriageTeleportTime; }
            set
            {
                if (_MarriageTeleportTime == value) return;

                var oldValue = _MarriageTeleportTime;
                _MarriageTeleportTime = value;

                OnChanged(oldValue, value, "MarriageTeleportTime");
            }
        }
        private DateTime _MarriageTeleportTime;

        public DateTime GroupRecallTime
        {
            get { return _GroupRecallTime; }
            set
            {
                if (_GroupRecallTime == value) return;

                var oldValue = _GroupRecallTime;
                _GroupRecallTime = value;

                OnChanged(oldValue, value, "GroupRecallTime");
            }
        }
        private DateTime _GroupRecallTime;

        public bool HideHelmet
        {
            get { return _HideHelmet; }
            set
            {
                if (_HideHelmet == value) return;

                var oldValue = _HideHelmet;
                _HideHelmet = value;

                OnChanged(oldValue, value, "HideHelmet");
            }
        }
        private bool _HideHelmet;

        public bool CanDeathDrop
        {
            get { return _CanDeathDrop; }
            set
            {
                if (_CanDeathDrop == value) return;

                var oldValue = _CanDeathDrop;
                _CanDeathDrop = value;

                OnChanged(oldValue, value, "CanDeathDrop");
            }
        }
        private bool _CanDeathDrop;

        public int Rebirth
        {
            get => _Rebirth;
            set
            {
                if (_Rebirth == value) return;

                int oldValue = _Rebirth;
                _Rebirth = value;

                OnChanged(oldValue, value, "Rebirth");
            }
        }
        private int _Rebirth;

        public int Fame
        {
            get => _Fame;
            set
            {
                if (_Fame == value) return;

                int oldValue = _Fame;
                _Fame = value;

                OnChanged(oldValue, value, "Fame");
            }
        }
        private int _Fame;

        public int CraftingLevel
        {
            get => _CraftingLevel;
            set { if (_CraftingLevel == value) return; int oldValue = _CraftingLevel; _CraftingLevel = value; OnChanged(oldValue, value, "CraftingLevel"); }
        }
        private int _CraftingLevel = 1;

        public long CraftingExperience
        {
            get => _CraftingExperience;
            set { if (_CraftingExperience == value) return; long oldValue = _CraftingExperience; _CraftingExperience = value; OnChanged(oldValue, value, "CraftingExperience"); }
        }
        private long _CraftingExperience;

        public CraftingRecipeInfo FavouriteCraftingRecipe
        {
            get => _FavouriteCraftingRecipe;
            set { if (_FavouriteCraftingRecipe == value) return; CraftingRecipeInfo oldValue = _FavouriteCraftingRecipe; _FavouriteCraftingRecipe = value; OnChanged(oldValue, value, "FavouriteCraftingRecipe"); }
        }
        private CraftingRecipeInfo _FavouriteCraftingRecipe;

        public DateTime NextDeathDropChange
        {
            get { return _NextDeathDropChange; }
            set
            {
                if (_NextDeathDropChange == value) return;

                var oldValue = _NextDeathDropChange;
                _NextDeathDropChange = value;

                OnChanged(oldValue, value, "NextDeathDropChange");
            }
        }
        private DateTime _NextDeathDropChange;

        [Association("Companion")]
        public UserCompanion Companion
        {
            get { return _Companion; }
            set
            {
                if (_Companion == value) return;

                var oldValue = _Companion;
                _Companion = value;

                OnChanged(oldValue, value, "Companion");
            }
        }
        private UserCompanion _Companion;

        [Association("Discipline")]
        public UserDiscipline Discipline
        {
            get { return _Discipline; }
            set
            {
                if (_Discipline == value) return;

                var oldValue = _Discipline;
                _Discipline = value;

                OnChanged(oldValue, value, "Discipline");
            }
        }
        private UserDiscipline _Discipline;

        [Association("Items", true)]
        public DBBindingList<UserItem> Items { get; set; }

        [Association("BeltLinks", true)]
        public DBBindingList<CharacterBeltLink> BeltLinks { get; set; }

        [Association("AutoPotionLinks", true)]
        public DBBindingList<AutoPotionLink> AutoPotionLinks { get; set; }

        [Association("Magics", true)]
        public DBBindingList<UserMagic> Magics { get; set; }

        [Association("Buffs", true)]
        public DBBindingList<BuffInfo> Buffs { get; set; }

        [Association("Refines", true)]
        public DBBindingList<RefineInfo> Refines { get; set; }

        [Association("Quests", true)]
        public DBBindingList<UserQuest> Quests { get; set; }

        [Association("Friends", true)]
        public DBBindingList<FriendInfo> Friends { get; set; }

        [Association("FriendedBy", true)]
        public DBBindingList<FriendInfo> FriendedBy { get; set; }

        [Association("MilestoneLogs", true)]
        public DBBindingList<UserMilestoneLog> MilestoneLogs { get; set; }

        [Association("Milestones", true)]
        public DBBindingList<UserMilestone> Milestones { get; set; }

        public OnlineState OnlineState
        {
            get { return _OnlineState; }
            set
            {
                if (_OnlineState == value) return;

                var oldValue = _OnlineState;
                _OnlineState = value;

                OnChanged(oldValue, value, "OnlineState");
            }
        }
        private OnlineState _OnlineState;

        [Association("Marriage")]
        public CharacterInfo Partner
        {
            get { return _Partner; }
            set
            {
                if (_Partner == value) return;

                var oldValue = _Partner;
                _Partner = value;

                OnChanged(oldValue, value, "Partner");
            }
        }
        private CharacterInfo _Partner;

        public GroupLootMode GroupLootMode
        {
            get { return _GroupLootMode; }
            set
            {
                if (_GroupLootMode == value) return;

                var oldValue = _GroupLootMode;
                _GroupLootMode = value;

                OnChanged(oldValue, value, "GroupLootMode");
            }
        }
        private GroupLootMode _GroupLootMode;

        public bool GroupLootBagEnabled
        {
            get { return _GroupLootBagEnabled; }
            set
            {
                if (_GroupLootBagEnabled == value) return;

                var oldValue = _GroupLootBagEnabled;
                _GroupLootBagEnabled = value;

                OnChanged(oldValue, value, "GroupLootBagEnabled");
            }
        }
        private bool _GroupLootBagEnabled = true;

        public bool GroupLootNeedRestrictions
        {
            get { return _GroupLootNeedRestrictions; }
            set
            {
                if (_GroupLootNeedRestrictions == value) return;

                var oldValue = _GroupLootNeedRestrictions;
                _GroupLootNeedRestrictions = value;

                OnChanged(oldValue, value, "GroupLootNeedRestrictions");
            }
        }
        private bool _GroupLootNeedRestrictions;

        public bool GroupLootAllowManualTaking
        {
            get { return _GroupLootAllowManualTaking; }
            set
            {
                if (_GroupLootAllowManualTaking == value) return;

                var oldValue = _GroupLootAllowManualTaking;
                _GroupLootAllowManualTaking = value;

                OnChanged(oldValue, value, "GroupLootAllowManualTaking");
            }
        }
        private bool _GroupLootAllowManualTaking = true;

        public string GroupLootRarities
        {
            get { return _GroupLootRarities; }
            set
            {
                if (_GroupLootRarities == value) return;

                var oldValue = _GroupLootRarities;
                _GroupLootRarities = value;

                OnChanged(oldValue, value, "GroupLootRarities");
            }
        }
        private string _GroupLootRarities = "";

        public string GroupLootItemTypes
        {
            get { return _GroupLootItemTypes; }
            set
            {
                if (_GroupLootItemTypes == value) return;

                var oldValue = _GroupLootItemTypes;
                _GroupLootItemTypes = value;

                OnChanged(oldValue, value, "GroupLootItemTypes");
            }
        }
        private string _GroupLootItemTypes = "";

        public string FiltersClass
        {
            get { return _FiltersClass; }
            set
            {
                if (_FiltersClass == value) return;

                var oldValue = _FiltersClass;
                _FiltersClass = value;

                OnChanged(oldValue, value, "FiltersClass");
            }
        }
        private string _FiltersClass = "";

        public string FiltersRarity
        {
            get { return _FiltersRarity; }
            set
            {
                if (_FiltersRarity == value) return;

                var oldValue = _FiltersRarity;
                _FiltersRarity = value;

                OnChanged(oldValue, value, "FiltersRarity");
            }
        }
        private string _FiltersRarity = "";

        public string FiltersItemType
        {
            get { return _FiltersItemType; }
            set
            {
                if (_FiltersItemType == value) return;

                var oldValue = _FiltersItemType;
                _FiltersItemType = value;

                OnChanged(oldValue, value, "FiltersItemType");
            }
        }
        private string _FiltersItemType = "";

        public Dictionary<RequiredClass, int> CurrentRank = new();
        public Dictionary<RequiredClass, int> RankChange = new();

        protected override void OnLoaded()
        {
            var removeList = new List<UserItem>();

            foreach (var item in Items)
            {
                if (item.Info == null)
                    removeList.Add(item);
            }

            foreach (var item in removeList)
                Items.Remove(item);

            base.OnLoaded();
        }

        protected override void OnDeleted()
        {
            Account = null;
            Companion = null;
            Partner = null;

            base.OnDeleted();
        }

        public PlayerObject Player;
        public LinkedListNode<CharacterInfo> RankingNode;

        public SelectInfo ToSelectInfo()
        {
            return new SelectInfo
            {
                CharacterIndex = Index,
                CharacterName = CharacterName,
                Class = Class,
                Gender = Gender,
                Level = Level,
                Location = CurrentMap?.Index ?? 0,
                LastLogin = LastLogin,
            };
        }

        protected override void OnCreated()
        {
            base.OnCreated();

            LastStats = new Stats();
            HermitStats = new Stats();

            Observable = true;
        }

        /*  protected override void OnLoaded()
          {
              base.OnLoaded();

              if (LastStats == null)
                  LastStats = new Stats();

              if (HermitStats == null)
                  HermitStats = new Stats();
          }*/

        public override string ToString()
        {
            return CharacterName;
        }
    }
}
