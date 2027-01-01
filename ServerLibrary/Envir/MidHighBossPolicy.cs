using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;

namespace Server.Envir
{
    public enum MidHighBossTier { Regional = 1, Elite = 2, Raid = 3 }

    // Only named DB monster/map combinations can opt in; no inferred tier from level/AI.
    public sealed class MidHighBossRule
    {
        public string MonsterName { get; }
        public string MapFileName { get; }
        public MidHighBossTier Tier { get; }
        public string RewardName { get; }
        public int RewardChance { get; }

        public MidHighBossRule(string monsterName, string mapFileName, MidHighBossTier tier,
            string rewardName, int rewardChance)
        {
            MonsterName = monsterName?.Trim() ?? "";
            MapFileName = mapFileName?.Trim() ?? "";
            RewardName = rewardName?.Trim() ?? "";
            if (MonsterName.Length == 0 || MapFileName.Length == 0 ||
                !Enum.IsDefined(tier) || rewardChance < 0 || rewardChance > 100 ||
                (rewardChance == 0) != (RewardName.Length == 0))
                throw new ArgumentException("Invalid boss rule, tier or bonus reward.");
            Tier = tier;
            RewardChance = rewardChance;
        }

        public int HealthPercent => Tier switch
        {
            MidHighBossTier.Regional => 100, MidHighBossTier.Elite => 125, MidHighBossTier.Raid => 150,
            _ => 100
        };

        // Power (before native defence, not a final damage multiplier).
        public int PowerPercent(int phase) => Tier switch
        {
            MidHighBossTier.Regional => phase >= 3 ? 110 : phase == 2 ? 105 : 100,
            MidHighBossTier.Elite => phase >= 3 ? 125 : phase == 2 ? 115 : 105,
            MidHighBossTier.Raid => phase >= 3 ? 140 : phase == 2 ? 125 : 110,
            _ => 100
        };

        public static int HealthPhase(int currentHp, int maxHp) =>
            maxHp <= 0 || currentHp <= 0 ? 1 :
            (long)currentHp * 100 <= (long)maxHp * 35 ? 3 :
            (long)currentHp * 100 <= (long)maxHp * 70 ? 2 : 1;

        public static int Scale(int value, int percent)
        {
            if (value <= 0 || percent == 100) return value;
            return (int)Math.Min(int.MaxValue, Math.Max(1L, (long)value * percent / 100));
        }

        public bool RewardRoll(int roll) => roll >= 0 && roll < 100 && roll < RewardChance;

        // A separate roll cannot be repeated by duplicate legacy YieldReward/Die calls.
        public static bool TakeRewardAttempt(ref bool attempted)
        {
            if (attempted) return false;
            attempted = true;
            return true;
        }
    }

    public sealed class MidHighBossPolicy
    {
        private readonly Dictionary<string, MidHighBossRule> _rules =
            new Dictionary<string, MidHighBossRule>(StringComparer.OrdinalIgnoreCase);
        public IEnumerable<MidHighBossRule> Rules => _rules.Values;
        public int Count => _rules.Count;
        private static string Key(string monster, string map) => monster + "\u001f" + map;

        public MidHighBossPolicy(string config)
        {
            if (string.IsNullOrWhiteSpace(config)) return;
            foreach (string value in config.Split(';'))
            {
                string[] fields = value.Split('|');
                if (fields.Length != 5 || !Enum.TryParse(fields[2].Trim(), true, out MidHighBossTier tier) ||
                    !Enum.IsDefined(tier) || !string.Equals(tier.ToString(), fields[2].Trim(), StringComparison.OrdinalIgnoreCase) ||
                    !int.TryParse(fields[4].Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out int chance) ||
                    fields[0].Contains('\u001f') || fields[1].Contains('\u001f'))
                    throw new ArgumentException("BossRules expects Monster|MapFileName|Regional/Elite/Raid|Material|ChancePercent.");
                var rule = new MidHighBossRule(fields[0], fields[1], tier, fields[3], chance);
                if (!_rules.TryAdd(Key(rule.MonsterName, rule.MapFileName), rule))
                    throw new ArgumentException("Duplicate boss/map rule: " + rule.MonsterName + " / " + rule.MapFileName);
            }
        }

        public MidHighBossRule Find(string monsterName, string mapFileName) =>
            _rules.TryGetValue(Key(monsterName, mapFileName), out var rule) ? rule : null;
    }

    // Local eight-direction search; never enters a blocked, safe or transition cell.
    // The game supplies its live cell checks; the caller must still Walk() every step.
    public static class MidHighBossPursuit
    {
        public const int Radius = 12;
        public const int MaxVisited = 256;
        public static long Distance(Point a, Point b) =>
            Math.Max(Math.Abs((long)a.X - b.X), Math.Abs((long)a.Y - b.Y));

        public static List<Point> FindPath(Point start, Point target, Func<Point, bool> passable)
        {
            if (passable == null || Distance(start, target) <= 1 || Distance(start, target) > Radius)
                return null;

            var previous = new Dictionary<Point, Point> { [start] = start };
            var queue = new Queue<Point>();
            queue.Enqueue(start);
            while (queue.Count > 0)
            {
                Point current = queue.Dequeue();
                if (Distance(current, target) == 1)
                {
                    var path = new List<Point>();
                    while (current != start)
                    {
                        path.Add(current);
                        current = previous[current];
                    }
                    path.Reverse();
                    return path;
                }
                for (int dy = -1; dy <= 1; dy++)
                for (int dx = -1; dx <= 1; dx++)
                {
                    if (dx == 0 && dy == 0) continue;
                    long x = (long)current.X + dx, y = (long)current.Y + dy;
                    if (x < int.MinValue || x > int.MaxValue || y < int.MinValue || y > int.MaxValue) continue;
                    var next = new Point((int)x, (int)y);
                    if (next == target || Distance(start, next) > Radius || previous.ContainsKey(next)) continue;
                    if (previous.Count >= MaxVisited) continue;
                    if (!passable(next)) continue;
                    previous.Add(next, current);
                    queue.Enqueue(next);
                }
            }
            return null;
        }
    }
}
