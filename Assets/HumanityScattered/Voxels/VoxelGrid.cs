using System;
using Unity.Burst;
using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;
using Unity.Jobs;
using Unity.Mathematics;

namespace HumanityScattered.Voxels
{
    /// <summary>Dense voxel volume: a material byte and a quantised signed distance (1/32 voxel) per cell.</summary>
    public sealed class VoxelGrid : IDisposable
    {
        public const float DistScale = 32f;
        public const int Brick = 8;

        public readonly float cell;
        public readonly float3 origin;
        public readonly int3 dims;
        public NativeArray<byte> mats;
        public NativeArray<sbyte> dist;

        public VoxelGrid(float cell, float3 lo, float3 hi)
        {
            this.cell = cell;
            int3 a = (int3)math.floor(lo / cell + 0.001f) - 2, b = (int3)math.ceil(hi / cell - 0.001f) + 2;
            origin = (float3)a * cell;
            dims = b - a;
            int n = dims.x * dims.y * dims.z;
            mats = new NativeArray<byte>(n, Allocator.Persistent, NativeArrayOptions.UninitializedMemory);
            dist = new NativeArray<sbyte>(n, Allocator.Persistent, NativeArrayOptions.UninitializedMemory);
        }

        /// <summary>Empty grid of a known size, to be filled from the model cache.</summary>
        public VoxelGrid(float cell, float3 origin, int3 dims) { this.cell = cell; this.origin = origin; this.dims = dims; int n = dims.x * dims.y * dims.z; mats = new NativeArray<byte>(n, Allocator.Persistent, NativeArrayOptions.UninitializedMemory); dist = new NativeArray<sbyte>(n, Allocator.Persistent, NativeArrayOptions.UninitializedMemory); }

        public int Index(int3 c) => c.x + dims.x * (c.y + dims.y * c.z);
        public bool Inside(int3 c) => math.all(c >= 0) && math.all(c < dims);
        public int3 CellAt(float3 p) => (int3)math.floor((p - origin) / cell);
        public Mat MatAt(float3 p) { var c = CellAt(p); return Inside(c) ? (Mat)(mats[Index(c)] & 0x7F) : Mat.Air; }
        public bool SolidAt(float3 p) => MatAt(p) != Mat.Air;

        /// <summary>True if any solid voxel overlaps the box. Used for walking inside ships.</summary>
        public unsafe bool Overlaps(float3 lo, float3 hi)
        {
            int3 a = math.max(CellAt(lo), 0), b = math.min(CellAt(hi), dims - 1);
            byte* m = (byte*)mats.GetUnsafeReadOnlyPtr();
            for (int z = a.z; z <= b.z; z++)
                for (int y = a.y; y <= b.y; y++)
                {
                    byte* row = m + dims.x * (y + dims.y * z);
                    for (int x = a.x; x <= b.x; x++) if (row[x] != 0) return true;
                }
            return false;
        }

        public JobHandle ScheduleFill(NativeArray<VoxelOp> ops, JobHandle dep = default)
        {
            int3 bricks = (dims + Brick - 1) / Brick;
            return new FillJob { ops = ops, mats = mats, dist = dist, dims = dims, bricks = bricks, origin = origin, cell = cell }
                .Schedule(bricks.x * bricks.y * bricks.z, 32, dep);
        }

        public void Dispose()
        {
            if (mats.IsCreated) mats.Dispose();
            if (dist.IsCreated) dist.Dispose();
        }
    }

    [BurstCompile(FloatMode = FloatMode.Fast)]
    unsafe struct FillJob : IJobParallelFor
    {
        [ReadOnly] public NativeArray<VoxelOp> ops;
        [NativeDisableParallelForRestriction] public NativeArray<byte> mats;
        [NativeDisableParallelForRestriction] public NativeArray<sbyte> dist;
        public int3 dims, bricks; public float3 origin; public float cell;

        public void Execute(int index)
        {
            int3 b = new int3(index % bricks.x, index / bricks.x % bricks.y, index / (bricks.x * bricks.y));
            int3 lo = b * VoxelGrid.Brick, hi = math.min(lo + VoxelGrid.Brick, dims);
            float3 wlo = origin + (float3)lo * cell - cell * 3, whi = origin + (float3)hi * cell + cell * 3;
            int* list = stackalloc int[ops.Length + 1];
            int count = 0;
            for (int i = 0; i < ops.Length; i++)
            {
                VoxelOp o = ops[i];
                if (math.all(o.min <= whi) && math.all(o.max >= wlo)) list[count++] = i;
            }
            float inv = VoxelGrid.DistScale / cell;
            // Empty air: these shapes never shrink faster than one metre per metre, so the distance in the middle bounds the whole brick.
            bool exact = true; float mid = 1e6f; float3 mp = origin + (float3)(lo + hi) * 0.5f * cell;
            for (int k = 0; k < count && exact; k++) { VoxelOp o = ops[list[k]]; exact = o.shape != Shape.Rock && o.shape != Shape.Ellipsoid; if (o.mode == OpMode.Add) mid = math.min(mid, Sdf.Eval(o, mp)); else if (o.mode == OpMode.Cut) mid = math.max(mid, -Sdf.Eval(o, mp)); }
            if (exact && mid > cell * (math.length((float3)(hi - lo)) * 0.5f + 4.5f))
            {
                for (int z = lo.z; z < hi.z; z++) for (int y = lo.y; y < hi.y; y++) { int i = lo.x + dims.x * (y + dims.y * z); for (int x = lo.x; x < hi.x; x++, i++) { mats[i] = 0; dist[i] = 127; } }
                return;
            }
            for (int z = lo.z; z < hi.z; z++)
                for (int y = lo.y; y < hi.y; y++)
                    for (int x = lo.x; x < hi.x; x++)
                    {
                        float3 p = origin + (new float3(x, y, z) + 0.5f) * cell;
                        float d = 1e6f; byte m = 0;
                        for (int k = 0; k < count; k++)
                        {
                            VoxelOp o = ops[list[k]];
                            float s = Sdf.Eval(o, p);
                            if (o.mode == OpMode.Add) { if (s < 0) m = o.mat; d = math.min(d, s); }
                            else if (o.mode == OpMode.Cut) { if (s < 0) m = 0; d = math.max(d, -s); }
                            else if (s < 0 && m != 0) m = o.mat;
                        }
                        int i = x + dims.x * (y + dims.y * z);
                        mats[i] = m;
                        int q = (int)math.round(math.clamp(d * inv, -127, 127));
                        // Occupancy and distance sign must always agree.
                        if (m != 0) q = math.min(q, -1); else q = math.max(q, 1);
                        dist[i] = (sbyte)q;
                    }
        }
    }

    public static class Sdf
    {
        public static float Eval(in VoxelOp o, float3 wp)
        {
            float3 p = math.mul(math.conjugate(o.rot), wp - o.pos);
            switch (o.shape)
            {
                case Shape.Box:
                {
                    float3 q = math.abs(p) - o.a.xyz + o.a.w;
                    return math.length(math.max(q, 0)) + math.min(math.cmax(q), 0) - o.a.w;
                }
                case Shape.Cylinder:
                {
                    float t = math.saturate((p.z + o.a.z) / (2 * o.a.z));
                    float r = math.lerp(o.a.x, o.a.y, t);
                    float slope = (o.a.y - o.a.x) / (2 * o.a.z);
                    float l = math.length(p.xy);
                    float d = (l - r) * math.rsqrt(1 + slope * slope);
                    if (o.a.w > 0) d = math.max(d, o.a.w - l);
                    return math.max(d, math.abs(p.z) - o.a.z);
                }
                case Shape.Ellipsoid:
                {
                    float k0 = math.length(p / o.a.xyz), k1 = math.length(p / (o.a.xyz * o.a.xyz));
                    return k1 < 1e-5f ? -math.cmin(o.a.xyz) : k0 * (k0 - 1) / k1;
                }
                case Shape.Loft:
                {
                    float h = o.c.x, t = math.saturate((p.z + h) / (2 * h));
                    float4 r = math.lerp(o.a, o.b, t);
                    float4 dr = (o.b - o.a) / (2 * h);
                    float ch = math.lerp(o.c.y, o.c.z, t);
                    float2 v = p.xy - r.zw, q = math.abs(v), sg = math.select(new float2(-1), new float2(1), v >= 0);
                    float2 slope = dr.xy + sg * dr.zw;
                    float2 e = (q - r.xy) * math.rsqrt(1 + slope * slope);
                    float cs = (slope.x + slope.y - (o.c.z - o.c.y) / (2 * h)) * 0.70710678f;
                    float cd = (q.x + q.y - (r.x + r.y - ch)) * 0.70710678f * math.rsqrt(1 + cs * cs);
                    return math.max(math.max(math.max(e.x, e.y), cd), math.abs(p.z) - h);
                }
                case Shape.Capsule:
                    p.z -= math.clamp(p.z, -o.a.y, o.a.y);
                    return math.length(p) - o.a.x;
                case Shape.Torus:
                    return math.length(new float2(math.length(p.xy) - o.a.x, p.z)) - o.a.y;
                default: return Rock(o, p);
            }
        }

        static float Rock(in VoxelOp o, float3 p)
        {
            float3 n = p / o.a.xyz;
            float k0 = math.length(n);
            if (k0 > 1.6f) return (k0 - 1.45f) * math.cmin(o.a.xyz);
            float3 dir = n / math.max(k0, 1e-4f), s = o.b.x * new float3(13.7f, 7.3f, 3.1f);
            float h = noise.snoise(dir * 1.1f + s) * 0.20f + noise.snoise(dir * 2.4f + s) * 0.10f;
            float f = 4.7f, a = 0.055f;
            for (int i = 0; i < 4; i++) { h += noise.snoise(dir * f + s) * a * o.b.y; f *= 2.05f; a *= 0.52f; }
            float ridge = 1 - math.abs(noise.snoise(dir * 1.9f - s));
            h += (ridge * ridge - 0.4f) * 0.16f * o.b.w;
            for (int layer = 0; layer < 3; layer++) // craters from cellular noise, three sizes
            {
                float fr = 1.5f + layer * 2.2f;
                float2 c = noise.cellular(dir * fr + s * (layer + 2));
                float r = c.x / 0.55f;
                float bowl = r < 1 ? (r * r - 1) * 0.9f : 0;
                float rim = math.exp(-(r - 1) * (r - 1) * 18) * 0.35f;
                h += (bowl + rim) * 0.15f / fr * 1.6f * o.b.z;
            }
            return (k0 - (1 + h)) * math.cmin(o.a.xyz) * 0.8f;
        }
    }
}
