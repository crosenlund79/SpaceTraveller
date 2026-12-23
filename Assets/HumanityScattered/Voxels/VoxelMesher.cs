using Unity.Burst;
using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;
using Unity.Jobs;
using Unity.Mathematics;

namespace HumanityScattered.Voxels
{
    /// <summary>24-byte vertex. normal and packed channels are normalised bytes.</summary>
    public struct VoxelVertex
    {
        public float3 pos;
        public uint normal;  // snorm8 xyz
        public uint surface; // unorm8: ambient occlusion, material index, edge curvature, sky visibility
        public uint light;   // unorm8: sqrt(baked light / 4)
    }

    /// <summary>Minimal growable buffer that Burst jobs can allocate and the main thread frees.</summary>
    public unsafe struct JobList<T> where T : unmanaged
    {
        public T* ptr; public int length, capacity;
        public void Add(T v)
        {
            if (length == capacity)
            {
                int cap = math.max(256, capacity * 2);
                T* n = (T*)UnsafeUtility.Malloc((long)cap * sizeof(T), 16, Allocator.Persistent);
                if (ptr != null)
                {
                    UnsafeUtility.MemCpy(n, ptr, (long)length * sizeof(T));
                    UnsafeUtility.Free(ptr, Allocator.Persistent);
                }
                ptr = n; capacity = cap;
            }
            ptr[length++] = v;
        }
        public void Free() { if (ptr != null) UnsafeUtility.Free(ptr, Allocator.Persistent); this = default; }
    }

    public struct ChunkOutput
    {
        public JobList<VoxelVertex> verts;
        public JobList<uint> opaque, glass;
        public float3 min, max;
        public void Free() { verts.Free(); opaque.Free(); glass.Free(); }
    }

    /// <summary>
    /// Meshes one chunk. Voxel faces keep the blocky topology; corners next to "smooth" materials are pulled onto the
    /// signed-distance surface, which rounds slopes and cylinders and bevels hard edges. Flat faces merge greedily.
    /// </summary>
    [BurstCompile(FloatMode = FloatMode.Fast)]
    public unsafe struct MeshChunkJob : IJob
    {
        const int MergeBlock = 8;
        [ReadOnly] public NativeArray<byte> mats;
        [ReadOnly] public NativeArray<sbyte> dist;
        public int3 dims, lo, hi;
        public float3 origin; public float cell;
        [NativeDisableUnsafePtrRestriction] public ChunkOutput* output;

        struct Corner { public float3 disp, normal; public float avg, edge; }

        byte M(int3 c) => math.all(c >= 0) && math.all(c < dims) ? mats[c.x + dims.x * (c.y + dims.y * c.z)] : (byte)0;
        float D(int3 c) => math.all(c >= 0) && math.all(c < dims) ? dist[c.x + dims.x * (c.y + dims.y * c.z)] * (1f / VoxelGrid.DistScale) : 4f;

        Corner GetCorner(int3 c, float3 face)
        {
            float sum = 0; float3 g = 0; bool air = false, hard = false;
            for (int i = 0; i < 8; i++)
            {
                int3 o = new int3(i & 1, (i >> 1) & 1, i >> 2);
                int3 q = c - 1 + o;
                float d = D(q); byte m = M(q);
                sum += d; g += d * ((float3)o * 2 - 1);
                if (m == 0) air = true; else if ((m & VoxelRecipe.HardBit) != 0) hard = true;
            }
            sum *= 0.125f; g *= 0.25f;
            var r = new Corner { avg = air ? sum : 0, normal = face };
            float len = math.length(g);
            if (air)
            {
                // Curvature: a wider average equals the near one on any plane, however it cuts the lattice.
                float far = 0;
                for (int i = 0; i < 8; i++) far += D(c - 2 + new int3(i & 1, (i >> 1) & 1, i >> 2) * 3);
                r.edge = far * 0.125f - sum;
            }
            if (!air || hard || len < 0.25f) return r;
            float3 n = g / len;
            float move = -sum / math.max(len, 0.5f);
            r.disp = n * math.clamp(move, -0.8f, 0.8f);
            if (math.dot(n, face) > 0.05f) r.normal = n;
            return r;
        }

        static uint PackN(float3 n)
        {
            int3 i = (int3)math.round(math.clamp(n, -1, 1) * 127);
            return (uint)(i.x & 255) | (uint)(i.y & 255) << 8 | (uint)(i.z & 255) << 16;
        }

        void Emit(int3 baseC, int u, int v, int w, int h, bool flip, byte mat, in Corner c00, in Corner c10, in Corner c11, in Corner c01)
        {
            uint start = (uint)output->verts.length;
            for (int i = 0; i < 4; i++)
            {
                int3 c = baseC;
                if (i == 1 || i == 2) c[u] += w;
                if (i >= 2) c[v] += h;
                Corner k = i == 0 ? c00 : i == 1 ? c10 : i == 2 ? c11 : c01;
                float3 p = origin + ((float3)c + k.disp) * cell;
                uint edge = (uint)math.round(math.saturate(0.5f + k.edge * 0.95f) * 255);
                output->verts.Add(new VoxelVertex { pos = p, normal = PackN(k.normal), surface = 255u | (uint)(mat & 0x7F) << 8 | edge << 16 | 255u << 24 });
                output->min = math.min(output->min, p); output->max = math.max(output->max, p);
            }
            bool isGlass = (mat & 0x7F) == (byte)Mat.Glass;
            ref var idx = ref (isGlass ? ref output->glass : ref output->opaque);
            // Split along the diagonal whose normals agree best, which keeps rounded shapes even.
            bool alt = math.dot(c00.normal, c11.normal) < math.dot(c10.normal, c01.normal);
            uint a = start, b = start + 1, d = start + 2, e = start + 3;
            if (alt) { a = start + 1; b = start + 2; d = start + 3; e = start; }
            if (flip) { idx.Add(a); idx.Add(d); idx.Add(b); idx.Add(a); idx.Add(e); idx.Add(d); }
            else { idx.Add(a); idx.Add(b); idx.Add(d); idx.Add(a); idx.Add(d); idx.Add(e); }
        }

        public void Execute()
        {
            output->min = float.MaxValue; output->max = float.MinValue;
            int3 size = hi - lo;
            int maxSide = math.cmax(size);
            int* mask = stackalloc int[maxSide * maxSide];
            for (int dir = 0; dir < 6; dir++)
            {
                int ax = dir >> 1, u = (ax + 1) % 3, v = (ax + 2) % 3;
                int sign = (dir & 1) == 0 ? 1 : -1;
                float3 face = 0; face[ax] = sign;
                int3 step = 0; step[ax] = sign;
                int su = size[u], sv = size[v];
                for (int s = lo[ax]; s < hi[ax]; s++)
                {
                    bool any = false;
                    for (int j = 0; j < sv; j++)
                        for (int i = 0; i < su; i++)
                        {
                            int3 c = 0; c[ax] = s; c[u] = lo[u] + i; c[v] = lo[v] + j;
                            int key = 0;
                            byte m = M(c);
                            if (m != 0)
                            {
                                byte n = M(c + step);
                                bool glass = (m & 0x7F) == (byte)Mat.Glass;
                                bool faceOut = n == 0 || (!glass && (n & 0x7F) == (byte)Mat.Glass);
                                if (faceOut)
                                {
                                    int3 bc = c; if (sign > 0) bc[ax]++;
                                    int3 c10 = bc, c11 = bc, c01 = bc; c10[u]++; c11[u]++; c11[v]++; c01[v]++;
                                    Corner k0 = GetCorner(bc, face), k1 = GetCorner(c10, face), k2 = GetCorner(c11, face), k3 = GetCorner(c01, face);
                                    if (Flat(k0, k1, k2, k3, face, out int off)) { key = (off + 128) << 8 | m; any = true; }
                                    else Emit(bc, u, v, 1, 1, sign < 0, m, k0, k1, k2, k3);
                                }
                            }
                            mask[i + j * su] = key;
                        }
                    if (!any) continue;
                    for (int j = 0; j < sv; j++)
                        for (int i = 0; i < su; i++)
                        {
                            int key = mask[i + j * su];
                            if (key == 0) continue;
                            int maxW = math.min(su, (i / MergeBlock + 1) * MergeBlock), maxH = math.min(sv, (j / MergeBlock + 1) * MergeBlock);
                            int w = 1; while (i + w < maxW && mask[i + w + j * su] == key) w++;
                            int h = 1;
                            for (; j + h < maxH; h++)
                            {
                                bool ok = true;
                                for (int k = 0; k < w && ok; k++) ok = mask[i + k + (j + h) * su] == key;
                                if (!ok) break;
                            }
                            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) mask[i + x + (j + y) * su] = 0;
                            int3 bc = 0; bc[ax] = sign > 0 ? s + 1 : s; bc[u] = lo[u] + i; bc[v] = lo[v] + j;
                            var f = new Corner { disp = face * (((key >> 8) - 128) / 32f), normal = face, avg = 0 };
                            Emit(bc, u, v, w, h, sign < 0, (byte)(key & 255), f, f, f, f);
                        }
                }
            }
            Weld();
        }

        /// <summary>Quads that meet in the same corner with the same normal and material share one vertex: a third of the vertices to light, store and draw.</summary>
        void Weld()
        {
            int n = output->verts.length; if (n == 0) return; int size = math.ceilpow2(n * 2), used = 0; var v = output->verts.ptr;
            int* table = (int*)UnsafeUtility.Malloc((long)size * 4, 16, Allocator.Temp); uint* map = (uint*)UnsafeUtility.Malloc((long)n * 4, 16, Allocator.Temp); UnsafeUtility.MemSet(table, 255, (long)size * 4);
            for (int i = 0; i < n; i++)
            {
                VoxelVertex a = v[i]; uint h = (math.hash(a.pos) ^ a.normal * 0x9E3779B1u ^ a.surface * 0x85EBCA77u) & (uint)(size - 1);
                while (true)
                {
                    int k = table[h]; if (k < 0) { table[h] = used; v[used] = a; map[i] = (uint)used++; break; }
                    if (math.all(v[k].pos == a.pos) && v[k].normal == a.normal && v[k].surface == a.surface) { map[i] = (uint)k; break; } h = (h + 1) & (uint)(size - 1);
                }
            }
            output->verts.length = used; for (int i = 0; i < output->opaque.length; i++) output->opaque.ptr[i] = map[output->opaque.ptr[i]]; for (int i = 0; i < output->glass.length; i++) output->glass.ptr[i] = map[output->glass.ptr[i]];
            UnsafeUtility.Free(table, Allocator.Temp); UnsafeUtility.Free(map, Allocator.Temp);
        }

        static bool Flat(in Corner a, in Corner b, in Corner c, in Corner d, float3 face, out int off)
        {
            float o = math.dot(a.disp, face);
            off = (int)math.round(o * 32);
            return One(a, face, o) && One(b, face, o) && One(c, face, o) && One(d, face, o);
        }

        static bool One(in Corner k, float3 face, float o)
        {
            float n = math.dot(k.disp, face);
            return math.abs(n - o) < 0.02f && math.lengthsq(k.disp - face * n) < 0.0009f && math.dot(k.normal, face) > 0.996f
                && math.abs(k.avg + n) < 0.06f;
        }
    }

    /// <summary>
    /// Bakes occlusion, sky visibility and the model's own lamps into the vertices by marching rays through the voxels.
    /// </summary>
    [BurstCompile(FloatMode = FloatMode.Fast)]
    public unsafe struct LightVerticesJob : IJobParallelFor
    {
        [NativeDisableUnsafePtrRestriction] public VoxelVertex* verts;
        [ReadOnly] public NativeArray<byte> mats;
        [ReadOnly] public NativeArray<VoxelLight> lights;
        [ReadOnly] public NativeArray<float3> ambient; // light volume, may be length 1
        public int3 dims, ambDims; public float3 origin; public float cell, ambCell, aoRadius;
        public float4x4 toGrid; // vertex space to grid space (props are lit by the ship that carries them)

        bool Opaque(float3 p, out bool outside)
        {
            int3 c = (int3)math.floor((p - origin) / cell);
            outside = math.any(c < 0) || math.any(c >= dims);
            if (outside) return false;
            int m = mats[c.x + dims.x * (c.y + dims.y * c.z)] & 0x7F;
            return m != 0 && m != (int)Mat.Glass;
        }

        bool Blocked(float3 from, float3 to)
        {
            float3 d = to - from; float len = math.length(d);
            int n = (int)(len / (cell * 0.9f));
            float3 st = d / math.max(n, 1); float3 p = from;
            for (int i = 1; i < n; i++)
            {
                p += st;
                if (Opaque(p, out bool o)) return true;
                if (o) return false;
            }
            return false;
        }

        public void Execute(int i)
        {
            VoxelVertex v = verts[i];
            float3 n = new float3((sbyte)(v.normal & 255), (sbyte)(v.normal >> 8 & 255), (sbyte)(v.normal >> 16 & 255)) / 127f;
            n = math.normalize(math.mul((float3x3)toGrid, n));
            float3 p = math.transform(toGrid, v.pos) + n * cell * 1.05f;

            float occ = 0, sky = 0, wsum = 0;
            float3 t = math.normalize(math.cross(n, math.abs(n.y) < 0.9f ? new float3(0, 1, 0) : new float3(1, 0, 0))), bt = math.cross(n, t);
            const int Rays = 16;
            for (int r = 0; r < Rays; r++)
            {
                float z = 1 - (r + 0.5f) / Rays * 0.92f, ang = r * 2.39996323f, s = math.sqrt(1 - z * z);
                float3 dir = n * z + (t * math.cos(ang) + bt * math.sin(ang)) * s;
                float w = z; wsum += w;
                bool hit = false; float dist = cell * 1.2f;
                for (int k = 0; k < 26; k++)
                {
                    if (Opaque(p + dir * dist, out bool o)) { hit = true; break; }
                    if (o) break;
                    dist *= 1.27f;
                }
                if (hit) occ += w * math.saturate(1 - dist / aoRadius); else sky += w;
            }
            float ao = 1 - occ / wsum; sky /= wsum;

            float3 light = 0;
            for (int l = 0; l < lights.Length; l++)
            {
                VoxelLight L = lights[l];
                float3 d = L.pos - p; float dd = math.lengthsq(d);
                if (dd > L.range * L.range) continue;
                float len = math.sqrt(dd); float3 dir = d / math.max(len, 1e-3f);
                float ndl = math.saturate((math.dot(n, dir) + 0.15f) / 1.15f);
                if (ndl <= 0) continue;
                float win = math.saturate(1 - dd * dd / (L.range * L.range * L.range * L.range));
                float att = win * win / (dd + 0.12f) * ndl;
                if (L.cosOuter > -1) { float cd = -math.dot(dir, L.dir); att *= math.smoothstep(L.cosOuter, math.lerp(L.cosOuter, 1, 0.45f), cd); }
                if (att < 0.002f) continue;
                float vis = 0;
                for (int k = 0; k < 4; k++)
                {
                    float3 j = new float3((k & 1) * 2 - 1, (k >> 1) * 2 - 1, ((k ^ (k >> 1)) & 1) * 2 - 1) * 0.577f * L.size;
                    if (!Blocked(p, L.pos + j)) vis += 0.25f;
                }
                light += L.color * att * vis;
            }
            if (ambient.Length > 1) light += SampleAmbient(p + n * ambCell * 0.4f) * ao;

            uint3 q = (uint3)math.round(math.saturate(math.sqrt(light * 0.25f)) * 255);
            v.light = q.x | q.y << 8 | q.z << 16 | 255u << 24;
            v.surface = (v.surface & 0x00FFFF00u) | (uint)math.round(math.saturate(ao) * 255) | (uint)math.round(math.saturate(sky) * 255) << 24;
            verts[i] = v;
        }

        float3 SampleAmbient(float3 p) => LightVolume.Sample(ambient, ambDims, origin, ambCell, p);
    }
}
