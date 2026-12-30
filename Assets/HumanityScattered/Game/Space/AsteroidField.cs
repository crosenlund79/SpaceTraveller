using System.Collections.Generic;
using HumanityScattered.Data;
using HumanityScattered.Models;
using HumanityScattered.Voxels;
using Unity.Burst;
using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;
using Unity.Jobs;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Rendering;
using Random = Unity.Mathematics.Random;

namespace HumanityScattered.Space
{
    /// <summary>
    /// Endless, deterministic local asteroid field. Space is divided into cells; each cell's rocks follow from its
    /// coordinates alone, so nothing is stored and every place looks the same when you return. Drawn with GPU instancing.
    /// </summary>
    public sealed class AsteroidField : MonoBehaviour
    {
        public const float CellSize = 1500, ViewDistance = 9500, FadeStart = 7000;
        public const int Variants = 8, Lods = 4;
        static readonly int[] Capacity = { 400, 1200, 3000, 6000 }; // instances per variant and level
        static int Start(int variant, int lod) { int per = 0, at = 0; for (int i = 0; i < Lods; i++) { if (i < lod) at += Capacity[i]; per += Capacity[i]; } return variant * per + at; }

        public struct Rock { public double3 position; /* as it is now, 0: mined away */ public float radius; public float3 axis; public float spin, phase; public int variant; /* as it was before anybody cut it */ public float full; /* the same rock always has the same number */ public ulong id; }

        public struct Hit { public bool any; public float distance; public Vector3 point, normal; public Rock rock; public int index; }

        BeltDefinition belt; double3 safeCenter; double3[] rich = new double3[0]; float safeRadius; /* places without rocks: centre in metres, radius */ double4[] clear = new double4[0];
        /// <summary>What has been taken from rocks, by number. The saved game keeps the same list.</summary>
        public readonly Dictionary<ulong, float> taken = new Dictionary<ulong, float>();
        /// <summary>Rocks cut since the game was last saved.</summary>
        public readonly HashSet<ulong> touched = new HashSet<ulong>();
        NativeArray<Rock> rocks; int count; int3 lastCell = int.MinValue;
        NativeArray<Matrix4x4> instances; NativeArray<int> counts, starts, capacity; Material material;
        readonly List<(MeshCollider col, int rock)> colliders = new List<(MeshCollider, int)>();
        float time; public float viewScale = 1; public bool Suppressed;
        public int Count => count; public int Drawn { get; private set; }

        static readonly string[] Ids = { "rock_0", "rock_1", "rock_2", "rock_3", "rock_4", "rock_5", "rock_6", "rock_7" };

        public static void RegisterModels()
        {
            for (int i = 0; i < Variants; i++) { int v = i; ModelLibrary.Register(Ids[i], new ModelLibrary.Entry { make = () => Recipe(v), cell = 0.036f, lods = Lods }); }
        }

        public static string ModelId(int variant) => Ids[variant];

        static VoxelRecipe Recipe(int v)
        {
            var r = new VoxelRecipe(Ids[v]); var rnd = new Random((uint)(v * 7919 + 13));
            float3 e = rnd.NextFloat3(-180, 180);
            switch (v)
            {
                case 0: r.RockBody(Mat.Rock, 0, new float3(0.9f, 0.7f, 0.65f), new float4(1, 1, 1, 0.6f), e); break;                       // potato
                case 1: r.RockBody(Mat.Rock, new float3(-0.36f, 0, 0), new float3(0.55f, 0.5f, 0.48f), new float4(2, 1, 1, 0.3f), e);        // contact binary
                        r.RockBody(Mat.RockDark, new float3(0.42f, 0.06f, 0), new float3(0.42f, 0.40f, 0.38f), new float4(3, 1, 0.8f, 0.3f), e); break;
                case 2: r.RockBody(Mat.RockDark, 0, new float3(0.95f, 0.42f, 0.5f), new float4(4, 1.6f, 0.4f, 1.6f), 0); break;              // shard
                case 3: r.RockBody(Mat.Rock, 0, new float3(0.82f, 0.72f, 0.82f), new float4(5, 0.7f, 0.5f, 0.2f), 0);                        // spinning top
                        r.Loft(Mat.Rock, -0.05f, new float4(0.5f, 0.5f, 0, 0), 0.2f, 0.05f, new float4(0.5f, 0.5f, 0, 0), 0.2f); break;
                case 4: r.RockBody(Mat.RockDark, 0, new float3(0.8f, 0.78f, 0.74f), new float4(6, 0.9f, 2.0f, 0.2f), e); break;              // heavily cratered
                case 5: r.RockBody(Mat.Ice, 0, new float3(0.85f, 0.62f, 0.6f), new float4(7, 1.4f, 0.4f, 1.3f), e); break;                   // dirty ice
                case 6: r.RockBody(Mat.RockDark, 0, new float3(0.78f, 0.7f, 0.66f), new float4(8, 1.2f, 0.7f, 1.0f), e); break;              // ore bearing
                default: r.RockBody(Mat.Rock, 0, new float3(0.95f, 0.5f, 0.78f), new float4(9, 1.1f, 1.2f, 0.9f), e); break;                 // slab
            }
            Mat patch = v == 6 ? Mat.Ore : v == 5 ? Mat.RockDark : v % 2 == 0 ? Mat.RockDark : Mat.Rock;
            for (int i = 0; i < (v == 6 ? 9 : 5); i++)
            {
                float3 d = rnd.NextFloat3Direction();
                r.Ball(patch, d * rnd.NextFloat(0.6f, 0.85f), rnd.NextFloat3(0.08f, 0.34f), OpMode.Paint);
            }
            return r;
        }

        public void Init(BeltDefinition b, GameAssets a, double3 clearCenter, float clearRadius, double3[] richFields = null, double4[] clearings = null)
        {
            belt = b; rich = richFields ?? rich; clear = clearings ?? clear; safeCenter = clearCenter; safeRadius = clearRadius;
            material = new Material(a.asteroid) { enableInstancing = true }; material.SetFloat("_VoxelSize", 0.036f);
            rocks = new NativeArray<Rock>(24000, Allocator.Persistent);
            instances = new NativeArray<Matrix4x4>(Start(Variants, 0), Allocator.Persistent);
            counts = new NativeArray<int>(Variants * Lods, Allocator.Persistent); starts = new NativeArray<int>(counts.Length, Allocator.Persistent); capacity = new NativeArray<int>(counts.Length, Allocator.Persistent);
            for (int i = 0; i < counts.Length; i++) { starts[i] = Start(i / Lods, i % Lods); capacity[i] = Capacity[i % Lods]; }
            for (int i = 0; i < 14; i++)
            {
                var go = new GameObject("Rock collider"); go.transform.SetParent(transform, false);
                var c = go.AddComponent<MeshCollider>(); c.enabled = false; colliders.Add((c, -1));
            }
        }

        void OnDestroy()
        {
            if (rocks.IsCreated) rocks.Dispose(); if (counts.IsCreated) { counts.Dispose(); starts.Dispose(); capacity.Dispose(); instances.Dispose(); }
        }

        public float InBelt(double3 world)
        {
            if (belt.orbitKm <= 0) return 0; double r = math.length(world.xz) / 1000;
            return (float)math.saturate(1.2 - math.max(math.abs(r - belt.orbitKm) / belt.halfWidthKm, math.abs(world.y) / 1000 / belt.halfHeightKm) * 0.6);
        }

        public void Tick(Camera cam, float dt, double3 shipWorld, float speed)
        {
            time += dt;
            // At cruise speed cells would stream past faster than they can matter.
            float target = Suppressed || speed > 4000 ? 0 : 1;
            viewScale = Mathf.MoveTowards(viewScale, target, dt * 0.7f);
            double3 camWorld = WorldSpace.ToWorld(cam.transform.position);
            int3 cell = (int3)math.floor(camWorld / CellSize);
            if (viewScale > 0 && math.any(cell != lastCell)) { lastCell = cell; Populate(cell); }
            if (viewScale <= 0) { Drawn = 0; if (target == 0) lastCell = int.MinValue; DisableColliders(); return; }

            var planes = GeometryUtility.CalculateFrustumPlanes(cam);
            var np = new NativeArray<float4>(6, Allocator.TempJob);
            for (int i = 0; i < 6; i++) np[i] = new float4(planes[i].normal, planes[i].distance);
            new CullJob
            {
                rocks = rocks, count = count, origin = WorldSpace.Origin, cam = cam.transform.position, planes = np, time = time, counts = counts, viewScale = viewScale,
                pixel = 1f / (cam.pixelHeight / (2 * Mathf.Tan(cam.fieldOfView * Mathf.Deg2Rad / 2))),
                instances = instances, starts = starts, capacity = capacity, bias = Mathf.Sqrt(QualitySettings.lodBias)
            }.Run();
            np.Dispose();
            Drawn = 0;
            var rp = new RenderParams(material) { worldBounds = new Bounds(cam.transform.position, Vector3.one * 2 * ViewDistance), receiveShadows = true };
            for (int v = 0; v < Variants; v++)
                for (int l = 0; l < Lods; l++)
                {
                    int i = v * Lods + l, n = counts[i];
                    if (n == 0) continue;
                    Drawn += n;
                    rp.shadowCastingMode = l == 0 ? ShadowCastingMode.On : ShadowCastingMode.Off;
                    foreach (var mesh in ModelLibrary.Model(Ids[v], l).chunks)
                        for (int s = 0; s < n; s += 450) Graphics.RenderMeshInstanced(rp, mesh, 0, instances, Mathf.Min(450, n - s), starts[i] + s);
                }
            UpdateColliders(shipWorld);
        }

        // ------------------------------------------------------------------ single rocks
        /// <summary>Radius, in metres, under which an emptied rock falls apart instead of staying behind as a husk.</summary>
        public const float Crumbles = 18;
        /// <summary>Rocks near a mapped field are richer. Kilometres.</summary>
        public const float FieldReach = 14;
        public Rock this[int i] => rocks[i];
        /// <summary>Index of a rock that is loaded now, or -1. Indices change when the ship crosses into another cell.</summary>
        public int Find(ulong id) { for (int i = 0; i < count; i++) if (rocks[i].id == id) return i; return -1; }
        public int RockOf(Collider c) { foreach (var (col, rock) in colliders) if (col == c) return rock; return -1; }
        public Quaternion RotationOf(in Rock r) => CullJob.Rotation(r, time);
        /// <summary>How much richer than the rest of the belt this place is, 0..0.3.</summary>
        public float Richness(double3 at) { float best = 0; foreach (var f in rich) best = math.max(best, 0.3f * (float)math.saturate(1.4 - math.distance(at, f) / (FieldReach * 1000))); return best; }
        public HumanityScattered.Economy.RockContent Content(in Rock r) => HumanityScattered.Economy.Minerals.Of(r.id, r.variant, r.full, Richness(r.position));
        public float Taken(ulong id) => taken.TryGetValue(id, out float t) ? t : 0;

        /// <summary>Cuts material out of a rock: it shrinks, and in the end a small one is gone. Returns what really came out.</summary>
        public float Cut(int index, float units)
        {
            var r = rocks[index]; var c = Content(r); float before = Taken(r.id), now = math.min(c.units, before + units); if (now <= before) return 0; taken[r.id] = now; touched.Add(r.id); rocks[index] = Worn(r, c, now); return now - before;
        }
        /// <summary>Draws loose fragments with the rocks' own meshes.</summary>
        public void DrawChips(Matrix4x4[] at, int n, Camera cam) { foreach (var mesh in ModelLibrary.Model(Ids[0], 3).chunks) Graphics.RenderMeshInstanced(new RenderParams(material) { worldBounds = new Bounds(cam.transform.position, Vector3.one * 4000), receiveShadows = false }, mesh, 0, at, n); }
        static Rock Worn(Rock r, in HumanityScattered.Economy.RockContent c, float taken) { r.radius = taken >= c.units - 0.001f && r.full < Crumbles ? 0 : r.full * HumanityScattered.Economy.Minerals.Scale(taken, c.units); return r; }
        public void Restore() { taken.Clear(); lastCell = int.MinValue; }

        /// <summary>Loads the rocks around a place immediately.</summary>
        public void Prime(double3 world) { lastCell = (int3)math.floor(world / CellSize); Populate(lastCell); }

        /// <summary>Distance from a point to the nearest loaded rock surface.</summary>
        public float Clearance(double3 world)
        {
            double best = 1e6; for (int i = 0; i < count; i++) if (rocks[i].radius > 0) best = math.min(best, math.length(rocks[i].position - world) - rocks[i].radius * 1.4f); return (float)best;
        }

        void DisableColliders() { for (int i = 0; i < colliders.Count; i++) if (colliders[i].rock >= 0) { colliders[i].col.enabled = false; colliders[i] = (colliders[i].col, -1); } }

        void Populate(int3 center)
        {
            var c = new NativeArray<int>(1, Allocator.TempJob);
            new PopulateJob { mixture = belt.mixture, rocks = rocks, center = center, orbit = belt.orbitKm * 1000, halfW = belt.halfWidthKm * 1000, halfH = belt.halfHeightKm * 1000, seed = belt.seed, safe = safeCenter, safeRadius = safeRadius, count = c }.Run();
            count = c[0]; c.Dispose(); foreach (var p in clear) for (int i = 0; i < count; i++) if (math.distance(rocks[i].position, p.xyz) < p.w + rocks[i].radius) { var gone = rocks[i]; gone.radius = 0; rocks[i] = gone; } if (taken.Count > 0) for (int i = 0; i < count; i++) if (rocks[i].radius > 0 && taken.TryGetValue(rocks[i].id, out float t)) rocks[i] = Worn(rocks[i], Content(rocks[i]), t);
            DisableColliders();
        }

        readonly List<(float d, int i)> near = new List<(float, int)>();
        void UpdateColliders(double3 ship)
        {
            near.Clear();
            for (int i = 0; i < count; i++)
            {
                var r = rocks[i]; double3 dd = r.position - ship;
                if (r.radius <= 0 || math.abs(dd.x) > 700 || math.abs(dd.y) > 700 || math.abs(dd.z) > 700) continue;
                float gap = (float)math.length(dd) - r.radius * 1.4f;
                if (gap < 160) near.Add((gap, i));
            }
            near.Sort((a, b) => a.d.CompareTo(b.d));
            NearestGap = near.Count > 0 ? near[0].d : 1e6f;
            int use = Mathf.Min(near.Count, colliders.Count);
            for (int i = 0; i < colliders.Count; i++) // release colliders whose rock is no longer near
            {
                if (colliders[i].rock < 0) continue; bool keep = false;
                for (int k = 0; k < use; k++) if (near[k].i == colliders[i].rock) keep = true;
                if (!keep) { colliders[i].col.enabled = false; colliders[i] = (colliders[i].col, -1); }
            }
            for (int k = 0; k < use; k++)
            {
                int slot = -1;
                for (int i = 0; i < colliders.Count; i++) if (colliders[i].rock == near[k].i) slot = i;
                if (slot < 0) for (int i = 0; i < colliders.Count && slot < 0; i++) if (colliders[i].rock < 0) slot = i;
                if (slot < 0) break;
                var (col, id) = colliders[slot]; var r = rocks[near[k].i];
                var t = col.transform; t.position = WorldSpace.ToLocal(r.position); t.rotation = CullJob.Rotation(r, time);
                if (Mathf.Abs(t.localScale.x - r.radius) > r.radius * 0.004f) t.localScale = Vector3.one * r.radius;
                if (id == near[k].i) continue;
                col.sharedMesh = ModelLibrary.Model(Ids[r.variant], 1).chunks[0]; col.enabled = true;
                colliders[slot] = (col, near[k].i);
            }
        }

        /// <summary>Distance from the ship to the nearest rock surface, roughly. Large when none is near.</summary>
        public float NearestGap { get; private set; } = 1e6f;

        /// <summary>Approximate ray test against every loaded rock, for weapons that reach beyond the physics colliders.</summary>
        public Hit Raycast(Vector3 from, Vector3 dir, float max)
        {
            var h = new Hit { distance = max }; double3 o = WorldSpace.ToWorld(from); float3 d = dir;
            for (int i = 0; i < count; i++)
            {
                var r = rocks[i]; float3 c = (float3)(r.position - o); float t = math.dot(c, d);
                if (r.radius <= 0 || t < 0 || t - r.radius > h.distance) continue;
                float rr = r.radius * 0.74f; float q = math.lengthsq(c) - t * t;
                if (q > rr * rr) continue;
                float e = t - math.sqrt(rr * rr - q);
                if (e < h.distance && e > 0) { h.any = true; h.distance = e; h.point = from + dir * e; h.normal = (Vector3)math.normalize(d * e - c); h.rock = r; h.index = i; }
            }
            return h;
        }

        /// <summary>All rocks of one cell. Pure function of the cell coordinates and seed.</summary>
        public static int CellRocks(int3 cell, int seed, double orbit, double halfW, double halfH, double3 safe, float safeRadius, NativeArray<Rock> output, int at, BeltMixture mixture = default)
        {
            if (orbit <= 0) return at; // a system without a belt
            double3 center = ((double3)cell + 0.5) * CellSize;
            double radial = math.abs(math.length(center.xz) - orbit) / halfW, vertical = math.abs(center.y) / halfH;
            double density = math.saturate(1.25 - radial) * math.saturate(1.25 - vertical);
            if (density <= 0) return at;
            var rnd = new Random(math.hash(new int4(cell, seed)) | 1);
            // Clumps and voids, so the belt has structure instead of an even haze of rocks.
            float clump = noise.snoise((float3)cell * 0.23f) * 0.5f + 0.5f;
            int n = (int)(density * (2 + 15 * clump * clump) + rnd.NextFloat());
            for (int i = 0; i < n && at < output.Length; i++)
            {
                float u = rnd.NextFloat(); float size = 7 * math.pow(1 - u * 0.985f, -0.95f); // many small, few giants
                var r = new Rock
                {
                    position = ((double3)cell + (double3)rnd.NextFloat3()) * CellSize, radius = math.min(size, 330), axis = rnd.NextFloat3Direction(),
                    spin = rnd.NextFloat(-1, 1) * 0.9f / math.sqrt(size), phase = rnd.NextFloat(6.283f), variant = rnd.NextInt(Variants)
                };
                r.full = r.radius; r.id = (ulong)math.hash(new int4(cell, i)) << 32 | math.hash(new int4(cell.zyx, i * 31 + seed));
                r.variant = Economy.Minerals.Shape(r.variant, (uint)r.id, mixture);
                if (math.length(r.position - safe) < safeRadius + r.radius * 1.5f) continue;
                output[at++] = r;
            }
            return at;
        }

        [BurstCompile]
        struct PopulateJob : IJob
        {
            public BeltMixture mixture; public NativeArray<Rock> rocks; public int3 center; public double orbit, halfW, halfH; public int seed; public double3 safe; public float safeRadius; public NativeArray<int> count;
            public void Execute()
            {
                int r = (int)math.ceil(ViewDistance / CellSize), n = 0;
                for (int z = -r; z <= r; z++) for (int y = -r; y <= r; y++) for (int x = -r; x <= r; x++)
                    if (x * x + y * y + z * z <= (r + 1) * (r + 1)) n = CellRocks(center + new int3(x, y, z), seed, orbit, halfW, halfH, safe, safeRadius, rocks, n, mixture);
                count[0] = n;
            }
        }

        [BurstCompile(FloatMode = FloatMode.Fast)]
        struct CullJob : IJob
        {
            [ReadOnly] public NativeArray<Rock> rocks; public int count; public double3 origin; public float3 cam; [ReadOnly] public NativeArray<float4> planes; public float time, pixel, viewScale;
            public NativeArray<int> counts;
            [NativeDisableContainerSafetyRestriction] public NativeArray<Matrix4x4> instances; [ReadOnly] public NativeArray<int> starts, capacity; public float bias;

            public static quaternion Rotation(in Rock r, float time) => quaternion.AxisAngle(r.axis, r.phase + r.spin * time);

            public void Execute()
            {
                for (int i = 0; i < counts.Length; i++) counts[i] = 0;
                for (int i = 0; i < count; i++)
                {
                    Rock r = rocks[i]; float3 p = (float3)(r.position - origin); float d = math.distance(p, cam);
                    float s = r.radius * viewScale * math.saturate((ViewDistance - d) / (ViewDistance - FadeStart));
                    float px = s / math.max(d * pixel, 1e-6f); // projected radius in pixels
                    if (px < 0.55f) continue;
                    bool outside = false; float bound = s * 1.45f;
                    for (int k = 0; k < 6; k++) if (math.dot(planes[k].xyz, p) + planes[k].w < -bound) { outside = true; break; }
                    // Rocks just outside the view may still throw shadows into it.
                    if (outside && d - bound > 250) continue;
                    float q = px * bias; int lod = q > 150 ? 0 : q > 40 ? 1 : q > 10 ? 2 : 3, b = r.variant * Lods + lod, n = counts[b];
                    if (n >= capacity[b]) continue;
                    instances[starts[b] + n] = float4x4.TRS(p, Rotation(r, time), s); counts[b] = n + 1;
                }
            }
        }
    }
}
