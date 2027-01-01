using System;

namespace Server.Envir
{
    public sealed class MidHighPartyPolicy
    {
        public int Range { get; }
        public TimeSpan ActivityWindow { get; }
        private readonly decimal _memberShare;
        private readonly int _maxRewardMembers;

        public MidHighPartyPolicy(int range, int activitySeconds, int memberSharePercent, int maxRewardMembers)
        {
            if (range < 1 || range > 30) throw new ArgumentOutOfRangeException(nameof(range));
            if (activitySeconds < 1 || activitySeconds > 120) throw new ArgumentOutOfRangeException(nameof(activitySeconds));
            if (memberSharePercent < 1 || memberSharePercent > 100) throw new ArgumentOutOfRangeException(nameof(memberSharePercent));
            if (maxRewardMembers < 2 || maxRewardMembers > 12) throw new ArgumentOutOfRangeException(nameof(maxRewardMembers));
            Range = range;
            ActivityWindow = TimeSpan.FromSeconds(activitySeconds);
            _memberShare = memberSharePercent / 100M;
            _maxRewardMembers = maxRewardMembers;
        }

        public bool IsRecent(DateTime now, DateTime activity)
        {
            return activity != DateTime.MinValue && activity <= now && now - activity <= ActivityWindow;
        }

        public decimal GetPoolMultiplier(int eligibleCount)
        {
            if (eligibleCount < 1) return 0M;
            if (eligibleCount == 1) return 1M;
            return Math.Min(eligibleCount, _maxRewardMembers) * _memberShare;
        }

        public decimal GetMemberShare(decimal monsterBase, int eligibleCount)
        {
            if (monsterBase <= 0M || eligibleCount <= 0) return 0M;
            return monsterBase * GetPoolMultiplier(eligibleCount) / eligibleCount;
        }
    }
}
