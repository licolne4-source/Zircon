using System;
using System.Collections.Generic;
using System.Linq;

namespace Library
{
    // One registry per game environment. All operations run on the game thread.
    public sealed class MythicRiftRegistry
    {
        private readonly Dictionary<(int Instance, byte Sequence), MythicRiftReservation> slots = new();
        private readonly Dictionary<int, MythicRiftReservation> players = new();

        public MythicRiftReservation[] Snapshot() => slots.Values.ToArray();

        public MythicRiftReservation Find(int instance, byte sequence) =>
            slots.TryGetValue((instance, sequence), out var value) ? value : null;

        public MythicRiftReservation FindPlayer(int character) =>
            players.TryGetValue(character, out var value) ? value : null;

        public MythicRiftReservation Reserve(int profile, int instance, byte sequence, int leader,
            IEnumerable<int> participants, int level, int maximumLevel, int monsters, int bosses,
            TimeSpan limit, TimeSpan deathPenalty, string tierTable)
        {
            if (profile <= 0 || instance <= 0 || leader <= 0 ||
                level < 1 || maximumLevel > MythicRiftTier.MaxLevel || level > maximumLevel ||
                participants == null || !MythicRiftSettings.TryParseTiers(tierTable, out var tiers))
                return null;

            // Limit enumeration and reject duplicate IDs rather than silently dropping participants.
            int[] ids = participants.Take(256).ToArray();
            if (ids.Length == 0 || ids.Length > 255 || ids.Any(x => x <= 0) ||
                ids.Distinct().Count() != ids.Length || !ids.Contains(leader) ||
                slots.ContainsKey((instance, sequence)) || ids.Any(players.ContainsKey))
                return null;

            MythicRiftRun run;
            try { run = new MythicRiftRun(level, monsters, bosses, limit, deathPenalty); }
            catch (ArgumentException) { return null; }

            var reservation = new MythicRiftReservation(profile, instance, sequence, leader, ids, run, tiers[(level - 1) / 5], maximumLevel);
            slots.Add((instance, sequence), reservation);
            foreach (int id in ids) players.Add(id, reservation);
            return reservation;
        }

        // A stale callback must not remove a later run reusing the same native slot.
        public bool Release(int instance, byte sequence, Guid runId)
        {
            var reservation = Find(instance, sequence);
            if (reservation == null || reservation.Id != runId || reservation.Activating) return false;
            slots.Remove((instance, sequence));
            foreach (int id in reservation.Participants) players.Remove(id);
            reservation.Close();
            return true;
        }

        public void Clear()
        {
            if (slots.Values.Any(x => x.Activating)) throw new InvalidOperationException("Activation in progress.");
            foreach (var reservation in slots.Values) reservation.Close();
            slots.Clear();
            players.Clear();
        }
    }

    public sealed class MythicRiftReservation
    {
        public Guid Id { get; } = Guid.NewGuid();
        public int ProfileIndex { get; }
        public int InstanceIndex { get; }
        public byte Sequence { get; }
        public int LeaderIndex { get; }
        public IReadOnlyList<int> Participants { get; }
        public MythicRiftTier Tier { get; }
        public MythicRiftAffix Affixes => MythicRiftAffixes.ForCount(Tier.AffixCount);
        public int MaximumLevel { get; }
        public bool Active { get; private set; }
        public bool Closed { get; private set; }
        internal bool Activating { get; private set; }
        private readonly MythicRiftRun run;
        private readonly Dictionary<Guid, bool> population = new();
        public const int MaximumPopulation = 11000;
        public int PopulationCount => population.Count;
        public int InitialBosses => population.Values.Count(x => x);
        public int InitialMonsters => population.Count - InitialBosses;
        private readonly System.Diagnostics.Stopwatch clock = new();

        public MythicRiftRun Run => Active && !Closed ? run : null;
        public TimeSpan Elapsed => clock.Elapsed;
        public int NextKeyLevel => Math.Min(MaximumLevel, run.NextKeyLevel);

        internal MythicRiftReservation(int profile, int instance, byte sequence, int leader, int[] participants,
            MythicRiftRun run, MythicRiftTier tier, int maximumLevel)
        {
            ProfileIndex = profile; InstanceIndex = instance; Sequence = sequence; LeaderIndex = leader;
            Participants = Array.AsReadOnly(participants); this.run = run; Tier = tier; MaximumLevel = maximumLevel;
        }

        // Only the pre-entry population can contribute; no registration after activation.
        public bool RegisterSpawn(Guid token, bool boss)
        {
            if (Active || Closed || Activating || token == Guid.Empty || population.Count >= MaximumPopulation) return false;
            return population.TryAdd(token, boss);
        }

        public bool ObjectivesReachable => InitialMonsters >= run.MonsterTarget && InitialBosses >= run.BossTarget;

        public bool RecordPopulationKill(Guid token, int character, TimeSpan elapsed)
        {
            if (!Active || Closed || !Participants.Contains(character) || !population.TryGetValue(token, out bool boss)) return false;
            return run.RecordKill(token, boss, elapsed);
        }

        public bool AllowsEntry(int character, bool duringStart, bool alreadyInside) =>
            !Closed && Participants.Contains(character) &&
            ((!Active && duringStart) || (Active && run.Status == MythicRiftStatus.Active && alreadyInside));

        // Both delegates are trusted server functions, never client-supplied results.
        // Consume must check the same key again and be non-reentrant and non-throwing after mutation.
        public bool TryActivate(Func<int, bool> isInside, Func<bool> consumeKey)
        {
            if (Active || Closed || Activating || isInside == null || consumeKey == null) return false;
            Activating = true;
            try
            {
                if (!Participants.All(isInside) || !consumeKey()) return false;
                clock.Start();
                Active = true;
                return true;
            }
            finally { Activating = false; }
        }

        internal void Close()
        {
            if (Closed) return;
            if (Active) run.Abandon(clock.Elapsed);
            clock.Stop();
            Closed = true;
            Active = false;
        }
    }

    public static class MythicRiftKeyPolicy
    {
        // Keys in storage, companion inventory, or blocked slots are intentionally excluded.
        public static bool CanConsume(int expectedDefinition, int actualDefinition, long quantity,
            bool blocked, bool expired, bool ownedByLeader) =>
            expectedDefinition > 0 && expectedDefinition == actualDefinition && quantity > 0 &&
            !blocked && !expired && ownedByLeader;
    }
}
