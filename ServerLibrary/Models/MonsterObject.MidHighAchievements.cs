using Library;
using Server.Envir;
using System.Collections.Generic;

namespace Server.Models
{
    public partial class MonsterObject
    {
        private bool _midHighAchievementBossCounted;

        // Independent of the optional Mastery module. Use its already-audited
        // natural-spawn and tag/recipient qualification, not raw MonsterKill logs.
        private void CreditMidHighBossAchievement(List<PlayerObject> activeParty)
        {
            if (!MidHighRateRuntime.AchievementExpansion || _midHighAchievementBossCounted ||
                !Dead || CurrentHP > 0 || !IsMasteryNaturalMonster() || !MonsterInfo.IsBoss) return;
            _midHighAchievementBossCounted = true;
            if (!IsMasteryRecipient(EXPOwner) || SEnvir.Now > EXPOwnerTime) return;

            // Same reward recipients as the active-party profile. No credit for legacy
            // inactive party members or an owner who is not in the active share list.
            var recipients = new HashSet<PlayerObject>();
            if (activeParty == null) recipients.Add(EXPOwner);
            else foreach (var member in activeParty)
                if (IsMasteryRecipient(member)) recipients.Add(member);

            foreach (var player in recipients)
            {
                if (player.Level <= 0 || Level <= 0 || (long)player.Level - Level > 15) continue;
                player.CreditMidHighAchievement(MilestoneType.MidHighNaturalBossDefeats, 1);
            }
        }
    }
}
