using System;
using System.Runtime.CompilerServices;
using Server.DBModels;

namespace Server.Models
{
    public static class MonsterCodexBonuses
    {
        private sealed class Cache
        {
            public string Snapshot;
            public MonsterCodexProgress Progress;
        }

        private static readonly ConditionalWeakTable<CharacterInfo, Cache> Cached = new();

        private static MonsterCodexProgress GetProgress(CharacterInfo character)
        {
            if (character == null || string.IsNullOrEmpty(character.MonsterCodexData)) return null;
            var cache = Cached.GetValue(character, _ => new Cache());
            if (!string.Equals(cache.Snapshot, character.MonsterCodexData, StringComparison.Ordinal))
            {
                cache.Snapshot = character.MonsterCodexData;
                cache.Progress = MonsterCodexProgress.TryLoad(character, out var progress) ? progress : null;
            }
            return cache.Progress;
        }

        // Restrict combat bonuses to naturally spawned, non-owned monsters.
        public static bool IsWildMonster(MonsterObject monster) =>
            monster?.MonsterInfo != null && monster.PetOwner == null &&
            monster.Master == null && monster.SpawnInfo != null;

        private static int Combined(CharacterInfo character, string normal, string boss, bool isBoss)
        {
            var progress = GetProgress(character);
            if (progress?.SkillRanks == null || progress.SkillRanks.Count == 0) return 0;
            var nodes = MonsterCodexSkillTree.Nodes;
            int percent = MonsterCodexSkillTree.BonusPercent(progress, normal, nodes);
            if (isBoss && boss != null)
                percent += MonsterCodexSkillTree.BonusPercent(progress, boss, nodes);
            return Math.Clamp(percent, 0, 50);
        }

        public static int ScaleDamage(int damage, int percent)
        {
            if (damage <= 0) return damage;
            long adjusted = damage + (long)damage * Math.Clamp(percent, -50, 50) / 100;
            return (int)Math.Clamp(adjusted, 1L, int.MaxValue);
        }

        public static int OutgoingDamage(PlayerObject player, MonsterObject target, int damage) =>
            player == null || !IsWildMonster(target) ? damage :
                ScaleDamage(damage, Combined(player.Character, "pve_damage", "boss_damage", target.MonsterInfo.IsBoss));

        public static int IncomingDamage(PlayerObject player, MonsterObject attacker, int damage) =>
            player == null || !IsWildMonster(attacker) ? damage :
                ScaleDamage(damage, -Combined(player.Character, "pve_resistance", "boss_resistance", attacker.MonsterInfo.IsBoss));

        public static decimal Experience(PlayerObject player, MonsterObject monster, decimal experience)
        {
            if (player == null || !IsWildMonster(monster) || experience <= 0) return experience;
            return experience * (1M + Combined(player.Character, "experience", null, false) / 100M);
        }

        public static decimal DropRate(PlayerObject player, MonsterObject monster, decimal rate)
        {
            if (player == null || !IsWildMonster(monster) || rate <= 0) return rate;
            return rate * (1M + Combined(player.Character, "drop_rate", null, false) / 100M);
        }
    }
}
