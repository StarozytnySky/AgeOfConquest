using System;
using System.Collections.Generic;

namespace Aoc.Simulation
{
    public sealed partial class Match
    {
        /// <summary>Choose an independent dry landmark pad outside every reserved settlement.
        /// Bounded deterministic attempts never force a feature into a wall, water or another object.</summary>
        private bool TryGeneratedFeaturePosition(ProceduralTerrain terrain,ref uint random,int radius,
            out Position position,Position? distantFrom=null,int minimumDistance=0)
        {
            position=default;
            if (navigation==null || terrain==null) return false;
            int width=terrain.Columns, height=terrain.Rows, homeRegion=navigation.PhysicalRegion(settlements[homeSites[0]].Position);
            if (homeRegion<0 || width<=2*radius || height<=2*radius) return false;
            int buffer = World.HalfWidth >= 192000 ? 7 : World.HalfWidth >= 144000 ? 3 : 1;
            for (int attempt=0;attempt<384;attempt++)
            {
                int x=radius+(int)(NextPlacementRandom(ref random)%(uint)(width-2*radius));
                int z=radius+(int)(NextPlacementRandom(ref random)%(uint)(height-2*radius));
                Position p=navigation.GetCellCenter(x,z);
                if (distantFrom.HasValue && p.DistanceSquared(distantFrom.Value)<(long)minimumDistance*minimumDistance) continue;
                bool clear=true;
                foreach (var site in settlements)
                    if (GeneratedSettlementLayout.WithinPad(site.Position,site.Kind,p,radius+buffer)) { clear=false; break; }
                if (!clear || navigation.PhysicalRegion(p)!=homeRegion) continue;
                for (int dz=-radius;dz<=radius && clear;dz++) for (int dx=-radius;dx<=radius;dx++)
                {
                    var surface=terrain.SurfaceAt(x+dx,z+dz);
                    if (surface==TerrainSurface.Water || surface==TerrainSurface.Rock ||
                        !navigation.IsWalkable(navigation.GetCellCenter(x+dx,z+dz))) { clear=false; break; }
                }
                if (!clear) continue;
                long spacing=(long)(radius+2+buffer)*ProceduralTerrain.Step;
                spacing*=spacing;
                foreach (var cave in caves) if (p.DistanceSquared(cave.Position)<spacing) { clear=false; break; }
                foreach (var item in groundItems) if (p.DistanceSquared(item.Position)<spacing) { clear=false; break; }
                foreach (var ruin in ruins) if (p.DistanceSquared(ruin.Position)<spacing) { clear=false; break; }
                foreach (Position landmark in stonehengeSites) if (p.DistanceSquared(landmark)<spacing) { clear=false; break; }
                foreach (var camp in teutonCamps) if (p.DistanceSquared(camp.Position)<spacing) { clear=false; break; }
                if (!clear) continue;
                position=p; return true;
            }
            return false;
        }

        /// <summary>Generate reciprocal cave pairs only on suitable Medium or larger maps.
        /// Both endpoints have a dry exit court; authored cave links are never replaced.</summary>
        private void SeedGeneratedCaves(ProceduralTerrain terrain)
        {
            if (World.HalfWidth<=72000) return;
            uint random=unchecked((uint)terrain.Seed^0xD11F9367u);
            int pairs=World.HalfWidth<=96000?1:Math.Min(3,PlayerCount/2);
            var endpoints=new List<ClassicCaveDefinition>();
            for (int i=0;i<pairs;i++)
            {
                if (!TryGeneratedFeaturePosition(terrain,ref random,4,out Position a) ||
                    !TryGeneratedFeaturePosition(terrain,ref random,4,out Position b,a,Math.Max(36000,World.HalfWidth/2))) break;
                int first=endpoints.Count;
                endpoints.Add(new ClassicCaveDefinition(a,first+1,ClassicCaveFacing.SouthWest));
                endpoints.Add(new ClassicCaveDefinition(b,first,ClassicCaveFacing.SouthEast));
                caves=endpoints.ToArray();
            }
        }
    }
}
