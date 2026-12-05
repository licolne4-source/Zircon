using System;
using System.Collections.Generic;
using System.Globalization;
using Server.DBModels;
using Server.Envir;

namespace Server.Models
{
    public sealed record CodexSkillNode(string Id, string Branch, string Settings, string Requires = null, int RequiredRank = 0);
    public sealed record CodexSkillSettings(int MaximumRank, int BaseCost, int BonusPerRank);

    public enum CodexPurchaseResult
    {
        Success, InvalidNode, InvalidProgress, InvalidConfiguration, StaleRank,
        MaximumRank, PrerequisiteMissing, InsufficientPoints
    }

    public enum CodexResetResult
    {
        Success, InvalidProgress, Disabled, InvalidConfiguration, Cooldown, NothingToReset
    }

    public static class MonsterCodexSkillTree
    {
        public static IReadOnlyList<CodexSkillNode> Nodes => Array.AsReadOnly(new CodexSkillNode[]
        {
            new("pve_damage", "Combat", Config.CodexSkillDamage),
            new("boss_damage", "Combat", Config.CodexSkillBossDamage, "pve_damage", 2),
            new("pve_resistance", "Defense", Config.CodexSkillResistance),
            new("boss_resistance", "Defense", Config.CodexSkillBossResistance, "pve_resistance", 2),
            new("experience", "Fortune", Config.CodexSkillExperience),
            new("drop_rate", "Fortune", Config.CodexSkillDropRate, "experience", 2)
        });

        // Settings format: maximum rank:base CP cost:percentage bonus per rank.
        public static bool TryParse(string value, out CodexSkillSettings settings)
        {
            settings = null;
            if (string.IsNullOrWhiteSpace(value)) return false;
            var parts = value.Split(':');
            if (parts.Length != 3 ||
                !int.TryParse(parts[0], NumberStyles.None, CultureInfo.InvariantCulture, out int max) ||
                !int.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out int cost) ||
                !int.TryParse(parts[2], NumberStyles.None, CultureInfo.InvariantCulture, out int bonus) ||
                max < 0 || max > 20 || cost <= 0 || bonus < 0 || (long)max * bonus > 50)
                return false;
            settings = new CodexSkillSettings(max, cost, bonus);
            return true;
        }

        public static CodexPurchaseResult TryPurchase(MonsterCodexProgress progress,
            string id, int expectedRank, IReadOnlyList<CodexSkillNode> nodes)
        {
            if (progress?.SkillRanks == null || progress.EarnedPoints < 0 ||
                progress.SpentPoints < 0 || progress.SpentPoints > progress.EarnedPoints)
                return CodexPurchaseResult.InvalidProgress;

            CodexSkillNode node = null;
            if (nodes != null)
                foreach (var candidate in nodes)
                    if (candidate.Id == id) { node = candidate; break; }
            if (node == null) return CodexPurchaseResult.InvalidNode;
            if (!TryParse(node.Settings, out var settings)) return CodexPurchaseResult.InvalidConfiguration;

            progress.SkillRanks.TryGetValue(id, out int rank);
            if (rank < 0) return CodexPurchaseResult.InvalidProgress;
            if (rank != expectedRank) return CodexPurchaseResult.StaleRank;
            if (rank >= settings.MaximumRank) return CodexPurchaseResult.MaximumRank;

            if (node.Requires != null)
            {
                CodexSkillNode prerequisite = null;
                foreach (var candidate in nodes)
                    if (candidate.Id == node.Requires) { prerequisite = candidate; break; }
                if (prerequisite == null || !TryParse(prerequisite.Settings, out var prerequisiteSettings))
                    return CodexPurchaseResult.InvalidConfiguration;
                progress.SkillRanks.TryGetValue(node.Requires, out int required);
                if (Math.Min(required, prerequisiteSettings.MaximumRank) < node.RequiredRank)
                    return CodexPurchaseResult.PrerequisiteMissing;
            }

            long cost = (long)settings.BaseCost * (rank + 1);
            if (cost > progress.EarnedPoints - progress.SpentPoints)
                return CodexPurchaseResult.InsufficientPoints;

            progress.SkillRanks[id] = rank + 1;
            progress.SpentPoints += cost;
            return CodexPurchaseResult.Success;
        }

        public static CodexPurchaseResult TryPurchase(CharacterInfo character, string id, int expectedRank)
        {
            if (!MonsterCodexProgress.TryLoad(character, out var progress))
                return CodexPurchaseResult.InvalidProgress;
            var result = TryPurchase(progress, id, expectedRank, Nodes);
            if (result == CodexPurchaseResult.Success)
                progress.Save(character);
            return result;
        }

        // This method is called only on the server game thread.
        public static CodexResetResult TryReset(CharacterInfo character)
        {
            if (!MonsterCodexProgress.TryLoad(character, out var progress))
                return CodexResetResult.InvalidProgress;

            var result = TryReset(progress, DateTimeOffset.UtcNow, Config.CodexSkillResetHours);
            if (result == CodexResetResult.Success)
                progress.Save(character);
            return result;
        }

        // Clock injection is reserved for tests; clients never supply a timestamp.
        public static CodexResetResult TryReset(MonsterCodexProgress progress, DateTimeOffset now, int cooldownHours)
        {
            if (progress?.SkillRanks == null || progress.EarnedPoints < 0 ||
                progress.SpentPoints < 0 || progress.SpentPoints > progress.EarnedPoints)
                return CodexResetResult.InvalidProgress;

            if (cooldownHours == 0) return CodexResetResult.Disabled;
            if (cooldownHours < 0 || cooldownHours > 8760)
                return CodexResetResult.InvalidConfiguration;

            if (progress.NextSkillResetUtc.HasValue && now < progress.NextSkillResetUtc.Value)
                return CodexResetResult.Cooldown;

            if (progress.SpentPoints == 0 || progress.SkillRanks.Count == 0)
                return CodexResetResult.NothingToReset;

            DateTimeOffset nextReset;
            try
            {
                nextReset = now.ToUniversalTime().AddHours(cooldownHours);
            }
            catch (ArgumentOutOfRangeException)
            {
                return CodexResetResult.InvalidConfiguration;
            }

            // EarnedPoints and all collection progress remain unchanged.
            progress.SkillRanks.Clear();
            progress.SpentPoints = 0;
            progress.NextSkillResetUtc = nextReset;
            return CodexResetResult.Success;
        }

        // Only called by the validated server-side consumable item-use path.
        internal static CodexResetResult TryResetWithItem(CharacterInfo character)
        {
            if (!MonsterCodexProgress.TryLoad(character, out var progress))
                return CodexResetResult.InvalidProgress;

            var result = TryResetWithItem(progress, Config.CodexItemResetEnabled);
            if (result == CodexResetResult.Success)
                progress.Save(character);
            return result;
        }

        // Pure state transition; the item-use handler must consume one item on success.
        public static CodexResetResult TryResetWithItem(MonsterCodexProgress progress, bool enabled)
        {
            if (!enabled) return CodexResetResult.Disabled;
            if (progress?.SkillRanks == null || progress.EarnedPoints < 0 ||
                progress.SpentPoints < 0 || progress.SpentPoints > progress.EarnedPoints)
                return CodexResetResult.InvalidProgress;

            if (progress.SpentPoints == 0 || progress.SkillRanks.Count == 0)
                return CodexResetResult.NothingToReset;

            progress.SkillRanks.Clear();
            progress.SpentPoints = 0;
            // Do not change NextSkillResetUtc: paid and free resets are independent.
            return CodexResetResult.Success;
        }

        public static int BonusPercent(MonsterCodexProgress progress, string id, IReadOnlyList<CodexSkillNode> nodes)
        {
            if (progress?.SkillRanks == null || nodes == null || string.IsNullOrEmpty(id)) return 0;
            foreach (var node in nodes)
            {
                if (node.Id != id || !TryParse(node.Settings, out var settings)) continue;
                progress.SkillRanks.TryGetValue(id, out int rank);
                if (node.Requires != null)
                {
                    bool eligible = false;
                    foreach (var prerequisite in nodes)
                    {
                        if (prerequisite.Id != node.Requires || !TryParse(prerequisite.Settings, out var requiredSettings))
                            continue;
                        progress.SkillRanks.TryGetValue(node.Requires, out int requiredRank);
                        eligible = Math.Min(requiredRank, requiredSettings.MaximumRank) >= node.RequiredRank;
                        break;
                    }
                    if (!eligible) return 0;
                }
                return Math.Clamp(rank, 0, settings.MaximumRank) * settings.BonusPerRank;
            }
            return 0;
        }
    }
}
