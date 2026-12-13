using System.Collections.Generic;
using Aoc.Simulation;
using UnityEngine;

namespace Aoc.Prototype
{
    /// <summary>Isolated developer map using exactly the same local terrain shader as gameplay.</summary>
    public sealed class ClassicTerrainComparison : MonoBehaviour
    {
        public const int Columns = 8, Rows = 12, PatchCount = 96;
        private const float Step = 2f;
        [SerializeField] private WorldSeason season = WorldSeason.Spring;
        [SerializeField] private bool showLabels = true;
        [SerializeField] private bool useMeasuredCamera;
        private LocalClassicTerrainPack pack;
        private Texture2D corners;
        private Material material;
        private Mesh mesh;
        private Camera view;
        private ClassicCameraRig rig;
        private float aspect;
        private string error;

        /// <summary>Build every original mask family and eight representative layer pairs.</summary>
        internal static Color32[] BuildGrid()
        {
            var result = new Color32[Columns * Rows];
            for (int i = 0; i < PatchCount; i++)
            {
                if (i >= 72 && i < 88)
                {
                    int layer = i-72;
                    result[i] = ClassicTerrainCorners.Encode(layer,layer,layer,layer);
                    continue;
                }
                if (i >= 88)
                {
                    result[i] = ShorePatch(i-88);
                    continue;
                }
                int bits = i % 16, family = i / 16, lower = 0, upper = 3;
                if (i >= 64)
                {
                    family = 0; bits = 12;
                    Pair(i - 64, out lower, out upper);
                }
                result[i] = ClassicTerrainCorners.Encode((bits & 8) != 0 ? upper : lower,
                    (bits & 4) != 0 ? upper : lower, (bits & 2) != 0 ? upper : lower,
                    (bits & 1) != 0 ? upper : lower, family);
            }
            return result;
        }

        /// <summary>Exercise shallow, deep, sand and rock combinations, including diagonal boundaries.</summary>
        internal static Color32 ShorePatch(int i) => i switch
        {
            0 => ClassicTerrainCorners.Encode(9,12,12,9),
            1 => ClassicTerrainCorners.Encode(12,9,12,9),
            2 => ClassicTerrainCorners.Encode(12,13,9,11),
            3 => ClassicTerrainCorners.Encode(11,12,12,11),
            4 => ClassicTerrainCorners.Encode(13,13,9,9),
            5 => ClassicTerrainCorners.Encode(12,13,13,12),
            6 => ClassicTerrainCorners.Encode(3,12,9,12),
            _ => ClassicTerrainCorners.Encode(9,11,12,13)
        };

        /// <summary>Use the most relevant pairs from the local comparison-map manifest.</summary>
        private static void Pair(int i, out int lower, out int upper)
        {
            switch (i)
            {
                case 0: lower = 0; upper = 7; break;
                case 1: lower = 3; upper = 6; break;
                case 2: lower = 3; upper = 9; break;
                case 3: lower = 9; upper = 12; break;
                case 4: lower = 12; upper = 13; break;
                case 5: lower = 3; upper = 14; break;
                case 6: lower = 9; upper = 10; break;
                default: lower = 9; upper = 11; break;
            }
        }

        /// <summary>Load local assets on Play; never store the decoded data in the scene.</summary>
        private void Start()
        {
            pack = LocalClassicTerrainPack.TryLoad(season,authored:true);
            if (pack == null)
            {
                error = "Local original CK pack is missing or invalid. Export it with tools/prepare-ck-terrain.py.";
                return;
            }
            corners = ClassicTerrainCorners.CreateTexture(Columns, Rows, BuildGrid());
            material = pack.CreateMaterial(corners, Vector2.zero, Step);
            if (material == null)
            {
                error = "Local terrain shader is unavailable.";
                return;
            }
            material.SetFloat("_NativeShorePreview",1f);
            mesh = CreateMesh();
            var surface = new GameObject("96 local terrain comparison patches");
            surface.transform.SetParent(transform, false);
            surface.AddComponent<MeshFilter>().sharedMesh = mesh;
            surface.AddComponent<MeshRenderer>().sharedMaterial = material;
            var cameraObject = new GameObject("Comparison camera");
            cameraObject.transform.SetParent(transform, false);
            view = cameraObject.AddComponent<Camera>();
            view.clearFlags = CameraClearFlags.SolidColor;
            view.backgroundColor = new Color(.075f, .08f, .09f);
            float pitch = ClassicCameraRig.AuthoredPitch, yaw = ClassicCameraRig.AuthoredYaw, zoom = ClassicCameraRig.AuthoredZoom(view.pixelHeight);
            if (useMeasuredCamera && ClassicCameraCalibration.TryLoad(out var profile, authored: true))
            {
                pitch = profile.pitch; yaw = profile.yaw;
                zoom = ClassicCameraRig.MeasuredZoom(profile.zoom, profile.referenceHeight, view.pixelHeight, true);
            }
            rig = new ClassicCameraRig(new Rect(0, 0, Columns * Step, Rows * Step),
                new Vector3(Columns * Step * .5f, 0, Rows * Step * .5f), 0, pitch, yaw, zoom, ClassicCameraRig.AuthoredMinimumZoom);
            Fit();
        }

        /// <summary>Fit the test grid after viewport changes while retaining the fixed orientation.</summary>
        private void LateUpdate()
        {
            if (view != null && !Mathf.Approximately(aspect, view.aspect)) Fit();
            if (material != null) pack.ApplyWaterFrame(material, Time.unscaledTime);
        }

        /// <summary>Use the existing strategic bounds fit for the isolated comparison camera.</summary>
        private void Fit()
        {
            aspect = view.aspect;
            rig.EnterStrategic(aspect, new Rect(.02f, .08f, .96f, .84f));
            rig.Apply(view);
        }

        /// <summary>Generate one shared mesh with slightly separated flat test cells.</summary>
        private static Mesh CreateMesh()
        {
            var vertices = new List<Vector3>(PatchCount * 4);
            var triangles = new List<int>(PatchCount * 6);
            const float gap = .035f;
            for (int i = 0; i < PatchCount; i++)
            {
                float x = i % Columns * Step, z = i / Columns * Step;
                int a = vertices.Count;
                vertices.Add(new Vector3(x + gap, 0, z + gap));
                vertices.Add(new Vector3(x + Step - gap, 0, z + gap));
                vertices.Add(new Vector3(x + gap, 0, z + Step - gap));
                vertices.Add(new Vector3(x + Step - gap, 0, z + Step - gap));
                triangles.Add(a); triangles.Add(a + 2); triangles.Add(a + 1);
                triangles.Add(a + 1); triangles.Add(a + 2); triangles.Add(a + 3);
            }
            var result = new Mesh { name = "CK comparison grid" };
            result.SetVertices(vertices); result.SetTriangles(triangles, 0);
            result.RecalculateBounds();
            return result;
        }

        /// <summary>Label the synthetic comparison without adding UI or allocations to normal matches.</summary>
        private void OnGUI()
        {
            if (error != null) { GUI.Label(new Rect(16, 16, Screen.width - 32, 60), error); return; }
            if (view == null) return;
            GUI.Label(new Rect(12, 8, Screen.width - 24, 25), "CK terrain comparison | " + season + " | A-D masks, 16 layers and eight shoreline cases");
            GUI.Label(new Rect(12, Screen.height - 30, Screen.width - 24, 24), "Synthetic grid, provisional blend and scale; not a decoded CK scenario.");
            if (!showLabels) return;
            for (int i = 0; i < PatchCount; i++)
            {
                Vector3 p = view.WorldToScreenPoint(new Vector3((i % Columns + .5f) * Step, .01f, (i / Columns + .5f) * Step));
                string label;
                if (i < 64) label = ((char)('A' + i / 16)).ToString() + System.Convert.ToString(i % 16, 2).PadLeft(4, '0');
                else if (i < 72) { Pair(i - 64, out int lower, out int upper); label = lower + " > " + upper; }
                else if (i < 88) label = "Layer " + (i-72);
                else label = "Shore " + (i-87);
                GUI.Label(new Rect(p.x - 25, Screen.height - p.y - 9, 60, 20), label);
            }
        }

        /// <summary>Release the runtime-only comparison resources at scene teardown.</summary>
        private void OnDestroy()
        {
            if (mesh != null) Destroy(mesh);
            if (material != null) Destroy(material);
            if (corners != null) Destroy(corners);
            pack?.Dispose();
        }
    }
}
