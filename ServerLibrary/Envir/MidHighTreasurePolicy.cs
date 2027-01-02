using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Server.Envir
{
    // Pure, persistent daily hunt rules. Never trust a client-provided route or reward.
    public sealed class MidHighTreasurePolicy
    {
        public const int MaxXP = 1900, XPPerLevel = 100;
        public const string DefaultGold = "75000,110000,170000,250000,375000";
        public const string DefaultXP = "30,40,50,70,100";
        private static readonly int[] Steps = { 2, 3, 3, 4, 5 };
        private static readonly int[] Unlock = { 1, 4, 8, 12, 16 };
        private static readonly int[] Weights = { 55, 27, 12, 5, 1 };
        private static readonly string[] Names = { "Common", "Rare", "Epic", "Legendary", "Mythic" };
        private readonly int[] _gold, _xp;
        public int MinimumLevel { get; }

        public sealed class Rule
        {
            public string MapFile { get; }
            public string RegionName { get; }
            public string Hint { get; }
            internal Rule(string map, string region, string hint) { MapFile = map; RegionName = region; Hint = hint; }
        }

        public sealed class State
        {
            public int Day { get; internal set; }
            public int CharacterIndex { get; internal set; }
            public int XP { get; internal set; }
            public int Tier { get; internal set; }
            public int Stage { get; internal set; }
            public int Gold { get; internal set; }
            public int AwardXP { get; internal set; }
            public bool Claimed { get; internal set; }
            internal int[] Route { get; set; }
            public int Goal => Route.Length;
            public int NextRegion => Stage < Goal ? Route[Stage] : -1;
            public bool Completed => Stage == Goal;
            public string Encode() => "v1|" + Numbers(Day, CharacterIndex, XP, Tier, Stage, Gold, AwardXP, Claimed ? 1 : 0) +
                "|" + string.Join(",", Route.Select(x => x.ToString(CultureInfo.InvariantCulture)));
        }

        private static string Numbers(params int[] values) =>
            string.Join("|", values.Select(x => x.ToString(CultureInfo.InvariantCulture)));
        private static int[] ParseNumbers(IEnumerable<string> parts) =>
            parts.Select(x => int.TryParse(x, NumberStyles.None, CultureInfo.InvariantCulture, out int n)
                ? n : throw new ArgumentException("Invalid treasure number.")).ToArray();

        public MidHighTreasurePolicy(int minimumLevel, string gold, string xp)
        {
            if (minimumLevel < 20 || minimumLevel > 100) throw new ArgumentException("Invalid treasure minimum level.");
            MinimumLevel = minimumLevel;
            _gold = ParseRewards(gold, 500000);
            _xp = ParseRewards(xp, 200);
        }
        private static int[] ParseRewards(string raw, int cap)
        {
            if (string.IsNullOrWhiteSpace(raw) || raw.Length > 80) throw new ArgumentException("Invalid reward list.");
            var n = ParseNumbers(raw.Split(','));
            if (n.Length != 5 || n.Any(x => x < 1 || x > cap) ||
                n.Zip(n.Skip(1), (a, b) => a <= b).Any(x => !x))
                throw new ArgumentException("Expected 5 nondecreasing bounded rewards.");
            return n;
        }
        public static Rule[] ParseRules(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw) || raw.Length > 24000) throw new ArgumentException("Treasure sites are required.");
            var rules = raw.Split(';').Select(r =>
            {
                var p = r.Split('|').Select(x => x.Trim()).ToArray();
                if (p.Length != 3 || p[0].Length < 1 || p[0].Length > 80 ||
                    p[1].Length < 1 || p[1].Length > 100 || p[2].Length < 8 || p[2].Length > 180 ||
                    p.Any(x => x.Any(char.IsControl)))
                    throw new ArgumentException("Expected MapFile|RegionDescription|Hint.");
                return new Rule(p[0], p[1], p[2]);
            }).ToArray();
            if (rules.Length < 2 || rules.Length > 80 ||
                rules.Select(r => r.MapFile + "|" + r.RegionName).Distinct(StringComparer.OrdinalIgnoreCase).Count() != rules.Length ||
                rules.Select(r => r.MapFile).Distinct(StringComparer.OrdinalIgnoreCase).Count() < 2)
                throw new ArgumentException("Expected 2-80 unique sites on at least two maps.");
            return rules;
        }

        public static int DayKey(DateTime utc) => (int)(utc.Ticks / TimeSpan.TicksPerDay) + 1;
        public static int SecondsToReset(DateTime utc) =>
            (int)Math.Ceiling((TimeSpan.TicksPerDay - utc.Ticks % TimeSpan.TicksPerDay) / (double)TimeSpan.TicksPerSecond);
        public static int HunterLevel(int xp) => 1 + Math.Max(0, Math.Min(MaxXP, xp)) / XPPerLevel;
        public static string TierName(int tier) => tier >= 0 && tier < Names.Length ? Names[tier] : "";
        public static int TierSteps(int tier) => tier >= 0 && tier < Steps.Length ? Steps[tier] : 0;
        public static int HighestTier(int xp, int mapCount)
        {
            int level = HunterLevel(xp);
            for (int i = Names.Length - 1; i >= 0; i--)
                if (level >= Unlock[i] && mapCount >= Steps[i]) return i;
            return -1;
        }
        public static int RollTier(int xp, int mapCount, Random random)
        {
            int high = HighestTier(xp, mapCount);
            if (high < 0 || random == null) return -1;
            int roll = random.Next(Weights.Take(high + 1).Sum());
            for (int i = 0; i <= high; i++)
            {
                if (roll < Weights[i]) return i;
                roll -= Weights[i];
            }
            return -1;
        }

        public static bool TryRead(string raw, out State state)
        {
            state = null;
            if (string.IsNullOrEmpty(raw) || raw.Length > 200) return false;
            var p = raw.Split('|');
            if (p.Length != 10 || p[0] != "v1") return false;
            try
            {
                var n = ParseNumbers(p.Skip(1).Take(8));
                var route = ParseNumbers(p[9].Split(','));
                if (n[0] <= 0 || n[2] > MaxXP || n[3] >= Steps.Length ||
                    HunterLevel(n[2]) < Unlock[n[3]] || route.Length != Steps[n[3]] || route.Distinct().Count() != route.Length ||
                    n[4] > route.Length || n[5] < 1 || n[5] > 500000 ||
                    n[6] < 1 || n[6] > 200 || n[7] > 1 || (n[7] == 1 && n[4] != route.Length))
                    return false;
                state = new State { Day = n[0], CharacterIndex = n[1], XP = n[2], Tier = n[3],
                    Stage = n[4], Gold = n[5], AwardXP = n[6], Claimed = n[7] == 1, Route = route };
                return true;
            }
            catch (ArgumentException) { return false; }
        }
        public static bool CanStart(string raw, DateTime utc, out int xp)
        {
            xp = 0;
            if (string.IsNullOrEmpty(raw)) return true;
            if (!TryRead(raw, out var saved) || saved.Day >= DayKey(utc)) return false;
            xp = saved.XP;
            return true;
        }

        public State Start(string raw, DateTime utc, int characterIndex, int tier, int[] route)
        {
            if (!CanStart(raw, utc, out int xp) || characterIndex < 0 || tier < 0 || tier >= Steps.Length ||
                HunterLevel(xp) < Unlock[tier] || route == null || route.Length != Steps[tier] ||
                route.Any(x => x < 0) || route.Distinct().Count() != route.Length) return null;
            return new State { Day = DayKey(utc), CharacterIndex = characterIndex, XP = xp,
                Tier = tier, Gold = _gold[tier], AwardXP = _xp[tier], Route = route.ToArray() };
        }
        public static bool Owns(State s, DateTime utc, int character) =>
            s != null && s.Day == DayKey(utc) && s.CharacterIndex == character;
        public static bool Search(State s, DateTime utc, int character, int region)
        {
            if (!Owns(s, utc, character) || s.Claimed || s.Completed || region != s.NextRegion) return false;
            s.Stage++;
            return true;
        }
        public static bool Claim(State s, DateTime utc, int character, out int gold)
        {
            gold = 0;
            if (!Owns(s, utc, character) || !s.Completed || s.Claimed) return false;
            s.Claimed = true;
            gold = s.Gold;
            s.XP = Math.Min(MaxXP, s.XP + s.AwardXP);
            return true;
        }
    }
}
