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

        /// <summary>Use authored slot colors first, then the original default Classic player palette.
        /// Preserve the legacy non-Classic and neutral fallback.</summary>
        internal static Color At(Match match,int faction) => match?.NativePlan != null &&
            match.NativePlan.TryGetSourceColor(faction,out int value) ? (Color)FromSourceColor(value) :
            match?.ClassicRules == true && faction >= 0 && faction < Match.RosterCapacity ? (Color)DefaultClassic(faction) : At(faction);

        /// <summary>VXCONST.INI PlayerColors id1 through id12, in declared slot order.</summary>
        internal static Color32 DefaultClassic(int faction) => faction switch
        {
            0 => new Color32(255,23,23,255),
            1 => new Color32(255,255,0,255),
            2 => new Color32(0,255,0,255),
            3 => new Color32(0,232,232,255),
            4 => new Color32(237,160,255,255),
            5 => new Color32(182,230,134,255),
            6 => new Color32(174,0,0,255),
            7 => new Color32(249,155,32,255),
            8 => new Color32(16,155,18,255),
            9 => new Color32(0,0,248,255),
            10 => new Color32(196,13,198,255),
            11 => new Color32(159,154,0,255),
            _ => faction >= 12 && faction < Match.RosterCapacity ? Extended[faction-12] : (Color32)At(faction)
        };

        // Original palette slots 0–11 stay unchanged; independent additional colors complete the
        // experimental roster. Labels remain available where colors are hard to distinguish.
        private static readonly Color32[] Extended =
        {
            new Color32(109,68,227,255), new Color32(255,111,162,255), new Color32(24,103,159,255),
            new Color32(255,220,174,255), new Color32(0,116,112,255), new Color32(153,89,44,255),
            new Color32(181,182,242,255), new Color32(255,95,37,255), new Color32(97,133,57,255),
            new Color32(208,83,115,255), new Color32(54,149,255,255), new Color32(128,46,99,255),
            new Color32(230,194,81,255), new Color32(50,85,54,255), new Color32(121,222,198,255),
            new Color32(198,154,127,255), new Color32(205,211,216,255), new Color32(92,99,115,255),
            new Color32(157,233,54,255), new Color32(130,100,55,255)
        };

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
                default: return faction>=8 && faction<Match.RosterCapacity ? (Color)DefaultClassic(faction) : new Color(.75f,.63f,.35f);
            }
        }
        internal static string Name(int faction) => faction < 0 ? "Neutral" : $"Player {faction + 1}";
    }
}
