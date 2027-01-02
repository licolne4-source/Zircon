using System;
using System.Collections.Generic;
using System.Linq;
using Library.SystemModels;

namespace Server.Envir
{
    public sealed class MidHighMutationSites
    {
        private readonly HashSet<(MapInfo Map, MonsterInfo Monster)> _sites = new HashSet<(MapInfo, MonsterInfo)>();
        private readonly HashSet<MapInfo> _maps = new HashSet<MapInfo>();
        public MidHighMutationPolicy Policy { get; }
        public int Count => _sites.Count;
        public int MapCount => _maps.Count;
        public MidHighMutationSites(MidHighMutationPolicy policy, string rules)
        {
            Policy = policy;
            foreach (var rule in MidHighMutationPolicy.ParseRules(rules))
            {
                var maps = SEnvir.MapInfoList.Binding.Where(m =>
                    string.Equals(m.FileName, rule.MapFile, StringComparison.OrdinalIgnoreCase)).Take(2).ToArray();
                var monsters = SEnvir.MonsterInfoList.Binding.Where(m =>
                    string.Equals(m.MonsterName, rule.MonsterName, StringComparison.OrdinalIgnoreCase)).Take(2).ToArray();
                if (maps.Length != 1 || monsters.Length != 1)
                    throw new ArgumentException("Unique map and monster required: " + rule.MapFile + "/" + rule.MonsterName);
                var mob = monsters[0];
                if (maps[0].Dungeon != null || mob.AI != 0 || mob.IsBoss || mob.CanTame || mob.Experience <= 0 ||
                    mob.Level < policy.MinimumMonsterLevel || mob.MoveDelay <= 0 || mob.AttackDelay <= 0 ||
                    !mob.Respawns.Any(r => r.Region?.Map == maps[0] && !r.EventSpawn && r.Count > 0) ||
                    !_sites.Add((maps[0], mob)))
                    throw new ArgumentException("Expected eligible base AI 0 natural respawn: " + rule.MapFile + "/" + rule.MonsterName);
                _maps.Add(maps[0]);
            }
        }
        public bool Contains(MapInfo map, MonsterInfo monster) => map != null && monster != null && _sites.Contains((map, monster));
        public bool HasMap(MapInfo map) => map != null && _maps.Contains(map);
    }
}
