using Library;
using Server.Envir;
using System;
using System.Globalization;
using C = Library.Network.ClientPackets;
using S = Library.Network.ServerPackets;

namespace Server.Models
{
    public partial class PlayerObject
    {
        private DateTime _nextMutationGuideRequest;

        public void ProcessMutationGuide(C.ZirconMutationGuideRequest request)
        {
            if (SEnvir.Now < _nextMutationGuideRequest) return;
            _nextMutationGuideRequest = SEnvir.Now.AddMilliseconds(500);
            var runtime = MidHighRateRuntime.Mutations;
            var result = new S.ZirconMutationGuideState { RequestId = request.RequestId,
                Enabled = runtime != null, Status = "Monster Mutations are disabled." };
            if (runtime != null)
            {
                var policy = runtime.Policy;
                result.CurrentMapEligible = CurrentMap?.Instance == null && runtime.HasMap(CurrentMap?.Info);
                result.ChanceBasisPoints = policy.ChanceBasisPoints;
                result.MinimumMonsterLevel = policy.MinimumMonsterLevel;
                result.Rules = runtime.Count; result.Maps = runtime.MapCount;
                string Describe(MidHighMutationPolicy.Profile p) =>
                    (100M * policy.Weight(p.Kind) / policy.TotalWeight).ToString("0.#", CultureInfo.InvariantCulture) +
                    "% of mutations | HP " + p.HealthPercent + "% | EXP " + p.ExperiencePercent +
                    "% | " + p.Gold.ToString("N0") + " Gold\n" + p.Mechanic;
                result.Vampiric = Describe(policy.Profiles[0]);
                result.Berserker = Describe(policy.Profiles[1]);
                result.Frozen = Describe(policy.Profiles[2]);
                result.Explosive = Describe(policy.Profiles[3]);
                result.Legendary = Describe(policy.Profiles[4]);
                result.Status = result.CurrentMapEligible ? "This map has eligible configured spawns." :
                    "This map is not configured for mutations.";
            }
            Enqueue(result);
        }
    }
}
