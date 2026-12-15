using System;
using System.Collections.Generic;
using UnityEngine;

namespace Aoc.Prototype
{
    public enum BattleCommand { Infantry, Spearman, Archer, Cavalry, SelectAll, Focus, Map, Territory, Diagnostics, Capture, Roster }

    /// <summary>Shared top-left pixel geometry for rendering, pointer routing and strategic fit.</summary>
    public readonly struct ClassicBattleLayout
    {
        public const int CommandCount = 11;
        public const int NativeEmptyCommandCount = 9;

        private const float NativeEmptyButtonSize = 51f;
        private const float NativeEmptyButtonPitch = 71f;

        /// <summary>Center the source nine-button group, excluding any trailing gap.</summary>
        private float NativeEmptyMenuLeft =>
            (Width - ((NativeEmptyCommandCount - 1) * NativeEmptyButtonPitch + NativeEmptyButtonSize) * Scale) * .5f;

        /// <summary>Preserve the source 51px buttons and 20px gaps, centered on the bottom strip.</summary>
        public Rect NativeEmptyCommandRect(int index)
        {
            if ((uint)index >= NativeEmptyCommandCount) throw new ArgumentOutOfRangeException(nameof(index));
            return new Rect(NativeEmptyMenuLeft + index * NativeEmptyButtonPitch * Scale,
                Bottom.y + Scale, NativeEmptyButtonSize * Scale, NativeEmptyButtonSize * Scale);
        }

        /// <summary>Test the half-open bounds in the same single-precision coordinates as the drawn rectangle.</summary>
        private static bool ContainsCommand(Rect rect, Vector2 point)
        {
            // Round the sums explicitly to float before comparing. Otherwise a fractional
            // right/bottom edge stored in Vector2 may compare below an unrounded sum.
            float right = (float)((double)rect.x + rect.width);
            float bottom = (float)((double)rect.y + rect.height);
            return point.x >= rect.xMin && point.x < right &&
                point.y >= rect.yMin && point.y < bottom;
        }

        /// <summary>Resolve a centered empty-menu slot using the exact drawn rectangles, excluding gaps and margins.</summary>
        public int HitNativeEmptyCommand(Vector2 point)
        {
            if (!ContainsCommand(Bottom, point)) return -1;
            for (int i = 0; i < NativeEmptyCommandCount; i++)
                if (ContainsCommand(NativeEmptyCommandRect(i), point)) return i;
            return -1;
        }
        /// <summary>Center any contextual icon group, retaining a gap and fitting narrow viewports.</summary>
        internal Rect BuildingCommandRect(int index, int count)
        {
            if (index < 0 || index >= count) throw new ArgumentOutOfRangeException(nameof(index));
            float size = Mathf.Min(51 * Scale, (Width - 8 * Scale) / count - 2 * Scale);
            float pitch = size + 2 * Scale;
            float left = (Width - (count * pitch - 2 * Scale)) * .5f;
            return new Rect(left + index * pitch, Bottom.y + (Bottom.height - size) * .5f, size, size);
        }

        public readonly float Width, Height, Scale;
        public readonly bool OriginalSkin;
        private readonly bool roman;
        public ClassicBattleLayout(float width, float height, bool originalSkin = false, bool roman = false)
        {
            OriginalSkin = originalSkin; this.roman = roman;
            Width = Mathf.Max(1, width); Height = Mathf.Max(1, height);
            Scale = Mathf.Max(.01f, originalSkin ? Mathf.Min(3f, Width / 1024f, Height / 720f) :
                Mathf.Min(1.5f, Width / 1024f, Height / 480f));
        }

        public Rect Top => new Rect(0, 0, Width, 80 * Scale);
        private float BottomHeight => (OriginalSkin ? 53f : 60f) * Scale;
        public Rect Bottom => new Rect(0, Height - BottomHeight, Width, BottomHeight);
        // INFOBAR_GAUL/ROME: the frame is 104x80, with a separate 70x76 thumbnail.
        // Clip the frame to the 80px bar rather than overlap the playable area.
        public Rect Portrait => OriginalSkin
            ? new Rect((roman ? 2f : 0f) * Scale, 2 * Scale, 104 * Scale, 78 * Scale)
            : new Rect(3 * Scale, 2 * Scale, 69 * Scale, 76 * Scale);
        public Rect PortraitImage => OriginalSkin
            ? new Rect((roman ? 20f : 18f) * Scale, 2 * Scale, 70 * Scale, 76 * Scale)
            : new Rect(Portrait.x + 3 * Scale, Portrait.y + 2 * Scale, Portrait.width - 6 * Scale, Portrait.height - 4 * Scale);
        public Rect Minimap => new Rect(Width - 132 * Scale, 4 * Scale, 126 * Scale, 72 * Scale);
        private float InfoLeft => OriginalSkin ? 114 * Scale : Portrait.xMax + 6 * Scale;
        public Rect Info => new Rect(InfoLeft, 0, Mathf.Max(0, Minimap.xMin - InfoLeft - 6 * Scale), Top.height);

        /// <summary>Fit a rectangular map without stretching its world aspect ratio.</summary>
        public Rect MinimapImage(float aspect, bool expanded = false)
        {
            Rect area = expanded ? ExpandedMinimapArea : new Rect(Minimap.x + 3 * Scale, Minimap.y + 3 * Scale,
                Minimap.width - 6 * Scale, Minimap.height - 6 * Scale);
            aspect = Mathf.Max(.001f, aspect);
            float width = Mathf.Min(area.width, area.height * aspect);
            float height = width / aspect;
            return new Rect(area.center.x - width * .5f, area.center.y - height * .5f, width, height);
        }
        /// <summary>Source common minimap dialog dimensions, adapted to a fixed right-hand anchor.</summary>
        public Rect ExpandedMinimap
        {
            get
            {
                float scale = Mathf.Min(Scale, Mathf.Max(.001f, (Height - Top.height - Bottom.height) / 300f));
                return new Rect(Width - 277 * scale, Top.yMax + 4 * scale, 273 * scale, 292 * scale);
            }
        }

        /// <summary>Original map client area: 9px inset, 27px title and 36px vertical total inset.</summary>
        private Rect ExpandedMinimapArea
        {
            get
            {
                Rect frame = ExpandedMinimap;
                float scale = frame.width / 273f;
                return new Rect(frame.x + 9 * scale, frame.y + 27 * scale, 256 * scale, 256 * scale);
            }
        }

        /// <summary>Close affordance within the expanded map title, disjoint from the map client.</summary>
        public Rect ExpandedMinimapClose
        {
            get
            {
                Rect frame = ExpandedMinimap;
                float scale = frame.width / 273f;
                return new Rect(frame.xMax - 25 * scale, frame.y + 3 * scale, 22 * scale, 22 * scale);
            }
        }

        /// <summary>Project the authored selection radius into screen pixels with bounded usability margins.
        /// This is a conservative circular hit proxy, not the original engine's sprite picking algorithm.</summary>
        public static float NativeUnitHitRadius(int referenceRadius,float pixelsPerMeter,bool precise)
        {
            float radius = Aoc.Simulation.ClassicUnitCatalog.ReferenceDistance(referenceRadius,true) * .001f * pixelsPerMeter;
            return Mathf.Clamp(radius,precise ? 6f : 10f,96f);
        }

        /// <summary>Rank a click on the visible sprite card; a small margin admits edge clicks.
        /// Actual body hits always outrank hits in the tolerance margin.</summary>
        internal static float UnitBodyPickDistance(Rect body,Vector2 point)
        {
            float margin=Mathf.Clamp(Mathf.Min(body.width,body.height)*.15f,3f,8f);
            Rect padded=Rect.MinMaxRect(body.xMin-margin,body.yMin-margin,body.xMax+margin,body.yMax+margin);
            if (!padded.Contains(point)) return float.PositiveInfinity;
            float distance=(body.center-point).sqrMagnitude;
            return body.Contains(point) ? distance : distance+1000000f;
        }

        /// <summary>Fit source 70px holder/queue cards without overlapping the embedded minimap.</summary>
        public int NativeHolderSlots
        {
            get
            {
                float right = Minimap.xMin - 6 * Scale;
                int slots = 0;
                while (slots < 6 && NativeInventorySlot(slots).xMax <= right) slots++;
                return slots;
            }
        }

        /// <summary>Reserve the final card for page navigation only when the roster overflows.</summary>
        public static int HolderPageSize(int count,int slots) =>
            slots <= 0 ? 0 : count > slots && slots > 1 ? slots-1 : slots;

        /// <summary>Clamp a requested page against a changing live roster.</summary>
        public static int HolderPage(int count,int slots,int requested)
        {
            int size = HolderPageSize(count,slots);
            return size == 0 ? 0 : Mathf.Clamp(requested,0,Mathf.Max(0,(count-1)/size));
        }

        /// <summary>Source infobar name and health coordinates at the 1024-pixel reference width.</summary>
        public Rect SelectionName => new Rect(114 * Scale, 12 * Scale, 225 * Scale, 20 * Scale);
        public Rect SelectionHealth => new Rect(137 * Scale, 39 * Scale, 124 * Scale, 4 * Scale);
        public Rect SelectionHealthFrame => new Rect(110 * Scale, 30 * Scale, 164 * Scale, 30 * Scale);
        public Rect SelectionDetails => Rect.MinMaxRect(353 * Scale, 0, Info.xMax, Top.yMax);
        // INFOBAR_GAUL/ROME: the army health bar is separate from the commander health.
        public Rect ArmyHealth => new Rect(137 * Scale, 62 * Scale, 124 * Scale, 4 * Scale);
        public Rect ArmyHealthFrame => new Rect(110 * Scale, 53 * Scale, 164 * Scale, 27 * Scale);

        /// <summary>Four source value rows, clipped to the reserved inventory/minimap region.</summary>
        public Rect SelectionValueRow(int index, bool inventory)
        {
            float right = inventory ? NativeInventorySlot(0).xMin - 6 * Scale : Info.xMax;
            return new Rect(353 * Scale, (3 + 19 * index) * Scale, Mathf.Max(0, right - 353 * Scale), 19 * Scale);
        }

        /// <summary>Source inventory starts at (504,2), with 70-pixel cards and up to six pixels of spacing.
        /// Reserve the embedded minimap as a deliberate adaptation rather than overlaying either control.</summary>
        public Rect NativeInventorySlot(int index) => new Rect((504 + 76 * index) * Scale, 2 * Scale, 70 * Scale, 76 * Scale);

        /// <summary>Fit all queued jobs in the same strip; reduce widths before reducing card height.</summary>
        internal Rect NativeRecruitmentSlot(int index, int count)
        {
            if (index < 0 || index >= count) throw new ArgumentOutOfRangeException(nameof(index));
            float left = 504 * Scale;
            // Village and service contexts do not show the compact minimap.
            float available = Mathf.Max(1f, Width - left - 8 * Scale);
            float gap = Mathf.Min(6 * Scale, available / (count * 8f));
            float width = Mathf.Min(70 * Scale, (available - (count - 1) * gap) / count);
            return new Rect(left + index * (width + gap), 2 * Scale, width, 76 * Scale);
        }

        /// <summary>Resolve queue clicks using the exact same compressed card geometry.</summary>
        internal int HitNativeRecruitment(Vector2 point, int count)
        {
            for (int i = 0; i < count; i++)
                if (ContainsCommand(NativeRecruitmentSlot(i, count), point)) return i;
            return -1;
        }

        /// <summary>Reserve the former inventory strip for full contextual text and targeting feedback.</summary>
        public Rect HeroStatus => new Rect(6 * Scale, Top.yMax + 3 * Scale,
            Width - 12 * Scale, 38 * Scale);

        /// <summary>Fit a native 51-pixel command icon inside the existing hit target.</summary>
        public Rect CommandIconRect(int index)
        {
            Rect slot = CommandRect(index);
            float size = Mathf.Min(51 * Scale, Mathf.Min(slot.width, slot.height));
            return new Rect(slot.center.x - size / 2, slot.center.y - size / 2, size, size);
        }

        /// <summary>Use the same existing eight-pixel threshold for tactical and strategic picking.</summary>
        internal static bool IsSelectionClick(Vector2 start, Vector2 end) =>
            (start - end).sqrMagnitude < 64f;

        /// <summary>Reject clicks over HUD or outside the viewport; preserve deliberate marquee drags
        /// whose endpoint is clamped to the playable area.</summary>
        internal static bool AcceptSelectionRelease(Vector2 start, Vector2 rawEnd, Vector2 clampedEnd,
            bool insideViewport, bool overHud) =>
            !IsSelectionClick(start, clampedEnd) ||
            (IsSelectionClick(start, rawEnd) && insideViewport && !overHud);

        /// <summary>Convert a minimap panel point into normalized map coordinates with north at the top.</summary>
        public static Vector2 MinimapCoordinates(Rect image, Vector2 point) =>
            new Vector2(Mathf.Clamp01((point.x - image.xMin) / Mathf.Max(.001f, image.width)),
                Mathf.Clamp01((image.yMax - point.y) / Mathf.Max(.001f, image.height)));

        /// <summary>Convert normalized map coordinates back to the same panel rectangle.</summary>
        public static Vector2 MinimapPoint(Rect image, Vector2 normalized) =>
            new Vector2(Mathf.Lerp(image.xMin, image.xMax, normalized.x),
                Mathf.Lerp(image.yMax, image.yMin, normalized.y));

        /// <summary>Clip a convex polygon in place to the unit square using a caller-owned scratch buffer.
        /// Vertices must be supplied in perimeter order; both buffers need room for count + four vertices.</summary>
        internal static int ClipUnitSquare(Vector2[] vertices, Vector2[] scratch, int count)
        {
            for (int edge = 0; edge < 4 && count > 0; edge++)
            {
                int output = 0;
                Vector2 a = vertices[count - 1];
                float da = EdgeDistance(a, edge);
                for (int i = 0; i < count; i++)
                {
                    Vector2 b = vertices[i];
                    float db = EdgeDistance(b, edge);
                    // Strict opposite signs avoid duplicating a vertex exactly on an edge.
                    if ((da < 0 && db > 0) || (da > 0 && db < 0))
                        scratch[output++] = Vector2.LerpUnclamped(a, b, da / (da - db));
                    if (db >= 0) scratch[output++] = b;
                    a = b; da = db;
                }
                count = output;
                Array.Copy(scratch, vertices, count);
            }
            // Clamp only roundoff after the actual polygon intersection, never each original corner.
            for (int i = 0; i < count; i++)
                vertices[i] = new Vector2(Mathf.Clamp01(vertices[i].x), Mathf.Clamp01(vertices[i].y));
            return count;
        }

        /// <summary>Signed distance to one of the four normalized map edges.</summary>
        private static float EdgeDistance(Vector2 point, int edge) => edge switch
        {
            0 => point.x, 1 => 1f - point.x, 2 => point.y, _ => 1f - point.y
        };

        public Rect Diagnostics => new Rect(Width - 300 * Scale, Top.yMax + 4 * Scale, 300 * Scale, 252 * Scale);

        /// <summary>Return the visible slot for a command, leaving gaps non-interactive.</summary>
        public Rect CommandRect(int index)
        {
            float slot = Width / CommandCount;
            float verticalInset = (OriginalSkin ? 1f : 3f) * Scale;
            return new Rect(index * slot + 2 * Scale, Bottom.y + verticalInset,
                Mathf.Max(0, slot - 4 * Scale), Bottom.height - 2 * verticalInset);
        }

        /// <summary>Arrange visible semantic commands in a centered source-size group, without reserving
        /// positions for hidden prototype actions. The selected-context ordering is a project adaptation.</summary>
        internal Rect NativeContextCommandRect(int index, int visibleMask)
        {
            if ((uint)index >= CommandCount || (visibleMask & (1 << index)) == 0) return default;
            int rank = 0, count = 0;
            for (int i = 0; i < CommandCount; i++)
            {
                if ((visibleMask & (1 << i)) == 0) continue;
                if (i < index) rank++;
                count++;
            }
            float size = NativeEmptyButtonSize * Scale;
            float gap = Mathf.Min(12 * Scale, Mathf.Max(0, (Width - count * size - 8 * Scale) / Mathf.Max(1, count - 1)));
            float left = (Width - count * size - (count - 1) * gap) * .5f;
            return new Rect(left + rank * (size + gap), Bottom.center.y - size * .5f, size, size);
        }

        /// <summary>Resolve the visible semantic index using the same rectangles as the renderer.</summary>
        internal int HitNativeContextCommand(Vector2 point, int visibleMask)
        {
            if (!ContainsCommand(Bottom, point)) return -1;
            for (int i = 0; i < CommandCount; i++)
                if ((visibleMask & (1 << i)) != 0 && ContainsCommand(NativeContextCommandRect(i, visibleMask), point)) return i;
            return -1;
        }

        /// <summary>Keep contextual feedback clear of the expanded minimap and optional diagnostics.</summary>
        internal Rect ContextStatus(bool expanded, bool diagnostics)
        {
            Rect status = HeroStatus;
            if (expanded) status.xMax = Mathf.Min(status.xMax, ExpandedMinimap.xMin - 4 * Scale);
            if (diagnostics) status.xMax = Mathf.Min(status.xMax, Diagnostics.xMin - 4 * Scale);
            return status;
        }

        /// <summary>Identify a command only within its actual drawn rectangle.</summary>
        public int HitCommand(Vector2 point)
        {
            if (!ContainsCommand(Bottom, point)) return -1;
            int index = Mathf.Clamp(Mathf.FloorToInt(point.x * CommandCount / Width), 0, CommandCount - 1);
            return ContainsCommand(CommandRect(index), point) ? index : -1;
        }

        /// <summary>Keep pointer orders outside all opaque HUD areas.</summary>
        public bool Blocks(Vector2 point, bool diagnostics) =>
            Top.Contains(point) || Bottom.Contains(point) || (diagnostics && Diagnostics.Contains(point));

        /// <summary>Fit the whole map between the two bars in bottom-left viewport coordinates.</summary>
        public Rect StrategicViewport() =>
            Rect.MinMaxRect(.05f, Bottom.height / Height + .025f, .95f, 1f - Top.height / Height - .025f);

        /// <summary>Translate a Unity screen point to the constant-pixel panel coordinate system.</summary>
        public Vector2 PanelPoint(Vector2 screen) => new Vector2(screen.x, Height - screen.y);
    }

    /// <summary>Snapshot a context-sensitive button press, preventing release from dispatching a different action.</summary>
    internal sealed class ClassicCommandPress
    {
        private readonly List<int> selection = new List<int>();
        private (int settlement, int structure, int hero, int page, int mode, int result) context;

        /// <summary>Retain the exact selected IDs and semantic context using a reusable buffer.</summary>
        internal void Capture((int settlement, int structure, int hero, int page, int mode, int result) value,
            IReadOnlyList<int> selected)
        {
            context = value;
            selection.Clear();
            for (int i = 0; i < selected.Count; i++) selection.Add(selected[i]);
        }

        /// <summary>Return false if a casualty, capture, or mode change invalidated the original press.</summary>
        internal bool Matches((int settlement, int structure, int hero, int page, int mode, int result) value,
            IReadOnlyList<int> selected)
        {
            if (!context.Equals(value) || selection.Count != selected.Count) return false;
            for (int i = 0; i < selection.Count; i++)
                if (selection[i] != selected[i]) return false;
            return true;
        }
    }

    /// <summary>Nine local selection bookmarks, deliberately separate from authoritative hero squads.</summary>
    public sealed class ClassicControlGroups
    {
        private readonly List<int>[] groups = new List<int>[9];

        /// <summary>Replace a bookmark with a snapshot of stable identifiers.</summary>
        public void Store(int index, IEnumerable<int> ids)
        {
            if (index < 0 || index >= groups.Length) throw new ArgumentOutOfRangeException(nameof(index));
            var group = groups[index] ?? (groups[index] = new List<int>());
            group.Clear();
            foreach (int id in ids) group.Add(id);
        }

        /// <summary>Restore living eligible members and permanently remove retired identifiers.</summary>
        public void Recall(int index, List<int> destination, Predicate<int> eligible)
        {
            if (index < 0 || index >= groups.Length) throw new ArgumentOutOfRangeException(nameof(index));
            destination.Clear();
            var group = groups[index];
            if (group == null) return;
            group.RemoveAll(id => !eligible(id));
            destination.AddRange(group);
        }

        /// <summary>Discard bookmarks before a new authoritative match can reuse IDs.</summary>
        public void Clear()
        {
            foreach (var group in groups) group?.Clear();
        }
    }
}
