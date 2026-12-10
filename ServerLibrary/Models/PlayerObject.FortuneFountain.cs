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
        }

        private FountainRound _fountainRound;
        private long _fountainRoundSerial;
        private long _nextFountainRequest;
        private static long FountainTicks => Stopwatch.GetTimestamp();
        private static double FountainElapsed(long tick) =>
            (FountainTicks - tick) * 1000.0 / Stopwatch.Frequency;

        private bool AtFountain(FortuneFountainInfo f)
        {
            return f != null && f.Enabled && f.Map != null && CurrentMap?.Info == f.Map
                && Node != null && !Dead && InSafeZone && Level >= Math.Max(1, f.MinimumLevel)
                && Math.Abs((long)CurrentLocation.X - f.X) <= Math.Clamp(f.Radius, 1, 15)
                && Math.Abs((long)CurrentLocation.Y - f.Y) <= Math.Clamp(f.Radius, 1, 15);
        }

        private FortuneFountainInfo NearbyFountain() =>
            SEnvir.FortuneFountainInfoList?.Binding.Where(AtFountain).OrderBy(f => f.Index).FirstOrDefault();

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
            return new S.FortuneFountainState
            {
                ObserverPacket = false,
                Phase = phase,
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
        }

        private void SendFountain(FortuneFountainInfo f, FountainPhase phase, string message) =>
            Enqueue(FountainState(f, phase, message));

        private void SendFountainRound(FountainRound r, FountainPhase phase, string message,
            FountainGrade grade = FountainGrade.Miss, int power = 0)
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
            var r = _fountainRound;
            if (r == null) return;
            if (!AtFountain(r.Fountain))
            {
                ClearFountainRound();
                SendFountain(null, FountainPhase.Closed, "You left the fountain. The attempt was used.");
                return;
            }
            if (FountainElapsed(r.PowerStartedAt == 0 ? r.PreparedAt : r.PowerStartedAt) >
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

            var fountain = NearbyFountain();
            if (request.Action == FountainAction.Cancel)
            {
                if (_fountainRound != null && request.RoundId == _fountainRound.Id)
                    ClearFountainRound();
                return;
            }

            if (fountain == null)
            {
                ClearFountainRound();
                SendFountain(null, FountainPhase.Closed, "Stand in a safe zone beside an enabled Fortune Fountain.");
                return;
            }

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

            _fountainRound = new FountainRound
            {
                Id = ++_fountainRoundSerial,
                Fountain = f,
                Distance = SEnvir.Random.Next(15, 49),
                IdealAngle = SEnvir.Random.Next(7, 12) * 5,
                Angle = 45,
                Period = FortuneFountainMath.SweepPeriod(f.SweepMilliseconds),
                Tolerance = Math.Clamp(f.TolerancePercent, 50, 150),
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
            FountainGrade grade = FortuneFountainMath.Grade(power, r.TargetPower, r.Angle, r.IdealAngle, r.Tolerance);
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

            var a = Character.Account;
            a.FountainThrows++;
            a.FountainPoints = Math.Min(1_000_000_000L, a.FountainPoints + points);
            a.FountainWeeklyScore = Math.Min(1_000_000_000L, a.FountainWeeklyScore + points);
            a.FountainDisplayName = Name;
            a.FountainStreak = (int)grade >= (int)FountainGrade.Good ? Math.Min(10000, a.FountainStreak + 1) : 0;
            string message = $"{grade}! +{points} Fortune Points.";
            if (grade == FountainGrade.Perfect)
            {
                a.FountainPerfects++;
                if (f.PerfectBonusItem != null && SEnvir.Random.Next(100) < Math.Clamp(f.PerfectBonusChance, 0, 100))
                {
                    if (TryFountainItem(f.PerfectBonusItem, f.PerfectBonusCount))
                        message += $" Bonus: {f.PerfectBonusItem.ItemName}!";
                    else
                        message += " Bonus unavailable (check inventory or reward configuration).";
                }
            }
            SendFountainRound(r, FountainPhase.Result, message, grade, power);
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
                state.ShopIds.Add(row.Index);
                state.Rows.Add($"{row.Item.ItemName} x{row.Count} - {row.PointsCost} FP");
            }
            Enqueue(state);
        }

        private void BuyFountainReward(FortuneFountainInfo f, int index, int page)
        {
            var row = FountainShop(f).FirstOrDefault(x => x.Index == index);
            var a = Character.Account;
            string message;
            if (row == null) message = "This reward is not available.";
            else if (a.FountainPoints < row.PointsCost) message = "Not enough Fortune Points.";
            else if (!TryFountainItem(row.Item, row.Count)) message = "Not enough inventory space or invalid reward.";
            else
            {
                a.FountainPoints -= row.PointsCost;
                message = $"Purchased {row.Item.ItemName} x{row.Count}.";
            }
            SendFountainShop(f, page, message);
        }

        private void SendFountainRanking(FortuneFountainInfo f)
        {
            var week = FortuneFountainMath.WeekStart(DateTime.UtcNow);
            var state = FountainState(f, FountainPhase.Ranking, "Weekly ranking (Monday UTC reset).");
            var list = SEnvir.AccountInfoList.Binding.Where(a => a.FountainWeek == week && a.FountainWeeklyScore > 0)
                .OrderByDescending(a => a.FountainWeeklyScore).ThenBy(a => a.Index).Take(5).ToList();
            for (int i = 0; i < list.Count; i++)
                state.Rows.Add($"{i + 1}. {list[i].FountainDisplayName ?? "Unknown"} - {list[i].FountainWeeklyScore} FP");
            Enqueue(state);
        }
    }
}
