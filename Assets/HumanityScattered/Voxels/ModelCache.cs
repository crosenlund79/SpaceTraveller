using System;
using System.IO;
using System.Threading.Tasks;
using Unity.Burst;
using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;
using Unity.IO.LowLevel.Unsafe;
using Unity.Jobs;
using Unity.Mathematics;
using UnityEngine;

namespace HumanityScattered.Voxels
{
    /// <summary>
    /// Finished models on disk. A file is named after the exact recipe and settings it was made from, so a changed model
    /// never finds an old file; a damaged or missing file only means the model is built again.
    /// </summary>
    public static unsafe class ModelCache
    {
        const uint Magic = 0x344D5348; public const int Version = 1;
        /// <summary>Null switches the cache off (tests, tools).</summary>
        public static string Folder; public static int Hits, Misses; /// <summary>Different for every version of the meshing code, so that code never meets files of an older one.</summary>
        public static uint Salt;

        [Serializable] public struct Header { public uint magic, key, sum; public int version; public long size; public int chunks, triangles, vertices, hasGrid, hasVolume; public int3 dims; public float3 origin; public float cell; public long packedMats, packedDist; public int3 volDims; public float volCell; public float3 volOrigin; public Bounds bounds; }
        public struct Chunk { public int id, verts, opaque, glass; public Bounds bounds; }

        public static uint Key(VoxelRecipe r, in BuildSettings s)
        {
            uint h = Salt ^ (uint)Version * 31 + math.asuint(s.cell) ^ (uint)s.chunk * 7919u ^ math.asuint(s.aoRadius) * 3 ^ (s.keepGrid ? 1u : 0) << 20 ^ (s.lightVolume ? 1u : 0) << 21;
            var o = r.ops.ToArray(); fixed (VoxelOp* p = o) h = Hash((byte*)p, (long)o.Length * sizeof(VoxelOp), h); var l = r.lights.ToArray(); fixed (VoxelLight* p = l) h = Hash((byte*)p, (long)l.Length * sizeof(VoxelLight), h); return h;
        }

        // Padding bytes inside the structs are zero: they start from default(T).
        static uint Hash(byte* p, long n, uint seed) { if (n == 0) return seed; var j = new HashJob { p = p, n = n, seed = seed }; uint r; j.result = &r; j.Run(); return r; }
        [BurstCompile] struct HashJob : IJob { [NativeDisableUnsafePtrRestriction] public byte* p; public long n; public uint seed; [NativeDisableUnsafePtrRestriction] public uint* result; public void Execute() { uint h = seed ^ 0x9E3779B9u; uint* q = (uint*)p; for (long i = 0; i < n / 4; i++) h = math.rol(h ^ q[i] * 0xCC9E2D51u, 13) * 5 + 0xE6546B64u; for (long i = n / 4 * 4; i < n; i++) h = (h ^ p[i]) * 16777619u; *result = h; } }

        static string PathOf(string name, uint key, float cell) => Path.Combine(Folder, $"{name}-{Mathf.RoundToInt(cell * 1000)}-{key:x8}.hsm");
        public static bool Has(string name, uint key, float cell) => Folder != null && File.Exists(PathOf(name, key, cell));

        /// <summary>Control numbers of runs: n > 0 repeats one byte n times, n < 0 copies -n bytes.</summary>
        [BurstCompile]
        struct PackJob : IJob
        {
            [NativeDisableUnsafePtrRestriction] public byte* src, dst; public long n; [NativeDisableUnsafePtrRestriction] public long* length;
            public void Execute()
            {
                long i = 0, o = 0;
                while (i < n)
                {
                    long r = 1; while (i + r < n && r < 32000 && src[i + r] == src[i]) r++;
                    if (r >= 4) { Put(ref o, (short)r); dst[o++] = src[i]; i += r; continue; }
                    long s = i; while (i < n && i - s < 32000 && !(i + 3 < n && src[i] == src[i + 1] && src[i] == src[i + 2] && src[i] == src[i + 3])) i++;
                    Put(ref o, (short)-(i - s)); UnsafeUtility.MemCpy(dst + o, src + s, i - s); o += i - s;
                }
                *length = o;
            }
            void Put(ref long o, short v) { dst[o++] = (byte)(v & 255); dst[o++] = (byte)(v >> 8); }
        }

        [BurstCompile]
        struct UnpackJob : IJob
        {
            [NativeDisableUnsafePtrRestriction] public byte* src; public long length; [NativeDisableUnsafePtrRestriction] public byte* dst; public long n;
            public void Execute()
            {
                long i = 0, o = 0;
                while (i + 2 < length && o < n)
                {
                    int c = (short)(src[i] | src[i + 1] << 8); i += 2;
                    if (c > 0) { long k = math.min(c, n - o); UnsafeUtility.MemSet(dst + o, src[i++], k); o += k; } else { long k = math.min(math.min(-c, n - o), length - i); UnsafeUtility.MemCpy(dst + o, src + i, k); o += k; i += k; }
                }
            }
        }

        /// <summary>Copies a finished build and writes it in the background.</summary>
        internal static void Save(string name, uint key, float cell, VoxelModel m, ChunkOutput* outputs, int count, VoxelGrid grid, LightVolume vol)
        {
            if (Folder == null) return; var h = new Header { magic = Magic, key = key, version = Version, triangles = m.triangles, vertices = m.vertices, bounds = m.bounds, cell = cell }; long cells = 0, size = sizeof(Header);
            for (int i = 0; i < count; i++) if (outputs[i].verts.length > 0) { h.chunks++; size += sizeof(Chunk) + (long)outputs[i].verts.length * sizeof(VoxelVertex) + ((long)outputs[i].opaque.length + outputs[i].glass.length) * 4; }
            if (grid != null) { h.hasGrid = 1; h.dims = grid.dims; h.origin = grid.origin; cells = grid.mats.Length; size += cells * 3 + 64; } if (vol != null) { h.hasVolume = 1; h.volDims = vol.dims; h.volCell = vol.cell; h.volOrigin = vol.origin; size += (long)vol.light.Length * sizeof(float3); }
            byte* buf = (byte*)UnsafeUtility.Malloc(size + 64, 16, Allocator.Persistent); long at = sizeof(Header); void Put(void* p, long n) { UnsafeUtility.MemCpy(buf + at, p, n); at += n; }
            for (int i = 0; i < count; i++) { ref var o = ref outputs[i]; if (o.verts.length == 0) continue; var b = new Bounds(); b.SetMinMax(o.min, o.max); var c = new Chunk { id = i, verts = o.verts.length, opaque = o.opaque.length, glass = o.glass.length, bounds = b }; Put(&c, sizeof(Chunk)); Put(o.verts.ptr, (long)o.verts.length * sizeof(VoxelVertex)); if (o.opaque.length > 0) Put(o.opaque.ptr, (long)o.opaque.length * 4); if (o.glass.length > 0) Put(o.glass.ptr, (long)o.glass.length * 4); }
            if (vol != null) Put(vol.light.GetUnsafeReadOnlyPtr(), (long)vol.light.Length * sizeof(float3));
            if (grid != null) { long n; new PackJob { src = (byte*)grid.mats.GetUnsafeReadOnlyPtr(), dst = buf + at, n = cells, length = &n }.Run(); h.packedMats = n; at += n; new PackJob { src = (byte*)grid.dist.GetUnsafeReadOnlyPtr(), dst = buf + at, n = cells, length = &n }.Run(); h.packedDist = n; at += n; }
            h.size = at; h.sum = Hash(buf + sizeof(Header), at - sizeof(Header), 1); *(Header*)buf = h; string folder = Folder, path = PathOf(name, key, cell), old = $"{name}-{Mathf.RoundToInt(cell * 1000)}-*.hsm"; IntPtr p0 = (IntPtr)buf;
            Task.Run(() =>
            {
                try
                {
                    Directory.CreateDirectory(folder); foreach (var f in Directory.GetFiles(folder, old)) File.Delete(f); string temp = path + ".tmp";
                    using (var s = new FileStream(temp, FileMode.Create, FileAccess.Write, FileShare.None, 1 << 20)) using (var u = new UnmanagedMemoryStream((byte*)p0, at)) u.CopyTo(s, 1 << 20); File.Move(temp, path);
                }
                catch (Exception e) { Debug.Log("[HS] Model cache not written: " + e.Message); }
                finally { UnsafeUtility.Free((void*)p0, Allocator.Persistent); }
            });
        }

        /// <summary>Reads one file without blocking. <see cref="Poll"/> until true; <see cref="Result"/> stays null when the file was no good.</summary>
        public sealed class Reader
        {
            readonly string name, path; readonly uint key; readonly float cell; readonly bool readable; byte* buf; long size; ReadHandle read; NativeArray<ReadCommand> cmd; JobHandle work; int stage; uint sum; uint* sumAt; VoxelGrid grid; LightVolume vol; public VoxelModel Result;
            public Reader(string name, uint key, float cell, bool readable)
            {
                this.name = name; this.key = key; this.cell = cell; this.readable = readable; path = PathOf(name, key, cell); size = new FileInfo(path).Length; if (size < sizeof(Header)) { stage = 3; return; }
                buf = (byte*)UnsafeUtility.Malloc(size + 64, 16, Allocator.Persistent); cmd = new NativeArray<ReadCommand>(1, Allocator.Persistent); cmd[0] = new ReadCommand { Buffer = buf, Offset = 0, Size = size }; read = AsyncReadManager.Read(path, (ReadCommand*)cmd.GetUnsafePtr(), 1);
            }

            public bool Poll()
            {
                if (stage == 3) return true;
                if (stage == 0)
                {
                    if (read.Status == ReadStatus.InProgress) return false; bool ok = read.Status == ReadStatus.Complete; read.Dispose(); cmd.Dispose(); ref var h = ref *(Header*)buf; if (!ok || h.magic != Magic || h.version != Version || h.key != key || h.size != size) return Fail();
                    sumAt = (uint*)UnsafeUtility.Malloc(4, 4, Allocator.Persistent); work = new HashJob { p = buf + sizeof(Header), n = size - sizeof(Header), seed = 1, result = sumAt }.Schedule(); JobHandle.ScheduleBatchedJobs(); stage = 1; return false;
                }
                if (!work.IsCompleted) return false; work.Complete(); ref var hd = ref *(Header*)buf;
                if (stage == 1)
                {
                    sum = *sumAt; UnsafeUtility.Free(sumAt, Allocator.Persistent); if (sum != hd.sum) return Fail(); stage = 2; if (hd.hasGrid == 0) return Finish();
                    grid = new VoxelGrid(cell, hd.origin, hd.dims); byte* m = buf + size - hd.packedMats - hd.packedDist; work = JobHandle.CombineDependencies(new UnpackJob { src = m, length = hd.packedMats, dst = (byte*)grid.mats.GetUnsafePtr(), n = grid.mats.Length }.Schedule(), new UnpackJob { src = m + hd.packedMats, length = hd.packedDist, dst = (byte*)grid.dist.GetUnsafePtr(), n = grid.dist.Length }.Schedule()); JobHandle.ScheduleBatchedJobs(); return false;
                }
                return Finish();
            }

            bool Fail() { stage = 3; UnsafeUtility.Free(buf, Allocator.Persistent); Debug.Log($"[HS] Model cache: {name} is damaged and will be built again"); try { File.Delete(path); } catch (IOException) { } return true; }

            bool Finish()
            {
                ref var h = ref *(Header*)buf; long at = sizeof(Header); var model = new VoxelModel { name = name, cell = cell, bounds = h.bounds, triangles = h.triangles, vertices = h.vertices };
                for (int i = 0; i < h.chunks; i++) { var c = *(Chunk*)(buf + at); at += sizeof(Chunk); var v = (VoxelVertex*)(buf + at); at += (long)c.verts * sizeof(VoxelVertex); var a = (uint*)(buf + at); at += (long)c.opaque * 4; var g = (uint*)(buf + at); at += (long)c.glass * 4; model.chunks.Add(VoxelBuild.MakeMesh(name + "_" + c.id, v, c.verts, a, c.opaque, g, c.glass, c.bounds, readable)); }
                if (h.hasVolume != 0) { vol = new LightVolume(h.volDims, h.volCell, h.volOrigin); UnsafeUtility.MemCpy(vol.light.GetUnsafePtr(), buf + at, (long)vol.light.Length * sizeof(float3)); }
                model.grid = grid; model.volume = vol; Result = model; UnsafeUtility.Free(buf, Allocator.Persistent); stage = 3; return true;
            }
        }
    }
}
