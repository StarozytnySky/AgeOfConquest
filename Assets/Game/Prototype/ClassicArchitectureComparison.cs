using Aoc.Simulation;
using UnityEngine;

namespace Aoc.Prototype
{
    /// <summary>Local-only architecture gallery showing all samples at a common pixel scale.</summary>
    public sealed class ClassicArchitectureComparison : MonoBehaviour
    {
        [SerializeField] private WorldSeason season = WorldSeason.Spring;
        private LocalClassicArchitecturePack pack;
        private LocalClassicArchitecturePack fortifications, fortificationShadows;
        private bool showFortifications;
        private int wallPage;
        private LocalClassicShadowPack shadows;
        private LocalClassicShadowPack.Atlas shadow;

        /// <summary>Load the same validated atlas used by gameplay.</summary>
        private void Start()
        {
            pack = LocalClassicArchitecturePack.TryLoad(season);
            fortifications = LocalClassicArchitecturePack.TryLoad(season, fortifications: true);
            if (fortifications != null)
                fortificationShadows = LocalClassicArchitecturePack.TryLoad(season, fortifications: true, silhouettes: true);
            Shader shader = Resources.Load<Shader>("AocClassicSprite");
            if (pack != null && shader != null && shader.isSupported)
            {
                shadows = new LocalClassicShadowPack(shader);
                shadow = shadows.Architecture(LocalClassicArchitecturePack.Season(season),pack.PixelsPerUnit);
            }
        }

        /// <summary>Handle the gallery tabs and page navigation through Input System.</summary>
        private void Update()
        {
            if (!ClassicComparisonInput.TryClick(out var point)) return;
            if (new Rect(12,34,128,24).Contains(point)) showFortifications=false;
            else if (new Rect(144,34,160,24).Contains(point)) showFortifications=true;
            else if (showFortifications && fortifications != null)
            {
                if (new Rect(308,34,30,24).Contains(point)) wallPage=(wallPage+3)%4;
                else if (new Rect(342,34,30,24).Contains(point)) wallPage=(wallPage+1)%4;
            }
        }

        /// <summary>Draw all available samples with a shared scale and original projected origin marker.</summary>
        private void OnGUI()
        {
            if (Event.current.type != EventType.Repaint) return;
            GUI.Label(new Rect(12, 8, Screen.width - 24, 24), "CK architecture | " + season +
                " | original XML origins; provisional static layer ordering");
            GUI.Button(new Rect(12, 34, 128, 24), "Architecture");
            GUI.Button(new Rect(144, 34, 160, 24), "Directional walls");
            var active = showFortifications ? fortifications : pack;
            if (active == null)
            {
                GUI.Label(new Rect(12, 66, Screen.width - 24, 50),
                    showFortifications
                        ? "Export LocalClassicArt/fortifications-as or fortifications-w using --fortifications."
                        : "Export LocalClassicArt/architecture-as or architecture-w using tools/prepare-ck-architecture.py.");
                return;
            }
            int first = 0, count = active.EntryCount;
            if (showFortifications)
            {
                GUI.Button(new Rect(308, 34, 30, 24), "<");
                GUI.Button(new Rect(342, 34, 30, 24), ">");
                GUI.Label(new Rect(378, 34, 160, 24), (wallPage + 1) + "/4");
                first = wallPage * 8; count = 8;
            }
            float cellWidth = Mathf.Max(1, (Screen.width - 24f) / 4f);
            float cellHeight = Mathf.Max(1, (Screen.height - 100f) / Mathf.Ceil(count / 4f));
            float scale = Mathf.Min(cellWidth / 720f, Mathf.Max(1, cellHeight - 22f) / 680f);
            for (int cell = 0; cell < count; cell++)
            {
                int i = first + cell;
                var entry = active.At(i);
                float left = 12 + cell % 4 * cellWidth, top = 64 + cell / 4 * cellHeight;
                float ox = left + cellWidth * .5f, oy = top + (cellHeight - 22f) * .63f;
                GUI.Box(new Rect(left, top, cellWidth - 2, cellHeight - 2), GUIContent.none);
                var rect = new Rect(ox + entry.left * scale, oy + entry.top * scale,
                    entry.width * scale, entry.height * scale);
                if (!showFortifications && shadow != null && i < shadow.Data.entries.Length)
                {
                    var se = shadow.Data.entries[i];
                    Vector4 su = shadow.Frames[i];
                    GUI.DrawTextureWithTexCoords(new Rect(ox+se.left*scale,oy+se.top*scale,se.width*scale,se.height*scale),
                        shadow.Texture,new Rect(su.x,su.y,su.z,su.w),true);
                }
                if (showFortifications && fortificationShadows != null &&
                    Mathf.Approximately(fortificationShadows.PixelsPerUnit, active.PixelsPerUnit))
                {
                    var se = fortificationShadows.At(i);
                    Vector4 su = se.Frame(fortificationShadows.Width, fortificationShadows.Height);
                    GUI.DrawTextureWithTexCoords(new Rect(ox+se.left*scale,oy+se.top*scale,se.width*scale,se.height*scale),
                        fortificationShadows.Texture,new Rect(su.x,su.y,su.z,su.w),true);
                }
                Vector4 uv = entry.Frame(active.Width, active.Height);
                GUI.DrawTextureWithTexCoords(rect, active.Texture, new Rect(uv.x, uv.y, uv.z, uv.w), true);
                GUI.Label(new Rect(left + 4, top + cellHeight - 24, cellWidth - 8, 22), entry.id);
                Color old = GUI.color;
                GUI.color = Color.yellow;
                GUI.DrawTexture(new Rect(ox - 4, oy, 9, 1), Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(ox, oy - 4, 1, 9), Texture2D.whiteTexture);
                GUI.color = old;
            }
            GUI.Label(new Rect(12, Screen.height - 24, Screen.width - 24, 22),
                showFortifications ? (fortificationShadows != null ? "Wall bodies and silhouettes" : "Wall bodies only") + " | connection and layer metadata in layers.json; short sample runtime mapping provisional; connected geometry pending." :
                    (shadow != null ? "Original silhouettes loaded" : "No local silhouettes") + " | animated gates and exact sorting pending.");
        }

        /// <summary>Release the runtime-only atlas on scene exit.</summary>
        private void OnDestroy() { shadows?.Dispose(); fortificationShadows?.Dispose(); fortifications?.Dispose(); pack?.Dispose(); }
    }
}
