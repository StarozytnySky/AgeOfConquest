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
        public readonly float Width, Height, Scale;
        public ClassicBattleLayout(float width, float height, bool originalSkin = false)
        {
            Width = Mathf.Max(1, width); Height = Mathf.Max(1, height);
            Scale = Mathf.Max(.01f, originalSkin ? Mathf.Min(3f, Width / 1024f, Height / 720f) :
                Mathf.Min(1.5f, Width / 1024f, Height / 480f));
        }

        public Rect Top => new Rect(0, 0, Width, 80 * Scale);
        public Rect Bottom => new Rect(0, Height - 60 * Scale, Width, 60 * Scale);
        public Rect Portrait => new Rect(3 * Scale, 2 * Scale, 69 * Scale, 76 * Scale);
        public Rect Minimap => new Rect(Width - 132 * Scale, 4 * Scale, 126 * Scale, 72 * Scale);
        public Rect Info => new Rect(Portrait.xMax + 6 * Scale, 0,
            Mathf.Max(0, Minimap.xMin - Portrait.xMax - 12 * Scale), Top.height);
        public Rect Diagnostics => new Rect(Width - 300 * Scale, Top.yMax + 4 * Scale, 300 * Scale, 252 * Scale);

        /// <summary>Return the visible slot for a command, leaving gaps non-interactive.</summary>
        public Rect CommandRect(int index)
        {
            float slot = Width / CommandCount;
            return new Rect(index * slot + 2 * Scale, Bottom.y + 3 * Scale,
                Mathf.Max(0, slot - 4 * Scale), Bottom.height - 6 * Scale);
        }

        /// <summary>Identify a command only within its actual drawn rectangle.</summary>
        public int HitCommand(Vector2 point)
        {
            if (!Bottom.Contains(point)) return -1;
            int index = Mathf.Clamp(Mathf.FloorToInt(point.x * CommandCount / Width), 0, CommandCount - 1);
            return CommandRect(index).Contains(point) ? index : -1;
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
