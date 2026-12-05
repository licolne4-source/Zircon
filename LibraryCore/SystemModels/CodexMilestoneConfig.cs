using System;
using System.Collections.Generic;
using System.Globalization;

namespace Library.SystemModels
{
    public static class CodexMilestoneConfig
    {
        public const int MaximumMilestones = 32;

        // Empty means use the normal monster or boss defaults.
        // Format: requiredKills:points,requiredKills:points
        public static bool TryParse(string value, out List<(int Kills, int Points)> milestones)
        {
            milestones = new();
            if (string.IsNullOrWhiteSpace(value)) return true;
            if (value.Length > 1024) return false;

            var entries = value.Split(',');
            if (entries.Length > MaximumMilestones) return false;
            int previous = 0;
            foreach (string entry in entries)
            {
                var pair = entry.Split(':');
                if (pair.Length != 2 ||
                    !int.TryParse(pair[0].Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out int kills) ||
                    !int.TryParse(pair[1].Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out int points) ||
                    kills <= previous)
                {
                    milestones.Clear();
                    return false;
                }

                milestones.Add((kills, points));
                previous = kills;
            }

            return true;
        }
    }
}
