using System;
using System.Buffers.Binary;

namespace Aoc.Simulation
{
    public enum NativeGridLayer { Decoration, Height, Light, Pass, Terrain, Transition }

    /// <summary>Immutable source-space DIRG samples. No world projection or navigation semantics are assumed.</summary>
    public sealed class NativeMapGrid
    {
        private readonly byte[] payload;
        public NativeGridLayer Layer { get; }
        public int Width { get; }
        public int Height { get; }
        public int Step { get; }
        public int Bits { get; }
        public int Columns => Width / Step;
        public int Rows => Height / Step;

        private NativeMapGrid(NativeGridLayer layer, int width, int height, int step, int bits, byte[] payload)
        {
            Layer = layer; Width = width; Height = height; Step = step; Bits = bits;
            this.payload = payload;
        }

        /// <summary>Return the original file name for a supported grid.</summary>
        public static string FileName(NativeGridLayer layer) => layer switch
        {
            NativeGridLayer.Decoration => "Terrain.decor.grid",
            NativeGridLayer.Height => "Terrain.height.grid",
            NativeGridLayer.Light => "Terrain.light.grid",
            NativeGridLayer.Pass => "Terrain.pass.grid",
            NativeGridLayer.Terrain => "Terrain.terrain.grid",
            NativeGridLayer.Transition => "Terrain.trans.grid",
            _ => throw new ArgumentOutOfRangeException(nameof(layer))
        };

        /// <summary>Validate the header, exact dimensions and payload size before copying the samples.</summary>
        public static NativeMapGrid Decode(NativeGridLayer layer, byte[] raw, int expectedWidth, int expectedHeight)
        {
            var (step, bits) = layer switch
            {
                NativeGridLayer.Decoration => (64, 16),
                NativeGridLayer.Height => (32, 8),
                NativeGridLayer.Light => (32, 8),
                NativeGridLayer.Pass => (16, 1),
                NativeGridLayer.Terrain => (64, 4),
                NativeGridLayer.Transition => (64, 4),
                _ => throw new ArgumentOutOfRangeException(nameof(layer))
            };
            if (raw == null || raw.Length < 20 || raw[0] != 68 || raw[1] != 73 ||
                raw[2] != 82 || raw[3] != 71)
                throw new ArgumentException("Invalid DIRG header.", nameof(raw));
            int width = BinaryPrimitives.ReadInt32LittleEndian(raw.AsSpan(12, 4));
            int height = BinaryPrimitives.ReadInt32LittleEndian(raw.AsSpan(16, 4));
            if (width != expectedWidth || height != expectedHeight ||
                width <= 0 || height <= 0 || width > 65536 || height > 65536 ||
                width % step != 0 || height % step != 0 ||
                BinaryPrimitives.ReadInt32LittleEndian(raw.AsSpan(4, 4)) != step ||
                BinaryPrimitives.ReadInt32LittleEndian(raw.AsSpan(8, 4)) != bits)
                throw new ArgumentException("Invalid DIRG layout.", nameof(raw));
            long length = ((long)(width / step) * (height / step) * bits + 7) / 8;
            if (raw.LongLength != 20 + length)
                throw new ArgumentException("Invalid DIRG payload length.", nameof(raw));
            var payload = new byte[(int)length];
            Buffer.BlockCopy(raw, 20, payload, 0, payload.Length);
            return new NativeMapGrid(layer, width, height, step, bits, payload);
        }

        /// <summary>Read a row-major sample using the observed low-bit-first packing; no sign or scale conversion.</summary>
        public int Sample(int column, int row)
        {
            if ((uint)column >= (uint)Columns || (uint)row >= (uint)Rows)
                throw new ArgumentOutOfRangeException();
            int index = row * Columns + column;
            switch (Bits)
            {
                case 1: return (payload[index >> 3] >> (index & 7)) & 1;
                case 4: return (payload[index >> 1] >> ((index & 1) * 4)) & 15;
                case 8: return payload[index];
                case 16: return payload[index * 2] | (payload[index * 2 + 1] << 8);
                default: throw new InvalidOperationException();
            }
        }

        /// <summary>Sample an exact native XY coordinate; the far boundary is exclusive.</summary>
        public int SampleAt(int x, int y)
        {
            if ((uint)x >= (uint)Width || (uint)y >= (uint)Height)
                throw new ArgumentOutOfRangeException();
            return Sample(x / Step, y / Step);
        }
    }
}
