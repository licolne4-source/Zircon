using Server.Envir;
using System.Collections.Generic;

namespace Server.Models
{
    public partial class MonsterObject
    {
        private bool _weeklyDeathCounted;

        private void CreditWeeklyDeath(List<PlayerObject> activeParty)
        {
            if (MidHighRateRuntime.WeeklyChallenges == null || _weeklyDeathCounted ||
                !Dead || CurrentHP > 0 || !IsMasteryNaturalMonster()) return;
            _weeklyDeathCounted = true;
            if (!IsMasteryRecipient(EXPOwner) || SEnvir.Now > EXPOwnerTime) return;
            var recipients = new HashSet<PlayerObject>();
            if (activeParty == null) recipients.Add(EXPOwner);
            else foreach (var member in activeParty)
                if (IsMasteryRecipient(member)) recipients.Add(member);
            foreach (var player in recipients) player.CreditWeeklyKill(Level, MonsterInfo.IsBoss);
        }
    }
}
