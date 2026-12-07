using System;
using System.Linq;
using Library;
using Library.Network;
using Library.SystemModels;
using Server.DBModels;
using Server.Models;
using S = Library.Network.ServerPackets;

namespace Server.Envir
{
    // Server-thread only. Entry is explicitly restricted to test-server mode.
    public static class MythicRiftService
    {
        private static readonly MythicRiftRegistry registry = new();
        private static MythicRiftReservation entering;
        public static bool TestEntryEnabled => Config.TestServer && Config.EnableMythicRiftTestEntry;

        public static MythicRiftReservation Find(InstanceInfo instance, byte sequence) =>
            instance == null ? null : registry.Find(instance.Index, sequence);

        public static MythicRiftReservation FindPlayer(int characterIndex) => registry.FindPlayer(characterIndex);

        public static bool IsDedicated(InstanceInfo instance) =>
            TestEntryEnabled && instance != null && SEnvir.MythicRiftInfoList != null &&
            SEnvir.MythicRiftInfoList.Binding.Any(x => x.Enabled && x.Instance == instance);

        public static bool CanEnter(PlayerObject player, Map destination)
        {
            if (destination == null) return false;
            var reservation = Find(destination.Instance, destination.InstanceSequence);
            if (reservation == null) return !IsDedicated(destination.Instance);
            if (player?.Character == null) return false;
            return reservation.AllowsEntry(player.Character.Index, reservation == entering,
                player.CurrentMap?.Instance == destination.Instance && player.CurrentMap.InstanceSequence == destination.InstanceSequence);
        }

        public static InstanceResult TryStart(InstanceInfo instance, PlayerObject leader)
        {
            if (!IsDedicated(instance) || entering != null || !IsLive(leader)) return InstanceResult.Invalid;
            var profiles = SEnvir.MythicRiftInfoList.Binding.Where(x => x.Enabled && x.Instance == instance).ToArray();
            if (profiles.Length != 1 || profiles[0].Validate() != null) return InstanceResult.Invalid;
            var profile = profiles[0];
            if (!TryFindKey(leader, profile, out _, out _)) return InstanceResult.MissingItem;
            var maps = SEnvir.GetInstance(instance);
            if (maps == null) return InstanceResult.Invalid;
            int index = Array.FindIndex(maps, x => x == null);
            if (index < 0 || index > byte.MaxValue) return InstanceResult.NoSlots;
            byte sequence = (byte)index;
            var reservation = TryReserve(profile, leader, sequence);
            if (reservation == null) return InstanceResult.Invalid;
            var origins = SEnvir.Players.Where(p => p.Character != null && reservation.Participants.Contains(p.Character.Index))
                .Select(p => (Player: p, Map: p.CurrentMap, Location: p.CurrentLocation)).ToArray();
            bool success = false;
            entering = reservation;
            try
            {
                if (origins.Length != reservation.Participants.Count ||
                    origins.Any(x => !IsLive(x.Player) || x.Player.Fishing ||
                        x.Map?.GetCell(x.Location) == null || x.Map.GetCell(x.Location).Movements != null))
                    return InstanceResult.Invalid;

                if (SEnvir.LoadInstance(instance, sequence) == null) return InstanceResult.NoMap;
                var destination = SEnvir.GetMap(instance.ConnectRegion.Map, instance, sequence);
                if (destination == null) return InstanceResult.NoMap;
                var entryCells = instance.ConnectRegion.PointList.Where(p =>
                    destination.GetCell(p) is { } cell && cell.Movements == null).ToArray();
                if (entryCells.Length == 0) return InstanceResult.NoMap;
                foreach (var origin in origins)
                {
                    if (!CanEnterMapLevel(origin.Player, destination)) return InstanceResult.InsufficientLevel;
                }

                foreach (var origin in origins)
                {
                    var point = entryCells[SEnvir.Random.Next(entryCells.Length)];
                    if (!origin.Player.Teleport(destination, point) ||
                        origin.Player.CurrentMap != destination) return InstanceResult.NoMap;
                }

                // Records are provisional until activation; rollback removes them without cooldown.
                foreach (var origin in origins) instance.UserRecord.Add(origin.Player.Name, sequence);
                if (!TryActivate(reservation, profile, leader)) return InstanceResult.Invalid;
                success = true;
                DateTime expiry = SEnvir.Now.Add(reservation.Run.Remaining);
                foreach (var room in maps[sequence].Values) room.InstanceExpiry = expiry;
                foreach (var origin in origins)
                {
                    try
                    {
                        origin.Player.SetTimer("Map", expiry);
                        origin.Player.Connection.ReceiveChatWithObservers(_ => "Mythic Rift +1 started (test mode).", MessageType.System);
                    }
                    catch (Exception ex) { SEnvir.Log("Mythic Rift start notification: " + ex.Message); }
                }
                return InstanceResult.Success;
            }
            catch (Exception ex)
            {
                SEnvir.Log("Mythic Rift start failed: " + ex);
                return success ? InstanceResult.Success : InstanceResult.Invalid;
            }
            finally
            {
                entering = null;
                if (!success)
                {
                    // Inspect actual positions, including a teleport that returned false after moving.
                    foreach (var origin in origins)
                    {
                        try
                        {
                            if (origin.Player.CurrentMap?.Instance == instance &&
                                origin.Player.CurrentMap.InstanceSequence == sequence)
                                origin.Player.Teleport(origin.Map, origin.Location);
                        }
                        catch (Exception ex) { SEnvir.Log("Mythic Rift rollback: " + ex.Message); }
                        if (instance.UserRecord.TryGetValue(origin.Player.Name, out byte recorded) && recorded == sequence)
                            instance.UserRecord.Remove(origin.Player.Name);
                    }
                    // Native unload is guarded against dropping occupied Rift maps. Pending runs are retried.
                    try
                    {
                        if (maps[sequence] != null) SEnvir.UnloadInstance(instance, sequence);
                        else Release(instance, sequence, reservation.Id);
                    }
                    catch (Exception ex) { SEnvir.Log("Mythic Rift cleanup will retry: " + ex.Message); }
                }
            }
        }

        private static bool CanEnterMapLevel(PlayerObject player, Map map)
        {
            if (map.Info.MinimumLevel > player.Level || (map.Info.MaximumLevel > 0 && map.Info.MaximumLevel < player.Level)) return false;
            var required = map.Info.RequiredClass;
            if (required == RequiredClass.None || required == RequiredClass.All) return true;
            var flag = player.Class switch
            {
                MirClass.Warrior => RequiredClass.Warrior, MirClass.Wizard => RequiredClass.Wizard,
                MirClass.Taoist => RequiredClass.Taoist, MirClass.Assassin => RequiredClass.Assassin,
                _ => RequiredClass.None
            };
            return flag != RequiredClass.None && (required & flag) == flag;
        }

        public static bool ShouldClose(InstanceInfo instance, byte sequence)
        {
            var reservation = Find(instance, sequence);
            if (reservation == null) return false;
            if (!reservation.Active) return reservation != entering;
            reservation.Run.Tick(reservation.Elapsed);
            return reservation.Run.Status != MythicRiftStatus.Active;
        }

        public static void RecordPlayerDeath(PlayerObject player)
        {
            var map = player?.CurrentMap;
            if (map?.Instance == null || player.Character == null) return;
            var reservation = Find(map.Instance, map.InstanceSequence);
            if (reservation?.Run == null || !reservation.Participants.Contains(player.Character.Index)) return;
            if (!reservation.Run.RecordDeath(reservation.Elapsed)) return;
            var maps = SEnvir.GetInstance(map.Instance);
            if (maps == null || maps[map.InstanceSequence] == null) return;
            DateTime expiry = SEnvir.Now.Add(reservation.Run.Remaining);
            foreach (var room in maps[map.InstanceSequence].Values)
            {
                room.InstanceExpiry = expiry;
                foreach (var member in room.Players)
                {
                    if (member.Character == null || !reservation.Participants.Contains(member.Character.Index)) continue;
                    try { member.SetTimer("Map", expiry); }
                    catch (Exception ex) { SEnvir.Log("Mythic Rift timer notification: " + ex.Message); }
                }
            }
        }

        private static bool IsLive(PlayerObject player) =>
            player?.Character != null && player.Connection != null && player.Node != null &&
            player.CurrentMap != null && !player.Dead;

        // Snapshot the actual native group; the client cannot supply a roster or a difficulty.
        // Entry tokens are ordinary configured items; only level 1 is supported until persistent key progression is added.
        public static MythicRiftReservation TryReserve(MythicRiftInfo profile, PlayerObject leader, byte sequence)
        {
            if (profile == null || !profile.Enabled || profile.Validate() != null || !IsLive(leader)) return null;
            var instance = profile.Instance;
            var maps = SEnvir.GetInstance(instance);
            if (maps == null || sequence >= maps.Length || maps[sequence] != null) return null;
            if (SEnvir.MythicRiftInfoList == null || !SEnvir.MythicRiftInfoList.Binding.Contains(profile) ||
                SEnvir.MythicRiftInfoList.Binding.Count(x => x.Enabled && x.Instance == instance) != 1) return null;

            PlayerObject[] members;
            if (instance.Type == InstanceType.Group)
            {
                if (leader.GroupMembers == null || leader.GroupMembers.Count == 0 || leader.GroupMembers[0] != leader) return null;
                members = leader.GroupMembers.ToArray();
            }
            else if (instance.Type == InstanceType.Player) members = new[] { leader };
            else return null;

            if ((instance.MinPlayerCount > 0 && members.Length < instance.MinPlayerCount) ||
                (instance.MaxPlayerCount > 0 && members.Length > instance.MaxPlayerCount)) return null;
            if (members.Any(member => !IsLive(member) || member.CurrentMap.Instance != null ||
                member.CurrentMap != leader.CurrentMap || member.TradePartner != null || member.Fishing ||
                member.Level < profile.MinimumCharacterLevel ||
                (instance.MinPlayerLevel > 0 && member.Level < instance.MinPlayerLevel) ||
                (instance.MaxPlayerLevel > 0 && member.Level > instance.MaxPlayerLevel) ||
                (instance.SafeZoneOnly && !member.InSafeZone) ||
                instance.UserRecord.ContainsKey(member.Name) ||
                (instance.UserCooldown.TryGetValue(member.Name, out var cooldown) && cooldown > SEnvir.Now))) return null;

            if (!TryFindKey(leader, profile, out _, out _)) return null;
            return registry.Reserve(profile.Index, instance.Index, sequence, leader.Character.Index,
                members.Select(x => x.Character.Index), 1, profile.MaximumRiftLevel, profile.MonsterTarget, profile.BossTarget,
                TimeSpan.FromMinutes(profile.TimeLimitMinutes), TimeSpan.FromSeconds(profile.DeathPenaltySeconds), profile.TierTable);
        }

        // Must be called synchronously after successful native load and teleport for every participant.
        // A failed activation has no key deduction; caller must unload/rollback and release the reservation.
        public static bool TryActivate(MythicRiftReservation reservation, MythicRiftInfo profile, PlayerObject leader)
        {
            if (reservation == null || profile == null || !profile.Enabled || profile.Validate() != null || !IsLive(leader) ||
                reservation.ProfileIndex != profile.Index || reservation.InstanceIndex != profile.Instance.Index ||
                reservation.LeaderIndex != leader.Character.Index ||
                Find(profile.Instance, reservation.Sequence) != reservation) return false;

            var maps = SEnvir.GetInstance(profile.Instance);
            if (maps == null || reservation.Sequence >= maps.Length || maps[reservation.Sequence] == null) return false;
            var loaded = maps[reservation.Sequence];
            var inside = loaded.Values.SelectMany(x => x.Players).ToArray();
            // The native slot must contain exactly the reserved players, with no outside participant.
            if (inside.Length != reservation.Participants.Count ||
                !inside.All(p => IsLive(p) && p.CurrentMap.Instance == profile.Instance &&
                    p.CurrentMap.InstanceSequence == reservation.Sequence && reservation.Participants.Contains(p.Character.Index)) ||
                inside.Select(p => p.Character.Index).Distinct().Count() != inside.Length) return false;

            return reservation.TryActivate(id => inside.Any(p => p.Character.Index == id),
                () => ConsumeKey(leader, profile));
        }

        private static bool TryFindKey(PlayerObject leader, MythicRiftInfo profile, out int slot, out UserItem key)
        {
            slot = -1; key = null;
            if (profile?.KeyItem == null || leader?.Inventory == null || leader.TradePartner != null) return false;
            for (int i = 0; i < leader.Inventory.Length; i++)
            {
                var item = leader.Inventory[i];
                if (item == null || item.Info != profile.KeyItem) continue;
                bool blocked = (item.Flags & (UserItemFlags.Locked | UserItemFlags.Marriage | UserItemFlags.QuestItem)) != 0 ||
                    leader.TradeItems.ContainsKey(item);
                bool expired = (item.Flags & UserItemFlags.Expirable) != 0 && item.ExpireTime <= TimeSpan.Zero;
                if (!MythicRiftKeyPolicy.CanConsume(profile.KeyItem.Index, item.Info.Index, item.Count,
                    blocked, expired, item.Character == leader.Character && item.Slot == i)) continue;
                slot = i; key = item; return true;
            }
            return false;
        }

        private static bool ConsumeKey(PlayerObject leader, MythicRiftInfo profile)
        {
            if (!TryFindKey(leader, profile, out int slot, out var key)) return false;
            long remaining = key.Count - 1;
            if (remaining > 0) key.Count = remaining;
            else
            {
                leader.RemoveItem(key);
                leader.Inventory[slot] = null;
                key.Delete();
            }

            // Do not turn a successful deduction into a failed activation because of a notification error.
            try
            {
                leader.Enqueue(new S.ItemChanged { Link = new CellLinkInfo { GridType = GridType.Inventory, Slot = slot, Count = remaining }, Success = true });
                leader.RefreshWeight();
            }
            catch (Exception ex) { SEnvir.Log("Mythic Rift key notification: " + ex.Message); }
            return true;
        }

        public static bool Release(InstanceInfo instance, byte sequence, Guid id) =>
            instance != null && registry.Release(instance.Index, sequence, id);

        public static void OnUnload(InstanceInfo instance, byte sequence)
        {
            var reservation = Find(instance, sequence);
            if (reservation != null) Release(instance, sequence, reservation.Id);
        }

        public static void Clear() { entering = null; registry.Clear(); }
    }
}
