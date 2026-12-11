using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Threading.Tasks;
using UnityEngine;

namespace Aoc.Prototype
{
    /// <summary>A match-owned, single-flight CPU work queue. Only the main thread consumes results or creates GPU objects.</summary>
    internal sealed class ClassicAtlasQueue<T> : IDisposable where T : class
    {
        private readonly Queue<(int slot, Func<T> read)> waiting = new Queue<(int, Func<T>)>();
        private Task<Result> active;
        private bool disposed;
        internal int Pending => waiting.Count + (active == null ? 0 : 1);

        internal sealed class Result
        {
            internal int Slot;
            internal T Value;
            internal Exception Error;
        }

        /// <summary>Queue a single known slot; callers deduplicate requests before submitting.</summary>
        internal void Enqueue(int slot, Func<T> read)
        {
            if (disposed) return;
            waiting.Enqueue((slot, read));
            StartNext();
        }

        /// <summary>Start at most one worker, including a completed result awaiting main-thread upload.</summary>
        private void StartNext()
        {
            if (disposed || active != null || waiting.Count == 0) return;
            var job = waiting.Dequeue();
            active = Task.Run(() =>
            {
                try { return new Result { Slot = job.slot, Value = job.read() }; }
                catch (Exception ex) { return new Result { Slot = job.slot, Error = ex }; }
            });
        }

        /// <summary>Consume only completed work; never wait for disk or decompression on the render thread.</summary>
        internal bool TryTake(out Result result)
        {
            result = null;
            if (disposed || active == null || !active.IsCompleted) return false;
            result = active.GetAwaiter().GetResult();
            active = null;
            return true;
        }

        /// <summary>Call after the previous payload has been uploaded or discarded to bound temporary memory.</summary>
        internal void Advance() => StartNext();

        /// <summary>Drop queued jobs; an already running CPU-only read may finish but cannot publish GPU objects.</summary>
        public void Dispose()
        {
            disposed = true;
            waiting.Clear();
            active = null;
        }
    }

    /// <summary>Lossless fast path for the exact non-interlaced, filter-zero RGBA PNGs emitted by the local exporter.</summary>
    internal sealed class ClassicAtlasPixels
    {
        internal readonly byte[] Bytes;
        internal readonly bool Raw, SingleChannel;
        private readonly byte[] fallbackPng;
        internal ClassicAtlasPixels(byte[] bytes, bool raw, bool singleChannel, byte[] fallbackPng = null)
        { Bytes = bytes; Raw = raw; SingleChannel = singleChannel; this.fallbackPng = fallbackPng; }

        /// <summary>Read a SHA-verified PNG and decode canonical exports on the CPU worker; other PNG layouts use Unity.</summary>
        internal static ClassicAtlasPixels Read(string path, string digest, int width, int height, bool alphaOnly, bool fastDecode = true)
        {
            byte[] png = LocalClassicTerrainPack.ReadVerifiedPng(path, digest, width, height);
            byte[] pixels = null;
            if (fastDecode)
            {
                try { pixels = TryDecode(png,width,height,alphaOnly); }
                catch (InvalidDataException) { /* Unity still validates the SHA-verified PNG in its compatibility decoder. */ }
                catch (NotSupportedException) { /* Some runtime implementations do not support the fast path. */ }
            }
            return pixels == null ? new ClassicAtlasPixels(png,false,false) : new ClassicAtlasPixels(pixels,true,alphaOnly,png);
        }

        /// <summary>Read a big-endian PNG or zlib integer.</summary>
        private static uint U32(byte[] data, int offset) => ((uint)data[offset] << 24) |
            ((uint)data[offset + 1] << 16) | ((uint)data[offset + 2] << 8) | data[offset + 3];

        /// <summary>Recognize only the exporter layout; preserve alpha 254 and flip rows into Unity's bottom-up storage.</summary>
        internal static byte[] TryDecode(byte[] png, int width, int height, bool alphaOnly)
        {
            if (png == null || png.Length < 57 || width < 1 || height < 1 || width > 4096 || height > 4096 ||
                U32(png,0) != 0x89504E47 || U32(png,4) != 0x0D0A1A0A ||
                U32(png, 8) != 13 || U32(png, 12) != 0x49484452 || U32(png,16) != (uint)width || U32(png,20) != (uint)height ||
                png[24] != 8 || png[25] != 6 || png[26] != 0 || png[27] != 0 || png[28] != 0 ||
                U32(png,37) != 0x49444154) return null;
            uint length = U32(png,33);
            if (length < 6 || length > (uint)(png.Length - 57)) return null;
            int end = 41 + (int)length;
            if (end + 16 != png.Length || U32(png,end+4) != 0 || U32(png,end+8) != 0x49454E44) return null;
            int cmf = png[41], flg = png[42];
            if ((cmf & 15) != 8 || (cmf >> 4) > 7 || ((cmf << 8) + flg) % 31 != 0 || (flg & 32) != 0) return null;
            int stride = width * 4;
            var row = new byte[stride + 1];
            int outputStride = alphaOnly ? width : stride;
            var pixels = new byte[outputStride * height];
            uint a = 1, b = 0;
            using var compressed = new MemoryStream(png,43,(int)length-6,false);
            using var inflater = new DeflateStream(compressed,CompressionMode.Decompress);
            for (int y = 0; y < height; y++)
            {
                int read = 0;
                while (read < row.Length)
                {
                    int n = inflater.Read(row,read,row.Length-read);
                    if (n == 0) throw new InvalidDataException("Truncated atlas scanline.");
                    read += n;
                }
                if (row[0] != 0) return null; // Other valid PNG filters remain supported by Unity's decoder.
                for (int start = 0; start < row.Length; start += 5552)
                {
                    int limit = Math.Min(start + 5552,row.Length);
                    for (int i = start; i < limit; i++) { a += row[i]; b += a; }
                    a %= 65521; b %= 65521;
                }
                int destination = (height - 1 - y) * outputStride;
                if (alphaOnly)
                    for (int x = 0; x < width; x++) pixels[destination+x] = row[x*4+4];
                else Buffer.BlockCopy(row,1,pixels,destination,stride);
            }
            if (inflater.ReadByte() != -1 || ((b << 16) | a) != U32(png,end-4))
                throw new InvalidDataException("Atlas decompression size or Adler checksum mismatch.");
            return pixels;
        }

        /// <summary>Upload a completed payload on the Unity thread. R8 is linear; RGBA32 preserves source alpha markers.</summary>
        internal Texture2D Upload(string name, int width, int height)
        {
            if (width > SystemInfo.maxTextureSize || height > SystemInfo.maxTextureSize)
                throw new InvalidDataException("Atlas exceeds device texture size.");
            if (!Raw) return LocalClassicTerrainPack.UploadPng(Bytes,name,width,height,false,false);
            Texture2D texture = null;
            try
            {
                TextureFormat format = SingleChannel ? TextureFormat.R8 : TextureFormat.RGBA32;
                texture = new Texture2D(width,height,format,false,SingleChannel);
                if (texture.format != format) throw new InvalidOperationException("Device substituted the raw atlas format.");
                texture.LoadRawTextureData(Bytes);
                texture.Apply(false,true);
                texture.name = name;
                texture.wrapMode = TextureWrapMode.Clamp;
                texture.filterMode = FilterMode.Point;
                return texture;
            }
            catch (Exception ex) when (fallbackPng != null && (ex is UnityException || ex is ArgumentException || ex is InvalidOperationException || ex is NotSupportedException))
            {
                if (texture != null) UnityEngine.Object.Destroy(texture);
                return LocalClassicTerrainPack.UploadPng(fallbackPng,name,width,height,false,false);
            }
            catch { if (texture != null) UnityEngine.Object.Destroy(texture); throw; }
        }

        /// <summary>Estimate nominal uncompressed resident texture bytes, excluding driver alignment and staging.</summary>
        internal long ByteCount(int width, int height) => (long)width * height * (SingleChannel ? 1 : 4);
    }
}
