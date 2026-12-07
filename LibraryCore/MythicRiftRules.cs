using System;
using System.Collections.Generic;
using System.Globalization;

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

        internal MythicRiftTier(int health, int damage, int affixes)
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

    // Six fixed level bands, serialized as health,damage,affixes;... using invariant integers.
    public static class MythicRiftScaling
    {
        public static int Scale(int value, int bonusPercent)
        {
            if (value <= 0) return 0;
            if (bonusPercent < 0 || bonusPercent > 1000) throw new ArgumentOutOfRangeException(nameof(bonusPercent));
            return (int)Math.Min(int.MaxValue, (long)value * (100L + bonusPercent) / 100L);
        }
    }

    public static class MythicRiftProgression
    {
        public static int EntryLevel(int unlocked, int maximum) =>
            Math.Clamp(unlocked, 1, Math.Clamp(maximum, 1, MythicRiftTier.MaxLevel));

        // Native Dungeon Finder uses zero for highest unlocked; explicit requests must be in range.
        public static bool TrySelectLevel(int unlocked, int requested, out int difficulty)
        {
            difficulty = 0;
            if (unlocked < 1 || unlocked > MythicRiftTier.MaxLevel || requested < 0 || requested > unlocked) return false;
            difficulty = requested == 0 ? unlocked : requested;
            return true;
        }

        // A lower-level clear must never remove an existing unlock.
        public static int Unlock(int previous, int completed, int proposed, int maximum)
        {
            if (completed < 1 || completed > MythicRiftTier.MaxLevel ||
                proposed < completed || proposed > MythicRiftTier.MaxLevel ||
                maximum < completed || maximum > MythicRiftTier.MaxLevel)
                throw new ArgumentOutOfRangeException(nameof(completed));
            return Math.Max(Math.Clamp(previous, 1, MythicRiftTier.MaxLevel), Math.Min(proposed, maximum));
        }
    }

    [Flags]
    public enum MythicRiftAffix
    {
        None = 0, Fortified = 1, Enraged = 2, Haste = 4,
        Regenerating = 8, Vampiric = 16, Volcanic = 32
    }

    public static class MythicRiftAffixes
    {
        // Stable cumulative order; the whole party shares the same snapshot.
        public static MythicRiftAffix ForCount(int count)
        {
            if (count < 0 || count > 6) throw new ArgumentOutOfRangeException(nameof(count));
            return (MythicRiftAffix)((1 << count) - 1);
        }

        public static bool Has(MythicRiftAffix mask, MythicRiftAffix affix) => (mask & affix) != 0;
        public static bool IsEnraged(int hp, int maximum) => hp > 0 && maximum > 0 && (long)hp * 100 <= (long)maximum * 30;
        public static int HasteDelay(int delay) => delay <= 0 ? delay : Math.Max(Math.Min(delay, 200), (int)((long)delay * 80 / 100));
        public static int Percent(int value, int percent) => (int)Math.Clamp((long)Math.Max(0, value) * percent / 100, 0, int.MaxValue);
    }

    public static class MythicRiftRewards
    {
        public const int AttachmentsPerMail = 5;
        public const int MaximumAttachments = 50;

        public static int Quantity(int baseCount, int perBand, int level)
        {
            if (baseCount < 0 || baseCount > 10000 || perBand < 0 || perBand > 10000 ||
                level < 1 || level > MythicRiftTier.MaxLevel) throw new ArgumentOutOfRangeException(nameof(baseCount));
            return checked(baseCount + perBand * ((level - 1) / 5));
        }

        public static int TokenQuantity(int perLevel, int level)
        {
            if (perLevel < 0 || perLevel > 1000 || level < 1 || level > MythicRiftTier.MaxLevel)
                throw new ArgumentOutOfRangeException(nameof(perLevel));
            return checked(perLevel * level);
        }

        public static int StackCount(int quantity, long stackSize)
        {
            if (quantity < 0 || (quantity > 0 && stackSize <= 0)) throw new ArgumentOutOfRangeException(nameof(quantity));
            return quantity == 0 ? 0 : (int)(1 + (quantity - 1L) / stackSize);
        }

        public static bool Fits(int quantity, long stackSize, int tokens, long tokenStackSize)
        {
            try { return (long)StackCount(quantity, stackSize) + StackCount(tokens, tokenStackSize) <= MaximumAttachments; }
            catch (ArgumentOutOfRangeException) { return false; }
        }

        public static bool CanDeliver(int occupied, int attachments, int capacity) =>
            occupied >= 0 && attachments > 0 && capacity >= 0 && occupied <= capacity &&
            attachments <= capacity - occupied;
    }

    public static class MythicRiftShopRules
    {
        public const int MaximumOffers = 100;
        public const int MaximumPrice = 1000000;
        public const int MaximumQuantity = 10000;

        public static bool ValidOffer(int price, int quantity, int minimumLevel, long stackSize) =>
            price > 0 && price <= MaximumPrice && quantity > 0 && quantity <= MaximumQuantity &&
            minimumLevel >= 1 && minimumLevel <= MythicRiftTier.MaxLevel &&
            MythicRiftRewards.Fits(quantity, stackSize, 0, 0);

        // Plans one exact payment across eligible inventory stacks; never subtracts on insufficient funds.
        public static bool TryPlanPayment(IReadOnlyList<long> counts, int price, out long[] debit)
        {
            debit = Array.Empty<long>();
            if (counts == null || price <= 0 || price > MaximumPrice) return false;
            var plan = new long[counts.Count];
            long remaining = price;
            for (int i = 0; i < counts.Count; i++)
            {
                if (counts[i] < 0) return false;
                plan[i] = Math.Min(remaining, counts[i]);
                remaining -= plan[i];
            }
            if (remaining != 0) return false;
            debit = plan;
            return true;
        }

        public static string PurchaseId(string requestId)
        {
            return requestId != null && requestId.Length == 32 &&
                Guid.TryParseExact(requestId, "N", out var id) && id != Guid.Empty
                ? "shop:" + id.ToString("N") : null;
        }
    }

    public enum MythicChestRarity { Common = 0, Rare = 1, Epic = 2, Legendary = 3, Mythic = 4 }

    public static class MythicChestRules
    {
        public const int MaximumEntries = 100;
        public const int MaximumWeight = 1000000;
        public const int MaximumPity = 10000;

        public static bool IsGuaranteed(int misses, int threshold) => threshold > 0 && misses >= threshold - 1;

        public static int TotalWeight(IReadOnlyList<int> weights, IReadOnlyList<int> rarities, int minimum)
        {
            if (weights == null || rarities == null || weights.Count != rarities.Count ||
                weights.Count == 0 || weights.Count > MaximumEntries || minimum < 0 || minimum > 4)
                throw new ArgumentException("Invalid chest pool.");
            int total = 0;
            for (int i = 0; i < weights.Count; i++)
            {
                if (weights[i] <= 0 || weights[i] > MaximumWeight || rarities[i] < 0 || rarities[i] > 4)
                    throw new ArgumentException("Invalid chest entry.");
                if (rarities[i] >= minimum) total += weights[i];
            }
            return total;
        }

        // Ticket is uniform over the eligible weights. Pity filters the same pool, not a second roll.
        public static int Select(IReadOnlyList<int> weights, IReadOnlyList<int> rarities, int minimum, int ticket)
        {
            int total = TotalWeight(weights, rarities, minimum);
            if (ticket < 0 || ticket >= total) throw new ArgumentOutOfRangeException(nameof(ticket));
            for (int i = 0; i < weights.Count; i++)
            {
                if (rarities[i] < minimum) continue;
                if (ticket < weights[i]) return i;
                ticket -= weights[i];
            }
            throw new InvalidOperationException("No eligible chest entry.");
        }

        public static int NextMisses(int misses, int rarity, int target) =>
            rarity >= target ? 0 : (int)Math.Min(MaximumPity, Math.Max(0L, (long)misses) + 1);

        public static string OpenId(string nonce)
        {
            return nonce != null && nonce.Length == 32 && Guid.TryParseExact(nonce, "N", out var id) && id != Guid.Empty
                ? "chest:" + id.ToString("N") : null;
        }
    }

    public static class MythicRiftRanking
    {
        public static DateTime WeekStartUtc(DateTime utc)
        {
            if (utc.Kind != DateTimeKind.Utc) throw new ArgumentException("UTC required.", nameof(utc));
            return utc.Date.AddDays(-(((int)utc.DayOfWeek + 6) % 7));
        }

        // Higher level first, then effective clear time (death penalties included), then deaths.
        public static int Compare(int levelA, long ticksA, int deathsA, int levelB, long ticksB, int deathsB)
        {
            int result = levelB.CompareTo(levelA);
            if (result != 0) return result;
            result = ticksA.CompareTo(ticksB);
            return result != 0 ? result : deathsA.CompareTo(deathsB);
        }

        public static int Award(int rank, int first, int second, int third) =>
            rank switch { 1 => first, 2 => second, 3 => third, _ => 0 };

        public static string AwardId(DateTime week, int profile, bool party) =>
            "weekly:" + week.ToString("yyyyMMdd", CultureInfo.InvariantCulture) + ":" +
            profile.ToString(CultureInfo.InvariantCulture) + ":" + (party ? "party" : "solo");
    }

    public static class MythicRiftSettings
    {
        public const string DefaultTiers = "25,10,1;60,25,2;120,50,3;200,80,4;350,120,5;500,180,6";

        public static bool TryParseTiers(string text, out MythicRiftTier[] tiers)
        {
            tiers = Array.Empty<MythicRiftTier>();
            if (string.IsNullOrWhiteSpace(text) || text.Length > 256) return false;
            var rows = text.Split(';');
            if (rows.Length != 6) return false;
            var result = new MythicRiftTier[6];
            for (int i = 0; i < rows.Length; i++)
            {
                var fields = rows[i].Split(',');
                if (fields.Length != 3 ||
                    !int.TryParse(fields[0], NumberStyles.None, CultureInfo.InvariantCulture, out int hp) ||
                    !int.TryParse(fields[1], NumberStyles.None, CultureInfo.InvariantCulture, out int damage) ||
                    !int.TryParse(fields[2], NumberStyles.None, CultureInfo.InvariantCulture, out int affixes) ||
                    hp < 0 || hp > 1000 || damage < 0 || damage > 500 || affixes < 0 || affixes > 6)
                    return false;
                result[i] = new MythicRiftTier(hp, damage, affixes);
            }
            tiers = result;
            return true;
        }

        public static string Validate(int minLevel, int maxRift, int monsters, int bosses,
            int minutes, int deathSeconds, int rewardCount, string tiers)
        {
            if (minLevel < 1 || minLevel > 255) return "Minimum character level must be 1-255.";
            if (maxRift < 1 || maxRift > MythicRiftTier.MaxLevel) return "Maximum Rift level must be 1-30.";
            if (monsters < 0 || monsters > 10000 || bosses < 0 || bosses > 1000 || (monsters == 0 && bosses == 0))
                return "Configure at least one valid kill objective.";
            if (minutes < 1 || minutes > 1440 || deathSeconds < 0 || deathSeconds > minutes * 60)
                return "Invalid time limit or death penalty.";
            if (rewardCount < 0 || rewardCount > 10000) return "Reward quantity must be 0-10000.";
            if (!TryParseTiers(tiers, out _)) return "Invalid difficulty table: HP 0-1000%, damage 0-500%, affixes 0-6.";
            return null;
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
