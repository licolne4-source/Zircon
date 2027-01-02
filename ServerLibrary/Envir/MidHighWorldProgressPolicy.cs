using System;
using System.Globalization;
using System.Linq;

namespace Server.Envir
{
    // Account snapshots are the persistent source of truth; no independently saved global counter.
    public sealed class MidHighWorldProgressPolicy
    {
        public const int StageCount = 4;
        public const string DefaultGoals = "2500,7500,15000,25000";
        public const string DefaultPersonal = "25,75,150,250";
        public const string DefaultGold = "50000,100000,150000,250000";
        public int MinimumLevel { get; }
        public int DailyCap { get; }
        public int WeeklyCap { get; }
        public int BossPoints { get; }
        private readonly int[] _goals, _personal, _gold;
        public int Goal(int stage) => _goals[stage];
        public int Personal(int stage) => _personal[stage];
        public int Gold(int stage) => _gold[stage];

        public MidHighWorldProgressPolicy(int minimumLevel, int dailyCap, int weeklyCap, int bossPoints,
            string goals, string personal, string gold)
        {
            if (minimumLevel < 20 || minimumLevel > 1000 || dailyCap < 1 || dailyCap > 1000 ||
                weeklyCap < dailyCap || weeklyCap > dailyCap * 7 || bossPoints < 1 || bossPoints > 50)
                throw new ArgumentException("World progress level/caps/boss points out of range.");
            MinimumLevel = minimumLevel; DailyCap = dailyCap; WeeklyCap = weeklyCap; BossPoints = bossPoints;
            _goals = Parse(goals, 10000000, true);
            _personal = Parse(personal, weeklyCap, true);
            _gold = Parse(gold, 500000, false);
            if (_gold.Sum() > 1000000) throw new ArgumentException("World progress total Gold exceeds 1M.");
            for (int i = 0; i < StageCount; i++)
                if (_personal[i] > _goals[i]) throw new ArgumentException("Personal goal exceeds world goal.");
        }

        private static int[] Parse(string raw, int limit, bool increasing)
        {
            var fields = (raw ?? "").Split(',');
            if (fields.Length != StageCount) throw new ArgumentException("Exactly four world stages required.");
            var values = new int[StageCount];
            for (int i = 0; i < StageCount; i++)
                if (!int.TryParse(fields[i].Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out values[i]) ||
                    values[i] < 1 || values[i] > limit || (increasing && i > 0 && values[i] <= values[i - 1]))
                    throw new ArgumentException("Invalid world stage value.");
            return values;
        }

        public sealed class State
        {
            public int Week, Day, Points, Today, Claimed;
            public string Encode() => string.Join("|", new[] { "v1", Week.ToString(CultureInfo.InvariantCulture),
                Day.ToString(CultureInfo.InvariantCulture), Points.ToString(CultureInfo.InvariantCulture),
                Today.ToString(CultureInfo.InvariantCulture), Claimed.ToString(CultureInfo.InvariantCulture) });
        }

        public static int WeekKey(DateTime utc) => MidHighWeeklyChallengePolicy.WeekKey(utc);
        public static int DayKey(DateTime utc) => MidHighWeeklyChallengePolicy.DayKey(utc);
        public static int SecondsToReset(DateTime utc) => MidHighWeeklyChallengePolicy.SecondsToReset(utc);
        public bool LevelAllowed(int player, int monster) => player >= MinimumLevel && monster > 0 &&
            Math.Abs((long)player - monster) <= 15;

        public static bool TryCurrent(string raw, DateTime utc, out State state)
        {
            state = null;
            int week = WeekKey(utc), day = DayKey(utc);
            if (string.IsNullOrEmpty(raw))
            {
                state = new State { Week = week, Day = day };
                return true;
            }
            if (raw.Length > 90) return false;
            var fields = raw.Split('|');
            if (fields.Length != 6 || fields[0] != "v1") return false;
            int[] n = new int[5];
            for (int i = 0; i < n.Length; i++)
                if (!int.TryParse(fields[i + 1], NumberStyles.None, CultureInfo.InvariantCulture, out n[i])) return false;
            if (n[0] < 1 || n[0] > week || n[1] < 1 || n[1] > day ||
                (n[1] - 1) / 7 + 1 != n[0] || n[2] > 7000 || n[3] > 1000 || n[3] > n[2] ||
                n[4] > 15 || (n[2] == 0 && n[4] != 0)) return false;
            state = n[0] != week ? new State { Week = week, Day = day } :
                new State { Week = week, Day = day, Points = n[2], Today = n[1] == day ? n[3] : 0, Claimed = n[4] };
            return true;
        }

        public bool Credit(string raw, DateTime utc, bool boss, out State state, out int gained)
        {
            gained = 0;
            if (!TryCurrent(raw, utc, out state)) return false;
            gained = Math.Min(boss ? BossPoints : 1, Math.Min(DailyCap - state.Today, WeeklyCap - state.Points));
            if (gained <= 0) { gained = 0; return false; }
            state.Points += gained; state.Today += gained;
            return true;
        }

        public int Unlocked(long world)
        {
            int mask = 0;
            for (int i = 0; i < StageCount; i++) if (world >= Goal(i)) mask |= 1 << i;
            return mask;
        }

        public int Available(State state, long world)
        {
            int mask = Unlocked(world) & ~state.Claimed;
            for (int i = 0; i < StageCount; i++) if (state.Points < Personal(i)) mask &= ~(1 << i);
            return mask;
        }

        public bool Claim(State state, long world, int rewardBit, out int gold)
        {
            gold = 0;
            if (state == null || (rewardBit != 1 && rewardBit != 2 && rewardBit != 4 && rewardBit != 8) ||
                (Available(state, world) & rewardBit) == 0) return false;
            int i = rewardBit == 1 ? 0 : rewardBit == 2 ? 1 : rewardBit == 4 ? 2 : 3;
            gold = Gold(i);
            state.Claimed |= rewardBit;
            return true;
        }
    }
}
