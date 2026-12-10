using System;
using System.Collections.Generic;
using Aoc.Simulation;
using UnityEngine;

namespace Aoc.Prototype
{
    /// <summary>Presentation-only asset references. Empty slots deliberately use prototype art.</summary>
    [CreateAssetMenu(menuName = "Age of Conquest/World Art Catalog", fileName = "AocWorldArt")]
    public sealed class WorldArtCatalog : ScriptableObject
    {
        public const string ResourceName = "AocWorldArt";
        public const int UnitKinds = 5, SettlementKinds = 3, PlantSlots = 7;
        public Mesh[] unitNear = new Mesh[UnitKinds];
        public Mesh[] unitFar = new Mesh[UnitKinds];
        public Mesh[] settlements = new Mesh[SettlementKinds];
        // Oak, pine, willow, shrub, grass, trunk, strategic canopy.
        public Mesh[] plants = new Mesh[PlantSlots];
        public Mesh[] distantCrowns = new Mesh[3];
        public Material unitMaterial;
        public Material groundMaterial;
        public Material buildingMaterial;

        /// <summary>Return a valid mesh or null, including when a serialized array is incomplete.</summary>
        public static Mesh At(Mesh[] entries, int index, Bounds envelope)
        {
            if (entries == null || index < 0 || index >= entries.Length) return null;
            Mesh mesh = entries[index];
            return Fits(mesh, envelope) ? mesh : null;
        }

        /// <summary>Reject empty, multi-submesh, non-finite or out-of-envelope geometry.</summary>
        public static bool Fits(Mesh mesh, Bounds envelope)
        {
            if (mesh == null || mesh.vertexCount == 0 || mesh.subMeshCount != 1 || mesh.GetIndexCount(0) == 0 ||
                mesh.GetTopology(0) != MeshTopology.Triangles) return false;
            Bounds b = mesh.bounds;
            Vector3 min = b.min, max = b.max;
            return Finite(min) && Finite(max) && envelope.Contains(min) && envelope.Contains(max) && b.size.sqrMagnitude > 0;
        }

        /// <summary>Check all components before comparing bounds.</summary>
        private static bool Finite(Vector3 point) =>
            !float.IsNaN(point.x) && !float.IsInfinity(point.x) &&
            !float.IsNaN(point.y) && !float.IsInfinity(point.y) &&
            !float.IsNaN(point.z) && !float.IsInfinity(point.z);

        /// <summary>Unit meshes share a centered envelope and existing archetype transforms.</summary>
        public static Bounds UnitEnvelope(bool distant) =>
            new Bounds(Vector3.zero, new Vector3(1.002f, distant ? 1.002f : 2.002f, 1.002f));

        /// <summary>Settlement assets are authored in metres, with their origin on the ground.</summary>
        public static Bounds SettlementEnvelope(SettlementKind kind)
        {
            float width = kind == SettlementKind.City ? 10f : kind == SettlementKind.Fortress ? 7f : 4f;
            return new Bounds(new Vector3(0, 3f, 0), new Vector3(width + .002f, 6.002f, width + .002f));
        }

        /// <summary>Vegetation assets preserve the existing normalized plant transforms.</summary>
        public static Bounds PlantEnvelope => new Bounds(new Vector3(0, .5f, 0), new Vector3(1.102f, 1.002f, 1.102f));

        /// <summary>Continuous UV coordinates: one texture repeat per four metres.</summary>
        public static Vector2 TerrainUv(float worldX, float worldZ) => new Vector2(worldX * .25f, worldZ * .25f);

        /// <summary>Collect diagnostics once, rather than logging per unit or plant.</summary>
        public List<string> Validate()
        {
            var issues = new List<string>();
            Check(issues, "unitNear", unitNear, UnitKinds, _ => UnitEnvelope(false));
            Check(issues, "unitFar", unitFar, UnitKinds, _ => UnitEnvelope(true));
            Check(issues, "settlements", settlements, SettlementKinds, i => SettlementEnvelope((SettlementKind)i));
            Check(issues, "plants", plants, PlantSlots, _ => PlantEnvelope);
            Check(issues, "distantCrowns", distantCrowns, 3, _ => PlantEnvelope);
            CheckMaterial(issues, "unitMaterial", unitMaterial);
            CheckMaterial(issues, "groundMaterial", groundMaterial);
            CheckMaterial(issues, "buildingMaterial", buildingMaterial);
            return issues;
        }

        /// <summary>Report material templates that cannot be tinted by the runtime.</summary>
        private static void CheckMaterial(List<string> issues, string label, Material material)
        {
            if (material != null && (material.shader == null ||
                (!material.HasProperty("_BaseColor") && !material.HasProperty("_Color"))))
                issues.Add(label + ": shader must support a base color.");
        }

        /// <summary>Validate the declared slot count and each populated slot independently.</summary>
        private static void Check(List<string> issues, string label, Mesh[] entries, int count, Func<int, Bounds> envelope)
        {
            if (entries == null || entries.Length != count) issues.Add(label + ": expected " + count + " slots.");
            if (entries == null) return;
            for (int i = 0; i < Math.Min(count, entries.Length); i++)
                if (entries[i] != null && !Fits(entries[i], envelope(i))) issues.Add(label + "[" + i + "]: invalid mesh or bounds.");
        }
    }
}
