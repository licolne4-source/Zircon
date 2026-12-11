using Library;
using Library.SystemModels;
using Server.DBModels;
using Server.Envir;
using System;
using System.Linq;
using S = Library.Network.ServerPackets;

namespace Server.Models
{
    public partial class PlayerObject
    {
        // At most one service window (earning + claim grace) may be active. A
        // deterministic order also protects against accidental manual DB overlap.
        private static FortuneSeasonInfo CurrentFountainSeason(DateTime now) =>
            SEnvir.FortuneSeasonInfoList?.Binding
                .Where(s => s.Enabled && FortuneFountainMath.ValidSeasonWindow(s.StartUtc, s.EndUtc, s.ClaimUntilUtc)
                    && FortuneFountainMath.SeasonClaimable(now, s.StartUtc, s.ClaimUntilUtc))
                .OrderByDescending(s => s.StartUtc).ThenBy(s => s.Index).FirstOrDefault();

        private UserFortuneSeasonProgress FindFountainSeasonProgress(FortuneSeasonInfo season, bool create)
        {
            if (season == null) return null;
            var account = Character.Account;
            var progress = account.FountainSeasonProgress.FirstOrDefault(p => p.Season == season);
            if (progress != null || !create) return progress;
            progress = SEnvir.UserFortuneSeasonProgressList.CreateNewObject();
            progress.Account = account;
            progress.Season = season;
            return progress;
        }

        private void FillFountainSeasonState(S.FortuneFountainState state)
        {
            DateTime now = DateTime.UtcNow;
            var season = CurrentFountainSeason(now);
            if (season == null) return;
            state.SeasonIndex = season.Index;
            state.SeasonName = season.Name;
            state.SeasonEndUtc = season.EndUtc;
            state.SeasonClaimUntilUtc = season.ClaimUntilUtc;
            state.SeasonEarning = FortuneFountainMath.SeasonEarnable(now, season.StartUtc, season.EndUtc);
            state.SeasonScore = FindFountainSeasonProgress(season, false)?.Score ?? 0;
        }

        private int AwardFountainSeason(int gradeXP, int talentBonusPercent = 0)
        {
            DateTime now = DateTime.UtcNow;
            var season = CurrentFountainSeason(now);
            if (season == null || !FortuneFountainMath.SeasonEarnable(now, season.StartUtc, season.EndUtc)) return 0;
            int award = FortuneFountainMath.ApplyTalentPercent(FortuneFountainMath.SeasonScoreForXP(gradeXP, season.ScorePercent), talentBonusPercent, 10000);
            if (award <= 0) return 0;

            // Uses raw grade XP rather than XP actually added: max-level players can compete.
            var progress = FindFountainSeasonProgress(season, true);
            long previous = Math.Clamp(progress.Score, 0, FortuneFountainMath.MaximumSeasonScore);
            progress.Score = Math.Min(FortuneFountainMath.MaximumSeasonScore, previous + award);
            return (int)(progress.Score - previous);
        }

        private static bool ValidSeasonReward(FortuneSeasonRewardInfo row, FortuneSeasonInfo season) =>
            row.Enabled && row.Season == season && row.RequiredScore > 0 &&
            row.FortunePoints >= 0 && row.FortunePoints <= 10000 &&
            (row.Item == null
                ? row.FortunePoints > 0
                : row.ItemCount >= 1 && row.ItemCount <= Math.Max(1, row.Item.StackSize));

        private static bool SeasonRewardClaimed(UserFortuneSeasonProgress progress, FortuneSeasonRewardInfo row) =>
            progress != null && progress.Claims.Any(c => c.Reward == row);

        private void SendFountainSeason(FortuneFountainInfo fountain, int page, string message = null)
        {
            DateTime now = DateTime.UtcNow;
            var season = CurrentFountainSeason(now);
            var state = FountainState(fountain, FountainPhase.Season, message ?? "Earn season score from successful throws.");
            if (season == null || state.SeasonIndex != season.Index)
            {
                state.Message = message ?? "No Fortune Season is currently available.";
                state.PageCount = 1;
                Enqueue(state);
                return;
            }

            var progress = FindFountainSeasonProgress(season, false);
            var rows = SEnvir.FortuneSeasonRewardInfoList.Binding.Where(r => ValidSeasonReward(r, season))
                .OrderBy(r => r.RequiredScore).ThenBy(r => r.Index).ToArray();
            const int pageSize = 5;
            state.PageCount = Math.Max(1, (rows.Length + pageSize - 1) / pageSize);
            state.Page = Math.Clamp(page, 0, state.PageCount - 1);
            if (message == null)
                state.Message = state.SeasonEarning
                    ? $"Earn until {season.EndUtc:yyyy-MM-dd HH:mm} UTC. Claim before {season.ClaimUntilUtc:yyyy-MM-dd HH:mm} UTC."
                    : $"Season ended. Claim unlocked rewards before {season.ClaimUntilUtc:yyyy-MM-dd HH:mm} UTC.";

            foreach (var row in rows.Skip(state.Page * pageSize).Take(pageSize))
            {
                bool claimed = SeasonRewardClaimed(progress, row);
                int requiredLevel = Math.Clamp(row.RequiredFortuneLevel, 1, FortuneFountainMath.MaximumFortuneLevel);
                bool eligible = FortuneFountainMath.SeasonRewardEligible(state.SeasonScore, state.FortuneXP, row.RequiredScore, requiredLevel, claimed);
                string status = claimed ? "CLAIMED" : eligible ? "CLAIM" : "LOCKED";
                string reward = row.Item != null ? $"{row.Item.ItemName} x{row.ItemCount}" : "";
                if (row.FortunePoints > 0)
                    reward += (reward.Length > 0 ? " + " : "") + $"{row.FortunePoints} FP";
                state.ShopIds.Add(row.Index);
                state.RowEnabled.Add(eligible);
                state.Rows.Add($"{row.Name}: {row.RequiredScore} pts, Lv.{requiredLevel} - {reward} [{status}]");
            }
            Enqueue(state);
        }

        private void ClaimFountainSeasonReward(FortuneFountainInfo fountain, int seasonIndex, int rewardIndex, int page)
        {
            DateTime now = DateTime.UtcNow;
            var season = CurrentFountainSeason(now);
            if (season == null || season.Index != seasonIndex)
            {
                SendFountainSeason(fountain, page, "The season is no longer available.");
                return;
            }

            var row = SEnvir.FortuneSeasonRewardInfoList.Binding.FirstOrDefault(r =>
                r.Index == rewardIndex && ValidSeasonReward(r, season));
            var progress = FindFountainSeasonProgress(season, false);
            string message;
            if (row == null) message = "This reward is not available.";
            else if (SeasonRewardClaimed(progress, row)) message = "Already claimed.";
            else if (progress == null || progress.Score < row.RequiredScore) message = "Not enough season score.";
            else if (!FortuneFountainMath.LevelUnlocked(GetFountainXP(), row.RequiredFortuneLevel)) message = "Fortune Level too low.";
            else if (row.Item != null && !TryFountainItem(row.Item, row.ItemCount)) message = "Not enough inventory space. Try again.";
            else
            {
                // All requests run on the game thread. The persisted claim is shared
                // by characters on the account; a repeated packet cannot pay again.
                var claim = SEnvir.UserFortuneSeasonClaimList.CreateNewObject();
                claim.Progress = progress;
                claim.Reward = row;
                claim.ClaimedUtc = now;
                var account = Character.Account;
                account.FountainPoints = Math.Min(1_000_000_000L, account.FountainPoints + row.FortunePoints);
                LogMilestone(MilestoneType.FountainSeasonReward, 1);
                message = $"Claimed {row.Name}!";
            }
            SendFountainSeason(fountain, page, message);
        }
    }
}
