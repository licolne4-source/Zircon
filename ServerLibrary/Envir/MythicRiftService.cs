using System;
using System.Collections.Generic;
using System.Drawing;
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
        private static readonly System.Diagnostics.Stopwatch tickClock = System.Diagnostics.Stopwatch.StartNew();
        private static readonly Dictionary<Guid, TimeSpan> closeAfter = new();
        private static TimeSpan nextTick;
        private static readonly Dictionary<Guid, VolcanicState> volcanic = new();
        private sealed class VolcanicState
        {
            public TimeSpan Next = TimeSpan.FromSeconds(12);
            public TimeSpan Detonate;
            public PlayerObject Target;
            public MonsterObject Source;
            public Map Map;
            public Point Cell;
        }
        public static bool TestEntryEnabled => Config.TestServer && Config.EnableMythicRiftTestEntry;

        public static MythicRiftReservation Find(InstanceInfo instance, byte sequence) =>
            instance == null ? null : registry.Find(instance.Index, sequence);

        public static MythicRiftReservation FindPlayer(int characterIndex) => registry.FindPlayer(characterIndex);

        public static bool IsDedicated(InstanceInfo instance) =>
            instance != null && SEnvir.MythicRiftInfoList != null &&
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

        public static InstanceResult TryStart(InstanceInfo instance, PlayerObject leader, int requestedLevel = 0)
        {
            if (!TestEntryEnabled || !IsDedicated(instance) || entering != null || !IsLive(leader)) return InstanceResult.Invalid;
            var profiles = SEnvir.MythicRiftInfoList.Binding.Where(x => x.Enabled && x.Instance == instance).ToArray();
            if (profiles.Length != 1 || profiles[0].Validate() != null) return InstanceResult.Invalid;
            var profile = profiles[0];
            if (Config.EnableMythicRiftTestRewards &&
                (!MythicRiftRewardService.ValidItem(profile.RewardItem, MythicRiftRewards.Quantity(profile.RewardCount, profile.RewardBonusPerBand, profile.MaximumRiftLevel)) ||
                 !MythicRiftRewardService.ValidItem(profile.TokenItem, MythicRiftRewards.TokenQuantity(profile.TokensPerLevel, profile.MaximumRiftLevel))))
                return InstanceResult.Invalid;
            if (!TryFindKey(leader, profile, out _, out _)) return InstanceResult.MissingItem;
            var maps = SEnvir.GetInstance(instance);
            if (maps == null) return InstanceResult.Invalid;
            int index = Array.FindIndex(maps, x => x == null);
            if (index < 0 || index > byte.MaxValue) return InstanceResult.NoSlots;
            byte sequence = (byte)index;
            var reservation = TryReserve(profile, leader, sequence, requestedLevel);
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

                if (!Populate(reservation, profile))
                {
                    leader.Connection.ReceiveChatWithObservers(_ => "Rift objectives cannot be met by the initial monster population. Check the respawn configuration.", MessageType.System);
                    return InstanceResult.Invalid;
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
                        MythicRiftClientService.SendState(origin.Player);
                        origin.Player.Connection.ReceiveChatWithObservers(_ => $"Mythic Rift +{reservation.Run.Level} started (test mode). Affixes: {reservation.Affixes}", MessageType.System);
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

        // Native timed/event respawns are excluded. Each eligible definition is populated once before entry.
        private static bool Populate(MythicRiftReservation reservation, MythicRiftInfo profile)
        {
            var definitions = SEnvir.Spawns.Where(s => s.CurrentMap?.Instance == profile.Instance &&
                s.CurrentMap.InstanceSequence == reservation.Sequence &&
                s.CurrentMap.RespawnIndex == s.Info.RespawnIndex && !s.Info.EventSpawn && s.Info.Delay < 1000000)
                .GroupBy(s => (s.CurrentMap.Info.Index, s.Info.Index)).Select(g => g.First()).ToArray();

            long total = definitions.Sum(s => (long)Math.Max(0, s.Info.Count));
            if (total <= 0 || total > MythicRiftReservation.MaximumPopulation) return false;

            foreach (var spawn in definitions)
            {
                var cells = spawn.Info.Region.PointList.Where(p =>
                    spawn.CurrentMap.GetCell(p) is { } cell && cell.Movements == null).ToArray();
                if (cells.Length == 0) continue;
                for (int i = 0; i < spawn.Info.Count; i++)
                {
                    var monster = MonsterObject.GetMonster(spawn.Info.Monster);
                    if (monster == null) return false;
                    monster.RiftRunId = reservation.Id;
                    monster.RiftSpawnToken = Guid.NewGuid();
                    monster.SpawnInfo = spawn;
                    monster.DropSet = spawn.Info.DropSet;
                    // Unlike the native region overload, the direct overload reports actual spawn success.
                    if (!monster.Spawn(spawn.CurrentMap, cells[SEnvir.Random.Next(cells.Length)]))
                    {
                        monster.SpawnInfo = null;
                        continue;
                    }
                    spawn.AliveCount++;
                    bool boss = monster.MonsterInfo.IsBoss;
                    // Other boss types still spawn but never count towards a specific boss objective.
                    if (boss && profile.RequiredBoss != null && monster.MonsterInfo != profile.RequiredBoss) continue;
                    if (!reservation.RegisterSpawn(monster.RiftSpawnToken, boss)) return false;
                }
            }
            return reservation.ObjectivesReachable;
        }

        public static MythicRiftTier GetMonsterTier(MonsterObject monster)
        {
            if (monster == null || monster.PetOwner != null || monster.RiftRunId == Guid.Empty) return null;
            var map = monster.CurrentMap;
            var reservation = map == null ? null : Find(map.Instance, map.InstanceSequence);
            return reservation != null && reservation.Id == monster.RiftRunId ? reservation.Tier : null;
        }

        public static bool CanMoveRiftMonster(MonsterObject monster, Map destination)
        {
            if (destination == null) return false;
            var target = Find(destination.Instance, destination.InstanceSequence);
            if (monster.RiftRunId != Guid.Empty) return target?.Id == monster.RiftRunId;
            if (target == null) return monster.CurrentMap == null ||
                Find(monster.CurrentMap.Instance, monster.CurrentMap.InstanceSequence) == null || monster.PetOwner != null;
            return monster.PetOwner?.Character != null && target.Participants.Contains(monster.PetOwner.Character.Index);
        }

        public static bool PrepareMonsterSpawn(MonsterObject monster, Map destination)
        {
            var reservation = Find(destination.Instance, destination.InstanceSequence);
            if (reservation == null) return monster.RiftRunId == Guid.Empty;
            if (monster.RiftRunId != Guid.Empty) return monster.RiftRunId == reservation.Id;
            if (monster.PetOwner != null) return monster.PetOwner.Character != null &&
                reservation.Participants.Contains(monster.PetOwner.Character.Index);
            // Secondary summons receive scaling and isolation but no objective token.
            monster.RiftRunId = reservation.Id;
            return true;
        }

        public static void RecordMonsterDeath(MonsterObject monster)
        {
            var map = monster?.CurrentMap;
            var owner = monster?.EXPOwner;
            if (map?.Instance == null || monster.RiftRunId == Guid.Empty || monster.PetOwner != null ||
                monster.Master != null || !IsLive(owner) || owner.CurrentMap != map ||
                !Functions.InRange(owner.CurrentLocation, monster.CurrentLocation, Config.MaxViewRange)) return;
            var reservation = Find(map.Instance, map.InstanceSequence);
            if (reservation?.Run == null || reservation.Id != monster.RiftRunId ||
                !reservation.RecordPopulationKill(monster.RiftSpawnToken, owner.Character.Index, reservation.Elapsed)) return;

            var run = reservation.Run;
            if (run.Status == MythicRiftStatus.Completed)
            {
                SaveCompletion(reservation, map);
                var profile = SEnvir.MythicRiftInfoList.Binding.FirstOrDefault(x => x.Index == reservation.ProfileIndex);
                try { MythicRiftWeeklyService.RecordCompletion(reservation, profile, map); }
                catch (Exception ex) { SEnvir.Log("Rift ranking: " + ex); }
                try { MythicRiftRewardService.QueueCompletion(reservation, profile, map); }
                catch (Exception ex) { SEnvir.Log("Rift completion rewards: " + ex); }
            }
            string message = run.Status == MythicRiftStatus.Completed
                ? $"Mythic Rift completed! Unlock up to +{reservation.NextKeyLevel} for eligible participants."
                : $"Rift progress: Monsters {run.MonstersKilled}/{run.MonsterTarget} | Bosses {run.BossesKilled}/{run.BossTarget}";
            foreach (var member in SEnvir.Players.Where(p => p.Character != null && reservation.Participants.Contains(p.Character.Index) &&
                p.CurrentMap?.Instance == map.Instance && p.CurrentMap.InstanceSequence == map.InstanceSequence))
            {
                try { MythicRiftClientService.SendState(member); member.Connection?.ReceiveChatWithObservers(_ => message, MessageType.System); }
                catch (Exception ex) { SEnvir.Log("Mythic Rift progress notification: " + ex.Message); }
            }
            if (run.Status == MythicRiftStatus.Completed)
                SEnvir.Log($"Mythic Rift {reservation.Id} completed at +{run.Level}, completion unlock +{reservation.NextKeyLevel}.");
        }

        internal static int GetEntryLevel(CharacterInfo character, MythicRiftInfo profile)
        {
            var progress = character.MythicRiftProgress?.FirstOrDefault(p => p.Profile == profile);
            return MythicRiftProgression.EntryLevel(progress?.UnlockedLevel ?? 1, profile.MaximumRiftLevel);
        }

        // Completion is credited only to original participants still in this instance.
        // MirDB persists through its normal user database save cycle.
        private static void SaveCompletion(MythicRiftReservation reservation, Map map)
        {
            var run = reservation.Run;
            if (run?.Status != MythicRiftStatus.Completed || SEnvir.UserMythicRiftProgressList == null) return;
            var profile = SEnvir.MythicRiftInfoList.Binding.FirstOrDefault(x => x.Index == reservation.ProfileIndex);
            if (profile == null) return;
            var runId = reservation.Id.ToString("N");
            foreach (var member in SEnvir.Players.Where(p => p.Character != null &&
                reservation.Participants.Contains(p.Character.Index) &&
                p.CurrentMap?.Instance == map.Instance && p.CurrentMap.InstanceSequence == map.InstanceSequence).ToArray())
            {
                try
                {
                    var progress = member.Character.MythicRiftProgress.FirstOrDefault(p => p.Profile == profile);
                    if (progress?.LastCompletedRun == runId) continue;
                    if (progress == null)
                    {
                        progress = SEnvir.UserMythicRiftProgressList.CreateNewObject();
                        progress.Character = member.Character;
                        progress.Profile = profile;
                    }
                    progress.UnlockedLevel = MythicRiftProgression.Unlock(progress.UnlockedLevel, run.Level, reservation.NextKeyLevel, reservation.MaximumLevel);
                    progress.HighestCompletedLevel = Math.Max(progress.HighestCompletedLevel, run.Level);
                    progress.LastCompletedRun = runId;
                }
                catch (Exception ex) { SEnvir.Log("Mythic Rift progression failed: " + ex.Message); }
            }
        }

        public static MythicRiftAffix GetMonsterAffixes(MonsterObject monster)
        {
            if (GetMonsterTier(monster) == null) return MythicRiftAffix.None;
            return Find(monster.CurrentMap.Instance, monster.CurrentMap.InstanceSequence).Affixes;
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

        private static void ProcessVolcanic(MythicRiftReservation reservation, InstanceInfo instance)
        {
            if (!MythicRiftAffixes.Has(reservation.Affixes, MythicRiftAffix.Volcanic)) return;
            if (!volcanic.TryGetValue(reservation.Id, out var state))
                volcanic.Add(reservation.Id, state = new VolcanicState());

            var elapsed = reservation.Elapsed;
            if (state.Target != null)
            {
                if (elapsed < state.Detonate) return;
                var target = state.Target;
                var source = state.Source;
                var map = state.Map;
                var cell = state.Cell;
                state.Target = null; state.Source = null; state.Map = null;
                if (!IsLive(target) || target.InSafeZone || target.CurrentMap != map || target.CurrentLocation != cell ||
                    !reservation.Participants.Contains(target.Character.Index) || source?.Node == null || source.Dead ||
                    source.PetOwner != null || source.CurrentMap != map || source.RiftRunId != reservation.Id || !source.CanAttackTarget(target) ||
                    !Functions.InRange(source.CurrentLocation, cell, Config.MaxViewRange)) return;
                // Normal damage processing; no unmitigated instant kill. Warning is currently chat-only.
                int power = Math.Max(1, MythicRiftAffixes.Percent(target.Stats[Stat.Health], 12));
                source.Attack(target, power, Element.Fire);
                return;
            }

            if (elapsed < state.Next) return;
            state.Next = elapsed + TimeSpan.FromSeconds(12);
            var candidates = SEnvir.Players.Where(p => IsLive(p) && !p.InSafeZone &&
                reservation.Participants.Contains(p.Character.Index) && p.CurrentMap.Instance == instance &&
                p.CurrentMap.InstanceSequence == reservation.Sequence).OrderBy(_ => SEnvir.Random.Next()).ToArray();

            foreach (var target in candidates)
            {
                var source = target.CurrentMap.Objects.OfType<MonsterObject>().FirstOrDefault(m =>
                    m.RiftRunId == reservation.Id && m.Node != null && !m.Dead && m.PetOwner == null &&
                    Functions.InRange(m.CurrentLocation, target.CurrentLocation, 6) && m.CanAttackTarget(target));
                if (source == null) continue;
                state.Target = target; state.Source = source; state.Map = target.CurrentMap;
                state.Cell = target.CurrentLocation; state.Detonate = elapsed + TimeSpan.FromSeconds(2);
                target.Connection.ReceiveChatWithObservers(_ => "VOLCANIC! Move away from your current tile within 2 seconds.", MessageType.System);
                break;
            }
        }

        public static bool ShouldClose(InstanceInfo instance, byte sequence)
        {
            var reservation = Find(instance, sequence);
            if (reservation == null) return false;
            if (!reservation.Active) return reservation != entering;
            reservation.Run.Tick(reservation.Elapsed);
            // Affixes are processed by ProcessActive, never by the native minute tick.
            return reservation.Run.Status != MythicRiftStatus.Active;
        }

        // Game-thread pulse: no full map scan, and no dependency on client polling.
        public static void ProcessActive()
        {
            var now = tickClock.Elapsed;
            if (now < nextTick) return;
            nextTick = now + TimeSpan.FromMilliseconds(250);
            foreach (var reservation in registry.Snapshot())
            {
                try
                {
                    if (reservation == entering || reservation.Closed) continue;
                    var instance = SEnvir.InstanceInfoList.Binding.FirstOrDefault(x => x.Index == reservation.InstanceIndex);
                    if (instance == null) continue;
                    var maps = SEnvir.GetInstance(instance);
                    if (maps == null || reservation.Sequence >= maps.Length || maps[reservation.Sequence] == null)
                    {
                        Release(instance, reservation.Sequence, reservation.Id);
                        continue;
                    }
                    var run = reservation.Run;
                    if (run != null)
                    {
                        run.Tick(reservation.Elapsed);
                        if (run.Status == MythicRiftStatus.Active)
                        {
                            ProcessVolcanic(reservation, instance);
                            continue;
                        }
                    }
                    if (!closeAfter.TryGetValue(reservation.Id, out var deadline))
                    {
                        // Brief result display, then evacuate. Retry failures without dropping occupied maps.
                        closeAfter[reservation.Id] = now + TimeSpan.FromSeconds(5);
                        foreach (var player in maps[reservation.Sequence].Values.SelectMany(x => x.Players).ToArray())
                            MythicRiftClientService.SendState(player);
                        continue;
                    }
                    if (now >= deadline)
                    {
                        closeAfter[reservation.Id] = now + TimeSpan.FromSeconds(5);
                        SEnvir.UnloadInstance(instance, reservation.Sequence);
                    }
                }
                catch (Exception ex) { SEnvir.Log("Mythic Rift active tick: " + ex); }
            }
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
                    try { member.SetTimer("Map", expiry); MythicRiftClientService.SendState(member); }
                    catch (Exception ex) { SEnvir.Log("Mythic Rift timer notification: " + ex.Message); }
                }
            }
        }

        private static bool IsLive(PlayerObject player) =>
            player?.Character != null && player.Connection != null && player.Node != null &&
            player.CurrentMap != null && !player.Dead;

        // Snapshot the actual native group; the client cannot supply a roster or a difficulty.
        // Entry tokens are ordinary configured items; difficulty is the leader's persistent unlock.
        public static MythicRiftReservation TryReserve(MythicRiftInfo profile, PlayerObject leader, byte sequence, int requestedLevel = 0)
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
                member.CurrentMap != leader.CurrentMap || member.TradePartner != null || member.Fishing || member.Observer ||
                member.Level < profile.MinimumCharacterLevel ||
                (instance.MinPlayerLevel > 0 && member.Level < instance.MinPlayerLevel) ||
                (instance.MaxPlayerLevel > 0 && member.Level > instance.MaxPlayerLevel) ||
                (instance.SafeZoneOnly && !member.InSafeZone) ||
                instance.UserRecord.ContainsKey(member.Name) ||
                (instance.UserCooldown.TryGetValue(member.Name, out var cooldown) && cooldown > SEnvir.Now))) return null;

            if (!TryFindKey(leader, profile, out _, out _)) return null;
            int unlocked = GetEntryLevel(leader.Character, profile);
            if (!MythicRiftProgression.TrySelectLevel(unlocked, requestedLevel, out int difficulty)) return null;
            return registry.Reserve(profile.Index, instance.Index, sequence, leader.Character.Index,
                members.Select(x => x.Character.Index), difficulty, profile.MaximumRiftLevel, profile.MonsterTarget, profile.BossTarget,
                TimeSpan.FromMinutes(profile.TimeLimitMinutes), TimeSpan.FromSeconds(profile.DeathPenaltySeconds), profile.TierTable);
        }

        // Must be called synchronously after successful native load and teleport for every participant.
        // A failed activation has no key deduction; caller must unload/rollback and release the reservation.
        public static bool TryActivate(MythicRiftReservation reservation, MythicRiftInfo profile, PlayerObject leader)
        {
            if (reservation == null || profile == null || !profile.Enabled || profile.Validate() != null || !IsLive(leader) ||
                !reservation.ObjectivesReachable || reservation.ProfileIndex != profile.Index || reservation.InstanceIndex != profile.Instance.Index ||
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

        internal static bool TryFindKey(PlayerObject leader, MythicRiftInfo profile, out int slot, out UserItem key)
        {
            slot = -1; key = null;
            if (profile?.KeyItem == null || leader?.Inventory == null || leader.TradePartner != null) return false;
            for (int i = 0; i < leader.Inventory.Length; i++)
            {
                var item = leader.Inventory[i];
                if (item == null || item.Info != profile.KeyItem || item.UserTask != null) continue;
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

        public static bool Release(InstanceInfo instance, byte sequence, Guid id)
        {
            if (instance == null || !registry.Release(instance.Index, sequence, id)) return false;
            volcanic.Remove(id);
            closeAfter.Remove(id);
            return true;
        }

        public static void OnUnload(InstanceInfo instance, byte sequence)
        {
            var reservation = Find(instance, sequence);
            if (reservation != null) Release(instance, sequence, reservation.Id);
        }

        public static void Clear() { entering = null; volcanic.Clear(); closeAfter.Clear(); nextTick = TimeSpan.Zero; registry.Clear(); }
    }
}
