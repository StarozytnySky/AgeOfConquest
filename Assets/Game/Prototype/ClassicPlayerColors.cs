using UnityEngine;

namespace Aoc.Prototype
{
    /// <summary>Stable per-player visual palette, independent of nation.</summary>
    internal static class ClassicPlayerColors
    {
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
