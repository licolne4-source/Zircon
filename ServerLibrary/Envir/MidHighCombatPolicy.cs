using System;
using System.Collections.Generic;
using System.Globalization;

namespace Server.Envir
{
    // One bounded wave per qualifying kill. The radius and delay retain the original values.
    public sealed class MidHighMassacrePolicy
    {
        public const int Radius = 1;
        public const int DelayMilliseconds = 600;
        public int MaxTargets { get; }

        public MidHighMassacrePolicy(int maxTargets)
        {
            if (maxTargets < 1 || maxTargets > 8)
                throw new ArgumentOutOfRangeException(nameof(maxTargets));
            MaxTargets = maxTargets;
        }

        public static bool CanTrigger(bool fromMassacre, bool dead, int currentHP) =>
            !fromMassacre && dead && currentHP < 0;

        public static int OverkillPower(int currentHP, int percent)
        {
            if (currentHP >= 0 || percent <= 0) return 0;
            return (int)Math.Min(int.MaxValue, -(long)currentHP * percent / 100);
        }

        public static bool InRadius(int x, int y, int centerX, int centerY) =>
            Math.Abs((long)x - centerX) <= Radius && Math.Abs((long)y - centerY) <= Radius;

        public IEnumerable<T> LimitDistinct<T>(IEnumerable<T> orderedEligibleTargets)
        {
            var seen = new HashSet<T>();
            foreach (T target in orderedEligibleTargets)
            {
                if (!seen.Add(target)) continue;
                yield return target;
                if (seen.Count == MaxTargets) yield break;
            }
        }
    }

    // Only unambiguous single-skill direct hits: no multiplying shared attack/buff combinations.
    // Generic to keep the arithmetic and configuration parser independently testable.
    public sealed class MidHighSkillDamagePolicy<TSkill> where TSkill : struct, Enum
    {
        private readonly Dictionary<TSkill, (int Pve, int Pvp)> _rates = new();

        public int Count => _rates.Count;

        // Format: FireBall:100:100;Massacre:100:100 (skill:PvE%:PvP%)
        public MidHighSkillDamagePolicy(string entries)
        {
            if (string.IsNullOrWhiteSpace(entries)) return;

            foreach (string entry in entries.Split(';'))
            {
                string[] parts = entry.Split(':');
                if (parts.Length != 3)
                    throw new ArgumentException("Expected Skill:PvePercent:PvpPercent: " + entry);
                string name = parts[0].Trim();
                if (!Enum.TryParse(name, true, out TSkill skill) ||
                    !string.Equals(Enum.GetName(skill), name, StringComparison.OrdinalIgnoreCase) ||
                    EqualityComparer<TSkill>.Default.Equals(skill, default))
                    throw new ArgumentException("Unknown or invalid skill: " + name);

                if (!int.TryParse(parts[1].Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out int pve) ||
                    !int.TryParse(parts[2].Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out int pvp) ||
                    pve < 25 || pve > 200 || pvp < 25 || pvp > 200)
                    throw new ArgumentException("Skill rates must be 25..200: " + entry);

                if (!_rates.TryAdd(skill, (pve, pvp)))
                    throw new ArgumentException("Duplicate skill: " + name);
            }
        }

        public int Scale(int power, IReadOnlyList<TSkill> skills, bool pvp)
        {
            if (power <= 0 || skills == null || skills.Count != 1 ||
                !_rates.TryGetValue(skills[0], out var rate)) return power;

            int percent = pvp ? rate.Pvp : rate.Pve;
            // Keep a positive hit positive, and avoid intermediate integer overflow.
            return (int)Math.Clamp((long)power * percent / 100, 1L, int.MaxValue);
        }
    }
}
