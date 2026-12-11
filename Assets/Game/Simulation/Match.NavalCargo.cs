namespace Aoc.Simulation
{
    public sealed partial class Match
    {
        /// <summary>Optional scenario support for the original ShipS cargo class; production cost is not established by the reference scripts.</summary>
        private void SpawnScenarioCargoBoats()
        {
            if (!NavalEnabled) return;
            for (int faction = 0; faction < PlayerCount; faction++)
            {
                int yard = ShipyardAt(HomeSettlement(faction));
                if (!shipyardDocks.TryGetValue(yard,out var dock)) continue;
                if (Spawn(faction,UnitKind.Infantry,dock.Water,ClassicUnitClass.ShipS))
                    shipPassengers.Add(nextUnitId-1,new System.Collections.Generic.List<int>(0));
            }
        }
        /// <summary>Validate land carriers and boats using their respective route domains and current ownership.</summary>
        private bool CanTransportAt(UnitState carrier, int site)
        {
            if (!OwnsTransportSite(carrier.Faction,site)) return false;
            if (carrier.ClassId == ClassicUnitClass.Wagon) return true;
            if (carrier.ClassId != ClassicUnitClass.ShipS || !NavalEnabled) return false;
            int yard = ShipyardAt(site);
            return OwnsStructure(carrier.Faction,yard) && structures[yard].Alive && shipyardDocks.TryGetValue(yard,out var dock) &&
                WaterRegion(carrier.Position) == WaterRegion(dock.Water);
        }
        private Position CargoDestination(UnitState carrier, int site) => carrier.ClassId == ClassicUnitClass.ShipS ? shipyardDocks[ShipyardAt(site)].Water : settlements[site].Position;
    }
}
