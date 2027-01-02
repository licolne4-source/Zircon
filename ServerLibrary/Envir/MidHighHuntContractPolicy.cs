using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Server.Envir
{
    // One account-wide contract per UTC day. An accepted rule is bound to an exact snapshot;
    // editing the config cannot increase an old contract's reward or reduce its goal.
    public sealed class MidHighHuntContractRule
    {
        public string Id { get; }
        public string MapFileName { get; }
        public string MonsterName { get; }
        public int MinLevel { get; }
        public int MaxLevel { get; }
        public int Kills { get; }
        public int Gold { get; }
        public string Key { get; }

        public MidHighHuntContractRule(string id, string map, string monster, int min, int max, int kills, int gold)
        {
            Id = id.Trim();
            MapFileName = map.Trim();
            MonsterName = monster.Trim();
            if (Id.Length == 0 || Id.Length > 32 ||
                !Id.All(c => c >= 'A' && c <= 'Z' || c >= 'a' && c <= 'z' || c >= '0' && c <= '9' || c == '_' || c == '-') ||
                !ValidName(MapFileName) || !ValidName(MonsterName) ||
                min < 1 || max < min || max > 100 || kills < 1 || kills > 1000 ||
                gold < 1 || gold > MidHighHuntContractPolicy.MaxRewardGold)
                throw new ArgumentException("Invalid HuntContract rule: " + id);

            MinLevel = min;
            MaxLevel = max;
            Kills = kills;
            Gold = gold;
            Key = string.Join("|", Id, MapFileName, MonsterName, min.ToString(CultureInfo.InvariantCulture),
                max.ToString(CultureInfo.InvariantCulture), kills.ToString(CultureInfo.InvariantCulture),
                gold.ToString(CultureInfo.InvariantCulture));
        }

        private static bool ValidName(string value) =>
            value.Length > 0 && value.Length <= 100 && !value.Any(char.IsControl) &&
            !value.Contains('|') && !value.Contains(';');

        public bool EligibleLevel(int level) => level >= MinLevel && level <= MaxLevel;
        public bool Matches(string map, string monster) =>
            string.Equals(MapFileName, map, StringComparison.OrdinalIgnoreCase) &&
            string.Equals(MonsterName, monster, StringComparison.OrdinalIgnoreCase);
    }

    public sealed class MidHighHuntContractPolicy
    {
        public const int MaxRewardGold = 1000000;
        public const int MaxOverlevel = 20;
        public const int MaxRules = 128;
        private readonly Dictionary<string, MidHighHuntContractRule> _byKey =
            new Dictionary<string, MidHighHuntContractRule>(StringComparer.OrdinalIgnoreCase);
        private readonly List<MidHighHuntContractRule> _rules = new List<MidHighHuntContractRule>();
        public IEnumerable<MidHighHuntContractRule> Rules => _rules;
        public int Count => _rules.Count;

        public MidHighHuntContractPolicy(string config)
        {
            if (string.IsNullOrWhiteSpace(config)) return;
            var ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (string value in config.Split(';'))
            {
                string[] f = value.Split('|');
                if (_rules.Count >= MaxRules || f.Length != 7 ||
                    !ParseInt(f[3], out int min) || !ParseInt(f[4], out int max) ||
                    !ParseInt(f[5], out int kills) || !ParseInt(f[6], out int gold))
                    throw new ArgumentException("HuntContractRules expects ID|MapFileName|MonsterName|MinLevel|MaxLevel|Kills|Gold.");
                var rule = new MidHighHuntContractRule(f[0], f[1], f[2], min, max, kills, gold);
                if (!ids.Add(rule.Id)) throw new ArgumentException("Duplicate HuntContract ID: " + rule.Id);
                _rules.Add(rule);
                _byKey.Add(rule.Key, rule);
            }
            _rules.Sort((a, b) => StringComparer.OrdinalIgnoreCase.Compare(a.Id, b.Id));
        }

        private static bool ParseInt(string s, out int result) =>
            int.TryParse(s.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out result);

        // Sort by stable ID so reordering config rows alone does not reroll today's offer.
        public MidHighHuntContractRule Offer(int day, int level)
        {
            if (day <= 0) return null;
            var eligible = _rules.Where(r => r.EligibleLevel(level)).ToArray();
            return eligible.Length == 0 ? null : eligible[day % eligible.Length];
        }

        public MidHighHuntContractRule FindAccepted(string key) =>
            !string.IsNullOrEmpty(key) && _byKey.TryGetValue(key, out var rule) ? rule : null;

        public static int UtcDay(DateTime utc) => DateOnly.FromDateTime(utc).DayNumber;
        public static bool CanAccept(int today, int acceptedDay) =>
            today > 0 && acceptedDay >= 0 && acceptedDay < today;
        public static bool CanProgress(int today, int acceptedDay, int character, int acceptedCharacter,
            bool claimed, int progress, int required) =>
            today > 0 && today == acceptedDay && character == acceptedCharacter && !claimed &&
            required > 0 && progress >= 0 && progress < required;
        public static bool CanClaim(int today, int acceptedDay, int character, int acceptedCharacter,
            bool claimed, int progress, int required) =>
            today > 0 && today == acceptedDay && character == acceptedCharacter && !claimed &&
            required > 0 && progress == required;
        public static bool LevelAllowed(int playerLevel, int monsterLevel) =>
            playerLevel > 0 && monsterLevel > 0 && (long)playerLevel - monsterLevel <= MaxOverlevel;
        public static bool CanCreditGold(long balance, int reward) =>
            balance >= 0 && reward > 0 && reward <= MaxRewardGold && balance <= long.MaxValue - reward;
    }
}
