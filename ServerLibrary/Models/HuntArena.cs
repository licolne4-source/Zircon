using Library;
using Library.SystemModels;
using Server.Envir;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;

namespace Server.Models
{
    internal sealed class HuntArena
    {
        private static readonly TimeZoneInfo Warsaw = TimeZoneInfo.FindSystemTimeZoneById("Europe/Warsaw");
        private readonly Map map;
        private readonly Dictionary<PlayerObject, Entry> entries = new();
        private readonly List<HuntTarget> targets = new();
        private MonsterInfo monster;
        private DateTime start, end;
        private bool underway;
        private sealed record Entry(Map Home, Point Location) { public int Score; }

        internal HuntArena(Map map) => this.map = map;

        // Registration is the minute immediately before the scheduled Warsaw wall-clock time.
        internal static DateTime? RegistrationStart(DateTime utc, TimeSpan hour)
        {
            if (hour < TimeSpan.Zero || hour >= TimeSpan.FromDays(1)) return null;
            var localDate = TimeZoneInfo.ConvertTimeFromUtc(utc.AddMinutes(1), Warsaw).Date;
            var localStart = DateTime.SpecifyKind(localDate + hour, DateTimeKind.Unspecified);
            if (Warsaw.IsInvalidTime(localStart)) return null;
            var scheduled = TimeZoneInfo.ConvertTimeToUtc(localStart, Warsaw);
            return utc >= scheduled.AddMinutes(-1) && utc < scheduled ? scheduled : null;
        }

        internal static void CheckRegistration()
        {
            if (Config.ArenaMapIndex <= 0 || Config.ArenaMonsterIndex <= 0 || Config.ArenaGoldPerKill <= 0) return;
            var scheduled = RegistrationStart(SEnvir.Now, Config.ArenaStartWarsaw);
            if (!scheduled.HasValue) return;
            var info = SEnvir.MapInfoList.Binding.FirstOrDefault(x => x.Index == Config.ArenaMapIndex);
            var arena = SEnvir.GetMap(info)?.Arena;
            if (arena == null || arena.start == scheduled.Value) return;
            arena.start = scheduled.Value;
            arena.monster = SEnvir.MonsterInfoList.Binding.FirstOrDefault(x => x.Index == Config.ArenaMonsterIndex);
            if (arena.monster == null || arena.map.ValidCells.Count == 0) return;
            arena.end = arena.start.AddMinutes(2);
            foreach (var player in SEnvir.Players)
                Tell(player, "Hunt Arena opens now! Type @Arena in a safe zone before the start. Two minutes, basic hits only.");
        }

        internal static void Join(PlayerObject player)
        {
            var scheduled = RegistrationStart(SEnvir.Now, Config.ArenaStartWarsaw);
            if (Config.ArenaMapIndex <= 0 || !scheduled.HasValue)
            {
                Tell(player, $"Hunt Arena starts at {Config.ArenaStartWarsaw:hh\\:mm} Warsaw time. Type @Arena in the minute before it starts.");
                return;
            }
            CheckRegistration();
            var info = SEnvir.MapInfoList.Binding.FirstOrDefault(x => x.Index == Config.ArenaMapIndex);
            var arena = SEnvir.GetMap(info)?.Arena;
            if (arena == null || arena.end != scheduled.Value.AddMinutes(2) || arena.monster == null)
            {
                Tell(player, "Hunt Arena is unavailable.");
                return;
            }
            if (player.Dead || !player.InSafeZone || player.CurrentMap.Instance != null || player.CurrentMap == arena.map)
            {
                Tell(player, "Join from a town safe zone while alive.");
                return;
            }
            var home = new Entry(player.CurrentMap, player.CurrentLocation);
            var cell = arena.FreeCell();
            if (cell == null || !player.Teleport(arena.map, cell.Location))
            {
                Tell(player, "Could not enter the arena.");
                return;
            }
            arena.entries.Add(player, home);
            player.SetTimer("Hunt starts", arena.start);
            Tell(player, "Hit the monsters on the square in front of you. One kill = one point.");
        }

        private Cell FreeCell()
        {
            if (map.ValidCells.Count == 0) return null;
            int first = SEnvir.Random.Next(map.ValidCells.Count);
            for (int i = 0; i < map.ValidCells.Count; i++)
            {
                var cell = map.ValidCells[(first + i) % map.ValidCells.Count];
                if (cell.Movements == null && cell.SafeZone == null && cell.Objects?.Any(o => o.Blocking) != true)
                    return cell;
            }
            return null;
        }

        internal void Process()
        {
            if (end != default && SEnvir.Now >= end)
            {
                foreach (var target in targets.ToArray())
                    if (target.Node != null) target.Despawn();
                targets.Clear();
                foreach (var (player, entry) in entries.ToArray())
                {
                    entries.Remove(player);
                    long award = Math.Min((long)entry.Score * Config.ArenaGoldPerKill, long.MaxValue - Math.Max(0, player.Gold.Amount));
                    player.Gold.Amount += award;
                    player.GoldChanged();
                    Tell(player, $"Hunt finished! {entry.Score} kills, {award:N0} gold.");
                    player.Teleport(entry.Home, entry.Location);
                }
                end = default;
                underway = false;
            }
            // Also sends characters who reconnect on the event map back to town.
            foreach (var visitor in map.Players.ToArray())
                if (!entries.ContainsKey(visitor) && visitor.Character.BindPoint?.BindRegion is MapRegion bind && bind.Map != map.Info)
                    visitor.Teleport(bind, null, 0);

            if (entries.Count == 0 || end == default || SEnvir.Now < start) return;
            if (!underway)
            {
                underway = true;
                foreach (var player in entries.Keys)
                {
                    player.SetTimer("Hunt Arena", end);
                    Tell(player, "Go! You have 120 seconds.");
                }
            }

            targets.RemoveAll(t => t.Node == null || t.Dead);
            int desired = Math.Min(40, 4 + entries.Count * 3);
            while (targets.Count < desired)
            {
                var cell = FreeCell();
                if (cell == null) break;
                var target = new HuntTarget { MonsterInfo = monster, Passive = true };
                if (!target.Spawn(map, cell.Location)) break;
                targets.Add(target);
            }
        }

        internal void Swing(PlayerObject player, Point location)
        {
            if (!underway || SEnvir.Now >= end || !entries.TryGetValue(player, out var entry)) return;
            var target = targets.FirstOrDefault(t => t.CurrentMap == map && t.CurrentLocation == location && !t.Dead);
            if (target == null) return;
            targets.Remove(target);
            target.Despawn();
            entry.Score++;
            Tell(player, $"Hunt score: {entry.Score}");
        }

        internal void Leave(PlayerObject player) => entries.Remove(player);

        private static void Tell(PlayerObject player, string message) =>
            player.Connection?.ReceiveChat(message, MessageType.Hint);

        private sealed class HuntTarget : MonsterObject
        {
            public override bool CanAttackTarget(MapObject ob) => false;
            public override int Attacked(MapObject attacker, int power, Element element, bool canReflect = true,
                bool ignoreShield = false, bool canCrit = true, bool canStruck = true) => 0;
            public override bool ApplyPoison(Poison p) => false;
        }
    }
}
