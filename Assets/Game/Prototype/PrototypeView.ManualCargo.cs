using Aoc.Simulation;

namespace Aoc.Prototype
{
    public sealed partial class PrototypeView
    {
        private Match observedManualCargoMatch;
        private int observedManualCargoMule = -1;

        /// <summary>Apply the original manual-mule selection only after a successful authoritative spawn.</summary>
        private void ResolveManualCargoSelection()
        {
            if (!ReferenceEquals(observedManualCargoMatch,match))
            {
                observedManualCargoMatch = match;
                observedManualCargoMule = -1;
            }
            int id = match.LastManualCargoMule(0);
            if (id < 0 || id == observedManualCargoMule) return;
            observedManualCargoMule = id;
            if (!match.TryGetUnit(id,out UnitState mule) || !match.CanControlUnit(0,mule)) return;

            TryCancelHudTarget();
            ClearHolderSelection(); ClearItemTarget();
            selectedSettlement = selectedStructure = selectedRuin = selectedTeutonCamp = selectedStonehenge = -1;
            formationMenuHero = -1; researchOpen = fieldInventoryOpen = false;
            selection.Clear(); selectedIds.Clear();
            selection.Add(id); selectedIds.Add(id);
            tacticalPage = true; strategicDirty = true;
        }
    }
}
