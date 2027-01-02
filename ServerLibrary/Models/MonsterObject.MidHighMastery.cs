using Library;
using Server.Envir;
using System.Collections.Generic;

namespace Server.Models
{
    public partial class MonsterObject
    {
        private bool _masteryDeathCounted;

        internal bool IsMasteryNaturalMonster() =>
            Node != null && CurrentMap != null && CurrentMap.Instance == null &&
            CanDropRewards && !IsMidHighBossHelper && PetOwner == null && Master == null &&
            SpawnInfo != null && SpawnInfo.CurrentMap == CurrentMap && SpawnInfo.Info?.EventSpawn == false &&
            MonsterInfo != null && MonsterInfo.Experience > 0 && !Passive && !NeedHarvest &&
            !EasterEventMob && !HalloweenEventMob && !ChristmasEventMob && !InSafeZone;

        private bool IsMasteryRecipient(PlayerObject player) =>
            player?.Node != null && player.Connection != null && !player.Dead && !player.GameMaster &&
            player.CurrentMap == CurrentMap && !player.InSafeZone &&
            Functions.InRange(player.CurrentLocation, CurrentLocation, System.Math.Min(12, Config.MaxViewRange));

        // Use the existing party activity filter only when enabled; otherwise credit the
        // live tag owner. No AFK legacy party credit or player-kill rewards.
        private HashSet<PlayerObject> CreditMasteryDeath(List<PlayerObject> activeParty)
        {
            if (MidHighRateRuntime.Mastery == null || _masteryDeathCounted ||
                !Dead || CurrentHP > 0 || !IsMasteryNaturalMonster()) return null;
            _masteryDeathCounted = true;
            if (!IsMasteryRecipient(EXPOwner) || SEnvir.Now > EXPOwnerTime) return null;
            var recipients = new HashSet<PlayerObject>();
            if (activeParty == null) recipients.Add(EXPOwner);
            else foreach (var member in activeParty)
                if (IsMasteryRecipient(member)) recipients.Add(member);
            foreach (var player in recipients)
                player.CreditMasteryKill(Level, MonsterInfo.IsBoss);
            return recipients;
        }
    }
}
