using Library;
using Library.SystemModels;
using Server.Envir;
using System;
using System.Diagnostics;
using System.Linq;
using C = Library.Network.ClientPackets;
using S = Library.Network.ServerPackets;

namespace Server.Models
{
    public partial class PlayerObject
    {
        private sealed class FountainRound
        {
            public long Id;
            public FortuneFountainInfo Fountain;
            public int Distance, IdealAngle, Angle, Period, TargetPower, Tolerance;
            public long PreparedAt, PowerStartedAt;
            public int OneWayPing;
            public DateTime Day;
            public FountainTalentBonuses Talents;
        }

        private FountainRound _fountainRound;
        private FortuneFountainInfo _openedFountain;
        private long _fountainViewId;
        private long _fountainRoundSerial;
        private long _nextFountainRequest;
        private static long FountainTicks => Stopwatch.GetTimestamp();
        private static double FountainElapsed(long tick) =>
            (FountainTicks - tick) * 1000.0 / Stopwatch.Frequency;

        private long GetFountainXP()
        {
            var a = Character.Account;
            if (!a.FountainXPInitialized)
            {
                a.FountainXP = Math.Min(FortuneFountainMath.MaximumXP,
                    Math.Max(a.FountainXP, FortuneFountainMath.SeedXP(a.FountainThrows, a.FountainPerfects)));
                a.FountainXPInitialized = true;
            }
            return Math.Clamp(a.FountainXP, 0, FortuneFountainMath.MaximumXP);
        }

        private int CurrentFountainLevel() => FortuneFountainMath.LevelForXP(GetFountainXP());

        private bool NearFountain(FortuneFountainInfo f)
        {
            return f != null && f.Enabled && f.Map != null && CurrentMap?.Info == f.Map
                && Node != null && !Dead && InSafeZone && Level >= Math.Max(1, f.MinimumLevel)
                && Math.Abs((long)CurrentLocation.X - f.X) <= Math.Clamp(f.Radius, 1, 15)
                && Math.Abs((long)CurrentLocation.Y - f.Y) <= Math.Clamp(f.Radius, 1, 15);
        }

        private bool AtFountain(FortuneFountainInfo f) =>
            NearFountain(f) && FortuneFountainMath.LevelUnlocked(GetFountainXP(), f.RequiredFortuneLevel);

        private string FountainLevelMessage(FortuneFountainInfo f) =>
            $"Requires Fortune Level {Math.Clamp(f.RequiredFortuneLevel, 1, FortuneFountainMath.MaximumFortuneLevel)} (your level: {CurrentFountainLevel()}).";

        private long FountainDistance(FortuneFountainInfo f) =>
            Math.Max(Math.Abs((long)CurrentLocation.X - f.X), Math.Abs((long)CurrentLocation.Y - f.Y));

        private FortuneFountainInfo NearbyFountain() =>
            SEnvir.FortuneFountainInfoList?.Binding.Where(AtFountain)
                .OrderBy(FountainDistance).ThenBy(f => f.Index).FirstOrDefault();

        // Called only from the existing server NPC interaction, never from client-provided NPC names.
        public bool TryOpenFountainNpc(NPCObject npc)
        {
            if (npc?.NPCInfo == null || CurrentMap == null) return false;
            var linked = SEnvir.FortuneFountainInfoList?.Binding
                .Where(f => f.Enabled && f.Map == CurrentMap.Info && f.FountainNPC == npc.NPCInfo)
                .OrderBy(FountainDistance).ThenBy(f => f.Index).ToList();
            if (linked == null || linked.Count == 0) return false;

            var fountain = linked.FirstOrDefault(NearFountain);
            if (fountain == null || !npc.CanBeSeenBy(this) ||
                !Functions.InRange(npc.CurrentLocation, CurrentLocation, 3))
            {
                Connection.ReceiveChat("Move closer to the Fortune Fountain NPC in the safe zone.", MessageType.System);
                return true;
            }

            if (!AtFountain(fountain))
            {
                Connection.ReceiveChat(FountainLevelMessage(fountain), MessageType.System);
                return true;
            }

            // Do not let a rapid sequence of NPC clicks restart the sweep.
            if (FountainTicks < _nextFountainRequest) return true;
            _nextFountainRequest = FountainTicks + Stopwatch.Frequency / 8;
            Enqueue(new S.NPCClose { ObserverPacket = false });
            OpenFountain(fountain);
            return true;
        }

        private void OpenFountain(FortuneFountainInfo fountain)
        {
            ClearFountainRound();
            _openedFountain = fountain;
            _fountainViewId++;
            SendFountain(fountain, FountainPhase.Ready, "Choose a free or coin attempt.");
        }

        private void RefreshFountainDates()
        {
            var a = Character.Account;
            var day = DateTime.UtcNow.Date;
            var week = FortuneFountainMath.WeekStart(day);
            if (a.FountainDay != day)
            {
                a.FountainDay = day;
                a.FountainFreeUsed = 0;
                a.FountainExtraUsed = 0;
                a.FountainDailyGood = 0;
                a.FountainDailyMissionClaimed = false;
                a.FountainStreak = 0;
            }
            if (a.FountainWeek != week)
            {
                a.FountainWeek = week;
                a.FountainWeeklyScore = 0;
            }
        }

        private long FountainCoins(FortuneFountainInfo f) =>
            f?.CoinItem == null ? 0 : Inventory.Where(i => i != null && i.Info == f.CoinItem).Sum(i => i.Count);

        private S.FortuneFountainState FountainState(FortuneFountainInfo f, FountainPhase phase, string message)
        {
            RefreshFountainDates();
            var a = Character.Account;
            long xp = GetFountainXP();
            int level = FortuneFountainMath.LevelForXP(xp);
            var state = new S.FortuneFountainState
            {
                ObserverPacket = false,
                Phase = phase,
                ViewId = _fountainViewId,
                FortuneLevel = level,
                FortuneXP = xp,
                LevelStartXP = FortuneFountainMath.LevelThreshold(level),
                LevelNextXP = FortuneFountainMath.LevelThreshold(level + 1),
                TolerancePercent = f == null ? 100 : Math.Clamp(f.TolerancePercent, 50, 150),
                BestStreak = a.FountainBestStreak,
                DailyGood = a.FountainDailyGood,
                DailyMissionTarget = f == null ? 0 : Math.Clamp(f.DailyMissionTarget, 0, 100),
                DailyMissionBonus = f == null ? 0 : Math.Clamp(f.DailyMissionBonus, 0, 10000),
                DailyMissionClaimed = a.FountainDailyMissionClaimed,
                ComboEvery = f == null ? 0 : Math.Clamp(f.ComboEvery, 0, 100),
                ComboBonusPoints = f == null ? 0 : Math.Clamp(f.ComboBonusPoints, 0, 10000),
                LifetimePoints = a.FountainLifetimePoints,
                Name = f?.Name ?? "Fortune Fountain",
                Message = message,
                Points = a.FountainPoints,
                FreeLeft = f == null ? 0 : Math.Max(0, Math.Clamp(f.DailyFreeAttempts, 0, 100) - a.FountainFreeUsed),
                ExtraLeft = f == null || f.CoinItem == null ? 0 : Math.Max(0, Math.Clamp(f.DailyExtraAttempts, 0, 100) - a.FountainExtraUsed),
                CoinName = f?.CoinItem?.ItemName ?? "Fortune Coin",
                Coins = FountainCoins(f),
                TotalThrows = a.FountainThrows,
                Perfects = a.FountainPerfects,
                WeeklyScore = a.FountainWeeklyScore,
                Streak = a.FountainStreak
            };
            if (f != null)
            {
                FillFountainSeasonState(state);
                FillFountainTalentState(state, f);
            }
            return state;
        }

        private void SendFountain(FortuneFountainInfo f, FountainPhase phase, string message) =>
            Enqueue(FountainState(f, phase, message));

        private void SendFountainRound(FountainRound r, FountainPhase phase, string message,
            FountainGrade grade = FountainGrade.Miss, int power = 0, int comboAward = 0, int missionAward = 0,
            int xpAward = 0, int seasonAward = 0)
        {
            var state = FountainState(r.Fountain, phase, message);
            state.RoundId = r.Id;
            state.Distance = r.Distance;
            state.IdealAngle = r.IdealAngle;
            state.Angle = r.Angle;
            state.PeriodMs = r.Period;
            state.TargetPower = r.TargetPower;
            state.ActualPower = power;
            state.Grade = grade;
            state.TolerancePercent = r.Tolerance;
            state.AnglePenaltyPercent = r.Talents?.AnglePenaltyPercent ?? 100;
            state.ComboAward = comboAward;
            state.MissionAward = missionAward;
            state.XPAward = xpAward;
            state.SeasonAward = seasonAward;
            Enqueue(state);
        }

        private void ClearFountainRound()
        {
            if (_fountainRound == null) return;
            _fountainRound = null;
            Character.Account.FountainStreak = 0;
        }

        private void ProcessFountainRound()
        {
            if (_openedFountain != null && !AtFountain(_openedFountain))
            {
                bool hadRound = _fountainRound != null;
                ClearFountainRound();
                SendFountain(null, FountainPhase.Closed, hadRound
                    ? "You left the fountain. The attempt was used."
                    : "You left the fountain.");
                _openedFountain = null;
                return;
            }

            var r = _fountainRound;
            if (r == null) return;
            if (r.Day != DateTime.UtcNow.Date ||
                FountainElapsed(r.PowerStartedAt == 0 ? r.PreparedAt : r.PowerStartedAt) >
                (r.PowerStartedAt == 0 ? 30000 : FortuneFountainMath.RoundTimeoutMs))
            {
                ClearFountainRound();
                SendFountain(r.Fountain, FountainPhase.Ready, "Time expired. The attempt was used.");
            }
        }

        public void HandleFountainRequest(C.FortuneFountainRequest request)
        {
            if (Character?.Account == null || Connection == null) return;
            long now = FountainTicks;
            if (request.Action != FountainAction.Cancel)
            {
                if (now < _nextFountainRequest) return;
                _nextFountainRequest = now + Stopwatch.Frequency / 8;
            }

            // A prepared round costs an attempt immediately: abandoning or reconnecting cannot reroll for free.
            ProcessFountainRound();

            if (request.Action == FountainAction.Open && request.ViewId == 0)
            {
                var nearby = NearbyFountain();
                if (nearby != null) OpenFountain(nearby);
                else
                {
                    var locked = SEnvir.FortuneFountainInfoList?.Binding.Where(NearFountain)
                        .OrderBy(FountainDistance).ThenBy(f => f.Index).FirstOrDefault();
                    Connection.ReceiveChat(locked != null ? FountainLevelMessage(locked) :
                        "Stand in a safe zone beside an enabled Fortune Fountain.", MessageType.System);
                }
                return;
            }

            // All UI operations require the current server-opened view. Late packets cannot
            // cancel or purchase from a newly opened window, even at overlapping fountains.
            if (_openedFountain == null || request.ViewId != _fountainViewId) return;

            if (request.Action == FountainAction.Cancel)
            {
                ClearFountainRound();
                _openedFountain = null;
                return;
            }

            var fountain = _openedFountain;
            if (!AtFountain(fountain)) return;

            RefreshFountainDates();
            switch (request.Action)
            {
                case FountainAction.Open:
                    if (_fountainRound != null)
                    {
                        // Never restart a running power sweep, as it would change the client clock.
                        ClearFountainRound();
                    }
                    SendFountain(fountain, FountainPhase.Ready, "Choose a free or coin attempt.");
                    break;

                case FountainAction.Prepare:
                    if (_fountainRound != null) return;
                    PrepareFountainRound(fountain, request.Extra);
                    break;

                case FountainAction.BeginPower:
                    BeginFountainPower(request);
                    break;

                case FountainAction.Throw:
                    FinishFountainThrow(request);
                    break;

                case FountainAction.Shop:
                    if (_fountainRound != null) return;
                    SendFountainShop(fountain, request.Page);
                    break;

                case FountainAction.Buy:
                    if (_fountainRound != null) return;
                    BuyFountainReward(fountain, request.ShopIndex, request.Page);
                    break;

                case FountainAction.Ranking:
                    if (_fountainRound != null) return;
                    SendFountainRanking(fountain);
                    break;

                case FountainAction.Season:
                    if (_fountainRound != null) return;
                    SendFountainSeason(fountain, request.Page);
                    break;

                case FountainAction.ClaimSeasonReward:
                    if (_fountainRound != null) return;
                    ClaimFountainSeasonReward(fountain, request.SeasonIndex, request.ShopIndex, request.Page);
                    break;

                case FountainAction.Progression:
                    if (_fountainRound != null) return;
                    SendFountainProgression(fountain, request.Page);
                    break;

                case FountainAction.Talents:
                    if (_fountainRound != null) return;
                    SendFountainTalents(fountain, request.TalentBranch, request.Page);
                    break;

                case FountainAction.LearnTalent:
                    if (_fountainRound != null) return;
                    LearnFountainTalent(fountain, request.TalentBranch, request.ShopIndex, request.Page);
                    break;

                case FountainAction.ResetTalents:
                    if (_fountainRound != null) return;
                    ResetFountainTalents(fountain, request.TalentBranch, request.Page, request.Extra);
                    break;
            }
        }

        private void PrepareFountainRound(FortuneFountainInfo f, bool extra)
        {
            var a = Character.Account;
            if (extra)
            {
                if (a.FountainExtraUsed >= Math.Clamp(f.DailyExtraAttempts, 0, 100) ||
                    f.CoinItem == null || FountainCoins(f) < 1)
                {
                    SendFountain(f, FountainPhase.Ready, "No extra attempts or coins remaining.");
                    return;
                }
                TakeItem(f.CoinItem, 1);
                a.FountainExtraUsed++;
            }
            else
            {
                if (a.FountainFreeUsed >= Math.Clamp(f.DailyFreeAttempts, 0, 100))
                {
                    SendFountain(f, FountainPhase.Ready, "All free attempts used today.");
                    return;
                }
                a.FountainFreeUsed++;
            }

            var talents = GetFountainTalentBonuses();
            _fountainRound = new FountainRound
            {
                Talents = talents,
                Id = ++_fountainRoundSerial,
                Fountain = f,
                Distance = SEnvir.Random.Next(15, 49),
                IdealAngle = SEnvir.Random.Next(7, 12) * 5,
                Angle = 45,
                Period = FortuneFountainMath.SweepPeriod(FortuneFountainMath.SweepPeriod(f.SweepMilliseconds) + talents.Get(FountainTalentEffect.SweepTime)),
                Tolerance = Math.Clamp(Math.Clamp(f.TolerancePercent, 50, 150) + talents.Get(FountainTalentEffect.Tolerance), 50, 150),
                Day = DateTime.UtcNow.Date,
                PreparedAt = FountainTicks
            };
            _fountainRound.TargetPower = FortuneFountainMath.TargetPower(_fountainRound.Distance, 45, _fountainRound.IdealAngle);
            SendFountainRound(_fountainRound, FountainPhase.Aim, "Choose your angle, then start the moving power bar.");
        }

        private void BeginFountainPower(C.FortuneFountainRequest request)
        {
            var r = _fountainRound;
            if (r == null || r.Id != request.RoundId || r.PowerStartedAt != 0 ||
                !FortuneFountainMath.ValidAngle(request.Angle)) return;
            r.Angle = request.Angle;
            r.TargetPower = FortuneFountainMath.TargetPower(r.Distance, r.Angle, r.IdealAngle);
            r.OneWayPing = Math.Clamp(Connection.Ping, 0, 250);
            r.PowerStartedAt = FountainTicks;
            SendFountainRound(r, FountainPhase.Power, "Stop the moving marker inside the gold target zone!");
        }

        private void FinishFountainThrow(C.FortuneFountainRequest request)
        {
            var r = _fountainRound;
            if (r == null || r.Id != request.RoundId || r.PowerStartedAt == 0) return;
            double elapsed = FountainElapsed(r.PowerStartedAt);
            if (elapsed < 150 || elapsed > FortuneFountainMath.RoundTimeoutMs) return;

            // Consume before granting anything. The client cannot submit a power, grade or reward.
            _fountainRound = null;
            int power = FortuneFountainMath.PowerAt(Math.Max(0, elapsed - 2 * r.OneWayPing), r.Period);
            var talents = r.Talents ?? new FountainTalentBonuses();
            FountainGrade grade = FortuneFountainMath.Grade(power, r.TargetPower, r.Angle, r.IdealAngle, r.Tolerance, talents.AnglePenaltyPercent);
            var f = r.Fountain;
            int points = grade switch
            {
                FountainGrade.Perfect => f.PerfectPoints,
                FountainGrade.Great => f.GreatPoints,
                FountainGrade.Good => f.GoodPoints,
                FountainGrade.Normal => f.NormalPoints,
                _ => 0
            };
            points = Math.Clamp(points, 0, 10000);
            int rankingPoints = points;
            points = FortuneFountainMath.ApplyTalentPercent(points, talents.Get(FountainTalentEffect.PointBonus), 20000);

            var a = Character.Account;
            long oldXP = GetFountainXP();
            int oldLevel = FortuneFountainMath.LevelForXP(oldXP);
            int gradeXP = Math.Clamp(grade switch
            {
                FountainGrade.Perfect => f.PerfectXP,
                FountainGrade.Great => f.GreatXP,
                FountainGrade.Good => f.GoodXP,
                FountainGrade.Normal => f.NormalXP,
                _ => 0
            }, 0, 1000);
            int talentXP = FortuneFountainMath.ApplyTalentPercent(gradeXP, talents.Get(FountainTalentEffect.XPBonus), 2000);
            a.FountainXP = Math.Min(FortuneFountainMath.MaximumXP, oldXP + talentXP);
            int xpAward = (int)(a.FountainXP - oldXP);
            int seasonAward = AwardFountainSeason(gradeXP, talents.Get(FountainTalentEffect.SeasonScoreBonus));
            int newLevel = CurrentFountainLevel();

            a.FountainThrows++;
            a.FountainDisplayName = Name;
            bool good = FortuneFountainMath.IsGood(grade);
            int previousStreak = a.FountainStreak;
            a.FountainStreak = good ? Math.Min(10000, a.FountainStreak + 1) : 0;
            a.FountainBestStreak = Math.Max(a.FountainBestStreak, a.FountainStreak);

            int comboAward = a.FountainStreak > previousStreak
                ? FortuneFountainMath.ComboReward(a.FountainStreak, f.ComboEvery, f.ComboBonusPoints) : 0;
            if (comboAward > 0) comboAward = Math.Min(10000, comboAward + talents.Get(FountainTalentEffect.ComboBonus));
            int missionAward = 0;
            bool missionCompleted = false;
            if (good)
            {
                a.FountainDailyGood = Math.Min(200, a.FountainDailyGood + 1);
                if (FortuneFountainMath.MissionCompleted(a.FountainDailyGood, f.DailyMissionTarget, a.FountainDailyMissionClaimed))
                {
                    a.FountainDailyMissionClaimed = true;
                    a.FountainDailyMissionsCompleted++;
                    missionAward = Math.Clamp(Math.Clamp(f.DailyMissionBonus, 0, 10000) + talents.Get(FountainTalentEffect.DailyMissionBonus), 0, 10000);
                    missionCompleted = true;
                }
            }

            int totalAward = points + comboAward + missionAward;
            a.FountainPoints = Math.Min(1_000_000_000L, a.FountainPoints + totalAward);
            a.FountainLifetimePoints = Math.Min(1_000_000_000_000L, a.FountainLifetimePoints + totalAward);
            // Rank by precision, not by configurable daily/combination bonuses.
            a.FountainWeeklyScore = Math.Min(1_000_000_000L, a.FountainWeeklyScore + rankingPoints);

            // Reuse the native achievement/title system (character-based).
            LogMilestone(MilestoneType.FountainThrow, 1);
            long recordedLevel = Character.MilestoneLogs.Where(x => x.Type == MilestoneType.FountainLevelReached)
                .Select(x => x.Count).DefaultIfEmpty(0L).Max();
            if (newLevel > recordedLevel)
                LogMilestone(MilestoneType.FountainLevelReached, newLevel, setAmount: true);
            if (good)
            {
                LogMilestone(MilestoneType.FountainGood, 1);
                long best = Character.MilestoneLogs.Where(x => x.Type == MilestoneType.FountainBestStreak)
                    .Select(x => x.Count).DefaultIfEmpty(0L).Max();
                if (a.FountainStreak > best)
                    LogMilestone(MilestoneType.FountainBestStreak, a.FountainStreak, setAmount: true);
            }
            if (totalAward > 0) LogMilestone(MilestoneType.FountainPointsEarned, totalAward);
            if (missionCompleted) LogMilestone(MilestoneType.FountainDailyMission, 1);

            string message = $"{grade}! +{points} FP, +{xpAward} XP.";
            if (newLevel > oldLevel) message += $" Fortune Level {newLevel} reached!";
            if (seasonAward > 0) message += $" Season +{seasonAward} score!";
            if (comboAward > 0) message += $" Combo +{comboAward} FP!";
            if (missionCompleted) message += $" Daily mission +{missionAward} FP!";
            if (grade == FountainGrade.Perfect)
            {
                a.FountainPerfects++;
                LogMilestone(MilestoneType.FountainPerfect, 1);
                if (f.PerfectBonusItem != null && SEnvir.Random.Next(100) < Math.Clamp(Math.Clamp(f.PerfectBonusChance, 0, 100) + talents.Get(FountainTalentEffect.PerfectBonusChance), 0, 100))
                {
                    if (TryFountainItem(f.PerfectBonusItem, f.PerfectBonusCount))
                        message += $" Bonus: {f.PerfectBonusItem.ItemName}!";
                    else
                        message += " Bonus unavailable (check inventory or reward configuration).";
                }
            }
            SendFountainRound(r, FountainPhase.Result, message, grade, power, comboAward, missionAward, xpAward, seasonAward);
        }

        private bool TryFountainItem(ItemInfo info, int count)
        {
            if (info == null || count < 1 || count > Math.Max(1, info.StackSize)) return false;
            var check = new ItemCheck(info, count, UserItemFlags.Bound, TimeSpan.Zero);
            if (!CanGainItems(false, check)) return false;
            GainItem(SEnvir.CreateDropItem(check));
            return true;
        }

        private FortuneShopInfo[] FountainShop(FortuneFountainInfo f) =>
            SEnvir.FortuneShopInfoList.Binding.Where(x => x.Enabled && (x.Fountain == null || x.Fountain == f)
                && x.Item != null && x.Count > 0 && x.Count <= Math.Max(1, x.Item.StackSize)
                && x.PointsCost > 0).OrderBy(x => x.Index).ToArray();

        private void SendFountainShop(FortuneFountainInfo f, int page, string message = "Spend Fortune Points on rewards.")
        {
            var rows = FountainShop(f);
            const int pageSize = 5;
            var state = FountainState(f, FountainPhase.Shop, message);
            state.PageCount = Math.Max(1, (rows.Length + pageSize - 1) / pageSize);
            state.Page = Math.Clamp(page, 0, state.PageCount - 1);
            foreach (var row in rows.Skip(state.Page * pageSize).Take(pageSize))
            {
                int required = Math.Clamp(row.RequiredFortuneLevel, 1, FortuneFountainMath.MaximumFortuneLevel);
                bool unlocked = state.FortuneLevel >= required;
                state.ShopIds.Add(row.Index);
                state.RowEnabled.Add(unlocked && state.Points >= row.PointsCost);
                state.Rows.Add($"{row.Item.ItemName} x{row.Count} - {row.PointsCost} FP" +
                    (unlocked ? "" : $" [Locked Lv.{required}]"));
            }
            Enqueue(state);
        }

        private void BuyFountainReward(FortuneFountainInfo f, int index, int page)
        {
            var row = FountainShop(f).FirstOrDefault(x => x.Index == index);
            var a = Character.Account;
            string message;
            if (row == null) message = "This reward is not available.";
            else if (!FortuneFountainMath.LevelUnlocked(GetFountainXP(), row.RequiredFortuneLevel))
                message = $"Requires Fortune Level {Math.Clamp(row.RequiredFortuneLevel, 1, FortuneFountainMath.MaximumFortuneLevel)}.";
            else if (a.FountainPoints < row.PointsCost) message = "Not enough Fortune Points.";
            else if (!TryFountainItem(row.Item, row.Count)) message = "Not enough inventory space or invalid reward.";
            else
            {
                a.FountainPoints -= row.PointsCost;
                message = $"Purchased {row.Item.ItemName} x{row.Count}.";
            }
            SendFountainShop(f, page, message);
        }

        private void SendFountainProgression(FortuneFountainInfo f, int page)
        {
            var state = FountainState(f, FountainPhase.Progression, "Fortune Journey: discover configured fountains and their unlock levels.");
            var rows = SEnvir.FortuneFountainInfoList.Binding.Where(x => x.Enabled && x.Map != null)
                .OrderBy(x => Math.Clamp(x.RequiredFortuneLevel, 1, FortuneFountainMath.MaximumFortuneLevel))
                .ThenBy(x => x.Index).ToArray();
            const int pageSize = 5;
            state.PageCount = Math.Max(1, (rows.Length + pageSize - 1) / pageSize);
            state.Page = Math.Clamp(page, 0, state.PageCount - 1);
            foreach (var row in rows.Skip(state.Page * pageSize).Take(pageSize))
            {
                int required = Math.Clamp(row.RequiredFortuneLevel, 1, FortuneFountainMath.MaximumFortuneLevel);
                bool unlocked = state.FortuneLevel >= required && Level >= Math.Max(1, row.MinimumLevel);
                state.Rows.Add($"Lv.{required} {row.Name} | {row.Map.Description} ({row.X},{row.Y})" +
                    (unlocked ? " [OPEN]" : " [LOCKED]"));
            }
            Enqueue(state);
        }

        private void SendFountainRanking(FortuneFountainInfo f)
        {
            var week = FortuneFountainMath.WeekStart(DateTime.UtcNow);
            var state = FountainState(f, FountainPhase.Ranking, "Weekly ranking (Monday UTC reset).");
            var list = SEnvir.AccountInfoList.Binding.Where(a => a.FountainWeek == week && a.FountainWeeklyScore > 0)
                .OrderByDescending(a => a.FountainWeeklyScore).ThenBy(a => a.Index).ToList();
            int rank = list.IndexOf(Character.Account);
            state.Message = rank < 0 ? "Weekly ranking: you have not scored yet (Monday UTC reset)."
                : $"Your weekly rank: #{rank + 1} of {list.Count} (Monday UTC reset).";
            for (int i = 0; i < Math.Min(list.Count, 5); i++)
                state.Rows.Add($"{i + 1}. {list[i].FountainDisplayName ?? "Unknown"} - {list[i].FountainWeeklyScore} FP");
            Enqueue(state);
        }
    }
}
