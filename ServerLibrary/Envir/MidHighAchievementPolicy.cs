using System;

namespace Server.Envir
{
    // Character-wide counters; no secondary item/monster ID and no new reward path.
    public static class MidHighAchievementPolicy
    {
        public static bool TryAdvance(long previous, long value, bool highWater, out long next)
        {
            next = previous;
            if (previous < 0 || value <= 0) return false;
            next = highWater ? Math.Max(previous, value) :
                previous > long.MaxValue - value ? long.MaxValue : previous + value;
            return next > previous;
        }
    }
}
