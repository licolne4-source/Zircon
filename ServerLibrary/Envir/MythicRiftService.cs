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
    // Server-thread only. Not connected to a client start request until the entry/rollback path is ready.
    public static class MythicRiftService
    {
        private static readonly MythicRiftRegistry registry = new();

        public static MythicRiftReservation Find(InstanceInfo instance, byte sequence) =>
            instance == null ? null : registry.Find(instance.Index, sequence);

        public static MythicRiftReservation FindPlayer(int characterIndex) => registry.FindPlayer(characterIndex);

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
                member.CurrentMap != leader.CurrentMap || member.TradePartner != null ||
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
                if (item?.Info != profile.KeyItem) continue;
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

        public static void Clear() => registry.Clear();
    }
}
