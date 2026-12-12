using Aoc.Simulation;
using UnityEngine;

namespace Aoc.Prototype
{
    /// <summary>Local-only architecture gallery showing all samples at a common pixel scale.</summary>
    public sealed class ClassicArchitectureComparison : MonoBehaviour
    {
        [SerializeField] private WorldSeason season = WorldSeason.Spring;
        private LocalClassicArchitecturePack pack;
        private LocalClassicShadowPack shadows;
        private LocalClassicShadowPack.Atlas shadow;

        /// <summary>Load the same validated atlas used by gameplay.</summary>
        private void Start()
        {
            pack = LocalClassicArchitecturePack.TryLoad(season);
            Shader shader = Resources.Load<Shader>("AocClassicSprite");
            if (pack != null && shader != null && shader.isSupported)
            {
                shadows = new LocalClassicShadowPack(shader);
                shadow = shadows.Architecture(LocalClassicArchitecturePack.Season(season),pack.PixelsPerUnit);
            }
        }

        /// <summary>Draw all available samples with a shared scale and original projected origin marker.</summary>
        private void OnGUI()
        {
            GUI.Label(new Rect(12, 8, Screen.width - 24, 24), "CK architecture | " + season +
                " | common scale; original XML origins (crosses); provisional static layer ordering");
            if (pack == null)
            {
                GUI.Label(new Rect(12, 38, Screen.width - 24, 50),
                    "Export LocalClassicArt/architecture-as or architecture-w using tools/prepare-ck-architecture.py.");
                return;
            }
            float cellWidth = Mathf.Max(1, (Screen.width - 24f) / 4f);
            float cellHeight = Mathf.Max(1, (Screen.height - 70f) / Mathf.Ceil(pack.EntryCount / 4f));
            float scale = Mathf.Min(cellWidth / 720f, Mathf.Max(1, cellHeight - 22f) / 680f);
            for (int i = 0; i < pack.EntryCount; i++)
            {
                var entry = pack.At(i);
                float left = 12 + i % 4 * cellWidth, top = 36 + i / 4 * cellHeight;
                float ox = left + cellWidth * .5f, oy = top + (cellHeight - 22f) * .63f;
                GUI.Box(new Rect(left, top, cellWidth - 2, cellHeight - 2), GUIContent.none);
                var rect = new Rect(ox + entry.left * scale, oy + entry.top * scale,
                    entry.width * scale, entry.height * scale);
                if (shadow != null && i < shadow.Data.entries.Length)
                {
                    var se = shadow.Data.entries[i];
                    Vector4 su = shadow.Frames[i];
                    GUI.DrawTextureWithTexCoords(new Rect(ox+se.left*scale,oy+se.top*scale,se.width*scale,se.height*scale),
                        shadow.Texture,new Rect(su.x,su.y,su.z,su.w),true);
                }
                Vector4 uv = entry.Frame(pack.Width, pack.Height);
                GUI.DrawTextureWithTexCoords(rect, pack.Texture, new Rect(uv.x, uv.y, uv.z, uv.w), true);
                GUI.Label(new Rect(left + 4, top + cellHeight - 24, cellWidth - 8, 22), entry.id);
                Color old = GUI.color;
                GUI.color = Color.yellow;
                GUI.DrawTexture(new Rect(ox - 4, oy, 9, 1), Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(ox, oy - 4, 1, 9), Texture2D.whiteTexture);
                GUI.color = old;
            }
            GUI.Label(new Rect(12, Screen.height - 24, Screen.width - 24, 22),
                (shadow != null ? "Original silhouettes loaded" : "No local silhouettes") + " | animated gates and exact sorting pending.");
        }

        /// <summary>Release the runtime-only atlas on scene exit.</summary>
        private void OnDestroy() { shadows?.Dispose(); pack?.Dispose(); }
    }
}
