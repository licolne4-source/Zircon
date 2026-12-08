using Library;
using Library.Network;
using Library.Network.CodexPackets;
using Server.Envir;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;

namespace Server.Models
{
    internal static class NemesisHunt
    {
        private static Point Camp => new(Config.NemesisCampX, Config.NemesisCampY);
        private static Point First => new(Config.NemesisLair1X, Config.NemesisLair1Y);
        private static Point Second => new(Config.NemesisLair2X, Config.NemesisLair2Y);
        private static bool OnHuntMap(Map map) => Config.NemesisMapIndex > 0 &&
            map?.Info.Index == Config.NemesisMapIndex && map.Instance == null;

        private static bool ValidSite(Map map, Point point) =>
            map.GetCell(point) is { SafeZone: null };

        private static bool SitesReady(Map map) => OnHuntMap(map) &&
            Camp != First && Camp != Second && First != Second &&
            ValidSite(map, Camp) && ValidSite(map, First) && ValidSite(map, Second);

        internal static void TryFindTrace(PlayerObject player, MonsterObject killed)
        {
            if (!OnHuntMap(killed.CurrentMap) || player.Dead || Config.NemesisBossIndex <= 0 ||
                SEnvir.Random.Next(10) != 0 || !SitesReady(killed.CurrentMap) ||
                !MonsterCodexProgress.TryLoad(player.Character, out var progress) || progress.NemesisStage != 0)
                return;

            progress.NemesisStage = 1;
            progress.Save(player.Character);
            player.Connection?.ReceiveChat("You found a beast trace! Open Monster Codex > Nemesis.", MessageType.System);
        }

        internal static string Hint(MonsterCodexProgress progress)
        {
            if (Config.NemesisMapIndex <= 0 || Config.NemesisBossIndex <= 0)
                return "The BV hunt has not been configured.";
            if (progress.NemesisStage == 0) return "Hunt wild monsters on BV to find a beast trace.";
            if (progress.NemesisStage == 1) return $"Inspect the abandoned camp at {Camp.X}, {Camp.Y}.";
            Point site = progress.NemesisStage == 2 ? First : Second;
            return $"Bring your party to the lair at {site.X}, {site.Y} and use the bait.";
        }

        internal static string Act(PlayerObject player, MonsterCodexProgress progress, CodexAction action)
        {
            var map = player.CurrentMap;
            if (player.Dead || !OnHuntMap(map)) return "Visit BV while alive.";
            if (!SitesReady(map)) return "The hunt sites are not configured.";
            if (action == CodexAction.FollowTrace)
            {
                if (progress.NemesisStage != 1) return "Find a fresh trace first.";
                if (!Functions.InRange(player.CurrentLocation, Camp, 2)) return "Move closer to the camp.";
                progress.NemesisStage = 2 + SEnvir.Random.Next(2);
                progress.Save(player.Character);
                return "You found tracks. Bait is ready!";
            }
            if (progress.NemesisStage != 2 && progress.NemesisStage != 3) return "Inspect the camp first.";
            Point lair = progress.NemesisStage == 2 ? First : Second;
            if (!Functions.InRange(player.CurrentLocation, lair, 2)) return "Move closer to your marked lair.";
            if (map.Objects.OfType<MonsterObject>().Any(m => !m.Dead && m.NemesisParty != null))
                return "Another hunt is active. Your bait is safe.";
            var info = SEnvir.MonsterInfoList?.Binding.FirstOrDefault(m => m.Index == Config.NemesisBossIndex && m.IsBoss);
            if (info == null) return "The Nemesis boss is not configured.";

            var boss = MonsterObject.GetMonster(info);
            if (boss == null) return "The configured boss cannot spawn.";
            boss.NemesisParty = new HashSet<int> { player.Character.Index };
            if (player.GroupMembers != null)
                foreach (var member in player.GroupMembers)
                    if (!member.Dead && member.CurrentMap == map &&
                        Functions.InRange(member.CurrentLocation, lair, Config.MaxViewRange))
                        boss.NemesisParty.Add(member.Character.Index);

            boss.NemesisExpiry = SEnvir.Now.AddMinutes(15);
            if (!boss.Spawn(map, lair)) return "The lair is blocked. Your bait is safe.";
            progress.NemesisStage = 0;
            progress.Save(player.Character);
            return "Nemesis has appeared! You have 15 minutes.";
        }
    }

    public partial class MonsterObject
    {
        internal HashSet<int> NemesisParty;
        internal DateTime NemesisExpiry;
        private bool nemesisSettled;

        private void FinishNemesis()
        {
            if (nemesisSettled) return;
            nemesisSettled = true;
            foreach (var hunter in CurrentMap.Objects.OfType<PlayerObject>())
            {
                if (hunter.Dead || !NemesisParty.Contains(hunter.Character.Index) ||
                    !Functions.InRange(hunter.CurrentLocation, CurrentLocation, Config.MaxViewRange) ||
                    !MonsterCodexProgress.TryLoad(hunter.Character, out var progress) || !progress.AwardNemesisFragment())
                    continue;

                progress.Save(hunter.Character);
                hunter.Connection?.ReceiveChat($"Nemesis trophy: {progress.NemesisFragments}/3." +
                    (progress.NemesisFragments == 3 ? " BV Nemesis Hunter unlocked!" : ""), MessageType.System);
            }
        }
    }
}
