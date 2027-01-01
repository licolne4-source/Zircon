using System;
using System.Collections.Generic;
using System.Drawing;

namespace Server.Envir
{
    [Flags]
    public enum MidHighBossMechanic { GroundStrike = 1, Barrier = 2, Adds = 4 }

    public sealed class MidHighBossMechanicRule
    {
        public string MonsterName { get; }
        public string MapFileName { get; }
        public MidHighBossMechanic Mechanics { get; }
        public string HelperName { get; }
        public bool Has(MidHighBossMechanic mechanic) => (Mechanics & mechanic) != 0;

        public MidHighBossMechanicRule(string monster, string map, string mechanics, string helper)
        {
            MonsterName = monster.Trim();
            MapFileName = map.Trim();
            HelperName = helper.Trim();
            if (MonsterName.Length == 0 || MapFileName.Length == 0 ||
                MonsterName.Contains('\u001f') || MapFileName.Contains('\u001f'))
                throw new ArgumentException("Expected explicit boss and map.");
            MidHighBossMechanic selected = 0;
            foreach (string value in mechanics.Split(','))
            {
                string name = value.Trim();
                if (!Enum.TryParse(name, true, out MidHighBossMechanic flag) ||
                    !Enum.IsDefined(flag) || !string.Equals(flag.ToString(), name, StringComparison.OrdinalIgnoreCase) ||
                    (selected & flag) != 0)
                    throw new ArgumentException("Unknown or duplicate mechanic: " + name);
                selected |= flag;
            }
            Mechanics = selected;
            if (Has(MidHighBossMechanic.Adds) != (HelperName.Length != 0))
                throw new ArgumentException("Adds requires exactly one explicit helper template; otherwise leave helper empty.");
        }
    }

    public sealed class MidHighBossMechanicPolicy
    {
        private readonly Dictionary<string, MidHighBossMechanicRule> _rules =
            new Dictionary<string, MidHighBossMechanicRule>(StringComparer.OrdinalIgnoreCase);
        public IEnumerable<MidHighBossMechanicRule> Rules => _rules.Values;
        public int Count => _rules.Count;
        private static string Key(string monster, string map) => monster + "\u001f" + map;

        public MidHighBossMechanicPolicy(string config)
        {
            if (string.IsNullOrWhiteSpace(config)) return;
            foreach (string value in config.Split(';'))
            {
                string[] fields = value.Split('|');
                if (fields.Length != 4)
                    throw new ArgumentException("BossMechanicRules expects Monster|MapFileName|GroundStrike,Barrier,Adds|Helper.");
                var rule = new MidHighBossMechanicRule(fields[0], fields[1], fields[2], fields[3]);
                if (!_rules.TryAdd(Key(rule.MonsterName, rule.MapFileName), rule))
                    throw new ArgumentException("Duplicate boss mechanic rule: " + rule.MonsterName + " / " + rule.MapFileName);
            }
        }

        public MidHighBossMechanicRule Find(string monster, string map) =>
            _rules.TryGetValue(Key(monster, map), out var rule) ? rule : null;

        public const int WarningMilliseconds = 3500;
        public const int ImpactGraceMilliseconds = 500;
        public const int BarrierSeconds = 7;
        public const int HelperLifetimeSeconds = 30;
        public const int CastRange = 8;
        public static int CooldownSeconds(MidHighBossTier tier) => tier switch
        {
            MidHighBossTier.Elite => 16, MidHighBossTier.Raid => 14, _ => 18
        };
        public static int HelperCount(MidHighBossTier tier) => tier switch
        {
            MidHighBossTier.Elite => 3, MidHighBossTier.Raid => 4, _ => 2
        };
        public static int GroundPower(int playerMaxHp, MidHighBossTier tier) =>
            playerMaxHp <= 0 ? 0 : MidHighBossRule.Scale(playerMaxHp, tier switch
            {
                MidHighBossTier.Elite => 12, MidHighBossTier.Raid => 16, _ => 8
            });
        public static int BarrierDamage(int power) => MidHighBossRule.Scale(power, 60);
        public static bool IsMarked(Point center, Point target) =>
            MidHighBossPursuit.Distance(center, target) <= 1;
        public static bool CanResolve(DateTime now, DateTime due) =>
            now >= due && now <= due.AddMilliseconds(ImpactGraceMilliseconds);
        public static bool TakePhaseAction(ref bool used, int phase, int required)
        {
            if (used || phase < required) return false;
            used = true;
            return true;
        }
    }
}
