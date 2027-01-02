using Library;
using Library.SystemModels;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Server.Envir
{
    // Resolve only configured DB definitions, never create a map/region or load a map here.
    public sealed class MidHighTreasureSites
    {
        public sealed class Site
        {
            public MapRegion Region { get; }
            public string Hint { get; }
            public MapInfo Map => Region.Map;
            internal Site(MapRegion region, string hint) { Region = region; Hint = hint; }
        }
        private readonly Dictionary<int, Site> _sites = new Dictionary<int, Site>();
        public MidHighTreasurePolicy Policy { get; }
        public int Count => _sites.Count;
        public MidHighTreasureSites(MidHighTreasurePolicy policy, string rules)
        {
            Policy = policy;
            foreach (var rule in MidHighTreasurePolicy.ParseRules(rules))
            {
                var maps = SEnvir.MapInfoList.Binding.Where(m =>
                    string.Equals(m.FileName, rule.MapFile, StringComparison.OrdinalIgnoreCase)).Take(2).ToArray();
                if (maps.Length != 1) throw new ArgumentException("Expected one map: " + rule.MapFile);
                var regions = SEnvir.MapRegionList.Binding.Where(r => r.Map == maps[0] &&
                    string.Equals(r.Description, rule.RegionName, StringComparison.OrdinalIgnoreCase)).Take(2).ToArray();
                if (regions.Length != 1 || regions[0].RegionType != RegionType.Area ||
                    (regions[0].BitRegion != null ? !regions[0].BitRegion.Cast<bool>().Any(x => x) :
                        regions[0].PointRegion == null || regions[0].PointRegion.Length == 0) ||
                    _sites.ContainsKey(regions[0].Index))
                    throw new ArgumentException("Expected unique nonempty Area region: " + rule.RegionName);
                _sites.Add(regions[0].Index, new Site(regions[0], rule.Hint));
            }
        }

        public Site Find(int region) => _sites.TryGetValue(region, out var site) ? site : null;
        private static bool LevelAllowed(Site site, int level) => level >= site.Map.MinimumLevel &&
            (site.Map.MaximumLevel <= 0 || level <= site.Map.MaximumLevel);
        public bool Accessible(Site site, int level) => site != null && LevelAllowed(site, level);

        private List<Site[]> Groups(int level) => _sites.Values.Where(s => LevelAllowed(s, level))
            .GroupBy(s => s.Map).Select(g => g.ToArray()).ToList();
        public int MapCount(int level) => Groups(level).Count;

        public MidHighTreasurePolicy.State Start(string raw, DateTime utc, int character, int level, Random random)
        {
            if (level < Policy.MinimumLevel || !MidHighTreasurePolicy.CanStart(raw, utc, out int xp)) return null;
            var groups = Groups(level);
            int tier = MidHighTreasurePolicy.RollTier(xp, groups.Count, random);
            if (tier < 0) return null;
            int[] route = new int[MidHighTreasurePolicy.TierSteps(tier)];
            for (int i = 0; i < route.Length; i++)
            {
                int index = random.Next(groups.Count);
                var sites = groups[index];
                route[i] = sites[random.Next(sites.Length)].Region.Index;
                groups.RemoveAt(index); // distinct maps; never consecutive overlapping checkpoints
            }
            return Policy.Start(raw, utc, character, tier, route);
        }
    }
}
