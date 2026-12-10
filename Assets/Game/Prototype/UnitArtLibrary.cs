using Aoc.Simulation;
using UnityEngine;

namespace Aoc.Prototype
{
    /// <summary>Shared unit asset and LOD policy for both GameObject and Entities Graphics presentation.</summary>
    public sealed class UnitArtLibrary
    {
        public const int MeshCount = WorldArtCatalog.UnitKinds * 2;
        public const float EnterFarPixels = 11f, ExitFarPixels = 14f;
        public Mesh[] Meshes { get; }
        public Bounds CombinedBounds { get; }
        private readonly float[] groundOffsets = new float[MeshCount];

        /// <summary>Resolve catalog overrides once per match; primitive meshes are borrowed, not owned.</summary>
        public UnitArtLibrary(WorldArtCatalog catalog)
        {
            Mesh capsule = PrimitiveMesh(PrimitiveType.Capsule);
            Mesh cylinder = PrimitiveMesh(PrimitiveType.Cylinder);
            Mesh cube = PrimitiveMesh(PrimitiveType.Cube);
            Meshes = new Mesh[MeshCount];
            Bounds bounds = capsule.bounds;
            for (int i = 0; i < WorldArtCatalog.UnitKinds; i++)
            {
                Meshes[i * 2] = WorldArtCatalog.At(catalog == null ? null : catalog.unitNear, i,
                    WorldArtCatalog.UnitEnvelope(false)) ?? (i == (int)UnitKind.Archer ? cylinder : capsule);
                Meshes[i * 2 + 1] = WorldArtCatalog.At(catalog == null ? null : catalog.unitFar, i,
                    WorldArtCatalog.UnitEnvelope(true)) ?? cube;
                bounds.Encapsulate(Meshes[i * 2].bounds);
                bounds.Encapsulate(Meshes[i * 2 + 1].bounds);
                groundOffsets[i * 2] = -Meshes[i * 2].bounds.min.y * Scale((UnitKind)i, false).y;
                groundOffsets[i * 2 + 1] = -Meshes[i * 2 + 1].bounds.min.y * Scale((UnitKind)i, true).y;
            }
            CombinedBounds = bounds;
        }

        /// <summary>Use the shared built-in mesh without retaining a temporary GameObject.</summary>
        private static Mesh PrimitiveMesh(PrimitiveType type)
        {
            GameObject source = GameObject.CreatePrimitive(type);
            source.SetActive(false);
            Mesh mesh = source.GetComponent<MeshFilter>().sharedMesh;
            if (Application.isPlaying) Object.Destroy(source);
            else Object.DestroyImmediate(source);
            return mesh;
        }

        /// <summary>Return the stable catalog slot for this kind and visual detail.</summary>
        public static int MeshIndex(UnitKind kind, bool distant) => (int)kind * 2 + (distant ? 1 : 0);

        /// <summary>Selected units retain detail; hysteresis avoids rapid mesh swaps.</summary>
        public static bool IsDistant(float pixelsPerUnit, bool selected, bool wasDistant) =>
            !selected && pixelsPerUnit < (wasDistant ? ExitFarPixels : EnterFarPixels);

        /// <summary>Preserve the prototype's visual archetype dimensions for both backends.</summary>
        public static Vector3 Scale(UnitKind kind, bool distant)
        {
            Vector3 scale = kind == UnitKind.Hero ? new Vector3(1.2f, 1.3f, 1.2f)
                : kind == UnitKind.Cavalry ? new Vector3(1.1f, .9f, 1.8f) : new Vector3(.75f, .85f, .75f);
            if (distant) scale.y *= 2f;
            return scale;
        }

        /// <summary>Lift centered unit meshes by the existing visual height convention.</summary>
        public float GroundOffset(UnitKind kind, bool distant) => groundOffsets[MeshIndex(kind, distant)];
    }
}
