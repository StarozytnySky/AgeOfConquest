using System;
using System.Collections.Generic;

namespace Aoc.Simulation
{
    public sealed partial class Match
    {
        private struct ResearchJob { public int Owner, Index, Finish; }
        private Dictionary<string, int>[] siteResearch, playerResearch;
        private ResearchJob[,] researchJobs;
        public bool InfrastructureEnabled { get; private set; }
        private void InitializeInfrastructure(bool enabled, ClassicMatchOptions options)
        {
            InfrastructureEnabled = enabled;
            siteResearch = new Dictionary<string, int>[settlements.Count];
            playerResearch = new Dictionary<string, int>[PlayerCount];
            researchJobs = new ResearchJob[settlements.Count, ClassicResearch.ServiceCount];
            for (int i = 0; i < siteResearch.Length; i++) siteResearch[i] = new Dictionary<string, int>(StringComparer.Ordinal);
            for (int i = 0; i < playerResearch.Length; i++)
            {
                playerResearch[i] = new Dictionary<string, int>(StringComparer.Ordinal);
                // The native command requires this flag; only an explicit scenario can currently grant it.
                if (enabled && options != null && options.ScenarioHelpSacrificeAt(i)) playerResearch[i]["Help Sacrifice"] = 1;
            }
            InitializeRecruitment();
        }
        private int LocalResearch(int site, string key) => siteResearch != null && (uint)site < siteResearch.Length && siteResearch[site].TryGetValue(key, out int value) ? value : 0;
        private int GlobalResearch(int faction, string key) => playerResearch != null && ValidPlayer(faction) && playerResearch[faction].TryGetValue(key, out int value) ? value : 0;
        public bool HasResearch(int faction, int site, string key) => OwnsGarrison(faction, site) && LocalResearch(site, key) != 0;
        public bool HasPlayerResearch(int faction, string key) => GlobalResearch(faction, key) != 0;
        public int TrainingLimit(int faction) => InfrastructureEnabled ? GlobalResearch(faction, "maxtrainlevel") : ClassicProgression.TrainingMaximumLevel;
        /// <summary>Validate ownership, scoped prerequisites, duplicate research and the service's independent work slot.</summary>
        public ResearchStatus GetResearchStatus(int faction, int site, int index)
        {
            if (!InfrastructureEnabled || (uint)index >= ClassicResearch.Count) return ResearchStatus.Invalid;
            if (!OwnsGarrison(faction, site)) return ResearchStatus.NotOwned;
            var d = ClassicResearch.At(index);
            if (!ServiceOperational(site,d.Service)) return ResearchStatus.ServiceUnavailable;
            if (d.Nation != Civilization.Common && d.Nation != NationOf(faction)) return ResearchStatus.Invalid;
            foreach (var op in d.Operations)
            {
                if (op.Kind == ResearchOperationKind.NameSet && LocalResearch(site, op.Key) != 0 || op.Kind == ResearchOperationKind.NamePlr && GlobalResearch(faction, op.Key) != 0) return ResearchStatus.Completed;
                if (op.Kind == ResearchOperationKind.ReqSet && LocalResearch(site, op.Key) == 0 || op.Kind == ResearchOperationKind.ReqPlr && GlobalResearch(faction, op.Key) == 0) return ResearchStatus.MissingPrerequisite;
                if (op.Kind == ResearchOperationKind.NamePlr)
                    for (int s = 0; s < settlements.Count; s++) for (int b = 0; b < ClassicResearch.ServiceCount; b++)
                    {
                        var job = researchJobs[s,b]; if (job.Finish == 0 || job.Owner != faction) continue;
                        foreach (var pending in ClassicResearch.At(job.Index).Operations)
                            if (pending.Kind == ResearchOperationKind.NamePlr && pending.Key == op.Key) return ResearchStatus.Busy;
                    }
            }
            if (researchJobs[site,(int)d.Service].Finish != 0 || ServiceHasRecruitment(site, d.Service) || d.Service == SettlementService.Tavern && TownActionRemaining(faction, site) > 0) return ResearchStatus.Busy;
            return localEconomies[site].Gold >= d.Gold ? ResearchStatus.Available : ResearchStatus.InsufficientGold;
        }
        public int ResearchRemaining(int faction, int site, SettlementService service) => InfrastructureEnabled && OwnsGarrison(faction, site) && (uint)service < ClassicResearch.ServiceCount ? Math.Max(0, researchJobs[site,(int)service].Finish - Tick) : 0;
        public bool QueueResearch(int faction, int site, int index)
        {
            if (Result != MatchResult.Running || GetResearchStatus(faction, site, index) != ResearchStatus.Available) return false;
            orders.Add(new Order { Kind = OrderKind.Research, Faction = faction, SettlementId = site, TargetId = index }); return true;
        }
        private void ApplyResearch(Order order)
        {
            int site = order.SettlementId, index = order.TargetId;
            if (GetResearchStatus(order.Faction, site, index) != ResearchStatus.Available) return;
            var d = ClassicResearch.At(index); var e = localEconomies[site]; e.Gold -= d.Gold; localEconomies[site] = e;
            researchJobs[site,(int)d.Service] = new ResearchJob { Owner = order.Faction, Index = index, Finish = Tick + d.Seconds * TicksPerSecond };
        }
        /// <summary>Apply completed effects only while the commissioning faction still owns the service.</summary>
        private void ResolveInfrastructure()
        {
            if (!InfrastructureEnabled) return;
            for (int site = 0; site < settlements.Count; site++) for (int b = 0; b < ClassicResearch.ServiceCount; b++)
            {
                var job = researchJobs[site,b]; if (job.Finish == 0) continue;
                if (!OwnsGarrison(job.Owner, site)) { researchJobs[site,b] = default; continue; }
                if (!ServiceOperational(site,(SettlementService)b)) { job.Finish++; researchJobs[site,b] = job; continue; }
                if (Tick < job.Finish) continue;
                foreach (var op in ClassicResearch.At(job.Index).Operations)
                {
                    if (op.Kind == ResearchOperationKind.NameSet) siteResearch[site][op.Key] = 1;
                    if (op.Kind == ResearchOperationKind.NamePlr) playerResearch[job.Owner][op.Key] = 1;
                    if (op.Kind == ResearchOperationKind.SetsSet) siteResearch[site][op.Key] = op.Value;
                    if (op.Kind == ResearchOperationKind.SetsPlr) playerResearch[job.Owner][op.Key] = op.Value;
                    if (op.Kind == ResearchOperationKind.NamePlr && op.Key == "Buy map") Fog?.ExploreCircle(job.Owner, settlements[site].Position, 16000 * ClassicUnitCatalog.MillimetersPerReferenceUnit, settlements);
                }
                researchJobs[site,b] = default;
            }
            ResolveRecruitment();
        }
        /// <summary>Research remains attached to a settlement; pending enemy work is cancelled at capture.</summary>
        private void CancelInfrastructureWork(int site)
        {
            if (!InfrastructureEnabled) return;
            for (int b = 0; b < ClassicResearch.ServiceCount; b++) researchJobs[site,b] = default;
            CancelRecruitment(site);
        }
    }
}
