using Library;
using MirDB;
using System;

namespace Server.DBModels
{
    public sealed partial class GuildInfo
    {
        public const int MaximumLevel = 20;
        public const int MaximumTalentRank = 8;

        private int huntExperience;
        public int HuntExperience
        {
            get => huntExperience;
            set
            {
                if (huntExperience == value) return;
                int previous = huntExperience;
                huntExperience = value;
                OnChanged(previous, value, nameof(HuntExperience));
            }
        }

        private int recruitmentRank;
        public int RecruitmentRank
        {
            get => recruitmentRank;
            set
            {
                if (recruitmentRank == value) return;
                int previous = recruitmentRank;
                recruitmentRank = value;
                OnChanged(previous, value, nameof(RecruitmentRank));
            }
        }

        private int warehouseRank;
        public int WarehouseRank
        {
            get => warehouseRank;
            set
            {
                if (warehouseRank == value) return;
                int previous = warehouseRank;
                warehouseRank = value;
                OnChanged(previous, value, nameof(WarehouseRank));
            }
        }

        private int bountyRank;
        public int BountyRank
        {
            get => bountyRank;
            set
            {
                if (bountyRank == value) return;
                int previous = bountyRank;
                bountyRank = value;
                OnChanged(previous, value, nameof(BountyRank));
            }
        }

        [IgnoreProperty]
        public int TalentPoints => Math.Max(0, Math.Clamp(GuildLevel, 1, MaximumLevel) - 1
            - RecruitmentRank - WarehouseRank - BountyRank);

        public static int ExperienceRequired(int level) => 100 * level * level;

        private DateTime contractWeekUtc;
        public DateTime ContractWeekUtc
        {
            get => contractWeekUtc;
            set
            {
                if (contractWeekUtc == value) return;
                var previous = contractWeekUtc;
                contractWeekUtc = value;
                OnChanged(previous, value, nameof(ContractWeekUtc));
            }
        }

        private int weeklyPartyKills;
        public int WeeklyPartyKills
        {
            get => weeklyPartyKills;
            set
            {
                if (weeklyPartyKills == value) return;
                var previous = weeklyPartyKills;
                weeklyPartyKills = value;
                OnChanged(previous, value, nameof(WeeklyPartyKills));
            }
        }

        private int weeklyBossKills;
        public int WeeklyBossKills
        {
            get => weeklyBossKills;
            set
            {
                if (weeklyBossKills == value) return;
                var previous = weeklyBossKills;
                weeklyBossKills = value;
                OnChanged(previous, value, nameof(WeeklyBossKills));
            }
        }

        private void RecordContracts(bool boss, int allies, DateTime utc)
        {
            DateTime week = GuildContracts.WeekStart(utc);
            if (week != ContractWeekUtc)
            {
                ContractWeekUtc = week;
                WeeklyPartyKills = WeeklyBossKills = 0;
            }

            if (allies > 0 && WeeklyPartyKills < GuildContracts.PartyTarget)
            {
                if (WeeklyPartyKills + 1 < GuildContracts.PartyTarget ||
                    PayContract(GuildContracts.PartyReward))
                {
                    WeeklyPartyKills++;
                    if (WeeklyPartyKills == GuildContracts.PartyTarget)
                        AnnounceProgress($"Weekly party hunt complete! +{GuildContracts.PartyReward:N0} guild gold.");
                }
            }

            if (boss && WeeklyBossKills < GuildContracts.BossTarget)
            {
                if (WeeklyBossKills + 1 < GuildContracts.BossTarget ||
                    PayContract(GuildContracts.BossReward))
                {
                    WeeklyBossKills++;
                    if (WeeklyBossKills == GuildContracts.BossTarget)
                        AnnounceProgress($"Weekly boss hunt complete! +{GuildContracts.BossReward:N0} guild gold.");
                }
            }
        }

        private bool PayContract(int reward)
        {
            if (GuildFunds > long.MaxValue - reward || DailyGrowth > long.MaxValue - reward) return false;
            GuildFunds += reward;
            DailyGrowth += reward;
            return true;
        }

        public void RecordHunt(bool boss, int allies) => RecordHunt(boss, allies, DateTime.UtcNow);

        public void RecordHunt(bool boss, int allies, DateTime utc)
        {
            if (StarterGuild) return;
            RecordContracts(boss, allies, utc);
            int previousLevel = Math.Max(1, GuildLevel);
            if (GuildLevel < 1) GuildLevel = 1;
            if (GuildLevel < MaximumLevel)
            {
                int baseReward = boss ? 100 : 10;
                HuntExperience += baseReward * (4 + Math.Clamp(allies, 0, 3)) / 4;
                while (GuildLevel < MaximumLevel && HuntExperience >= ExperienceRequired(GuildLevel))
                {
                    HuntExperience -= ExperienceRequired(GuildLevel);
                    GuildLevel++;
                }
                if (GuildLevel == MaximumLevel) HuntExperience = 0;
            }

            long bounty = boss ? 100L * BountyRank : 0;
            if (bounty > 0 && GuildFunds <= long.MaxValue - bounty && DailyGrowth <= long.MaxValue - bounty)
            {
                GuildFunds += bounty;
                DailyGrowth += bounty;
            }
            else bounty = 0;

            if (GuildLevel != previousLevel)
                AnnounceProgress($"Guild level {GuildLevel}! Unspent talent points: {TalentPoints}. Use @GuildProgress.");
            else if (bounty > 0)
                BroadcastGuildState();
        }

        public string LearnGuildTalent(string talent, GuildPermission permission)
        {
            if (StarterGuild) return "Starter guilds do not earn talents.";
            if ((permission & GuildPermission.Leader) != GuildPermission.Leader) return "Only guild leaders can spend points.";
            if (TalentPoints == 0) return "No unspent guild talent points.";

            switch (talent.ToUpperInvariant())
            {
                case "RECRUITMENT":
                    if (RecruitmentRank >= MaximumTalentRank || MemberLimit >= 100) return "Recruitment or member limit reached.";
                    RecruitmentRank++;
                    MemberLimit = Math.Min(100, MemberLimit + 2);
                    break;
                case "WAREHOUSE":
                    if (WarehouseRank >= MaximumTalentRank || StorageSize >= 500) return "Warehouse or storage limit reached.";
                    WarehouseRank++;
                    StorageSize = Math.Min(500, StorageSize + 5);
                    break;
                case "BOUNTY":
                    if (BountyRank >= MaximumTalentRank) return "Bounty rank limit reached.";
                    BountyRank++;
                    break;
                default:
                    return "Choose Recruitment, Warehouse or Bounty.";
            }
            AnnounceProgress($"Guild talent upgraded: {talent.ToUpperInvariant()}. Remaining points: {TalentPoints}.");
            return null;
        }

        private DateTime trainingUntilUtc;
        public DateTime TrainingUntilUtc
        {
            get => trainingUntilUtc;
            set
            {
                if (trainingUntilUtc == value) return;
                var previous = trainingUntilUtc;
                trainingUntilUtc = value;
                OnChanged(previous, value, nameof(TrainingUntilUtc));
            }
        }

        private DateTime fortuneUntilUtc;
        public DateTime FortuneUntilUtc
        {
            get => fortuneUntilUtc;
            set
            {
                if (fortuneUntilUtc == value) return;
                var previous = fortuneUntilUtc;
                fortuneUntilUtc = value;
                OnChanged(previous, value, nameof(FortuneUntilUtc));
            }
        }

        private DateTime BlessingExpiry(GuildBlessing kind) =>
            kind == GuildBlessing.Training ? TrainingUntilUtc : FortuneUntilUtc;

        public int HuntBonusPercent(GuildBlessing kind, DateTime now)
        {
            if (StarterGuild) return 0;
            int tier = GuildBonuses.PassiveTier(GuildLevel);
            int passive = tier * (kind == GuildBlessing.Training ? 2 : 3);
            return passive + (BlessingExpiry(kind) > now ? GuildBonuses.Percent(kind) : 0);
        }

        public GuildProgressView GetProgressView(DateTime now)
        {
            if (StarterGuild) return null;
            int level = Math.Max(1, GuildLevel);
            return new GuildProgressView
            {
                GuildIndex = Index, Level = level, Experience = HuntExperience,
                PartyKills = ContractWeekUtc == GuildContracts.WeekStart(now) ? WeeklyPartyKills : 0,
                BossKills = ContractWeekUtc == GuildContracts.WeekStart(now) ? WeeklyBossKills : 0,
                Required = level < MaximumLevel ? ExperienceRequired(level) : 0,
                Points = TalentPoints, Recruitment = RecruitmentRank, Warehouse = WarehouseRank, Bounty = BountyRank,
                TrainingSeconds = (int)Math.Ceiling(Math.Max(0, (TrainingUntilUtc - now).TotalSeconds)),
                FortuneSeconds = (int)Math.Ceiling(Math.Max(0, (FortuneUntilUtc - now).TotalSeconds))
            };
        }

        public string BuyBlessing(GuildBlessing kind, GuildPermission permission, DateTime now)
        {
            if (!Enum.IsDefined(kind) || StarterGuild || !permission.HasFlag(GuildPermission.Leader))
                return "Only player guild leaders can buy blessings.";
            if (GuildLevel < GuildBonuses.UnlockLevel(kind)) return "Guild level is too low.";
            if (BlessingExpiry(kind) > now) return "This guild blessing is already active.";
            int price = GuildBonuses.Price(kind);
            if (GuildFunds < price) return "Insufficient guild funds.";

            var until = now.AddMinutes(GuildBonuses.DurationMinutes);
            GuildFunds -= price;
            DailyGrowth -= price;
            if (kind == GuildBlessing.Training) TrainingUntilUtc = until;
            else FortuneUntilUtc = until;
            AnnounceProgress($"{kind} blessing activated for {GuildBonuses.DurationMinutes} minutes.");
            return null;
        }

        private void AnnounceProgress(string message)
        {
            foreach (var member in Members)
                member.Account.Connection?.ReceiveChat(message, MessageType.Guild);
            BroadcastGuildState();
        }

        private void BroadcastGuildState()
        {
            var update = GetUpdatePacket();
            foreach (var member in Members)
                member.Account.Connection?.Player?.Enqueue(update);
        }
    }
}
