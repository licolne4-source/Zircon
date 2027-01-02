using Library;
using Library.SystemModels;
using Server.DBModels;
using Server.Models;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;

namespace Server.Envir
{
    // One world event on the game thread, never a native RespawnInfo or dungeon instance.
    public sealed class MidHighWorldEventRuntime
    {
        private sealed class Site
        {
            public MidHighWorldEventPolicy.Rule Rule;
            public MapRegion Region;
            public MonsterInfo Template;
        }

        public MidHighWorldEventPolicy Policy { get; }
        private readonly Site[] _sites;
        private Site _site;
        private Map _map;
        private HashSet<Point> _area;
        private readonly List<WorldEventMonster> _mobs = new List<WorldEventMonster>();
        private readonly HashSet<WorldEventMonster> _recorded = new HashSet<WorldEventMonster>();
        private readonly Dictionary<AccountInfo, int> _contribution = new Dictionary<AccountInfo, int>();
        private long _lastMinute = -1;
        private DateTime _lastTick, _deadline, _nextWave, _claimUntil;
        private int _wave, _waveKills, _totalKills, _replacements;
        public long Slot { get; private set; }
        public WorldEventPhase Phase { get; private set; }
        public string Name => _site?.Rule.Name ?? "";
        public string MapName => _site?.Region.Map.Description ?? "";
        public string RegionName => _site?.Region.Description ?? "";
        public int MonsterLevel => _site?.Template.Level ?? 0;
        public int Wave => _site == null ? 0 : _wave + 1;
        public int WaveKills => _waveKills;
        public int WaveGoal => _site?.Rule.Wave(_wave) ?? 0;
        public int TotalKills => _totalKills;
        public int TotalGoal => _site?.Rule.Total ?? 0;
        public int Count => _sites.Length;
        private bool Running => Phase == WorldEventPhase.Fighting || Phase == WorldEventPhase.Intermission;

        public MidHighWorldEventRuntime(MidHighWorldEventPolicy policy, string rules)
        {
            Policy = policy;
            var sites = new List<Site>();
            foreach (var rule in policy.ParseRules(rules))
            {
                var maps = SEnvir.MapInfoList.Binding.Where(m =>
                    string.Equals(m.FileName, rule.MapFile, StringComparison.OrdinalIgnoreCase)).Take(2).ToArray();
                if (maps.Length != 1 || maps[0].Dungeon != null)
                    throw new ArgumentException("Expected one non-dungeon world map: " + rule.MapFile);
                var regions = SEnvir.MapRegionList.Binding.Where(r => r.Map == maps[0] &&
                    string.Equals(r.Description, rule.RegionName, StringComparison.OrdinalIgnoreCase)).Take(2).ToArray();
                if (regions.Length != 1 || regions[0].RegionType != RegionType.Area ||
                    (regions[0].BitRegion != null ? !regions[0].BitRegion.Cast<bool>().Any(x => x) :
                        regions[0].PointRegion == null || regions[0].PointRegion.Length == 0))
                    throw new ArgumentException("Expected a nonempty Area region: " + rule.RegionName);
                var template = MidHighRateRuntime.FindBossHelperTemplate(rule.MonsterName);
                if (template == null || template.AI != 0 || template.Level < 20)
                    throw new ArgumentException("Use a dedicated non-tameable AI 0 template with zero EXP, drops, respawns, quests and events: " + rule.MonsterName);
                int min = Math.Max(Math.Max(policy.MinimumLevel, maps[0].MinimumLevel), template.Level - 15);
                int max = Math.Min(template.Level + 15, maps[0].MaximumLevel <= 0 ? int.MaxValue : maps[0].MaximumLevel);
                if (min > max) throw new ArgumentException("No eligible player levels for " + rule.Name);
                sites.Add(new Site { Rule = rule, Region = regions[0], Template = template });
            }
            _sites = sites.ToArray();
        }

        private void Announce(string message)
        {
            SEnvir.Log("[WorldEvents] " + message);
            foreach (var connection in SEnvir.Connections)
                if (connection.Stage == GameStage.Game && connection.Player != null)
                    connection.ReceiveChat("World Event: " + message, MessageType.System);
        }

        public int SecondsRemaining(DateTime utc)
        {
            DateTime end = Running ? _deadline : Phase == WorldEventPhase.Claim ? _claimUntil : utc;
            return (int)Math.Max(0, Math.Min(3600, Math.Ceiling((end - utc).TotalSeconds)));
        }

        public int Contribution(AccountInfo account) =>
            account != null && _contribution.TryGetValue(account, out int n) ? n : 0;

        public bool CanClaim(AccountInfo account, DateTime utc) => account != null && utc < _claimUntil &&
            Policy.CanClaim(Slot, account.WorldEventLastClaimSlot, Contribution(account), Phase == WorldEventPhase.Claim);

        private void ClearMonsters()
        {
            foreach (var monster in _mobs.ToArray())
                if (monster.Node != null) monster.Despawn();
            _mobs.Clear();
            _recorded.Clear();
        }

        private void Fail(string reason)
        {
            Phase = WorldEventPhase.Failed;
            ClearMonsters();
            _contribution.Clear();
            Announce(Name + " ended: " + reason + ". No rewards.");
        }

        public void Tick(DateTime utc)
        {
            long minute = MidHighWorldEventPolicy.MinuteKey(utc);
            if (_lastMinute < 0)
            {
                // Starting or restarting within a scheduled minute must not replay that event.
                _lastMinute = minute; _lastTick = utc; return;
            }
            if (utc < _lastTick)
            {
                if (Running || Phase == WorldEventPhase.Claim) Fail("server clock changed");
                return;
            }
            _lastTick = utc;
            if (Running && utc >= _deadline && !(Phase == WorldEventPhase.Fighting && _wave == 2 && _waveKills >= WaveGoal))
                Fail("time expired");
            if (Phase == WorldEventPhase.Claim && utc >= _claimUntil)
            {
                Phase = WorldEventPhase.Finished; _contribution.Clear();
            }

            if (minute > _lastMinute)
            {
                _lastMinute = minute;
                if (!Running && Phase != WorldEventPhase.Claim && Policy.TrySlot(utc, out long slot, out long rotation))
                    Start(slot, rotation, utc);
            }

            if (Phase == WorldEventPhase.Intermission && utc >= _nextWave)
            {
                Phase = WorldEventPhase.Fighting;
                Announce(Name + " wave " + Wave + "/3 started.");
                if (!SpawnMissing(WaveGoal)) Fail("insufficient valid spawn cells");
            }
            if (Phase != WorldEventPhase.Fighting) return;

            // All deaths/out-of-region movement handled outside the monster callback.
            foreach (var monster in _mobs.ToArray())
                if (monster.Node == null || monster.Dead || !Inside(monster))
                {
                    if (monster.Node != null) monster.Despawn();
                    _mobs.Remove(monster);
                    _recorded.Remove(monster);
                }

            if (_waveKills >= WaveGoal)
            {
                ClearMonsters();
                if (_wave == 2)
                {
                    Phase = WorldEventPhase.Claim;
                    _claimUntil = utc.AddMinutes(Policy.ClaimMinutes);
                    Announce(Name + " completed! Contributors can claim in town via World Events for " +
                        Policy.ClaimMinutes + " minutes.");
                    return;
                }
                Phase = WorldEventPhase.Intermission;
                _wave++; _waveKills = 0;
                _nextWave = utc.AddSeconds(MidHighWorldEventPolicy.IntermissionSeconds);
                Announce(Name + " next wave in 10 seconds.");
                return;
            }

            int missing = WaveGoal - _waveKills - _mobs.Count;
            if (missing > 0)
            {
                _replacements += missing;
                if (_replacements > MidHighWorldEventPolicy.MaxReplacements || !SpawnMissing(missing))
                    Fail("too many invalid deaths or blocked spawn cells");
            }
        }

        private void Start(long slot, long rotation, DateTime utc)
        {
            ClearMonsters(); _contribution.Clear();
            _site = _sites[(int)(rotation % _sites.Length)];
            Slot = slot; _wave = _waveKills = _totalKills = _replacements = 0;
            _map = null; _area = null;
            _deadline = utc.AddMinutes(Policy.DurationMinutes);
            try
            {
                _map = SEnvir.GetMap(_site.Region.Map);
                if (_map == null || _map.Instance != null || _map.Info.Dungeon != null || _map.Width <= 0 ||
                    _map.Height <= 0) { Fail("map unavailable"); return; }
                var points = _site.Region.GetPoints(_map.Width);
                if (points.Count > 4096) { Fail("Area too large (maximum 4096 cells)"); return; }
                _area = new HashSet<Point>(points.Where(p =>
                {
                    var cell = _map.GetCell(p);
                    return cell != null && cell.SafeZone == null && cell.Movements == null;
                }));
                if (_area.Count < Math.Max(_site.Rule.Wave(0), Math.Max(_site.Rule.Wave(1), _site.Rule.Wave(2))))
                { Fail("not enough suitable Area cells"); return; }
                Phase = WorldEventPhase.Fighting;
                if (!SpawnMissing(WaveGoal)) { Fail("insufficient valid spawn cells"); return; }
                Announce(Name + " started on " + MapName + " / " + RegionName +
                    ". Three waves, " + Policy.DurationMinutes + " minutes. Open World Events.");
            }
            catch (Exception ex)
            {
                SEnvir.Log("[WorldEvents] Start failed: " + ex.Message);
                Fail("map or spawn error");
            }
        }

        private bool SpawnMissing(int count)
        {
            if (_area == null || count <= 0) return false;
            var cells = _area.OrderBy(_ => SEnvir.Random.Next()).ToArray();
            WorldEventMonster monster = null;
            foreach (Point point in cells)
            {
                if (count == 0) break;
                var cell = _map.GetCell(point);
                if (cell == null || cell.SafeZone != null || cell.Movements != null) continue;
                monster ??= new WorldEventMonster(this, _site.Template);
                if (cell.IsBlocking(monster, false) || (cell.Objects != null && cell.Objects.Any(ob => ob.Blocking))) continue;
                _mobs.Add(monster);
                if (!monster.Spawn(_map, point)) { _mobs.Remove(monster); continue; }
                count--;
                monster = null;
            }
            return count == 0;
        }

        internal bool Inside(MapObject ob) => ob?.CurrentMap == _map && _area != null &&
            ob.CurrentCell != null && ob.CurrentCell.SafeZone == null && ob.CurrentCell.Movements == null &&
            !ob.InSafeZone && _area.Contains(ob.CurrentLocation);
        internal bool CanMoveTo(Point point) => _area != null && _area.Contains(point) &&
            _map?.GetCell(point) is Cell cell && cell.SafeZone == null && cell.Movements == null;

        internal bool Active(WorldEventMonster monster) => Phase == WorldEventPhase.Fighting &&
            DateTime.UtcNow < _deadline && _mobs.Contains(monster) && Inside(monster);

        internal PlayerObject Owner(MapObject source) => source as PlayerObject ?? (source as MonsterObject)?.PetOwner;

        internal bool Eligible(PlayerObject player) => player?.Node != null && player.Connection != null &&
            !player.Dead && !player.GameMaster && !player.Observer && !player.Superman &&
            player.Character?.Account != null && !player.Character.Account.GoldBot && !player.Character.Account.ItemBot &&
            Inside(player) && Policy.LevelAllowed(player.Level, MonsterLevel);

        internal bool CanFight(WorldEventMonster monster, MapObject source) =>
            Active(monster) && source?.Node != null && !source.Dead && Inside(source) && Eligible(Owner(source));

        internal void RecordDeath(WorldEventMonster monster, PlayerObject owner, DateTime tagUntil)
        {
            if (!Active(monster) || !monster.Dead || monster.CurrentHP > 0 || !_recorded.Add(monster)) return;
            if (!Eligible(owner) || SEnvir.Now > tagUntil ||
                !Functions.InRange(owner.CurrentLocation, monster.CurrentLocation, Math.Min(12, Config.MaxViewRange))) return;
            if (_waveKills >= WaveGoal) return;
            _waveKills++; _totalKills++;
            var account = owner.Character.Account;
            _contribution[account] = Contribution(account) + 1;
        }
    }
}
