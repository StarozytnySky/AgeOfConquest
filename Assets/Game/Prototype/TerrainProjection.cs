using Aoc.Simulation;
using UnityEngine;

namespace Aoc.Prototype
{
    /// <summary>Project ground commands onto the exact height-field triangles without per-chunk colliders.</summary>
    public static class TerrainProjection
    {
        /// <summary>Find the nearest intersection within the bounded height slab and world footprint.</summary>
        public static bool TryPick(ProceduralTerrain terrain, Ray ray, out Position result)
        {
            result = default;
            if (Mathf.Abs(ray.direction.y) < .00001f) return false;
            float limit = ProceduralTerrain.MaximumHeight / 1000f;
            float a = (-limit - ray.origin.y) / ray.direction.y, b = (limit - ray.origin.y) / ray.direction.y;
            float near = Mathf.Max(0, Mathf.Min(a, b)), far = Mathf.Max(a, b);
            if (far < near) return false;
            Vector3 p = ray.GetPoint(near), q = ray.GetPoint(far);
            WorldLayout world = terrain.World;
            float width = world.HalfWidth / 1000f, depth = world.HalfDepth / 1000f;
            if (Mathf.Max(p.x, q.x) < -width || Mathf.Min(p.x, q.x) > width || Mathf.Max(p.z, q.z) < -depth || Mathf.Min(p.z, q.z) > depth) return false;
            if (terrain.NativeAssembly != null) return TryPickNative(terrain.NativeAssembly,ray,p,q,out result);
            int x0 = world.XCell(Mathf.FloorToInt(Mathf.Min(p.x, q.x) * 1000), ProceduralTerrain.Step);
            int x1 = world.XCell(Mathf.CeilToInt(Mathf.Max(p.x, q.x) * 1000), ProceduralTerrain.Step);
            int z0 = world.ZCell(Mathf.FloorToInt(Mathf.Min(p.z, q.z) * 1000), ProceduralTerrain.Step);
            int z1 = world.ZCell(Mathf.CeilToInt(Mathf.Max(p.z, q.z) * 1000), ProceduralTerrain.Step);
            float best = float.PositiveInfinity;
            for (int z = z0; z <= z1; z++)
                for (int x = x0; x <= x1; x++)
                {
                    Vector3 v00 = Vertex(terrain, x, z), v10 = Vertex(terrain, x + 1, z);
                    Vector3 v01 = Vertex(terrain, x, z + 1), v11 = Vertex(terrain, x + 1, z + 1);
                    if (terrain.SurfaceAt(x, z) == TerrainSurface.Water)
                    {
                        float level = WorldHydrology.SurfaceLevel / 1000f;
                        v00.y = v10.y = v01.y = v11.y = level;
                    }
                    Intersect(ray, v00, v01, v10, ref best);
                    Intersect(ray, v10, v01, v11, ref best);
                }
            if (float.IsPositiveInfinity(best)) return false;
            Vector3 hit = ray.GetPoint(best);
            result = world.Clamp(new Position(Mathf.RoundToInt(hit.x * 1000), Mathf.RoundToInt(hit.z * 1000)));
            return true;
        }

        /// <summary>Intersect the actual authored height triangles rather than the coarse presentation grid.</summary>
        private static bool TryPickNative(NativeWorldAssembly native,Ray ray,Vector3 p,Vector3 q,out Position result)
        {
            result=default;
            var world=native.World; int step=native.HeightStep;
            int x0=world.XCell(Mathf.FloorToInt(Mathf.Min(p.x,q.x)*1000),step), x1=world.XCell(Mathf.CeilToInt(Mathf.Max(p.x,q.x)*1000),step);
            int z0=world.ZCell(Mathf.FloorToInt(Mathf.Min(p.z,q.z)*1000),step), z1=world.ZCell(Mathf.CeilToInt(Mathf.Max(p.z,q.z)*1000),step);
            float best=float.PositiveInfinity;
            Vector3 VertexAt(int x,int z) => new Vector3((x*step-world.HalfWidth)/1000f,native.PreviewVertexHeight(x,z)/1000f,(z*step-world.HalfDepth)/1000f);
            for (int z=z0;z<=z1;z++) for (int x=x0;x<=x1;x++)
            {
                var a=VertexAt(x,z); var b=VertexAt(x+1,z); var c=VertexAt(x,z+1); var d=VertexAt(x+1,z+1);
                Intersect(ray,a,c,d,ref best); Intersect(ray,a,d,b,ref best);
            }
            if (float.IsPositiveInfinity(best)) return false;
            var hit=ray.GetPoint(best);
            result=world.Clamp(new Position(Mathf.RoundToInt(hit.x*1000),Mathf.RoundToInt(hit.z*1000)));
            return true;
        }

        /// <summary>Convert a lattice vertex to Unity world space.</summary>
        private static Vector3 Vertex(ProceduralTerrain t, int x, int z) => new Vector3(
            (x * ProceduralTerrain.Step - t.World.HalfWidth) / 1000f, t.VertexHeight(x, z) / 1000f,
            (z * ProceduralTerrain.Step - t.World.HalfDepth) / 1000f);

        /// <summary>Two-sided ray/triangle intersection retaining the closest forward hit.</summary>
        private static void Intersect(Ray ray, Vector3 a, Vector3 b, Vector3 c, ref float best)
        {
            Vector3 e1 = b - a, e2 = c - a, p = Vector3.Cross(ray.direction, e2);
            float det = Vector3.Dot(e1, p);
            if (Mathf.Abs(det) < .000001f) return;
            Vector3 t = ray.origin - a;
            float u = Vector3.Dot(t, p) / det;
            if (u < -.00001f || u > 1.00001f) return;
            Vector3 q = Vector3.Cross(t, e1);
            float v = Vector3.Dot(ray.direction, q) / det;
            if (v < -.00001f || u + v > 1.00001f) return;
            float distance = Vector3.Dot(e2, q) / det;
            if (distance >= 0 && distance < best) best = distance;
        }
    }
}
