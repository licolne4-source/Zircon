using Library;
using Library.SystemModels;
using Server.DBModels;
using Server.Envir;
using System;
using System.Collections.Generic;
using System.Linq;
using S = Library.Network.ServerPackets;

namespace Server.Models
{
    public partial class PlayerObject
    {
        private sealed class FountainTalentBonuses
        {
            private readonly Dictionary<FountainTalentEffect, int> _effects = new();
            public int Get(FountainTalentEffect effect) => _effects.TryGetValue(effect, out int value) ? value : 0;
            public void Add(FountainTalentEffect effect, int value)
            {
                _effects[effect] = Math.Min(FortuneFountainMath.TalentEffectCap(effect), Get(effect) + Math.Max(0, value));
            }
            public int AnglePenaltyPercent => 100 - Get(FountainTalentEffect.AngleForgiveness);
            public string Summary => $"Tol +{Get(FountainTalentEffect.Tolerance)} | Sweep +{Get(FountainTalentEffect.SweepTime)}ms | " +
                $"FP +{Get(FountainTalentEffect.PointBonus)}% | XP +{Get(FountainTalentEffect.XPBonus)}% | Season +{Get(FountainTalentEffect.SeasonScoreBonus)}%";
        }

        private UserFortuneTalent FindFountainTalentRecord(FortuneTalentInfo talent) =>
            Character.Account.FountainTalents.FirstOrDefault(r => r.Talent == talent);

        private long FountainTalentSpent() => Character.Account.FountainTalents.Sum(r => (long)Math.Max(0, r.SpentPoints));

        private int ActiveFountainTalentRank(FortuneTalentInfo talent, HashSet<FortuneTalentInfo> visited)
        {
            if (talent == null || !talent.Enabled || !FortuneTalentInfo.ValidDefinition(talent) ||
                CurrentFountainLevel() < talent.RequiredFortuneLevel || !visited.Add(talent)) return 0;
            int rank = Math.Clamp(FindFountainTalentRecord(talent)?.Rank ?? 0, 0, talent.MaxRank);
            if (rank == 0) return 0;
            if (talent.Prerequisite != null &&
                ActiveFountainTalentRank(talent.Prerequisite, visited) < talent.PrerequisiteRank) return 0;
            return rank;
        }

        private bool FountainTalentPrerequisiteMet(FortuneTalentInfo talent) =>
            talent.Prerequisite == null ||
            ActiveFountainTalentRank(talent.Prerequisite, new HashSet<FortuneTalentInfo> { talent }) >= talent.PrerequisiteRank;

        private FountainTalentBonuses GetFountainTalentBonuses()
        {
            var bonuses = new FountainTalentBonuses();
            foreach (var record in Character.Account.FountainTalents)
            {
                var talent = record.Talent;
                int rank = ActiveFountainTalentRank(talent, new HashSet<FortuneTalentInfo>());
                if (rank > 0) bonuses.Add(talent.Effect, rank * talent.ValuePerRank);
            }
            return bonuses;
        }

        private long FountainResetItems(FortuneFountainInfo fountain) =>
            fountain?.TalentResetItem == null ? 0 :
                Inventory.Where(i => i != null && i.Info == fountain.TalentResetItem).Sum(i => i.Count);

        private void FillFountainTalentState(S.FortuneFountainState state, FortuneFountainInfo fountain)
        {
            var account = Character.Account;
            long spent = FountainTalentSpent();
            state.TalentPointsTotal = FortuneFountainMath.TalentPointsForLevel(state.FortuneLevel);
            state.TalentPointsAvailable = FortuneFountainMath.TalentAvailable(state.FortuneLevel, spent);
            state.TalentNextResetUtc = FortuneFountainMath.TalentNextFreeReset(account.FountainTalentLastFreeResetUtc);
            bool allocated = spent > 0 || account.FountainTalents.Any(r => r.Rank > 0);
            state.TalentCanFreeReset = allocated && FortuneFountainMath.TalentFreeResetReady(DateTime.UtcNow, account.FountainTalentLastFreeResetUtc);
            state.TalentCanScrollReset = allocated && FountainResetItems(fountain) > 0;
            state.TalentResetItemName = fountain?.TalentResetItem?.ItemName ?? "";
            state.TalentSummary = GetFountainTalentBonuses().Summary;
        }

        private static string FountainTalentEffectDescription(FountainTalentEffect effect, int value) => effect switch
        {
            FountainTalentEffect.Tolerance => $"+{value} tolerance per rank",
            FountainTalentEffect.SweepTime => $"+{value} ms sweep period per rank",
            FountainTalentEffect.AngleForgiveness => $"-{value}% angle penalty per rank",
            FountainTalentEffect.PointBonus => $"+{value}% base Fortune Points per rank",
            FountainTalentEffect.PerfectBonusChance => $"+{value} percentage points Perfect item chance per rank",
            FountainTalentEffect.ComboBonus => $"+{value} FP per paid combo per rank",
            FountainTalentEffect.XPBonus => $"+{value}% Fortune XP per rank",
            FountainTalentEffect.DailyMissionBonus => $"+{value} FP per completed daily mission per rank",
            FountainTalentEffect.SeasonScoreBonus => $"+{value}% season score per rank",
            _ => "Invalid effect"
        };

        private string FountainTalentLock(FortuneTalentInfo row, int level, int available, int rank)
        {
            if (rank >= row.MaxRank) return "MAX";
            if (level < row.RequiredFortuneLevel) return $"Lv.{row.RequiredFortuneLevel}";
            if (!FountainTalentPrerequisiteMet(row)) return $"Need {row.Prerequisite.Name} {row.PrerequisiteRank}";
            if (available < row.CostPerRank) return "Not enough TP";
            return "";
        }

        private void SendFountainTalents(FortuneFountainInfo fountain, FountainTalentBranch branch, int page, string message = null)
        {
            if (!Enum.IsDefined(typeof(FountainTalentBranch), branch)) branch = FountainTalentBranch.Precision;
            var state = FountainState(fountain, FountainPhase.Talents,
                message ?? "Select a branch and click a talent to spend points. Bonuses apply only to Fortune Fountain.");
            state.TalentBranch = branch;
            var rows = SEnvir.FortuneTalentInfoList.Binding.Where(t => t.Enabled && t.Branch == branch && FortuneTalentInfo.ValidDefinition(t))
                .OrderBy(t => t.Order).ThenBy(t => t.Index).ToArray();
            const int pageSize = 5;
            state.PageCount = Math.Max(1, (rows.Length + pageSize - 1) / pageSize);
            state.Page = Math.Clamp(page, 0, state.PageCount - 1);
            foreach (var row in rows.Skip(state.Page * pageSize).Take(pageSize))
            {
                int rank = Math.Max(0, FindFountainTalentRecord(row)?.Rank ?? 0);
                string locked = FountainTalentLock(row, state.FortuneLevel, state.TalentPointsAvailable, rank);
                state.ShopIds.Add(row.Index);
                state.RowEnabled.Add(string.IsNullOrEmpty(locked));
                state.Rows.Add($"{row.Name} {rank}/{row.MaxRank} - {row.CostPerRank} TP" +
                    (string.IsNullOrEmpty(locked) ? " [LEARN]" : $" [{locked}]"));
                string hint = FountainTalentEffectDescription(row.Effect, row.ValuePerRank);
                if (row.Prerequisite != null) hint += $"; Requires {row.Prerequisite.Name} rank {row.PrerequisiteRank}";
                hint += $"; Fortune Lv.{row.RequiredFortuneLevel}";
                if (rank > 0 && ActiveFountainTalentRank(row, new HashSet<FortuneTalentInfo>()) == 0)
                    hint += "; Currently inactive: prerequisite or level requirement";
                state.RowHints.Add(hint);
            }
            if (rows.Length == 0 && message == null) state.Message = "No enabled talents configured for this branch. Ask an administrator to add the default tree.";
            Enqueue(state);
        }

        private void LearnFountainTalent(FortuneFountainInfo fountain, FountainTalentBranch branch, int index, int page)
        {
            var talent = SEnvir.FortuneTalentInfoList.Binding.FirstOrDefault(t => t.Index == index && t.Enabled && t.Branch == branch);
            string message;
            if (talent == null || !FortuneTalentInfo.ValidDefinition(talent)) message = "Talent is unavailable.";
            else
            {
                var record = FindFountainTalentRecord(talent);
                int rank = Math.Max(0, record?.Rank ?? 0);
                int level = CurrentFountainLevel();
                int available = FortuneFountainMath.TalentAvailable(level, FountainTalentSpent());
                string locked = FountainTalentLock(talent, level, available, rank);
                if (!string.IsNullOrEmpty(locked)) message = locked;
                else
                {
                    if (record == null)
                    {
                        record = SEnvir.UserFortuneTalentList.CreateNewObject();
                        record.Account = Character.Account;
                        record.Talent = talent;
                    }
                    record.Rank = rank + 1;
                    // Store the actual amount paid, not the current configurable price.
                    record.SpentPoints = Math.Max(0, record.SpentPoints) + talent.CostPerRank;
                    message = $"{talent.Name} upgraded to rank {record.Rank}.";
                }
            }
            SendFountainTalents(fountain, branch, page, message);
        }

        private void ResetFountainTalents(FortuneFountainInfo fountain, FountainTalentBranch branch, int page, bool useScroll)
        {
            var account = Character.Account;
            DateTime now = DateTime.UtcNow;
            string message;
            bool allocated = FountainTalentSpent() > 0 || account.FountainTalents.Any(r => r.Rank > 0);
            if (!allocated) message = "No talents to reset.";
            else if (useScroll && (fountain.TalentResetItem == null || FountainResetItems(fountain) < 1))
                message = "Talent reset scroll not available.";
            else if (!useScroll && !FortuneFountainMath.TalentFreeResetReady(now, account.FountainTalentLastFreeResetUtc))
                message = $"Free reset available at {FortuneFountainMath.TalentNextFreeReset(account.FountainTalentLastFreeResetUtc):yyyy-MM-dd HH:mm} UTC.";
            else
            {
                if (useScroll) TakeItem(fountain.TalentResetItem, 1);
                else account.FountainTalentLastFreeResetUtc = now;
                // Keep account records for stable DB references, clear ranks and paid points.
                foreach (var record in account.FountainTalents)
                {
                    record.Rank = 0;
                    record.SpentPoints = 0;
                }
                message = "All Fortune talents reset. Talent points refunded.";
            }
            SendFountainTalents(fountain, branch, page, message);
        }
    }
}
