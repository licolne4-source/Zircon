using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Server.Envir
{
    public sealed class MidHighWorldEventPolicy
    {
        public const string DefaultTimes = "12:00,18:00,21:00";
        public const string DefaultContribution = "3,8,15";
        public const string DefaultGold = "25000,50000,100000";
        public const int IntermissionSeconds = 10;
        public const int MaxReplacements = 6;
        public int MinimumLevel { get; }
        public int DurationMinutes { get; }
        public int ClaimMinutes { get; }
        private readonly int[] _times, _contribution, _gold;
        public int Goal(int tier) => _contribution[tier];
        public int Gold(int tier) => _gold[tier];

        public MidHighWorldEventPolicy(int minimumLevel, int duration, int claim, string times, string contribution, string gold)
        {
            if (minimumLevel < 20 || minimumLevel > 1000 || duration < 5 || duration > 30 || claim < 5 || claim > 20)
                throw new ArgumentException("World event level/duration/claim out of range.");
            MinimumLevel = minimumLevel; DurationMinutes = duration; ClaimMinutes = claim;
            _times = (times ?? "").Split(',').Select(x =>
            {
                if (!TimeSpan.TryParseExact(x.Trim(), @"hh\:mm", CultureInfo.InvariantCulture, out var time) ||
                    time < TimeSpan.Zero || time >= TimeSpan.FromDays(1)) throw new ArgumentException("Expected HH:mm UTC.");
                return (int)time.TotalMinutes;
            }).OrderBy(x => x).ToArray();
            if (_times.Length < 1 || _times.Length > 3) throw new ArgumentException("One to three UTC starts per day.");
            for (int i = 0; i < _times.Length; i++)
            {
                int next = i + 1 == _times.Length ? _times[0] + 1440 : _times[i + 1];
                if (next - _times[i] <= duration + claim + 1) throw new ArgumentException("Overlapping event slots.");
            }
            _contribution = ParseThree(contribution, 1, 60, true);
            _gold = ParseThree(gold, 1, 200000, true);
        }

        private static int[] ParseThree(string raw, int minimum, int maximum, bool increasing)
        {
            var fields = (raw ?? "").Split(',');
            if (fields.Length != 3) throw new ArgumentException("Expected three values.");
            int[] n = new int[3];
            for (int i = 0; i < n.Length; i++)
                if (!int.TryParse(fields[i].Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out n[i]) ||
                    n[i] < minimum || n[i] > maximum || (increasing && i > 0 && n[i] <= n[i - 1]))
                    throw new ArgumentException("Invalid event value.");
            return n;
        }

        public sealed class Rule
        {
            public string Name { get; }
            public string MapFile { get; }
            public string RegionName { get; }
            public string MonsterName { get; }
            private readonly int[] _waves;
            public int Wave(int index) => _waves[index];
            public int Total => _waves.Sum();
            internal Rule(string name, string map, string region, string monster, int[] waves)
            { Name = name; MapFile = map; RegionName = region; MonsterName = monster; _waves = waves; }
        }

        // Each profile is one distinct existing map/Area and a dedicated reward-free monster template.
        public Rule[] ParseRules(string raw)
        {
            var rows = (raw ?? "").Split(';');
            if (rows.Length < 1 || rows.Length > 8) throw new ArgumentException("One to eight event profiles required.");
            var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var locations = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var result = new List<Rule>();
            foreach (var row in rows)
            {
                var f = row.Split('|').Select(x => x.Trim()).ToArray();
                if (f.Length != 5 || f.Take(4).Any(x => x.Length == 0 || x.Length > 80) ||
                    !names.Add(f[0]) || !locations.Add(f[1] + "|" + f[2]))
                    throw new ArgumentException("Expected unique Name|MapFile|Area|Monster|Wave1,Wave2,Wave3.");
                int[] waves = ParseThree(f[4], 3, 30, true);
                if (waves.Sum() > 75 || waves.Sum() < Goal(2)) throw new ArgumentException("Event total outside goal bounds.");
                result.Add(new Rule(f[0], f[1], f[2], f[3], waves));
            }
            return result.ToArray();
        }

        public static long MinuteKey(DateTime utc) => utc.Ticks / TimeSpan.TicksPerMinute;

        public bool TrySlot(DateTime utc, out long slot, out long rotation)
        {
            slot = MinuteKey(utc); rotation = 0;
            int index = Array.IndexOf(_times, utc.Hour * 60 + utc.Minute);
            if (index < 0 || utc.Second > 10) return false;
            rotation = utc.Ticks / TimeSpan.TicksPerDay * _times.Length + index;
            return true;
        }

        public int SecondsToNext(DateTime utc)
        {
            foreach (int minute in _times)
            {
                var next = utc.Date.AddMinutes(minute);
                if (next > utc) return (int)Math.Ceiling((next - utc).TotalSeconds);
            }
            return (int)Math.Ceiling((utc.Date.AddDays(1).AddMinutes(_times[0]) - utc).TotalSeconds);
        }

        public bool LevelAllowed(int player, int monster) => player >= MinimumLevel && monster > 0 &&
            Math.Abs((long)player - monster) <= 15;
        public int RewardFor(int contribution)
        {
            for (int i = 2; i >= 0; i--) if (contribution >= Goal(i)) return Gold(i);
            return 0;
        }
        public bool CanClaim(long slot, long lastClaim, int contribution, bool completed) =>
            completed && slot > 0 && lastClaim >= 0 && lastClaim < slot && RewardFor(contribution) > 0;
    }
}
