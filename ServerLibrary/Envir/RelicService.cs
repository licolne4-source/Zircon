using System;
using System.Linq;
using Library;
using Library.SystemModels;
using Server.DBModels;

namespace Server.Envir
{
    public enum RelicTalent { Destruction, Protection, Mastery }

    // Invoke on the server game thread only, after validating the player's request.
    public static class RelicService
    {
        public static UserRelic Active(CharacterInfo character)
        {
            if (character?.Relics == null) return null;
            var active = character.Relics.Where(x => x.Active).Take(2).ToArray();
            return active.Length == 1 && RelicRules.IsEligible(active[0], character) ? active[0] : null;
        }

        public static UserRelic Unlock(CharacterInfo character, RelicInfo info)
        {
            if (character?.Relics == null || info == null || !info.Enabled ||
                info.Class != character.Class || character.Level < Math.Max(1, info.MinimumCharacterLevel))
                return null;
            var existing = character.Relics.Where(x => x.Info == info).Take(2).ToArray();
            if (existing.Length != 0) return existing.Length == 1 ? existing[0] : null;
            var relic = SEnvir.UserRelicList.CreateNewObject();
            relic.Info = info;
            relic.Character = character;
            return relic;
        }

        public static bool TryActivate(CharacterInfo character, UserRelic relic)
        {
            if (!RelicRules.IsEligible(relic, character) || character.Relics == null ||
                !character.Relics.Contains(relic)) return false;
            foreach (var other in character.Relics)
                if (other != relic) other.Active = false;
            relic.Active = true;
            return true;
        }

        public static bool TryAwardKill(CharacterInfo character, bool boss) =>
            RelicRules.TryAwardKill(Active(character), character, boss);

        public static bool ProcessKill(Server.Models.PlayerObject player, bool boss)
        {
            var character = player?.Character;
            if (character?.Relics == null || player.Dead || SEnvir.RelicInfoList == null) return false;
            var active = Active(character);
            int oldLevel = active?.Level ?? 0;
            bool awarded = RelicRules.TryAwardKill(active, character, boss);
            // At most one new relic per eligible kill. The server owns the roll.
            foreach (var info in SEnvir.RelicInfoList.Binding)
            {
                if (!info.Enabled || info.Class != character.Class ||
                    character.Level < Math.Max(1, info.MinimumCharacterLevel) ||
                    character.Relics.Any(x => x.Info == info)) continue;
                int chance = Math.Clamp(boss ? info.BossUnlockBasisPoints : info.MonsterUnlockBasisPoints, 0, 10000);
                if (chance == 0 || SEnvir.Random.Next(10000) >= chance) continue;
                var unlocked = Unlock(character, info);
                if (unlocked != null)
                {
                    if (!character.Relics.Any(x => x.Active)) TryActivate(character, unlocked);
                    player.RefreshStats();
                    return true;
                }
            }
            if (awarded && active.Level != oldLevel) player.RefreshStats();
            return awarded;
        }

        public static bool TryEvolve(Server.Models.PlayerObject player, UserRelic relic, int expectedStage)
        {
            var character = player?.Character;
            if (player == null || player.Dead || player.TradePartner != null ||
                !RelicRules.IsEligible(relic, character) || !character.Relics.Contains(relic) ||
                relic.EvolutionStage != expectedStage || expectedStage < 0 || expectedStage >= 5 ||
                relic.Level < (expectedStage + 1) * 10) return false;
            int next = expectedStage + 1;
            var item = relic.Info.GetEvolutionItem(next);
            int count = relic.Info.GetEvolutionCount(next);
            if (count < 0 || count > 1000000 || (count > 0 && item == null)) return false;
            if (count > 0 && !player.TryConsumeRelicMaterial(item, count)) return false;
            relic.EvolutionStage = next;
            player.RefreshStats();
            return true;
        }

        public static bool TrySpend(CharacterInfo character, UserRelic relic, RelicTalent talent, int expectedSpent)
        {
            if (!RelicRules.IsEligible(relic, character) || character.Relics == null ||
                !character.Relics.Contains(relic)) return false;
            if (relic.OffenseRank < 0 || relic.DefenseRank < 0 || relic.MasteryRank < 0 ||
                relic.OffenseRank > 5 || relic.DefenseRank > 5 || relic.MasteryRank > 5) return false;
            int spent = relic.OffenseRank + relic.DefenseRank + relic.MasteryRank;
            if (spent != expectedSpent || spent >= RelicProgression.TalentPoints(relic.Level)) return false;
            switch (talent)
            {
                case RelicTalent.Destruction when relic.OffenseRank < 5: relic.OffenseRank++; return true;
                case RelicTalent.Protection when relic.DefenseRank < 5: relic.DefenseRank++; return true;
                case RelicTalent.Mastery when relic.MasteryRank < 5: relic.MasteryRank++; return true;
                default: return false;
            }
        }
    }
}
