using Library;
using System;
using System.IO;
using System.Security.Cryptography;

namespace Server.Envir
{
    [ConfigPath(@".\Server.ini")]
    public static class Config
    {
        [ConfigSection("Network")]
        public static string IPAddress { get; set; } = "127.0.0.1";
        public static ushort Port { get; set; } = 7000;
        public static TimeSpan TimeOut { get; set; } = TimeSpan.FromSeconds(20);
        public static TimeSpan PingDelay { get; set; } = TimeSpan.FromSeconds(2);
        public static ushort UserCountPort { get; set; } = 3000;
        public static int MaxPacket { get; set; } = 50;
        public static TimeSpan PacketBanTime { get; set; } = TimeSpan.FromMinutes(5);
        public static string SyncRemotePreffix { get; set; } = "http://127.0.0.1:80/Command/";

        [ConfigSection("System")]
        public static bool CheckVersion { get; set; } = true;
        public static string VersionPath { get; set; } = @".\Zircon.dll";

        public static string MapPath { get; set; } = @".\Map\";
        public static byte[] ClientHash;
        public static string MasterPassword { get; set; } = @"REDACTED";
        public static string SyncKey { get; set; } = "REDACTED";
        public static string ClientPath { get; set; }
        public static DateTime ReleaseDate { get; set; } = new DateTime(2017, 12, 22, 18, 00, 00, DateTimeKind.Utc);
        public static bool TestServer { get; set; } = false;
        public static string StarterGuildName { get; set; } = "Starter Guild";
        public static bool LazyLoadMaps { get; set; } = true;
        public static DateTime EasterEventEnd { get; set; } = new DateTime(2018, 04, 09, 00, 00, 00, DateTimeKind.Utc);
        public static DateTime HalloweenEventEnd { get; set; } = new DateTime(2018, 11, 07, 00, 00, 00, DateTimeKind.Utc);
        public static DateTime ChristmasEventEnd { get; set; } = new DateTime(2019, 01, 03, 00, 00, 00, DateTimeKind.Utc);
        public static TimeSpan DBSaveDelay { get; set; } = TimeSpan.FromMinutes(5);
        public static bool EncryptionEnabled { get; set; } = false;
        public static string EncryptionKey { get; set; } = string.Empty;

        [ConfigSection("Control")]
        public static bool AllowLogin { get; set; } = true;
        public static bool AllowNewAccount { get; set; } = true;
        public static bool AllowChangePassword { get; set; } = true;

        public static bool AllowRequestPasswordReset { get; set; } = true;
        public static bool AllowWebResetPassword { get; set; } = true;
        public static bool AllowManualResetPassword { get; set; } = true;

        public static bool AllowDeleteAccount { get; set; } = true;

        public static bool AllowManualActivation { get; set; } = true;
        public static bool AllowWebActivation { get; set; } = true;
        public static bool AllowRequestActivation { get; set; } = true;
        public static bool AllowSystemDBSync { get; set; } = false;

        public static bool AllowNewCharacter { get; set; } = true;
        public static bool AllowDeleteCharacter { get; set; } = true;
        public static bool AllowStartGame { get; set; }
        public static TimeSpan RelogDelay { get; set; } = TimeSpan.FromSeconds(10);
        public static bool AllowWarrior { get; set; } = true;
        public static bool AllowWizard { get; set; } = true;
        public static bool AllowTaoist { get; set; } = true;
        public static bool AllowAssassin { get; set; } = true;

        [ConfigSection("Mail")]
        public static string MailServer { get; set; } = @"smtp.gmail.com";
        public static int MailPort { get; set; } = 587;
        public static bool MailUseSSL { get; set; } = true;
        public static string MailAccount { get; set; } = @"admin@zirconserver.com";
        public static string MailPassword { get; set; } = @"REDACTED";
        public static string MailFrom { get; set; } = "admin@zirconserver.com";
        public static string MailDisplayName { get; set; } = "Admin";

        [ConfigSection("WebServer")]
        public static bool EnableWebServer { get; set; } = false;
        public static string WebPrefix { get; set; } = @"http://*:80/Command/";
        public static string WebCommandLink { get; set; } = @"https://www.zirconserver.com/Command";

        public static string ActivationSuccessLink { get; set; } = @"https://www.zirconserver.com/activation-successful/";
        public static string ActivationFailLink { get; set; } = @"https://www.zirconserver.com/activation-unsuccessful/";
        public static string ResetSuccessLink { get; set; } = @"https://www.zirconserver.com/password-reset-successful/";
        public static string ResetFailLink { get; set; } = @"https://www.zirconserver.com/password-reset-unsuccessful/";
        public static string DeleteSuccessLink { get; set; } = @"https://www.zirconserver.com/account-deletetion-successful/";
        public static string DeleteFailLink { get; set; } = @"https://www.zirconserver.com/account-deletetion-unsuccessful/";

        public static string BuyPrefix { get; set; } = @"http://*:80/BuyGameGold/";
        public static string BuyAddress { get; set; } = @"http://145.239.204.13/BuyGameGold";
        public static string IPNPrefix { get; set; } = @"http://*:80/IPN/";
        public static string ReceiverEMail { get; set; } = @"REDACTED";
        public static bool ProcessGameGold { get; set; } = true;
        public static bool AllowBuyGameGold { get; set; } = true;


        [ConfigSection("Players")]
        public static int MaxViewRange { get; set; } = 18;
        public static TimeSpan ShoutDelay { get; set; } = TimeSpan.FromSeconds(10);
        public static TimeSpan GlobalDelay { get; set; } = TimeSpan.FromSeconds(60);
        public static int MaxLevel { get; set; } = 10;
        public static int DayCycleCount { get; set; } = 3;
        public static int SkillExp { get; set; } = 3;
        public static bool AllowObservation { get; set; } = true;
        public static bool AllowWaypoints { get; set; } = true;
        public static int MaxWaypoints { get; set; } = 5;
        public static TimeSpan BrownDuration { get; set; } = TimeSpan.FromSeconds(60);
        public static int PKPointRate { get; set; } = 50;
        public static TimeSpan PKPointTickRate { get; set; } = TimeSpan.FromSeconds(60);
        public static int RedPoint { get; set; } = 200;
        public static TimeSpan PvPCurseDuration { get; set; } = TimeSpan.FromMinutes(60);
        public static int PvPCurseRate { get; set; } = 4;
        public static TimeSpan AutoReviveDelay { get; set; } = TimeSpan.FromMinutes(10);
        public static TimeSpan RankChangeResetDelay { get; set; } = TimeSpan.FromHours(24);
        public static bool EnableStruck { get; set; } = false;
        public static bool EnableHermit { get; set; } = false;
        public static bool EnableGroupLoot { get; set; } = false;

        [ConfigSection("Monsters")]
        public static TimeSpan DeadDuration { get; set; } = TimeSpan.FromMinutes(1);
        public static TimeSpan HarvestDuration { get; set; } = TimeSpan.FromMinutes(5);
        public static int MysteryShipRegionIndex { get; set; } = 0;
        public static int LairRegionIndex { get; set; } = 0;

        [ConfigSection("Items")]
        public static TimeSpan DropDuration { get; set; } = TimeSpan.FromMinutes(60);
        public static int DropDistance { get; set; } = 5;
        public static int DropLayers { get; set; } = 5;
        public static int TorchRate { get; set; } = 10;
        public static int MaxGemPurity { get; set; } = 100;
        public static TimeSpan SpecialRepairDelay { get; set; } = TimeSpan.FromHours(8);
        public static int MaxLuck { get; set; } = 7;
        public static int MaxCurse { get; set; } = -10;
        public static int CurseRate { get; set; } = 20;
        public static int LuckRate { get; set; } = 10;
        public static int MaxStrength { get; set; } = 5;
        public static int StrengthAddRate { get; set; } = 10;
        public static int StrengthLossRate { get; set; } = 20;
        public static bool DropVisibleOtherPlayers { get; set; } = false;
        public static bool EnableFortune { get; set; } = true;
        public static bool AdminStartInGamemasterMode { get; set; } = true;
        public static bool AdminStartInObserverMode { get; set; } = true;
        public static bool AdminStartInSupermanMode { get; set; } = true;

        [ConfigSection("Rates")]
        public static int ExperienceRate { get; set; } = 0;
        public static int DropRate { get; set; } = 0;
        public static int GoldRate { get; set; } = 0;
        public static int SkillRate { get; set; } = 0;
        public static int CompanionRate { get; set; } = 0;

        [ConfigSection("TaoistPet")]
        public static bool TaoistPetEnabled { get; set; } = false;
        public static int TaoistPetRespawnSeconds { get; set; } = 30;
        public static bool TaoistPetSoulLinkEnabled { get; set; } = true;
        public static bool TaoistPetAwakeningEnabled { get; set; } = true;
        public static int TaoistPetSkeletonStage2MonsterIndex { get; set; } = 0;
        public static int TaoistPetSkeletonStage3MonsterIndex { get; set; } = 0;
        public static int TaoistPetSkeletonStage4MonsterIndex { get; set; } = 0;
        public static int TaoistPetDeadStage2MonsterIndex { get; set; } = 0;
        public static int TaoistPetDeadStage3MonsterIndex { get; set; } = 0;
        public static int TaoistPetDeadStage4MonsterIndex { get; set; } = 0;
        public static int TaoistPetDemonicCreatureStage2MonsterIndex { get; set; } = 0;
        public static int TaoistPetDemonicCreatureStage3MonsterIndex { get; set; } = 0;
        public static int TaoistPetDemonicCreatureStage4MonsterIndex { get; set; } = 0;
        public static int TaoistPetJinSkeletonStage2MonsterIndex { get; set; } = 0;
        public static int TaoistPetJinSkeletonStage3MonsterIndex { get; set; } = 0;
        public static int TaoistPetJinSkeletonStage4MonsterIndex { get; set; } = 0;
        public static int TaoistPetShinsuStage2MonsterIndex { get; set; } = 0;
        public static int TaoistPetShinsuStage3MonsterIndex { get; set; } = 0;
        public static int TaoistPetShinsuStage4MonsterIndex { get; set; } = 0;
        public static bool TaoistPetSkillTreeEnabled { get; set; } = true;
        public static int TaoistPetDestructionDamagePercent { get; set; } = 2;
        public static int TaoistPetProtectionHealthPercent { get; set; } = 3;
        public static int TaoistPetProtectionDefencePercent { get; set; } = 1;
        public static int TaoistPetSoulMasteryLifeStealPercent { get; set; } = 1;
        public static int TaoistPetSoulMasteryLinkPercent { get; set; } = 2;
        public static int TaoistPetRubySoulIndex { get; set; } = 0;
        public static int TaoistPetRubySoulPercent { get; set; } = 15;
        public static int TaoistPetEmeraldSoulIndex { get; set; } = 0;
        public static int TaoistPetEmeraldSoulPercent { get; set; } = 20;
        public static int TaoistPetSapphireSoulIndex { get; set; } = 0;
        public static int TaoistPetSapphireSoulPercent { get; set; } = 15;
        public static int TaoistPetVampireSoulIndex { get; set; } = 0;
        public static int TaoistPetVampireSoulPercent { get; set; } = 5;
        public static int TaoistPetInfernalSoulIndex { get; set; } = 0;
        public static int TaoistPetInfernalSoulPercent { get; set; } = 15;
        public static int TaoistPetBerserkerSoulIndex { get; set; } = 0;
        public static int TaoistPetBerserkerSoulPercent { get; set; } = 10;
        public static int TaoistPetExecutionSoulIndex { get; set; } = 0;
        public static int TaoistPetExecutionSoulPercent { get; set; } = 20;
        public static int TaoistPetGuardianSoulIndex { get; set; } = 0;
        public static int TaoistPetGuardianSoulPercent { get; set; } = 10;
        public static int TaoistPetAwakeningTier1ReductionPercent { get; set; } = 20;
        public static int TaoistPetAwakeningTier1RegenPercent { get; set; } = 3;
        public static int TaoistPetAwakeningTier2LifeStealPercent { get; set; } = 10;
        public static int TaoistPetAwakeningTier2ProcChance { get; set; } = 10;
        public static int TaoistPetAwakeningTier2ProcDamagePercent { get; set; } = 25;
        public static int TaoistPetAwakeningTier3ProcChance { get; set; } = 15;
        public static int TaoistPetAwakeningTier3ProcDamagePercent { get; set; } = 30;
        public static int TaoistPetAwakeningTier4BossDamagePercent { get; set; } = 20;
        public static int TaoistPetSoulLinkSCPercent { get; set; } = 20;
        public static int TaoistPetSoulLinkHPPercent { get; set; } = 10;
        public static int TaoistPetLevelDamageBonusPercent { get; set; } = 1;
        public static int TaoistPetLevelHealthBonusPercent { get; set; } = 1;
        public static long TaoistPetExperiencePerKill { get; set; } = 10;
        public static long TaoistPetExperiencePerLevel { get; set; } = 100;
        public static int TaoistPetTier1RequiredLevel { get; set; } = 1;
        public static int TaoistPetTier1MonsterIndex { get; set; } = 0;
        public static int TaoistPetTier1PvEDamage { get; set; } = 100;
        public static int TaoistPetTier1PvPDamage { get; set; } = 30;
        public static int TaoistPetTier1PvPvsWarrior { get; set; } = 100;
        public static int TaoistPetTier1PvPvsWizard { get; set; } = 100;
        public static int TaoistPetTier1PvPvsTaoist { get; set; } = 100;
        public static int TaoistPetTier1PvPvsAssassin { get; set; } = 100;
        public static int TaoistPetTier1HPPercent { get; set; } = 100;
        public static int TaoistPetTier1DCPercent { get; set; } = 100;
        public static int TaoistPetTier2RequiredLevel { get; set; } = 50;
        public static int TaoistPetTier2MonsterIndex { get; set; } = 0;
        public static int TaoistPetTier2PvEDamage { get; set; } = 100;
        public static int TaoistPetTier2PvPDamage { get; set; } = 30;
        public static int TaoistPetTier2PvPvsWarrior { get; set; } = 100;
        public static int TaoistPetTier2PvPvsWizard { get; set; } = 100;
        public static int TaoistPetTier2PvPvsTaoist { get; set; } = 100;
        public static int TaoistPetTier2PvPvsAssassin { get; set; } = 100;
        public static int TaoistPetTier2HPPercent { get; set; } = 100;
        public static int TaoistPetTier2DCPercent { get; set; } = 100;
        public static int TaoistPetTier3RequiredLevel { get; set; } = 100;
        public static int TaoistPetTier3MonsterIndex { get; set; } = 0;
        public static int TaoistPetTier3PvEDamage { get; set; } = 100;
        public static int TaoistPetTier3PvPDamage { get; set; } = 30;
        public static int TaoistPetTier3PvPvsWarrior { get; set; } = 100;
        public static int TaoistPetTier3PvPvsWizard { get; set; } = 100;
        public static int TaoistPetTier3PvPvsTaoist { get; set; } = 100;
        public static int TaoistPetTier3PvPvsAssassin { get; set; } = 100;
        public static int TaoistPetTier3HPPercent { get; set; } = 100;
        public static int TaoistPetTier3DCPercent { get; set; } = 100;
        public static int TaoistPetTier4RequiredLevel { get; set; } = 150;
        public static int TaoistPetTier4MonsterIndex { get; set; } = 0;
        public static int TaoistPetTier4PvEDamage { get; set; } = 100;
        public static int TaoistPetTier4PvPDamage { get; set; } = 30;
        public static int TaoistPetTier4PvPvsWarrior { get; set; } = 100;
        public static int TaoistPetTier4PvPvsWizard { get; set; } = 100;
        public static int TaoistPetTier4PvPvsTaoist { get; set; } = 100;
        public static int TaoistPetTier4PvPvsAssassin { get; set; } = 100;
        public static int TaoistPetTier4HPPercent { get; set; } = 100;
        public static int TaoistPetTier4DCPercent { get; set; } = 100;

        [ConfigSection("SpellUpgrade")]
        public static bool SpellUpgradeEnabled { get; set; } = false;
        public static int SpellUpgradeNPCPageIndex { get; set; } = 0;
        public static bool SpellUpgradeInfectionCanKill { get; set; } = false;

        public static int SpellUpgradeChance34 { get; set; } = 80;
        public static int SpellUpgradeChance45 { get; set; } = 60;
        public static int SpellUpgradeChance56 { get; set; } = 40;

        public static long SpellUpgradeGold34 { get; set; } = 2000000;
        public static long SpellUpgradeGold45 { get; set; } = 5000000;
        public static long SpellUpgradeGold56 { get; set; } = 10000000;

        // ItemInfo indices are server-database specific. Zero is unconfigured; positive material counts require a valid index.
        public static int SpellUpgradeArcaneCrystalIndex { get; set; } = 0;
        public static int SpellUpgradeMysticEssenceIndex { get; set; } = 0;
        public static int SpellUpgradeAncientScrollIndex { get; set; } = 0;
        public static int SpellUpgradeArcaneCrystal34 { get; set; } = 10;
        public static int SpellUpgradeArcaneCrystal45 { get; set; } = 20;
        public static int SpellUpgradeArcaneCrystal56 { get; set; } = 30;
        public static int SpellUpgradeMysticEssence45 { get; set; } = 5;
        public static int SpellUpgradeMysticEssence56 { get; set; } = 10;
        public static int SpellUpgradeAncientScroll56 { get; set; } = 2;

        public static int SpellUpgradeProtectionFailuresPerBonus { get; set; } = 5;
        public static int SpellUpgradeProtectionChanceBonus { get; set; } = 5;

        // UpgradeLevel 0-3 maps to the displayed spell tiers 3-6.
        public static int SpellUpgradePvELevel1 { get; set; } = 5;
        public static int SpellUpgradePvELevel2 { get; set; } = 10;
        public static int SpellUpgradePvELevel3 { get; set; } = 15;
        public static int SpellUpgradePvPLevel1 { get; set; } = 3;
        public static int SpellUpgradePvPLevel2 { get; set; } = 6;
        public static int SpellUpgradePvPLevel3 { get; set; } = 9;

        [ConfigSection("Fishing")]
        public static bool FishEnablePerfectCatch { get; set; } = true;
        public static int FishNibbleChanceBase { get; set; } = 10;
        public static int FishPointsRequired { get; set; } = 50;
        public static int FishPointSuccessRewardMin { get; set; } = 2;
        public static int FishPointSuccessRewardMax { get; set; } = 5;
        public static int FishPointFailureRewardMin { get; set; } = 0;
        public static int FishPointFailureRewardMax { get; set; } = 5;

        public static void LoadVersion()
        {
            try
            {
                if (File.Exists(VersionPath))
                    using (FileStream stream = File.OpenRead(VersionPath))
                    using (SHA256 sha256 = SHA256.Create())
                    {
                        ClientHash = sha256.ComputeHash(stream);
                    }
                else ClientHash = null;
            }
            catch (Exception ex)
            {
                SEnvir.Log(ex.ToString());
            }
        }
    }
}
