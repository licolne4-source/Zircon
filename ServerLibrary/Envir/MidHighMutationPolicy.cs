using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Server.Envir
{
    public enum MutationKind { Vampiric, Berserker, Frozen, Explosive, Legendary }

    public sealed class MidHighMutationPolicy
    {
        public const string DefaultWeights = "30,25,20,20,5";
        public const string DefaultExperience = "125,135,130,145,175";
        public const string DefaultGold = "3000,4000,4000,6000,12000";
        public const int RageThreshold = 35, BurstPowerPercent = 8, BurstWarningMs = 2500;
        public const int ChillCooldownSeconds = 8, LeechPercent = 8, LeechHealthCapPercent = 2;
        private static readonly int[] Health = { 115, 120, 120, 125, 150 };
        private readonly int[] _weights;
        private readonly Profile[] _profiles;
        public int ChanceBasisPoints { get; }
        public int MinimumMonsterLevel { get; }

        public sealed class Rule
        {
            public string MapFile { get; }
            public string MonsterName { get; }
            internal Rule(string map, string monster) { MapFile = map; MonsterName = monster; }
        }

        public sealed class Profile
        {
            public MutationKind Kind { get; }
            public int HealthPercent { get; }
            public int ExperiencePercent { get; }
            public int Gold { get; }
            internal Profile(MutationKind kind, int health, int experience, int gold)
            { Kind = kind; HealthPercent = health; ExperiencePercent = experience; Gold = gold; }
            public int PowerPercent(int hp, int maxHP) =>
                Kind == MutationKind.Legendary ? 115 :
                Kind == MutationKind.Berserker && InRage(hp, maxHP) ? 125 : 100;
            public string Mechanic => Kind switch
            {
                MutationKind.Vampiric => "Heals 8% of direct player HP loss, max 2% own HP per hit",
                MutationKind.Berserker => "+25% direct player attack power below 35% HP",
                MutationKind.Frozen => "Brief native slow on a damaging player hit, 8s cooldown",
                MutationKind.Explosive => "One 3x3 warning at 35% HP, 2.5s dodge window, max 8% player HP power",
                MutationKind.Legendary => "+15% direct player attack power",
                _ => ""
            };
        }

        public MidHighMutationPolicy(int chanceBasisPoints, int minimumMonsterLevel, string weights, string experience, string gold)
        {
            if (chanceBasisPoints < 1 || chanceBasisPoints > 1000 || minimumMonsterLevel < 20 || minimumMonsterLevel > 100)
                throw new ArgumentException("Chance must be 1-1000 bp; minimum monster level 20-100.");
            ChanceBasisPoints = chanceBasisPoints; MinimumMonsterLevel = minimumMonsterLevel;
            _weights = ParseFive(weights, 1, 1000);
            var e = ParseFive(experience, 100, 200);
            var g = ParseFive(gold, 0, 50000);
            _profiles = Enumerable.Range(0, 5).Select(i => new Profile((MutationKind)i, Health[i], e[i], g[i])).ToArray();
        }

        private static int[] ParseFive(string raw, int min, int max)
        {
            if (string.IsNullOrWhiteSpace(raw) || raw.Length > 80) throw new ArgumentException("Invalid mutation values.");
            int[] n = raw.Split(',').Select(s => int.TryParse(s, NumberStyles.None, CultureInfo.InvariantCulture, out int x)
                ? x : throw new ArgumentException("Expected unsigned mutation numbers.")).ToArray();
            if (n.Length != 5 || n.Any(x => x < min || x > max)) throw new ArgumentException("Expected five bounded mutation values.");
            return n;
        }

        public static Rule[] ParseRules(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw) || raw.Length > 24000) throw new ArgumentException("Explicit mutation rules required.");
            var rules = raw.Split(';').Select(r =>
            {
                var parts = r.Split('|').Select(x => x.Trim()).ToArray();
                if (parts.Length != 2 || parts.Any(x => x.Length < 1 || x.Length > 100 || x.Any(char.IsControl)))
                    throw new ArgumentException("Expected MapFile|MonsterName.");
                return new Rule(parts[0], parts[1]);
            }).ToArray();
            if (rules.Length < 1 || rules.Length > 100 ||
                rules.Select(r => r.MapFile + "|" + r.MonsterName).Distinct(StringComparer.OrdinalIgnoreCase).Count() != rules.Length)
                throw new ArgumentException("Expected 1-100 unique map/monster pairs.");
            return rules;
        }

        public IReadOnlyList<Profile> Profiles => _profiles;
        public int Weight(MutationKind kind) => _weights[(int)kind];
        public int TotalWeight => _weights.Sum();
        public bool ChancePassed(int roll) => roll >= 0 && roll < ChanceBasisPoints;
        public Profile Pick(int roll)
        {
            if (roll < 0 || roll >= TotalWeight) return null;
            for (int i = 0; i < _weights.Length; i++)
            {
                if (roll < _weights[i]) return _profiles[i];
                roll -= _weights[i];
            }
            return null;
        }
        public Profile Roll(Random random) =>
            random != null && ChancePassed(random.Next(10000)) ? Pick(random.Next(TotalWeight)) : null;
        public static bool InRage(int hp, int maxHP) => hp > 0 && maxHP > 0 && (long)hp * 100 <= (long)maxHP * RageThreshold;
        public static int Scale(int value, int percent)
        {
            if (value <= 0) return value;
            return (int)Math.Max(1L, Math.Min(int.MaxValue, (long)value * percent / 100));
        }
        public static int Leech(int actualHPDamage, int hp, int maxHP)
        {
            if (actualHPDamage <= 0 || hp <= 0 || maxHP <= hp) return 0;
            return (int)Math.Min((long)maxHP - hp,
                Math.Min((long)actualHPDamage * LeechPercent / 100, (long)maxHP * LeechHealthCapPercent / 100));
        }
        public static int BurstPower(int maxHP) => maxHP <= 0 ? 0 : (int)((long)maxHP * BurstPowerPercent / 100);
        public static bool EligibleRewardLevel(int player, int monster) => player > 0 && monster > 0 && (long)player - monster <= 15;
        public static bool TakeOnce(ref bool used)
        {
            if (used) return false;
            used = true;
            return true;
        }
    }
}
