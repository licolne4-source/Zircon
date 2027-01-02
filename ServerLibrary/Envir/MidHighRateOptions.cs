using Library;
using System;
using System.Linq;
using Library.SystemModels;

namespace Server.Envir
{
    // A separate ConfigReader path avoids overwriting the existing Server.ini.
    [ConfigPath(@".\MidHighRate.ini")]
    public static class MidHighRateOptions
    {
        [ConfigSection("MonsterExperience")]
        public static bool Enabled { get; set; } = false;
        public static bool TraceRewards { get; set; } = false;
        public static int Exp1To20Percent { get; set; } = 2000;
        public static int Exp21To40Percent { get; set; } = 1200;
        public static int Exp41To55Percent { get; set; } = 800;
        public static int Exp56To65Percent { get; set; } = 500;
        public static int Exp66To75Percent { get; set; } = 300;
        public static int Exp76To85Percent { get; set; } = 200;
        public static int Exp86PlusPercent { get; set; } = 150;
        public static int PersonalBonusCapPercent { get; set; } = 50;
        public static int WeaponExperiencePercent { get; set; } = 300;

        [ConfigSection("PartyExperience")]
        public static bool PartyEnabled { get; set; } = false;
        public static int PartyRange { get; set; } = 12;
        public static int PartyActivitySeconds { get; set; } = 30;
        public static int PartyMemberSharePercent { get; set; } = 90;
        public static int PartyMaxRewardMembers { get; set; } = 6;

        [ConfigSection("Progression")]
        public static bool QuestEnabled { get; set; } = false;
        public static int QuestExperiencePercent { get; set; } = 200;
        public static bool SkillEnabled { get; set; } = false;
        public static int SkillExperiencePercent { get; set; } = 500;
        public static bool CraftingEnabled { get; set; } = false;
        public static int CraftingExperiencePercent { get; set; } = 300;
        public static bool CompanionEnabled { get; set; } = false;
        public static int CompanionExperiencePercent { get; set; } = 300;

        [ConfigSection("Drop")]
        public static bool DropEnabled { get; set; } = false;
        public static int DropNormalPercent { get; set; } = 300;
        public static int DropRarePercent { get; set; } = 150;
        public static int DropBossPercent { get; set; } = 200;
        public static int DropBossChasePercent { get; set; } = 150;
        public static int DropPersonalBonusCapPercent { get; set; } = 20;

        [ConfigSection("Gold")]
        public static bool GoldEnabled { get; set; } = false;
        public static int GoldPercent { get; set; } = 200;
        public static int GoldPersonalBonusCapPercent { get; set; } = 20;

        [ConfigSection("Massacre")]
        public static bool MassacreGuardEnabled { get; set; } = false;
        public static int MassacreMaxTargets { get; set; } = 8;

        [ConfigSection("SkillDamage")]
        public static bool SkillDamageEnabled { get; set; } = false;
        public static string SkillDamageRates { get; set; } = "FireBall:100:100;FireSword:100:100;EvilSlayer:100:100;Massacre:100:100";

        [ConfigSection("EquipmentForge")]
        public static bool ForgeEnabled { get; set; } = false;
        public static int ForgeGoldBase { get; set; } = 50000;
        public static string ForgeMaterialName { get; set; } = "";
        public static int ForgeMaterialBaseCount { get; set; } = 1;
        public static bool ForgeWindowEnabled { get; set; } = true;
        public static bool ForgeRunesEnabled { get; set; } = false;

        [ConfigSection("BossSystem")]
        public static bool BossEnabled { get; set; } = false;
        public static bool BossPursuitEnabled { get; set; } = false;
        public static bool BossPursuitTrace { get; set; } = false;
        public static bool BossBonusLootEnabled { get; set; } = false;
        public static string BossRules { get; set; } = "";
        public static bool BossMechanicsEnabled { get; set; } = false;
        public static string BossMechanicRules { get; set; } = "";

        [ConfigSection("HuntContracts")]
        public static bool HuntContractsEnabled { get; set; } = false;
        public static string HuntContractRules { get; set; } = "";

        [ConfigSection("DeLevel")]
        public static bool DeLevelEnabled { get; set; } = false;
        public static int DeLevelMinimumLevel { get; set; } = 40;
        public static int DeLevelMaximumLoss { get; set; } = 10;
        public static int DeLevelCooldownHours { get; set; } = 72;
        public static int DeLevelGoldPerLevel { get; set; } = 50000;

        [ConfigSection("Mastery")]
        public static bool MasteryEnabled { get; set; } = false;
        public static int MasteryMinimumLevel { get; set; } = 60;
        public static int MasteryCreditsPerPoint { get; set; } = 200;
        public static int MasteryDailyCreditCap { get; set; } = 300;
        public static int MasteryResetHours { get; set; } = 72;
        public static int MasteryOffensivePercent { get; set; } = 2;
        public static int MasteryDefensivePercent { get; set; } = 1;
        public static int MasteryHuntingPercent { get; set; } = 2;
        public static int MasteryBossPercent { get; set; } = 2;
        public static int MasteryPvPPercent { get; set; } = 1;

        [ConfigSection("WeeklyChallenges")]
        public static bool WeeklyChallengesEnabled { get; set; } = false;
        public static int WeeklyMinimumLevel { get; set; } = 40;
        public static string WeeklyProfiles { get; set; } = MidHighWeeklyChallengePolicy.DefaultProfiles;

        [ConfigSection("TreasureHunt")]
        public static bool TreasureHuntEnabled { get; set; } = false;
        public static int TreasureMinimumLevel { get; set; } = 40;
        public static string TreasureSiteRules { get; set; } = "";
        public static string TreasureGoldRewards { get; set; } = MidHighTreasurePolicy.DefaultGold;
        public static string TreasureXPRewards { get; set; } = MidHighTreasurePolicy.DefaultXP;

        [ConfigSection("MonsterMutations")]
        public static bool MonsterMutationsEnabled { get; set; } = false;
        public static int MutationChanceBasisPoints { get; set; } = 300;
        public static int MutationMinimumMonsterLevel { get; set; } = 35;
        public static string MutationRules { get; set; } = "";
        public static string MutationWeights { get; set; } = MidHighMutationPolicy.DefaultWeights;
        public static string MutationExperiencePercent { get; set; } = MidHighMutationPolicy.DefaultExperience;
        public static string MutationGoldRewards { get; set; } = MidHighMutationPolicy.DefaultGold;

        [ConfigSection("WorldProgress")]
        public static bool WorldProgressEnabled { get; set; } = false;
        public static int WorldProgressMinimumLevel { get; set; } = 40;
        public static int WorldProgressDailyCap { get; set; } = 150;
        public static int WorldProgressWeeklyCap { get; set; } = 750;
        public static int WorldProgressBossPoints { get; set; } = 10;
        public static string WorldProgressGoals { get; set; } = MidHighWorldProgressPolicy.DefaultGoals;
        public static string WorldProgressPersonalGoals { get; set; } = MidHighWorldProgressPolicy.DefaultPersonal;
        public static string WorldProgressGold { get; set; } = MidHighWorldProgressPolicy.DefaultGold;

        [ConfigSection("WorldEvents")]
        public static bool WorldEventsEnabled { get; set; } = false;
        public static int WorldEventMinimumLevel { get; set; } = 40;
        public static int WorldEventDurationMinutes { get; set; } = 15;
        public static int WorldEventClaimMinutes { get; set; } = 10;
        public static string WorldEventTimesUtc { get; set; } = MidHighWorldEventPolicy.DefaultTimes;
        public static string WorldEventContribution { get; set; } = MidHighWorldEventPolicy.DefaultContribution;
        public static string WorldEventGold { get; set; } = MidHighWorldEventPolicy.DefaultGold;
        public static string WorldEventRules { get; set; } = "";

        [ConfigSection("Achievements")]
        public static bool AchievementExpansionEnabled { get; set; } = false;
    }

    public static class MidHighRateRuntime
    {
        public static MidHighRatePolicy Active { get; private set; }
        public static MidHighPartyPolicy Party { get; private set; }
        public static MidHighProgressionPolicy Progression { get; private set; }
        public static MidHighDropPolicy Drop { get; private set; }
        public static MidHighGoldPolicy Gold { get; private set; }
        public static MidHighMassacrePolicy Massacre { get; private set; }
        public static MidHighSkillDamagePolicy<MagicType> SkillDamage { get; private set; }
        public static MidHighForgePolicy Forge { get; private set; }
        public static MidHighBossPolicy Boss { get; private set; }
        public static MidHighBossMechanicPolicy BossMechanics { get; private set; }
        public static MidHighHuntContractPolicy HuntContracts { get; private set; }
        public static MidHighDeLevelPolicy DeLevel { get; private set; }
        public static MidHighMasteryPolicy Mastery { get; private set; }
        public static bool AchievementExpansion { get; private set; }
        public static MidHighWeeklyChallengePolicy WeeklyChallenges { get; private set; }
        public static MidHighTreasureSites TreasureHunt { get; private set; }
        public static MidHighMutationSites Mutations { get; private set; }
        public static MidHighWorldProgressRuntime WorldProgress { get; private set; }
        public static MidHighWorldEventRuntime WorldEvents { get; private set; }

        private static void ValidatePlayerLevelTable()
        {
            if (Config.MaxLevel < 1 || Config.MaxLevel > 100 ||
                Config.MaxLevel >= Globals.ExperienceList.Count)
                throw new InvalidOperationException("Set Players/MaxLevel to 1..100 and provide a valid EXP table.");

            for (int level = 1; level < Config.MaxLevel; level++)
                if (Globals.ExperienceList[level] <= 0)
                    throw new InvalidOperationException("Non-positive EXP requirement at level " + level);
        }

        // Snapshot once per environment start; independent modules fail closed.
        public static void Initialize()
        {
            Active = null;
            Party = null;
            Progression = null;
            InitializeMonster();
            InitializeParty();
            InitializeProgression();
            Drop = null;
            Gold = null;
            InitializeDrop();
            InitializeGold();
            Massacre = null;
            SkillDamage = null;
            InitializeMassacre();
            InitializeSkillDamage();
            Forge = null;
            InitializeForge();
            Boss = null;
            InitializeBoss();
            BossMechanics = null;
            InitializeBossMechanics();
            HuntContracts = null;
            InitializeHuntContracts();
            DeLevel = null;
            InitializeDeLevel();
            Mastery = null;
            InitializeMastery();
            WeeklyChallenges = null;
            InitializeWeeklyChallenges();
            TreasureHunt = null;
            InitializeTreasureHunt();
            Mutations = null;
            InitializeMutations();
            WorldProgress = null;
            InitializeWorldProgress();
            WorldEvents = null;
            InitializeWorldEvents();
            AchievementExpansion = MidHighRateOptions.AchievementExpansionEnabled;
            if (AchievementExpansion) SEnvir.Log("[Achievements] Mid/High milestone counters enabled.");
        }

        internal static ItemInfo FindBossRewardTemplate(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            var matches = SEnvir.ItemInfoList.Binding.Where(x => string.Equals(x.ItemName, name,
                StringComparison.OrdinalIgnoreCase)).Take(2).ToArray();
            if (matches.Length != 1) return null;
            var item = matches[0];
            return item.StackSize > 1 && item.CanDrop && item.ItemEffect == ItemEffect.None &&
                (item.ItemType == ItemType.Ore || item.ItemType == ItemType.Consumable) &&
                !SEnvir.IsCurrencyItem(item) && item != SEnvir.GoldInfo ? item : null;
        }

        private static void InitializeBoss()
        {
            if (!MidHighRateOptions.BossEnabled) return;
            try
            {
                var policy = new MidHighBossPolicy(MidHighRateOptions.BossRules);
                foreach (var rule in policy.Rules)
                {
                    var monsters = SEnvir.MonsterInfoList.Binding.Where(x => string.Equals(x.MonsterName,
                        rule.MonsterName, StringComparison.OrdinalIgnoreCase)).Take(2).ToArray();
                    var maps = SEnvir.MapInfoList.Binding.Where(x => string.Equals(x.FileName,
                        rule.MapFileName, StringComparison.OrdinalIgnoreCase)).Take(2).ToArray();
                    if (monsters.Length != 1 || !monsters[0].IsBoss || monsters[0].CanTame ||
                        monsters[0].AI < 0 || monsters[0].AI >= 1000 || maps.Length != 1)
                        throw new ArgumentException("Expected a unique untameable boss and map: " + rule.MonsterName + " / " + rule.MapFileName);
                    if (rule.RewardChance > 0 && FindBossRewardTemplate(rule.RewardName) == null)
                        throw new ArgumentException("Missing or invalid boss bonus material: " + rule.RewardName);
                }

                Boss = policy;
                SEnvir.Log("[MidHighRate] Boss System ON. Explicit boss/map rules: " + policy.Count +
                    "; pursuit: " + MidHighRateOptions.BossPursuitEnabled + "; bonus loot: " + MidHighRateOptions.BossBonusLootEnabled);
            }
            catch (ArgumentException ex)
            {
                SEnvir.Log("[MidHighRate] INVALID CONFIG; Boss System OFF. " + ex.Message);
            }
        }

        internal static MonsterInfo FindBossHelperTemplate(string name)
        {
            if (string.IsNullOrWhiteSpace(name)) return null;
            var matches = SEnvir.MonsterInfoList.Binding.Where(x => string.Equals(x.MonsterName, name,
                StringComparison.OrdinalIgnoreCase)).Take(2).ToArray();
            if (matches.Length != 1) return null;
            var helper = matches[0];
            return !helper.IsBoss && !helper.CanTame && (helper.AI == 0 || helper.AI == 15) &&
                helper.Experience == 0 && helper.Drops.Count == 0 && helper.Respawns.Count == 0 &&
                helper.Events.Count == 0 && helper.QuestDetails.Count == 0 &&
                helper.Stats[Stat.Health] > 0 && helper.MoveDelay > 0 && helper.AttackDelay > 0 ? helper : null;
        }

        private static void InitializeBossMechanics()
        {
            if (!MidHighRateOptions.BossMechanicsEnabled) return;
            if (Boss == null)
            {
                SEnvir.Log("[BossSystem] Boss mechanics OFF: valid BossEnabled profile required.");
                return;
            }
            try
            {
                var policy = new MidHighBossMechanicPolicy(MidHighRateOptions.BossMechanicRules);
                foreach (var rule in policy.Rules)
                {
                    if (Boss.Find(rule.MonsterName, rule.MapFileName) == null)
                        throw new ArgumentException("Mechanic rule has no base boss profile: " + rule.MonsterName + " / " + rule.MapFileName);
                    if (rule.Has(MidHighBossMechanic.Adds) && FindBossHelperTemplate(rule.HelperName) == null)
                        throw new ArgumentException("Missing or unsafe encounter helper: " + rule.HelperName);
                }
                BossMechanics = policy;
                SEnvir.Log("[BossSystem] Optional mechanics ON. Explicit boss/map rules: " + policy.Count);
            }
            catch (ArgumentException ex)
            {
                SEnvir.Log("[BossSystem] INVALID CONFIG; optional mechanics OFF. " + ex.Message);
            }
        }

        private static void InitializeWorldEvents()
        {
            if (!MidHighRateOptions.WorldEventsEnabled) return;
            try
            {
                var policy = new MidHighWorldEventPolicy(MidHighRateOptions.WorldEventMinimumLevel,
                    MidHighRateOptions.WorldEventDurationMinutes, MidHighRateOptions.WorldEventClaimMinutes,
                    MidHighRateOptions.WorldEventTimesUtc, MidHighRateOptions.WorldEventContribution, MidHighRateOptions.WorldEventGold);
                WorldEvents = new MidHighWorldEventRuntime(policy, MidHighRateOptions.WorldEventRules);
                SEnvir.Log("[WorldEvents] ON; UTC schedule; configured profiles: " + WorldEvents.Count);
            }
            catch (ArgumentException ex) { SEnvir.Log("[WorldEvents] INVALID CONFIG; OFF. " + ex.Message); }
        }

        private static void InitializeWorldProgress()
        {
            if (!MidHighRateOptions.WorldProgressEnabled) return;
            try
            {
                var policy = new MidHighWorldProgressPolicy(MidHighRateOptions.WorldProgressMinimumLevel,
                    MidHighRateOptions.WorldProgressDailyCap, MidHighRateOptions.WorldProgressWeeklyCap,
                    MidHighRateOptions.WorldProgressBossPoints, MidHighRateOptions.WorldProgressGoals,
                    MidHighRateOptions.WorldProgressPersonalGoals, MidHighRateOptions.WorldProgressGold);
                var runtime = new MidHighWorldProgressRuntime(policy);
                long total = runtime.Total(DateTime.UtcNow);
                WorldProgress = runtime;
                SEnvir.Log("[WorldProgress] ON; account-wide, Monday UTC rotation; restored " + total + " points.");
            }
            catch (ArgumentException ex) { SEnvir.Log("[WorldProgress] INVALID CONFIG; OFF. " + ex.Message); }
        }

        private static void InitializeMutations()
        {
            if (!MidHighRateOptions.MonsterMutationsEnabled) return;
            try
            {
                var policy = new MidHighMutationPolicy(MidHighRateOptions.MutationChanceBasisPoints,
                    MidHighRateOptions.MutationMinimumMonsterLevel, MidHighRateOptions.MutationWeights,
                    MidHighRateOptions.MutationExperiencePercent, MidHighRateOptions.MutationGoldRewards);
                if (policy.Profiles.Any(x => x.Gold > 0) && SEnvir.CurrencyInfoList.Binding.Count(x => x.Type == CurrencyType.Gold) != 1)
                    throw new ArgumentException("Unique Gold currency required for mutation rewards.");
                Mutations = new MidHighMutationSites(policy, MidHighRateOptions.MutationRules);
                SEnvir.Log("[MonsterMutations] ON. Eligible pairs: " + Mutations.Count + ", chance bp: " + policy.ChanceBasisPoints);
            }
            catch (ArgumentException ex) { SEnvir.Log("[MonsterMutations] INVALID CONFIG; OFF. " + ex.Message); }
        }

        private static void InitializeTreasureHunt()
        {
            if (!MidHighRateOptions.TreasureHuntEnabled) return;
            try
            {
                var policy = new MidHighTreasurePolicy(MidHighRateOptions.TreasureMinimumLevel,
                    MidHighRateOptions.TreasureGoldRewards, MidHighRateOptions.TreasureXPRewards);
                if (policy.MinimumLevel > Config.MaxLevel || SEnvir.CurrencyInfoList.Binding.Count(x => x.Type == CurrencyType.Gold) != 1)
                    throw new ArgumentException("Reachable minimum and unique Gold currency required.");
                TreasureHunt = new MidHighTreasureSites(policy, MidHighRateOptions.TreasureSiteRules);
                SEnvir.Log("[TreasureHunt] ON; validated sites: " + TreasureHunt.Count + ". Verify physical access in staging.");
            }
            catch (ArgumentException ex) { SEnvir.Log("[TreasureHunt] INVALID CONFIG; OFF. " + ex.Message); }
        }

        private static void InitializeWeeklyChallenges()
        {
            if (!MidHighRateOptions.WeeklyChallengesEnabled) return;
            try
            {
                var policy = new MidHighWeeklyChallengePolicy(MidHighRateOptions.WeeklyMinimumLevel, MidHighRateOptions.WeeklyProfiles);
                if (policy.MinimumLevel > Config.MaxLevel || SEnvir.CurrencyInfoList.Binding.Count(x => x.Type == CurrencyType.Gold) != 1)
                    throw new ArgumentException("Reachable minimum and unique Gold currency required.");
                WeeklyChallenges = policy;
                SEnvir.Log("[WeeklyChallenges] ON; unlock " + policy.MinimumLevel + "; Monday UTC rotation.");
            }
            catch (ArgumentException ex) { SEnvir.Log("[WeeklyChallenges] INVALID CONFIG; OFF. " + ex.Message); }
        }

        private static void InitializeMastery()
        {
            if (!MidHighRateOptions.MasteryEnabled) return;
            try
            {
                var policy = new MidHighMasteryPolicy(MidHighRateOptions.MasteryMinimumLevel,
                    MidHighRateOptions.MasteryCreditsPerPoint, MidHighRateOptions.MasteryDailyCreditCap,
                    MidHighRateOptions.MasteryResetHours, MidHighRateOptions.MasteryOffensivePercent,
                    MidHighRateOptions.MasteryDefensivePercent, MidHighRateOptions.MasteryHuntingPercent,
                    MidHighRateOptions.MasteryBossPercent, MidHighRateOptions.MasteryPvPPercent);
                if (policy.MinimumLevel > Config.MaxLevel)
                    throw new ArgumentException("Mastery minimum must be reachable.");
                Mastery = policy;
                SEnvir.Log("[Mastery] ON; unlock " + policy.MinimumLevel + ", credit goal " + policy.Goal);
            }
            catch (ArgumentException ex)
            {
                SEnvir.Log("[Mastery] disabled: " + ex.Message);
            }
        }

        private static void InitializeDeLevel()
        {
            if (!MidHighRateOptions.DeLevelEnabled) return;
            try
            {
                ValidatePlayerLevelTable();
                var policy = new MidHighDeLevelPolicy(MidHighRateOptions.DeLevelMinimumLevel,
                    MidHighRateOptions.DeLevelMaximumLoss, MidHighRateOptions.DeLevelCooldownHours,
                    MidHighRateOptions.DeLevelGoldPerLevel);
                if (policy.MinimumLevel >= Config.MaxLevel)
                    throw new ArgumentException("DeLevel minimum must be below the server level cap.");
                if (policy.GoldPerLevel > 0 && SEnvir.CurrencyInfoList.Binding.Count(x => x.Type == CurrencyType.Gold) != 1)
                    throw new ArgumentException("Unique Gold currency required for DeLevel.");
                DeLevel = policy;
                SEnvir.Log("[DeLevel] ON; floor " + policy.MinimumLevel + ", max reduction " + policy.MaximumLoss);
            }
            catch (Exception ex) when (ex is ArgumentException || ex is InvalidOperationException)
            {
                SEnvir.Log("[DeLevel] INVALID CONFIG; OFF. " + ex.Message);
            }
        }

        private static void InitializeHuntContracts()
        {
            if (!MidHighRateOptions.HuntContractsEnabled) return;
            try
            {
                var policy = new MidHighHuntContractPolicy(MidHighRateOptions.HuntContractRules);
                if (policy.Count > 0 && SEnvir.CurrencyInfoList.Binding.Count(x => x.Type == CurrencyType.Gold) != 1)
                    throw new ArgumentException("A unique Gold currency is required.");
                foreach (var rule in policy.Rules)
                {
                    var monsters = SEnvir.MonsterInfoList.Binding.Where(x => string.Equals(x.MonsterName,
                        rule.MonsterName, StringComparison.OrdinalIgnoreCase)).Take(2).ToArray();
                    var maps = SEnvir.MapInfoList.Binding.Where(x => string.Equals(x.FileName,
                        rule.MapFileName, StringComparison.OrdinalIgnoreCase)).Take(2).ToArray();
                    if (monsters.Length != 1 || maps.Length != 1 || monsters[0].Experience <= 0 ||
                        monsters[0].Level < 1 || !MidHighHuntContractPolicy.LevelAllowed(rule.MaxLevel, monsters[0].Level) ||
                        !monsters[0].Respawns.Any(r => r.Region?.Map == maps[0] && !r.EventSpawn && r.Count > 0))
                        throw new ArgumentException("Expected a unique rewarding natural spawn and suitable levels: " + rule.Id);
                }
                HuntContracts = policy;
                SEnvir.Log("[HuntContracts] ON. Explicit daily contract profiles: " + policy.Count);
            }
            catch (ArgumentException ex)
            {
                SEnvir.Log("[HuntContracts] INVALID CONFIG; Hunt Contracts OFF. " + ex.Message);
            }
        }

        private static void InitializeForge()
        {
            if (!MidHighRateOptions.ForgeEnabled) return;
            try
            {
                Forge = new MidHighForgePolicy(MidHighRateOptions.ForgeGoldBase,
                    MidHighRateOptions.ForgeMaterialName, MidHighRateOptions.ForgeMaterialBaseCount);
                SEnvir.Log("[MidHighRate] Equipment Forge ON. Optional material: " +
                    (Forge.MaterialName.Length == 0 ? "(none, gold only)" : Forge.MaterialName));
            }
            catch (ArgumentException ex)
            {
                SEnvir.Log("[MidHighRate] INVALID CONFIG; Equipment Forge OFF. " + ex.Message);
            }
        }

        private static void InitializeMassacre()
        {
            if (!MidHighRateOptions.MassacreGuardEnabled) return;
            try
            {
                Massacre = new MidHighMassacrePolicy(MidHighRateOptions.MassacreMaxTargets);
                SEnvir.Log("[MidHighRate] Massacre guard ON. Max targets: " + Massacre.MaxTargets);
            }
            catch (ArgumentException ex)
            {
                SEnvir.Log("[MidHighRate] INVALID CONFIG; Massacre guard OFF. " + ex.Message);
            }
        }

        private static void InitializeSkillDamage()
        {
            if (!MidHighRateOptions.SkillDamageEnabled) return;
            try
            {
                SkillDamage = new MidHighSkillDamagePolicy<MagicType>(MidHighRateOptions.SkillDamageRates);
                SEnvir.Log("[MidHighRate] Skill damage profile ON. Configured rules: " + SkillDamage.Count);
            }
            catch (ArgumentException ex)
            {
                SEnvir.Log("[MidHighRate] INVALID CONFIG; skill damage profile OFF. " + ex.Message);
            }
        }

        private static void InitializeDrop()
        {
            if (!MidHighRateOptions.DropEnabled) return;
            try
            {
                Drop = new MidHighDropPolicy(MidHighRateOptions.DropNormalPercent,
                    MidHighRateOptions.DropRarePercent, MidHighRateOptions.DropBossPercent,
                    MidHighRateOptions.DropBossChasePercent, MidHighRateOptions.DropPersonalBonusCapPercent);
                SEnvir.Log("[MidHighRate] Advanced Drop ON (eligible monster rows).");
            }
            catch (ArgumentException ex)
            {
                SEnvir.Log("[MidHighRate] INVALID CONFIG; drop profile OFF. " + ex.Message);
            }
        }

        private static void InitializeGold()
        {
            if (!MidHighRateOptions.GoldEnabled) return;
            try
            {
                Gold = new MidHighGoldPolicy(MidHighRateOptions.GoldPercent,
                    MidHighRateOptions.GoldPersonalBonusCapPercent);
                SEnvir.Log("[MidHighRate] Gold amount profile ON.");
            }
            catch (ArgumentException ex)
            {
                SEnvir.Log("[MidHighRate] INVALID CONFIG; gold profile OFF. " + ex.Message);
            }
        }

        private static void InitializeMonster()
        {
            if (!MidHighRateOptions.Enabled) return;
            try
            {
                ValidatePlayerLevelTable();

                Active = new MidHighRatePolicy(new[]
                {
                    MidHighRateOptions.Exp1To20Percent, MidHighRateOptions.Exp21To40Percent,
                    MidHighRateOptions.Exp41To55Percent, MidHighRateOptions.Exp56To65Percent,
                    MidHighRateOptions.Exp66To75Percent, MidHighRateOptions.Exp76To85Percent,
                    MidHighRateOptions.Exp86PlusPercent
                }, MidHighRateOptions.PersonalBonusCapPercent, MidHighRateOptions.WeaponExperiencePercent);

                SEnvir.Log("[MidHighRate] Monster EXP profile ON. Legacy base EXP rate is replaced for monster rewards only.");
            }
            catch (Exception ex) when (ex is ArgumentException || ex is InvalidOperationException)
            {
                // Invalid config fails closed to the legacy reward path; never partially activate.
                Active = null;
                SEnvir.Log("[MidHighRate] INVALID CONFIG; monster profile OFF. " + ex.Message);
            }
        }

        private static void InitializeParty()
        {
            if (!MidHighRateOptions.PartyEnabled) return;
            try
            {
                Party = new MidHighPartyPolicy(MidHighRateOptions.PartyRange, MidHighRateOptions.PartyActivitySeconds,
                    MidHighRateOptions.PartyMemberSharePercent, MidHighRateOptions.PartyMaxRewardMembers);
                SEnvir.Log("[MidHighRate] Party EXP ON.");
            }
            catch (ArgumentException ex)
            {
                SEnvir.Log("[MidHighRate] INVALID CONFIG; party profile OFF. " + ex.Message);
            }
        }

        private static void InitializeProgression()
        {
            if (!MidHighRateOptions.QuestEnabled && !MidHighRateOptions.SkillEnabled &&
                !MidHighRateOptions.CraftingEnabled && !MidHighRateOptions.CompanionEnabled) return;

            try
            {
                if (MidHighRateOptions.QuestEnabled) ValidatePlayerLevelTable();
                Progression = new MidHighProgressionPolicy(
                    MidHighRateOptions.QuestEnabled ? MidHighRateOptions.QuestExperiencePercent : null,
                    MidHighRateOptions.SkillEnabled ? MidHighRateOptions.SkillExperiencePercent : null,
                    MidHighRateOptions.CraftingEnabled ? MidHighRateOptions.CraftingExperiencePercent : null,
                    MidHighRateOptions.CompanionEnabled ? MidHighRateOptions.CompanionExperiencePercent : null);
                SEnvir.Log("[MidHighRate] Progression EXP ON (selected sources).");
            }
            catch (Exception ex) when (ex is ArgumentException || ex is InvalidOperationException)
            {
                SEnvir.Log("[MidHighRate] INVALID CONFIG; progression profile OFF. " + ex.Message);
            }
        }
    }
}
