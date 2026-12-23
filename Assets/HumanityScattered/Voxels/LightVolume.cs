using System;
using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;

namespace HumanityScattered.Voxels
{
    /// <summary>Coarse grid of bounced light around a voxel model. Lights furniture, doors and props that move with it.</summary>
    public sealed class LightVolume : IDisposable
    {
        public readonly int3 dims; public readonly float cell; public readonly float3 origin;
        public NativeArray<float3> light;
        NativeArray<float3> temp; NativeArray<byte> open;

        public LightVolume(VoxelGrid g, float targetCell)
        {
            int k = math.max(1, (int)math.round(targetCell / g.cell));
            cell = g.cell * k; origin = g.origin; dims = (g.dims + k - 1) / k;
            int n = dims.x * dims.y * dims.z;
            light = new NativeArray<float3>(n, Allocator.Persistent);
            temp = new NativeArray<float3>(n, Allocator.Persistent);
            open = new NativeArray<byte>(n, Allocator.Persistent);
        }

        public LightVolume(int3 dims, float cell, float3 origin) { this.dims = dims; this.cell = cell; this.origin = origin; light = new NativeArray<float3>(dims.x * dims.y * dims.z, Allocator.Persistent); }

        public JobHandle Schedule(VoxelGrid g, NativeArray<VoxelLight> lights, JobHandle dep)
        {
            dep = new DirectJob { mats = g.mats, gDims = g.dims, gCell = g.cell, lights = lights, light = light, temp = temp, open = open, dims = dims, cell = cell, origin = origin }.Schedule(light.Length, 256, dep);
            return new SpreadJob { light = light, temp = temp, open = open, dims = dims }.Schedule(dep);
        }

        public float3 Sample(float3 p) => Sample(light, dims, origin, cell, p);

        public static float3 Sample(in NativeArray<float3> a, int3 dims, float3 origin, float cell, float3 p)
        {
            float3 f = (p - origin) / cell - 0.5f;
            int3 b = (int3)math.floor(f); float3 t = f - b; float3 sum = 0;
            for (int i = 0; i < 8; i++)
            {
                int3 o = new int3(i & 1, (i >> 1) & 1, i >> 2), c = b + o;
                if (math.any(c < 0) || math.any(c >= dims)) continue;
                float3 w = math.lerp(1 - t, t, (float3)o);
                sum += a[c.x + dims.x * (c.y + dims.y * c.z)] * (w.x * w.y * w.z);
            }
            return sum;
        }

        public void Dispose()
        {
            if (light.IsCreated) light.Dispose();
            if (temp.IsCreated) temp.Dispose();
            if (open.IsCreated) open.Dispose();
        }

        [BurstCompile(FloatMode = FloatMode.Fast)]
        struct DirectJob : IJobParallelFor
        {
            [ReadOnly] public NativeArray<byte> mats; [ReadOnly] public NativeArray<VoxelLight> lights;
            [WriteOnly] public NativeArray<float3> light, temp; [WriteOnly] public NativeArray<byte> open;
            public int3 gDims, dims; public float gCell, cell; public float3 origin;

            bool Opaque(float3 p)
            {
                int3 c = (int3)math.floor((p - origin) / gCell);
                if (math.any(c < 0) || math.any(c >= gDims)) return false;
                int m = mats[c.x + gDims.x * (c.y + gDims.y * c.z)] & 0x7F;
                return m != 0 && m != (int)Mat.Glass;
            }

            public void Execute(int i)
            {
                {
                    int x = i % dims.x, y = i / dims.x % dims.y, z = i / (dims.x * dims.y);
                    float3 c = origin + (new float3(x, y, z) + 0.5f) * cell;
                    int solid = 0;
                    for (int q = 0; q < 8; q++) if (Opaque(c + (new float3(q & 1, (q >> 1) & 1, q >> 2) - 0.5f) * cell * 0.6f)) solid++;
                    open[i] = (byte)(solid < 5 ? 1 : 0);
                    if (solid >= 5) return;
                    float3 sum = 0;
                    for (int l = 0; l < lights.Length; l++)
                    {
                        VoxelLight L = lights[l];
                        float3 d = L.pos - c; float dd = math.lengthsq(d);
                        if (dd > L.range * L.range) continue;
                        float len = math.sqrt(dd); bool hit = false;
                        int n = (int)(len / (gCell * 1.5f));
                        for (int s = 1; s < n && !hit; s++) hit = Opaque(c + d * ((float)s / n));
                        if (hit) continue;
                        float win = math.saturate(1 - dd / (L.range * L.range));
                        float a = win / (dd + 0.35f);
                        if (L.cosOuter > -1) a *= math.smoothstep(L.cosOuter, 1, math.dot(d / math.max(len, 1e-3f), -L.dir));
                        sum += L.color * a;
                    }
                    temp[i] = sum * 0.16f;
                    light[i] = sum * 0.16f;
                }
            }
        }

        [BurstCompile(FloatMode = FloatMode.Fast)]
        struct SpreadJob : IJob
        {
            public NativeArray<float3> light, temp; [ReadOnly] public NativeArray<byte> open; public int3 dims;
            public void Execute()
            {
                int i;
                int3 st = new int3(1, dims.x, dims.x * dims.y);
                for (int it = 0; it < 24; it++)
                {
                    i = 0;
                    for (int z = 0; z < dims.z; z++) for (int y = 0; y < dims.y; y++) for (int x = 0; x < dims.x; x++, i++)
                    {
                        if (open[i] == 0) continue;
                        int3 c = new int3(x, y, z); float3 sum = 0;
                        for (int ax = 0; ax < 3; ax++)
                        {
                            if (c[ax] > 0) sum += open[i - st[ax]] != 0 ? light[i - st[ax]] : light[i] * 0.72f;
                            if (c[ax] < dims[ax] - 1) sum += open[i + st[ax]] != 0 ? light[i + st[ax]] : light[i] * 0.72f;
                        }
                        light[i] = temp[i] + sum / 6f * 0.86f; // Gauss-Seidel: updates in place, converges quickly
                    }
                }
                // Let light bleed one cell into walls so trilinear samples next to surfaces are not darkened.
                i = 0;
                for (int z = 0; z < dims.z; z++) for (int y = 0; y < dims.y; y++) for (int x = 0; x < dims.x; x++, i++) temp[i] = light[i];
                i = 0;
                for (int z = 0; z < dims.z; z++) for (int y = 0; y < dims.y; y++) for (int x = 0; x < dims.x; x++, i++)
                {
                    if (open[i] != 0) continue;
                    int3 c = new int3(x, y, z); float3 sum = 0; float w = 0;
                    for (int ax = 0; ax < 3; ax++)
                    {
                        if (c[ax] > 0 && open[i - st[ax]] != 0) { sum += temp[i - st[ax]]; w++; }
                        if (c[ax] < dims[ax] - 1 && open[i + st[ax]] != 0) { sum += temp[i + st[ax]]; w++; }
                    }
                    if (w > 0) light[i] = sum / w;
                }
            }
        }
    }
}
