using System;
using System.Collections.Generic;
using Unity.Mathematics;

namespace HumanityScattered.Voxels
{
    public enum Shape : byte { Box, Cylinder, Ellipsoid, Loft, Capsule, Torus, Rock }
    public enum OpMode : byte { Add, Cut, Paint }

    /// <summary>One constructive step of a voxel model. Blittable so Burst jobs evaluate it.</summary>
    public struct VoxelOp
    {
        public Shape shape; public OpMode mode; public byte mat;
        public float3 pos; public quaternion rot;
        public float4 a, b, c;
        public float3 min, max; // world bounds
    }

    /// <summary>A baked light: contributes to vertex lighting of the model it belongs to, at no runtime cost.</summary>
    public struct VoxelLight
    {
        public float3 pos; public float3 color; public float range; public float size;
        public float3 dir; public float cosOuter; // cosOuter <= -1: omnidirectional
    }

    /// <summary>
    /// Resolution-independent description of a voxel model: an ordered list of solid, cut and paint shapes in metres.
    /// The same recipe is sampled at any voxel size, which is how levels of detail are made.
    /// </summary>
    public sealed class VoxelRecipe
    {
        public const byte HardBit = 0x80;

        public readonly string name;
        public readonly List<VoxelOp> ops = new List<VoxelOp>();
        public readonly List<VoxelLight> lights = new List<VoxelLight>();

        /// <summary>When true, new solids keep crisp voxel steps instead of being smoothed onto the ideal surface.</summary>
        public bool hard;
        bool mirror;
        float3 offset;

        public VoxelRecipe(string name) { this.name = name; }

        public void Mirrored(Action build) { bool m = mirror; mirror = true; build(); mirror = m; }
        public void Hard(Action build) { bool h = hard; hard = true; build(); hard = h; }
        public void At(float3 o, Action build) { offset += o; build(); offset -= o; }

        static float4 V(float x, float y = 0, float z = 0, float w = 0) => new float4(x, y, z, w);

        void Push(Shape s, OpMode mode, Mat mat, float3 pos, quaternion rot, float4 a, float4 b, float4 c, float3 localHalf, float3 localCenter)
        {
            pos += offset;
            var op = new VoxelOp { shape = s, mode = mode, mat = (byte)((byte)mat | (hard ? HardBit : 0)), pos = pos, rot = rot, a = a, b = b, c = c };
            Bounds(ref op, localHalf, localCenter);
            ops.Add(op);
            if (!mirror) return;
            op.pos.x = -op.pos.x;
            op.rot = new quaternion(rot.value.x, -rot.value.y, -rot.value.z, rot.value.w);
            if (s == Shape.Loft) { op.a.z = -op.a.z; op.b.z = -op.b.z; }
            localCenter.x = -localCenter.x;
            Bounds(ref op, localHalf, localCenter);
            ops.Add(op);
        }

        static void Bounds(ref VoxelOp op, float3 h, float3 c)
        {
            var m = new float3x3(op.rot);
            float3 e = math.abs(m.c0) * h.x + math.abs(m.c1) * h.y + math.abs(m.c2) * h.z;
            float3 w = op.pos + math.mul(op.rot, c);
            op.min = w - e; op.max = w + e;
        }

        // ---- shapes ----
        /// <summary>Axis-aligned box from min to max corner.</summary>
        public void Box(Mat m, float3 lo, float3 hi, float round = 0, OpMode mode = OpMode.Add)
            => Push(Shape.Box, mode, m, (lo + hi) * 0.5f, quaternion.identity, new float4((hi - lo) * 0.5f, round), 0, 0, (hi - lo) * 0.5f, 0);

        public void BoxRot(Mat m, float3 center, float3 size, float3 eulerDeg, float round = 0, OpMode mode = OpMode.Add)
            => Push(Shape.Box, mode, m, center, quaternion.EulerXYZ(math.radians(eulerDeg)), new float4(size * 0.5f, round), 0, 0, size * 0.5f, 0);

        /// <summary>Cylinder or cone frustum between two points. inner &gt; 0 makes a tube.</summary>
        public void Cyl(Mat m, float3 from, float3 to, float r0, float r1 = -1, float inner = 0, OpMode mode = OpMode.Add)
        {
            if (r1 < 0) r1 = r0;
            float len = math.length(to - from);
            float r = math.max(r0, r1);
            Push(Shape.Cylinder, mode, m, (from + to) * 0.5f, Look((to - from) / len), V(r0, r1, len * 0.5f, inner), 0, 0, new float3(r, r, len * 0.5f), 0);
        }

        public void Pipe(Mat m, float r, params float3[] pts)
        {
            for (int i = 0; i + 1 < pts.Length; i++)
            {
                float len = math.length(pts[i + 1] - pts[i]);
                Push(Shape.Capsule, OpMode.Add, m, (pts[i] + pts[i + 1]) * 0.5f, Look((pts[i + 1] - pts[i]) / len), V(r, len * 0.5f), 0, 0, new float3(r, r, len * 0.5f + r), 0);
            }
        }

        public void Ball(Mat m, float3 c, float3 radii, OpMode mode = OpMode.Add)
            => Push(Shape.Ellipsoid, mode, m, c, quaternion.identity, new float4(radii, 0), 0, 0, radii, 0);

        public void Ring(Mat m, float3 c, float3 axis, float major, float minor, OpMode mode = OpMode.Add)
            => Push(Shape.Torus, mode, m, c, Look(axis), V(major, minor), 0, 0, new float3(major + minor, major + minor, minor), 0);

        /// <summary>
        /// Hull section along +Z between two chamfered rectangles. r = (half width, half height, centre x, centre y).
        /// </summary>
        public void Loft(Mat m, float z0, float4 r0, float ch0, float z1, float4 r1, float ch1, OpMode mode = OpMode.Add)
        {
            float h = (z1 - z0) * 0.5f;
            float2 lo = math.min(r0.zw - r0.xy, r1.zw - r1.xy), hi = math.max(r0.zw + r0.xy, r1.zw + r1.xy);
            Push(Shape.Loft, mode, m, new float3(0, 0, z0 + h), quaternion.identity, r0, r1, V(h, ch0, ch1),
                new float3((hi - lo) * 0.5f, h), new float3((hi + lo) * 0.5f, 0));
        }

        /// <summary>Noise-displaced ellipsoid for asteroids. a = radii, b = (seed, roughness, crater strength, ridge).</summary>
        public void RockBody(Mat m, float3 c, float3 radii, float4 noise, float3 eulerDeg)
            => Push(Shape.Rock, OpMode.Add, m, c, quaternion.EulerXYZ(math.radians(eulerDeg)), new float4(radii, 0), noise, 0, radii * 1.45f, 0);

        public void Cut(float3 lo, float3 hi, float round = 0) => Box(Mat.Air, lo, hi, round, OpMode.Cut);
        public void Paint(Mat m, float3 lo, float3 hi) => Box(m, lo, hi, 0, OpMode.Paint);

        public void Light(float3 pos, string hex, float intensity, float range, float size = 0.1f)
            => AddLight(pos, hex, intensity, range, size, 0, -2);

        public void Spot(float3 pos, float3 dir, string hex, float intensity, float range, float angleDeg, float size = 0.1f)
            => AddLight(pos, hex, intensity, range, size, math.normalize(dir), math.cos(math.radians(angleDeg * 0.5f)));

        void AddLight(float3 pos, string hex, float intensity, float range, float size, float3 dir, float cosOuter)
        {
            UnityEngine.ColorUtility.TryParseHtmlString(hex, out var c);
            c = c.linear;
            var l = new VoxelLight { pos = pos + offset, color = new float3(c.r, c.g, c.b) * intensity, range = range, size = size, dir = dir, cosOuter = cosOuter };
            lights.Add(l);
            if (mirror) { l.pos.x = -l.pos.x; l.dir.x = -l.dir.x; lights.Add(l); }
        }

        public void ComputeBounds(out float3 lo, out float3 hi)
        {
            lo = new float3(float.MaxValue); hi = new float3(float.MinValue);
            foreach (var o in ops)
                if (o.mode == OpMode.Add) { lo = math.min(lo, o.min); hi = math.max(hi, o.max); }
        }

        static quaternion Look(float3 f)
        {
            float3 up = math.abs(f.y) > 0.99f ? new float3(0, 0, 1) : new float3(0, 1, 0);
            return quaternion.LookRotation(f, up);
        }
    }
}
