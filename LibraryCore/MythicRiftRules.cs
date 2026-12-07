using System;
using System.Collections.Generic;

namespace Library
{
    // Pure rules only; the server must supply verified kills and monotonic elapsed time.
    public enum MythicRiftStatus { Active, Completed, Expired, Abandoned }

    public sealed class MythicRiftTier
    {
        public const int MaxLevel = 30;
        public int HealthBonusPercent { get; }
        public int DamageBonusPercent { get; }
        public int AffixCount { get; }

        private MythicRiftTier(int health, int damage, int affixes)
        {
            HealthBonusPercent = health;
            DamageBonusPercent = damage;
            AffixCount = affixes;
        }

        public static MythicRiftTier ForLevel(int level)
        {
            if (level < 1 || level > MaxLevel) throw new ArgumentOutOfRangeException(nameof(level));
            return ((level - 1) / 5) switch
            {
                0 => new MythicRiftTier(25, 10, 1),
                1 => new MythicRiftTier(60, 25, 2),
                2 => new MythicRiftTier(120, 50, 3),
                3 => new MythicRiftTier(200, 80, 4),
                4 => new MythicRiftTier(350, 120, 5),
                _ => new MythicRiftTier(500, 180, 6)
            };
        }
    }

    public sealed class MythicRiftRun
    {
        private readonly HashSet<Guid> creditedSpawns = new HashSet<Guid>();
        private TimeSpan lastElapsed;
        private TimeSpan penalty;

        public int Level { get; }
        public int MonsterTarget { get; }
        public int BossTarget { get; }
        public TimeSpan Limit { get; }
        public TimeSpan DeathPenalty { get; }
        public int MonstersKilled { get; private set; }
        public int BossesKilled { get; private set; }
        public int Deaths { get; private set; }
        public MythicRiftStatus Status { get; private set; }
        public int UpgradeSteps { get; private set; }
        public int NextKeyLevel => Math.Min(MythicRiftTier.MaxLevel, Level + UpgradeSteps);
        public TimeSpan Remaining => Limit - lastElapsed - penalty;

        public MythicRiftRun(int level, int monsterTarget, int bossTarget, TimeSpan limit, TimeSpan deathPenalty)
        {
            MythicRiftTier.ForLevel(level);
            if (monsterTarget < 0 || monsterTarget > 10000) throw new ArgumentOutOfRangeException(nameof(monsterTarget));
            if (bossTarget < 0 || bossTarget > 1000) throw new ArgumentOutOfRangeException(nameof(bossTarget));
            if (monsterTarget == 0 && bossTarget == 0) throw new ArgumentException("At least one objective is required.");
            if (limit <= TimeSpan.Zero || limit > TimeSpan.FromDays(1)) throw new ArgumentOutOfRangeException(nameof(limit));
            if (deathPenalty < TimeSpan.Zero || deathPenalty > limit) throw new ArgumentOutOfRangeException(nameof(deathPenalty));
            Level = level;
            MonsterTarget = monsterTarget;
            BossTarget = bossTarget;
            Limit = limit;
            DeathPenalty = deathPenalty;
            Status = MythicRiftStatus.Active;
        }

        // Calls must be serialized on the server game thread.
        public void Tick(TimeSpan elapsed)
        {
            if (elapsed < TimeSpan.Zero) throw new ArgumentOutOfRangeException(nameof(elapsed));
            if (Status != MythicRiftStatus.Active) return;
            if (elapsed < lastElapsed) throw new ArgumentOutOfRangeException(nameof(elapsed), "Elapsed time must be monotonic.");
            lastElapsed = elapsed > Limit - penalty ? Limit - penalty : elapsed;
            if (Remaining == TimeSpan.Zero) Status = MythicRiftStatus.Expired;
        }

        // A spawn token must be assigned by the server, once per eligible monster life.
        // Boss kills count only towards the boss objective.
        public bool RecordKill(Guid spawnToken, bool boss, TimeSpan elapsed)
        {
            Tick(elapsed);
            if (Status != MythicRiftStatus.Active || spawnToken == Guid.Empty) return false;
            if (boss ? BossesKilled >= BossTarget : MonstersKilled >= MonsterTarget) return false;
            if (!creditedSpawns.Add(spawnToken)) return false;
            if (boss) BossesKilled++;
            else MonstersKilled++;
            if (MonstersKilled == MonsterTarget && BossesKilled == BossTarget)
            {
                Status = MythicRiftStatus.Completed;
                double ratio = (Limit - Remaining).Ticks / (double)Limit.Ticks;
                UpgradeSteps = ratio <= 0.60 ? 3 : ratio <= 0.80 ? 2 : 1;
            }
            return true;
        }

        // Call exactly once per real participant death, not per packet.
        public bool RecordDeath(TimeSpan elapsed)
        {
            Tick(elapsed);
            if (Status != MythicRiftStatus.Active) return false;
            if (Deaths < int.MaxValue) Deaths++;
            penalty += DeathPenalty > Remaining ? Remaining : DeathPenalty;
            if (Remaining == TimeSpan.Zero) Status = MythicRiftStatus.Expired;
            return true;
        }

        public void Abandon(TimeSpan elapsed)
        {
            Tick(elapsed);
            if (Status == MythicRiftStatus.Active) Status = MythicRiftStatus.Abandoned;
        }
    }
}
