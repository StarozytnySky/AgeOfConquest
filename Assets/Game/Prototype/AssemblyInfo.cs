using System.Runtime.CompilerServices;

// Expose presentation-only encoding contracts to the Unity EditMode suite.
[assembly: InternalsVisibleTo("Aoc.Tests")]

// Isolated synthetic pack lifecycle fixtures never touch the owner's local assets.
[assembly: InternalsVisibleTo("Aoc.PlayModeTests")]
