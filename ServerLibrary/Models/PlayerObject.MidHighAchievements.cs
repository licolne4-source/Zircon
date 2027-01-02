using Library;
using Server.Envir;
using System.Linq;

namespace Server.Models
{
    public partial class PlayerObject
    {
        // Only called by validated gameplay paths. MilestoneInfo continues to control
        // thresholds, grade, title and existing one-time reward claims.
        internal void CreditMidHighAchievement(MilestoneType type, long value)
        {
            if (!MidHighRateRuntime.AchievementExpansion || value <= 0 || Character?.Account == null ||
                Node == null || Connection == null || GameMaster || Observer || Superman ||
                Character.Account.GoldBot || Character.Account.ItemBot) return;

            bool highWater;
            switch (type)
            {
                case MilestoneType.MidHighHuntContractsClaimed:
                case MilestoneType.MidHighNaturalBossDefeats:
                    highWater = false;
                    break;
                case MilestoneType.MidHighForgeHighestRank:
                case MilestoneType.MidHighMasteryPointsEarned:
                case MilestoneType.MidHighDeLevelRecoveries:
                    highWater = true;
                    break;
                default:
                    return;
            }

            // Reject duplicate/corrupt saved counters rather than inflating achievements.
            var entries = Character.MilestoneLogs.Where(x => x.Type == type).Take(2).ToArray();
            if (entries.Length > 1) return;
            long previous = entries.Length == 0 ? 0 : entries[0].Count;
            if (MidHighAchievementPolicy.TryAdvance(previous, value, highWater, out long next))
                LogMilestone(type, next, true);
        }
    }
}
