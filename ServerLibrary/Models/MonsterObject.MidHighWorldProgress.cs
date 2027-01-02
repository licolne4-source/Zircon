using Server.Envir;
using System;
using System.Collections.Generic;

namespace Server.Models
{
    public partial class MonsterObject
    {
        private bool _worldProgressDeathCounted;

        private void CreditWorldProgressDeath(List<PlayerObject> activeParty)
        {
            var runtime = MidHighRateRuntime.WorldProgress;
            if (runtime == null || _worldProgressDeathCounted || !Dead || CurrentHP > 0 ||
                !IsMasteryNaturalMonster() || CurrentMap.Info.Dungeon != null ||
                CurrentCell == null || CurrentCell.SafeZone != null) return;
            _worldProgressDeathCounted = true;
            var owner = EXPOwner;
            if (!IsMasteryRecipient(owner) || SEnvir.Now > EXPOwnerTime ||
                (activeParty != null && !activeParty.Contains(owner)) ||
                owner.Observer || owner.Superman || owner.CurrentCell == null || owner.CurrentCell.SafeZone != null ||
                owner.Character?.Account == null || owner.Character.Account.GoldBot || owner.Character.Account.ItemBot ||
                !runtime.Policy.LevelAllowed(owner.Level, MonsterInfo.Level)) return;
            // Tag owner only, regardless of party size. Never duplicate community points for one death.
            runtime.Credit(owner.Character.Account, DateTime.UtcNow, MonsterInfo.IsBoss);
        }
    }
}
