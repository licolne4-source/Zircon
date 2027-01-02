using Library;
using Server.Envir;
using System;

namespace Server.Models
{
    public partial class MonsterObject
    {
        private bool _huntContractDeathCounted;

        private void TryCreditHuntContractDeath()
        {
            if (MidHighRateRuntime.HuntContracts == null || _huntContractDeathCounted ||
                !Dead || CurrentHP > 0 || Node == null || CurrentMap == null || CurrentMap.Instance != null ||
                !CanDropRewards || IsMidHighBossHelper || PetOwner != null || Master != null ||
                SpawnInfo == null || SpawnInfo.CurrentMap != CurrentMap || SpawnInfo.Info?.EventSpawn != false ||
                MonsterInfo == null || MonsterInfo.Experience <= 0 || Passive || NeedHarvest ||
                EasterEventMob || HalloweenEventMob || ChristmasEventMob || InSafeZone) return;

            // Credit only the live, recent EXP tag owner, not every nearby party member.
            // Existing player and pet attacks refresh EXPOwnerTime, preserving Taoist play.
            var owner = EXPOwner;
            if (owner?.Node == null || owner.Connection == null || owner.Dead || owner.GameMaster ||
                owner.CurrentMap != CurrentMap || owner.InSafeZone || SEnvir.Now > EXPOwnerTime ||
                !Functions.InRange(owner.CurrentLocation, CurrentLocation, Math.Min(12, Config.MaxViewRange))) return;

            _huntContractDeathCounted = true;
            owner.CreditHuntContractKill(CurrentMap.Info.FileName, MonsterInfo.MonsterName, Level);
        }
    }
}
