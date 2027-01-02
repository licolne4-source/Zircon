using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Server.Envir
{
    // Independent of the rate, daily contract, mastery and achievement switches.
    public sealed class MidHighWeeklyChallengePolicy
    {
        public const string DefaultProfiles = "Slayer|600|3|3|25|250000|250000|150000|150000;BossHunter|350|6|3|25|200000|350000|150000|150000;Pathfinder|450|3|5|30|225000|250000|250000|150000";
        public const int Hunt = 1, Boss = 2, Activity = 4, Bonus = 8;
        public int MinimumLevel { get; }
        private readonly Profile[] _profiles;

        public sealed class Profile
        {
            public string Key { get; }
            public int HuntGoal { get; }
            public int BossGoal { get; }
            public int DaysGoal { get; }
            public int DailyGoal { get; }
            public int HuntGold { get; }
            public int BossGold { get; }
            public int DaysGold { get; }
            public int BonusGold { get; }

            internal Profile(string key, int[] n)
            {
                if (string.IsNullOrEmpty(key) || key.Length > 24 ||
                    !key.All(c => (c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z') ||
                        (c >= '0' && c <= '9') || c == '_' || c == '-') ||
                    n.Length != 8 || n[0] < 1 || n[0] > 5000 || n[1] < 1 || n[1] > 50 ||
                    n[2] < 1 || n[2] > 7 || n[3] < 1 || n[3] > 500 ||
                    n.Skip(4).Any(x => x < 1 || x > 500000) || n.Skip(4).Sum(x => (long)x) > 1200000)
                    throw new ArgumentException("Invalid weekly profile: " + key);
                Key = key; HuntGoal = n[0]; BossGoal = n[1]; DaysGoal = n[2]; DailyGoal = n[3];
                HuntGold = n[4]; BossGold = n[5]; DaysGold = n[6]; BonusGold = n[7];
            }

            internal string Encode() => Key + "|" + Numbers(HuntGoal, BossGoal, DaysGoal, DailyGoal,
                HuntGold, BossGold, DaysGold, BonusGold);
        }

        public sealed class State
        {
            public int Week { get; internal set; }
            public int CharacterIndex { get; internal set; }
            public Profile Rules { get; internal set; }
            public int HuntProgress { get; internal set; }
            public int BossProgress { get; internal set; }
            public int ActiveDays { get; internal set; }
            public int LastNormalDay { get; internal set; }
            public int DailyProgress { get; internal set; }
            public int Claimed { get; internal set; }

            public int Available
            {
                get
                {
                    int mask = (HuntProgress == Rules.HuntGoal ? Hunt : 0) |
                        (BossProgress == Rules.BossGoal ? Boss : 0) |
                        (ActiveDays == Rules.DaysGoal ? Activity : 0);
                    if ((Claimed & 7) == 7) mask |= Bonus;
                    return mask & ~Claimed;
                }
            }

            public string Encode() => Numbers(Week, CharacterIndex) + "|" + Rules.Encode() + "|" +
                Numbers(HuntProgress, BossProgress, ActiveDays, LastNormalDay, DailyProgress, Claimed);
        }

        private static string Numbers(params int[] n) =>
            string.Join("|", n.Select(x => x.ToString(CultureInfo.InvariantCulture)));

        private static int[] ParseNumbers(IEnumerable<string> parts) =>
            parts.Select(x => int.TryParse(x, NumberStyles.None, CultureInfo.InvariantCulture, out int n)
                ? n : throw new ArgumentException("Invalid weekly integer.")).ToArray();

        public MidHighWeeklyChallengePolicy(int minimumLevel, string profiles)
        {
            if (minimumLevel < 20 || minimumLevel > 100 || string.IsNullOrWhiteSpace(profiles) ||
                profiles.Length > 2400) throw new ArgumentException("Invalid weekly options.");
            MinimumLevel = minimumLevel;
            _profiles = profiles.Split(';').Select(s =>
            {
                var parts = s.Trim().Split('|');
                if (parts.Length != 9) throw new ArgumentException("Expected 9 weekly profile fields.");
                return new Profile(parts[0], ParseNumbers(parts.Skip(1)));
            }).ToArray();
            if (_profiles.Length < 2 || _profiles.Length > 12 ||
                _profiles.Select(x => x.Key).Distinct(StringComparer.OrdinalIgnoreCase).Count() != _profiles.Length)
                throw new ArgumentException("Expected 2-12 unique weekly profiles.");
        }

        // DateTime epoch is a Monday; UTC week resets Monday 00:00 (not ISO year-week).
        public static int WeekKey(DateTime utc) => (int)(utc.Ticks / (TimeSpan.TicksPerDay * 7)) + 1;
        public static int DayKey(DateTime utc) => (int)(utc.Ticks / TimeSpan.TicksPerDay) + 1;
        public static int SecondsToReset(DateTime utc) =>
            (int)Math.Ceiling((TimeSpan.TicksPerDay * 7 - utc.Ticks % (TimeSpan.TicksPerDay * 7)) /
                (double)TimeSpan.TicksPerSecond);
        public Profile Offer(DateTime utc) => _profiles[(WeekKey(utc) - 1) % _profiles.Length];
        public bool LevelAllowed(int player, int monster) => player >= MinimumLevel && monster > 0 &&
            (long)player - monster <= 15;

        public State Join(DateTime utc, int characterIndex) => new State
        {
            Week = WeekKey(utc), CharacterIndex = characterIndex, Rules = Offer(utc)
        };

        // Empty is handled by the caller; malformed/future data never grants a replacement.
        public static bool TryRead(string raw, out State state)
        {
            state = null;
            if (string.IsNullOrEmpty(raw) || raw.Length > 320) return false;
            var p = raw.Split('|');
            if (p.Length != 17) return false;
            try
            {
                var head = ParseNumbers(p.Take(2));
                var rules = new Profile(p[2], ParseNumbers(p.Skip(3).Take(8)));
                var n = ParseNumbers(p.Skip(11));
                if (head[0] < 1 || n[0] > rules.HuntGoal || n[1] > rules.BossGoal ||
                    n[2] > rules.DaysGoal || n[4] > rules.DailyGoal || n[5] > 15 ||
                    (n[3] == 0 ? n[2] != 0 || n[4] != 0 : (n[3] - 1) / 7 + 1 != head[0] || n[4] == 0) ||
                    (n[3] != 0 && n[2] > (n[3] - 1) % 7 + (n[4] == rules.DailyGoal ? 1 : 0)) ||
                    (n[4] == rules.DailyGoal && n[2] == 0) ||
                    ((n[5] & Hunt) != 0 && n[0] != rules.HuntGoal) ||
                    ((n[5] & Boss) != 0 && n[1] != rules.BossGoal) ||
                    ((n[5] & Activity) != 0 && n[2] != rules.DaysGoal) ||
                    ((n[5] & Bonus) != 0 && (n[5] & 7) != 7)) return false;
                state = new State { Week = head[0], CharacterIndex = head[1], Rules = rules,
                    HuntProgress = n[0], BossProgress = n[1], ActiveDays = n[2],
                    LastNormalDay = n[3], DailyProgress = n[4], Claimed = n[5] };
                return true;
            }
            catch (ArgumentException) { return false; }
        }

        public static bool CanJoin(string raw, DateTime utc) => string.IsNullOrEmpty(raw) ||
            (TryRead(raw, out var state) && state.Week < WeekKey(utc));

        public static bool Owns(State state, DateTime utc, int characterIndex) => state != null &&
            state.Week == WeekKey(utc) && state.CharacterIndex == characterIndex &&
            state.LastNormalDay <= DayKey(utc);

        public static bool Credit(State s, DateTime utc, int characterIndex, bool boss)
        {
            if (!Owns(s, utc, characterIndex)) return false;
            if (boss)
            {
                if (s.BossProgress >= s.Rules.BossGoal) return false;
                s.BossProgress++;
                return true;
            }
            bool changed = false;
            if (s.HuntProgress < s.Rules.HuntGoal) { s.HuntProgress++; changed = true; }
            if (s.ActiveDays >= s.Rules.DaysGoal) return changed;
            int day = DayKey(utc);
            if (s.LastNormalDay != day) { s.LastNormalDay = day; s.DailyProgress = 0; }
            if (s.DailyProgress < s.Rules.DailyGoal)
            {
                s.DailyProgress++;
                if (s.DailyProgress == s.Rules.DailyGoal) s.ActiveDays++;
                changed = true;
            }
            return changed;
        }

        public static bool Claim(State s, DateTime utc, int characterIndex, int bit, out int gold)
        {
            gold = 0;
            if (!Owns(s, utc, characterIndex) || (bit != Hunt && bit != Boss && bit != Activity && bit != Bonus) ||
                (s.Available & bit) == 0) return false;
            gold = bit == Hunt ? s.Rules.HuntGold : bit == Boss ? s.Rules.BossGold :
                bit == Activity ? s.Rules.DaysGold : s.Rules.BonusGold;
            s.Claimed |= bit;
            return true;
        }
    }
}
