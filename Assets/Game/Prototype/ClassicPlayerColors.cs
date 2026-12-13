using UnityEngine;
using Aoc.Simulation;

namespace Aoc.Prototype
{
    /// <summary>Stable per-player visual palette, independent of nation.</summary>
    internal static class ClassicPlayerColors
    {
        /// <summary>Expand the authored packed RGB555 color using the same conversion as the local art decoder.</summary>
        internal static Color32 FromSourceColor(int value) => new Color32(
            (byte)(((value >> 10) & 31)*255/31), (byte)(((value >> 5) & 31)*255/31), (byte)((value & 31)*255/31),255);

        /// <summary>Use authored slot colors when present, preserving the generated-world fallback.</summary>
        internal static Color At(Match match,int faction) => match?.NativePlan != null &&
            match.NativePlan.TryGetSourceColor(faction,out int value) ? (Color)FromSourceColor(value) : At(faction);

        internal static Color At(int faction)
        {
            switch (faction)
            {
                case 0: return new Color(.15f,.55f,.95f);
                case 1: return new Color(.85f,.20f,.12f);
                case 2: return new Color(.18f,.72f,.28f);
                case 3: return new Color(.92f,.72f,.12f);
                case 4: return new Color(.65f,.30f,.85f);
                case 5: return new Color(.12f,.72f,.75f);
                case 6: return new Color(.95f,.48f,.15f);
                case 7: return new Color(.88f,.50f,.68f);
                default: return new Color(.75f,.63f,.35f);
            }
        }
        internal static string Name(int faction) => faction < 0 ? "Neutral" : $"Player {faction + 1}";
    }
}
