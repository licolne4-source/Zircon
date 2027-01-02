using Library;
using Server.Envir;
using System;
using System.Collections.Generic;

namespace Server.Models
{
    public partial class PlayerObject
    {
        private Map _midHighActivityMap;
        private List<PlayerObject> _midHighActivityGroup;
        private DateTime _midHighCombatTime;
        private DateTime _midHighSupportTime;

        internal void ResetMidHighPartyActivity()
        {
            _midHighActivityMap = null;
            _midHighActivityGroup = null;
            _midHighCombatTime = _midHighSupportTime = DateTime.MinValue;
        }

        private void EnsureMidHighActivityContext()
        {
            if (_midHighActivityMap == CurrentMap && ReferenceEquals(_midHighActivityGroup, GroupMembers)) return;
            ResetMidHighPartyActivity();
            _midHighActivityMap = CurrentMap;
            _midHighActivityGroup = GroupMembers;
        }

        internal static PlayerObject GetMidHighCombatOwner(MapObject actor)
        {
            return actor is PlayerObject player ? player : (actor as MonsterObject)?.PetOwner;
        }

        internal void MarkMidHighPartyCombat(MonsterObject monster)
        {
            var policy = MidHighRateRuntime.Party;
            if (policy == null || GroupMembers == null || Node == null || Dead ||
                monster?.Node == null || monster.IsWorldEventMonster || monster.PetOwner != null || monster.CurrentMap != CurrentMap ||
                !Functions.InRange(CurrentLocation, monster.CurrentLocation, policy.Range)) return;

            EnsureMidHighActivityContext();
            _midHighCombatTime = SEnvir.Now;
        }

        private bool HasRecentMidHighCombat(MidHighPartyPolicy policy)
        {
            return _midHighActivityMap == CurrentMap && ReferenceEquals(_midHighActivityGroup, GroupMembers) &&
                policy.IsRecent(SEnvir.Now, _midHighCombatTime);
        }

        internal bool HasMidHighPartyActivity(MidHighPartyPolicy policy)
        {
            return _midHighActivityMap == CurrentMap && ReferenceEquals(_midHighActivityGroup, GroupMembers) &&
                (policy.IsRecent(SEnvir.Now, _midHighCombatTime) || policy.IsRecent(SEnvir.Now, _midHighSupportTime));
        }

        internal void MarkMidHighPartySupport(MapObject recipient)
        {
            var policy = MidHighRateRuntime.Party;
            if (policy == null || Node == null || Dead || GroupMembers == null ||
                recipient is not PlayerObject ally || ally == this || ally.Node == null || ally.Dead ||
                !ReferenceEquals(ally.GroupMembers, GroupMembers) || ally.CurrentMap != CurrentMap ||
                !Functions.InRange(CurrentLocation, ally.CurrentLocation, policy.Range) ||
                !ally.HasRecentMidHighCombat(policy)) return;
            EnsureMidHighActivityContext();
            _midHighSupportTime = SEnvir.Now;
        }
    }
}
