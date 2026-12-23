using HumanityScattered.Data;
using HumanityScattered.Models;
using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Rendering;

namespace HumanityScattered.Space
{
    /// <summary>
    /// The ground around a surface settlement as a pure function of place, in the settlement's own space (Y up, pad near the
    /// origin). The mesh, the boulders and the ship's terrain safety all ask this one function.
    /// </summary>
    public struct SurfaceShape
    {
        public float relief, craters, lava, seed; public bool volcanoes; public double radius; /* metres from the planet's centre to the site */ public float above; /* site above the planet's nominal surface */
        public const float Size = 16384, LavaLevel = -17; public static readonly float2 Middle = new float2(12, 45), Lake = new float2(880, -240);
        public static readonly float4[] Cones = { new float4(5200, -1500, 1500, 1500), new float4(8800, 4300, 2300, 2300), new float4(-5200, -6200, 1900, 2000) }; // x, z, height, width

        public static SurfaceShape From(TerrainLook t, CelestialBodyDefinition b, double heightKm) => new SurfaceShape { relief = t.relief, craters = t.craters, lava = t.lava, seed = t.seed, volcanoes = t.volcanoes, radius = (b.radiusKm + heightKm) * 1000, above = (float)(heightKm * 1000) };

        static float Fbm(float2 p, int oct) { float s = 0, a = 0.5f; for (int i = 0; i < oct; i++) { s += a * noise.snoise(p); p = p * 2.03f + 17.3f; a *= 0.5f; } return s; }
        static float Ridged(float2 p, int oct) { float s = 0, a = 0.5f, w = 1; for (int i = 0; i < oct; i++) { float n = 1 - math.abs(noise.snoise(p)); n *= n; s += a * n * w; w = math.saturate(n * 1.4f); p = p * 2.07f + 5.7f; a *= 0.5f; } return s; }

        float Crater(float2 p, float cell)
        {
            float2 q = p / cell + seed; float2 ip = math.floor(q); float h = 0;
            for (int y = -1; y <= 1; y++) for (int x = -1; x <= 1; x++)
                {
                    float2 c = ip + new float2(x, y); float3 r = new float3(math.hash(new float3(c, seed)) / (float)uint.MaxValue, math.hash(new float3(c, seed + 1)) / (float)uint.MaxValue, math.hash(new float3(c, seed + 2)) / (float)uint.MaxValue); if (r.z > 0.55f) continue;
                    float rad = 0.12f + 0.3f * r.z, t = math.distance(q, c + 0.3f + 0.4f * r.xy) / rad; if (t > 2.4f) continue; h += (t < 1 ? (t * t - 1) * 0.75f + 0.25f : 0.25f * math.exp(-(t - 1) * 3.5f)) * rad * cell * 0.36f;
                }
            return h;
        }

        /// <summary>x: metres above the pad's ground level, y: lava depth 0..1, z: the lake's shore as a smooth number, above 0.5 is lava.</summary>
        public float3 At(float2 p)
        {
            float r = math.distance(p, Middle), free = math.smoothstep(150, 850, r), far = math.smoothstep(1000, 5200, r); float2 o = p + seed * 911;
            float h = (Fbm(o / 1700, 5) * 95 + 42) * free + relief * (Ridged(o / 4300, 6) * 1250 - 330) * far + relief * Fbm(o / 330, 4) * 34 * math.smoothstep(160, 620, r) + Fbm(o / 46, 3) * 2.2f * math.smoothstep(105, 210, r);
            if (craters > 0) h += craters * (Crater(p, 2600) * math.smoothstep(700, 2400, r) + Crater(p + 777, 620) * math.smoothstep(260, 700, r) + Crater(p - 311, 150) * math.smoothstep(150, 260, r));
            float melt = 0;
            if (lava > 0) h -= 85 * math.exp(-math.lengthsq((p - Lake) / new float2(430, 560)));
            if (volcanoes)
                for (int i = 0; i < 3; i++)
                {
                    float4 c = i == 0 ? new float4(5200, -1500, 1500, 1500) : i == 1 ? new float4(8800, 4300, 2300, 2300) : new float4(-5200, -6200, 1900, 2000); float2 d = p - c.xy; float q = math.length(d); if (q > c.w * 4) continue;
                    float a = math.atan2(d.y, d.x), rough = 1 + 0.10f * noise.snoise(new float2(a * 3.1f, q / 900 + i)) + 0.05f * noise.snoise(new float2(a * 9, q / 300)); float rim = c.w * 0.16f, cone = c.z * math.exp(-math.max(q - rim, 0) / (c.w * 0.72f)) * rough; if (q < rim) { float k = q / rim; cone = c.z * (0.86f + 0.14f * k * k * k); }
                    cone *= math.smoothstep(1200, 4200, r); h = math.max(h, cone + h * 0.25f); // the plain at the pad stays a plain
                    if (lava <= 0 || q < rim) continue;
                    h -= 5 * Stream(q, a, i, c.w);
                }
            float shore = 0;
            if (lava > 0) { float sunk = LavaLevel - h - 260 * math.smoothstep(5500, 9500, r); shore = math.saturate(0.5f + sunk / 60); }
            if (lava > 0 && h < LavaLevel) { melt = math.max(melt, math.saturate((LavaLevel - h) / 14)); h = LavaLevel; }
            // The rim of the patch sinks to the planet's nominal surface, where the painted globe takes over.
            return new float3(math.lerp(h, -above - StationModels.GroundY, math.smoothstep(11500, 15600, r)), melt * lava, shore);
        }

        /// <summary>Lava streams run down from the notches of the rim and thin out on the way. 0: rock, 1: middle of a stream.</summary>
        static float Stream(float q, float a, int i, float w)
        {
            if (q > w * 2.2f) return 0; float bend = a + 0.24f * noise.snoise(new float2(q / 800, i * 5)), lane = math.abs(math.frac(bend / (2 * math.PI) * 5 + i * 0.31f) - 0.5f) / 5 * 2 * math.PI * q, width = math.lerp(46, 16, math.saturate(q / (w * 2.2f))); return math.saturate(1 - lane / width);
        }

        /// <summary>Lava on the volcanoes. A texture, because the ground mesh is far too coarse out there.</summary>
        public static float Melt(float2 p)
        {
            float m = 0;
            for (int i = 0; i < 3; i++) { float4 c = i == 0 ? new float4(5200, -1500, 1500, 1500) : i == 1 ? new float4(8800, 4300, 2300, 2300) : new float4(-5200, -6200, 1900, 2000); float2 d = p - c.xy; float q = math.length(d), rim = c.w * 0.16f; m = math.max(m, q < rim ? 0.7f * math.smoothstep(0.86f, 0.74f, q / rim) : Stream(q, math.atan2(d.y, d.x), i, c.w) * 0.8f * math.smoothstep(rim, rim * 1.25f, q)); }
            return m;
        }

        /// <summary>Settlement space position of a ground point.</summary>
        public float3 Point(float2 p, float h) { double3 d = math.normalize(new double3(p.x, radius, p.y)); return (float3)(d * (radius + StationModels.GroundY + h) - new double3(0, radius, 0)); }

        /// <summary>Metres between a settlement-space position and the ground below it.</summary>
        public float Clearance(float3 local)
        {
            double3 v = new double3(local) + new double3(0, radius, 0); double len = math.length(v); if (v.y < radius * 0.2) return 1e6f; float2 p = (float2)(v.xz / v.y * radius); return (float)(len - radius - StationModels.GroundY) - At(p).x;
        }
    }

    /// <summary>Shows a <see cref="SurfaceShape"/>: nested grids, fine at the pad and coarse at the horizon, plus boulders.</summary>
    public sealed class SurfacePatch : MonoBehaviour
    {
        const int Half = 64, Levels = 7; const float Cell0 = 4;
        public SurfaceShape shape; public Material material; public int Triangles { get; private set; } Transform rocks;

        public void Build(EnvironmentProfile e, SettlementDefinition s, GameAssets assets)
        {
            for (int i = transform.childCount - 1; i >= 0; i--) Destroy(transform.GetChild(i).gameObject); foreach (var m in meshes) Destroy(m); meshes.Clear();
            var t = e.terrain; shape = SurfaceShape.From(t, s.body, s.heightKm); if (!material) material = new Material(assets.terrain) { name = "Ground" };
            material.SetColor("_Low", t.low); material.SetColor("_High", t.high); material.SetColor("_Accent", t.accent); material.SetVector("_P", new Vector4(t.lava, t.frost, t.smoothness, 1)); Triangles = 0;
            for (int l = 0; l < Levels; l++) Level(l); Streams(t.volcanoes && t.lava > 0); Scatter(t);
        }

        readonly System.Collections.Generic.List<Mesh> meshes = new System.Collections.Generic.List<Mesh>();
        void Level(int l)
        {
            int n = Half * 2 + 1; float cell = Cell0 * (1 << l); var pos = new NativeArray<float3>(n * n, Allocator.TempJob); var nor = new NativeArray<float3>(n * n, Allocator.TempJob); var col = new NativeArray<float4>(n * n, Allocator.TempJob);
            new VertexJob { shape = shape, n = n, cell = cell, last = l == Levels - 1, pos = pos, nor = nor, col = col }.Schedule(n * n, 64).Complete();
            var tri = new System.Collections.Generic.List<int>(n * n * 6);
            for (int y = 0; y < n - 1; y++) for (int x = 0; x < n - 1; x++)
                {
                    if (l > 0 && x >= Half / 2 && x < Half * 3 / 2 && y >= Half / 2 && y < Half * 3 / 2) continue; int i = y * n + x; // the hole is filled by the finer level
                    if (((x ^ y) & 1) == 0) { tri.Add(i); tri.Add(i + n); tri.Add(i + n + 1); tri.Add(i); tri.Add(i + n + 1); tri.Add(i + 1); } else { tri.Add(i); tri.Add(i + n); tri.Add(i + 1); tri.Add(i + 1); tri.Add(i + n); tri.Add(i + n + 1); }
                }
            var m = new Mesh { name = "Ground " + l, indexFormat = IndexFormat.UInt32 }; m.SetVertices(pos); m.SetNormals(nor); m.SetColors(col); m.SetTriangles(tri, 0); m.RecalculateBounds(); m.UploadMeshData(true); meshes.Add(m); Triangles += tri.Count / 3; pos.Dispose(); nor.Dispose(); col.Dispose();
            var go = new GameObject(m.name); go.transform.SetParent(transform, false); go.AddComponent<MeshFilter>().sharedMesh = m; var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = material; r.shadowCastingMode = ShadowCastingMode.Off; r.lightProbeUsage = LightProbeUsage.Off; r.reflectionProbeUsage = ReflectionProbeUsage.Off;
        }

        Texture2D streams;
        void Streams(bool on)
        {
            if (streams) Destroy(streams); streams = null; material.SetTexture("_Streams", Texture2D.blackTexture); if (!on) return;
            const int n = 2048; const float size = 28000; streams = new Texture2D(n, n, TextureFormat.R8, true, true) { name = "Lava streams", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear, anisoLevel = 4 };
            var data = new NativeArray<byte>(n * n, Allocator.TempJob); new StreamJob { n = n, cell = size / n, data = data }.Schedule(n * n, 4096).Complete(); streams.SetPixelData(data, 0); data.Dispose(); streams.Apply(true, true);
            material.SetTexture("_Streams", streams); material.SetVector("_StreamMap", new Vector4(0, 0, 1 / size, 0));
        }

        [BurstCompile(FloatMode = FloatMode.Fast)]
        struct StreamJob : IJobParallelFor { public int n; public float cell; [WriteOnly] public NativeArray<byte> data; public void Execute(int i) => data[i] = (byte)(SurfaceShape.Melt((new float2(i % n, i / n) + 0.5f - n * 0.5f) * cell) * 255); }

        [BurstCompile]
        struct VertexJob : IJobParallelFor
        {
            [ReadOnly] public SurfaceShape shape; public int n; public float cell; public bool last; [WriteOnly] public NativeArray<float3> pos, nor; [WriteOnly] public NativeArray<float4> col;
            float2 Place(int x, int y) => math.round(SurfaceShape.Middle / 512) * 512 + new float2(x - Half, y - Half) * cell;
            public void Execute(int i)
            {
                int x = i % n, y = i / n; float2 p = Place(x, y); float3 h = shape.At(p);
                // On the outer edge every second vertex sits on the coarser neighbour's line, so no gap opens.
                if (!last && (x == 0 || x == n - 1) && (y & 1) == 1) h = (shape.At(Place(x, y - 1)) + shape.At(Place(x, y + 1))) * 0.5f; else if (!last && (y == 0 || y == n - 1) && (x & 1) == 1) h = (shape.At(Place(x - 1, y)) + shape.At(Place(x + 1, y))) * 0.5f;
                float e = math.max(cell, 3); float dx = shape.At(p + new float2(e, 0)).x - shape.At(p - new float2(e, 0)).x, dz = shape.At(p + new float2(0, e)).x - shape.At(p - new float2(0, e)).x;
                float3 nn = math.normalize(new float3(-dx, 2 * e, -dz)); pos[i] = shape.Point(p, h.x); nor[i] = math.normalize(nn + new float3(p.x, 0, p.y) / (float)shape.radius);
                col[i] = new float4(h.z, 1 - nn.y, 1 - math.smoothstep(14200, 15900, math.distance(p, SurfaceShape.Middle)), math.saturate((h.x + 60) / 1100));
            }
        }

        void Scatter(TerrainLook t)
        {
            var rnd = new Unity.Mathematics.Random((uint)(t.seed * 7) + 91); rocks = new GameObject("Boulders").transform; rocks.SetParent(transform, false); if (ModelLibrary.Model("rock_0") == null) return;
            var m = new Material(ModelLibrary.LitMaterial(0.036f)) { name = "Boulder" }; m.SetFloat("_VoxelLook", 0.3f); m.SetFloat("_PatternScale", 0.35f); m.SetColor("_Tint", t.rockTint * 1.5f);
            for (int i = 0; i < 190; i++)
            {
                float a = rnd.NextFloat(math.PI * 2), d = 118 + 820 * math.pow(rnd.NextFloat(), 1.7f), size = 0.5f * math.pow(1 - rnd.NextFloat() * 0.97f, -0.85f); var p = SurfaceShape.Middle + new float2(math.cos(a), math.sin(a)) * (d + size); var h = shape.At(p); if (h.y > 0.01f) continue;
                var g = ModelLibrary.Spawn("rock_" + rnd.NextInt(AsteroidField.Variants), rocks, m); g.transform.localPosition = shape.Point(p, h.x + size * 0.15f); g.transform.localRotation = rnd.NextQuaternionRotation(); g.transform.localScale = Vector3.one * math.min(size, 9);
            }
        }

        void OnDestroy() { foreach (var m in meshes) Destroy(m); if (streams) Destroy(streams); if (material) Destroy(material); }
    }
}
