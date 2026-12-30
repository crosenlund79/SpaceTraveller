using System;
using System.Collections.Generic;
using HumanityScattered.Data;
using HumanityScattered.Voxels;
using Unity.Mathematics;
using UnityEngine;
using static Unity.Mathematics.math;

namespace HumanityScattered.Models
{
    /// <summary>What makes one settlement look different from the next: materials, lamps and window type of the shared kit.</summary>
    public sealed class KitStyle
    {
        public enum WindowKind { Panorama, Slits, Portholes }
        public Mat shell, shellDark, accent, wall, trim, floor, aisle, ceiling, counter, top, strip; public string lamp, task; public float power = 1; public WindowKind window;
        /// <summary>Extra thickness of the outer shell in metres. Hot and cold sites wear armour or insulation.</summary>
        public float armour; public Mat armourMat; public bool pipes, frost, cells, plants, skylight; public float litShare = 1;

        static readonly Dictionary<string, KitStyle> All = new Dictionary<string, KitStyle>
        {
            // Orbital mining outpost: worn paint, orange bands, amber lamps
            ["industrial"] = new KitStyle { shell = Mat.StationPaint, shellDark = Mat.StationDark, accent = Mat.StationAccent, wall = Mat.StationPaint, trim = Mat.CabinTrim, floor = Mat.CabinFloor, aisle = Mat.Grating, ceiling = Mat.StationDark, counter = Mat.StationAccent, top = Mat.BareMetal, strip = Mat.GlowWarm, lamp = "#FFC890", task = "#FFD9A8", power = 1.0f, window = KitStyle.WindowKind.Panorama, pipes = true, skylight = true },
            // Hot world: ceramic armour, foil insulation, narrow deep viewports, coolant everywhere
            ["thermal"] = new KitStyle { shell = Mat.Ceramic, shellDark = Mat.StationDark, accent = Mat.Copper, wall = Mat.Ceramic, trim = Mat.DarkMetal, floor = Mat.DarkMetal, aisle = Mat.Grating, ceiling = Mat.Insulation, counter = Mat.Rust, top = Mat.DarkMetal, strip = Mat.GlowAmber, lamp = "#FFAE6A", task = "#FFE0B8", power = 0.8f, window = KitStyle.WindowKind.Slits, armour = 0.6f, armourMat = Mat.Insulation, pipes = true },
            // Energy depot: clean, cool, cells glowing in the walls
            ["depot"] = new KitStyle { shell = Mat.HullPaint, shellDark = Mat.HullDark, accent = Mat.PaintBlue, wall = Mat.White, trim = Mat.HullDark, floor = Mat.StationDark, aisle = Mat.PaintBlue, ceiling = Mat.HullPaint, counter = Mat.PaintBlue, top = Mat.White, strip = Mat.CellGlow, lamp = "#D6E8FF", task = "#E8F2FF", power = 0.9f, window = KitStyle.WindowKind.Panorama, cells = true, skylight = true },
            // Remote and short of power: half the lamps dark, insulation, frost in the corners
            ["remote"] = new KitStyle { shell = Mat.StationDark, shellDark = Mat.HullDark, accent = Mat.PaintGreen, wall = Mat.PaintGreen, trim = Mat.DarkMetal, floor = Mat.CabinFloor, aisle = Mat.Rubber, ceiling = Mat.StationDark, counter = Mat.Laminate, top = Mat.Laminate, strip = Mat.GlowWarm, lamp = "#A9C4E6", task = "#FFB26B", power = 0.62f, window = KitStyle.WindowKind.Panorama, armour = 0.3f, armourMat = Mat.ClothGrey, frost = true, pipes = true, litShare = 0.5f },
            // Spare styles for the frozen, barren and temperate profiles
            ["frozen"] = new KitStyle { shell = Mat.PaintBlue, shellDark = Mat.HullDark, accent = Mat.HullAccent, wall = Mat.CabinPanel, trim = Mat.CabinTrim, floor = Mat.CabinFloor, aisle = Mat.Rubber, ceiling = Mat.CabinPanel, counter = Mat.Laminate, top = Mat.Laminate, strip = Mat.GlowWarm, lamp = "#FFD2A0", task = "#FFD9A8", power = 0.95f, window = KitStyle.WindowKind.Portholes, armour = 0.45f, armourMat = Mat.ClothGrey, frost = true, pipes = true },
            ["barren"] = new KitStyle { shell = Mat.Concrete, shellDark = Mat.StationDark, accent = Mat.StationAccent, wall = Mat.Concrete, trim = Mat.DarkMetal, floor = Mat.Concrete, aisle = Mat.Grating, ceiling = Mat.StationDark, counter = Mat.StationAccent, top = Mat.BareMetal, strip = Mat.GlowWarm, lamp = "#FFE0B4", task = "#FFE6C4", power = 0.95f, window = KitStyle.WindowKind.Portholes, pipes = true },
            ["temperate"] = new KitStyle { shell = Mat.White, shellDark = Mat.CabinTrim, accent = Mat.PaintGreen, wall = Mat.CabinPanel, trim = Mat.Laminate, floor = Mat.Laminate, aisle = Mat.Paper, ceiling = Mat.White, counter = Mat.Laminate, top = Mat.White, strip = Mat.GlowWarm, lamp = "#FFF0DC", task = "#FFF0DC", power = 0.9f, window = KitStyle.WindowKind.Panorama, plants = true, skylight = true },
        };
        static KitStyle() { Regions(); }
        /// <summary>One style per port of the scattered worlds: other paint, other lamps, other windows, the same construction kit.</summary>
        static void Regions()
        {
            const WindowKind wide = WindowKind.Panorama, slit = WindowKind.Slits, round = WindowKind.Portholes;
            // Sol: a cutting yard under working lights, a customs post without a warm colour in it, and a barrack that has been painted over too often
            All["breaker"] = new KitStyle { shell = Mat.Rust, shellDark = Mat.DarkMetal, accent = Mat.Hazard, wall = Mat.BareMetal, trim = Mat.Rust, floor = Mat.DarkMetal, aisle = Mat.Grating, ceiling = Mat.StationDark, counter = Mat.Rust, top = Mat.BareMetal, strip = Mat.GlowAmber, lamp = "#FFB46C", task = "#FFE0B8", power = 0.85f, window = wide, pipes = true, litShare = 0.75f };
            All["cordon"] = new KitStyle { shell = Mat.HullDark, shellDark = Mat.DarkMetal, accent = Mat.ClothRed, wall = Mat.ClothGrey, trim = Mat.HullDark, floor = Mat.StationDark, aisle = Mat.Concrete, ceiling = Mat.HullDark, counter = Mat.HullDark, top = Mat.White, strip = Mat.GlowCool, lamp = "#CFE2FF", task = "#FFFFFF", power = 1.05f, window = wide, armour = 0.35f, armourMat = Mat.HullDark, skylight = true };
            All["barrack"] = new KitStyle { shell = Mat.StationPaint, shellDark = Mat.Rust, accent = Mat.PaintGreen, wall = Mat.Paper, trim = Mat.Rust, floor = Mat.Concrete, aisle = Mat.Rubber, ceiling = Mat.ClothGrey, counter = Mat.PaintGreen, top = Mat.Laminate, strip = Mat.GlowWarm, lamp = "#FFD9A0", task = "#FFE6C4", power = 0.72f, window = round, armour = 0.3f, armourMat = Mat.Concrete, pipes = true, litShare = 0.65f };
            // Alpha Centauri: money, and the yard that earns it
            All["exchange"] = new KitStyle { shell = Mat.White, shellDark = Mat.HullDark, accent = Mat.Copper, wall = Mat.CabinPanel, trim = Mat.Copper, floor = Mat.Laminate, aisle = Mat.ClothRed, ceiling = Mat.White, counter = Mat.Laminate, top = Mat.Copper, strip = Mat.GlowWarm, lamp = "#FFE6C8", task = "#FFF0DC", power = 1.1f, window = wide, plants = true, skylight = true };
            All["slipway"] = new KitStyle { shell = Mat.HullPaint, shellDark = Mat.StationDark, accent = Mat.HullAccent, wall = Mat.HullPaint, trim = Mat.StationDark, floor = Mat.Grating, aisle = Mat.HullAccent, ceiling = Mat.DarkMetal, counter = Mat.StationDark, top = Mat.HullAccent, strip = Mat.GlowCool, lamp = "#E4EEFF", task = "#FFFFFF", power = 1.05f, window = wide, pipes = true, skylight = true };
            // Lalande: ice and tin
            All["tally"] = new KitStyle { shell = Mat.PaintBlue, shellDark = Mat.StationDark, accent = Mat.White, wall = Mat.PaintBlue, trim = Mat.BareMetal, floor = Mat.CabinFloor, aisle = Mat.Grating, ceiling = Mat.White, counter = Mat.BareMetal, top = Mat.White, strip = Mat.GlowCool, lamp = "#BFD8FF", task = "#FFE0B0", power = 0.8f, window = round, frost = true, pipes = true, litShare = 0.8f };
            // Gliese 887: soot, and the clean floors where the machines are finished
            All["furnace"] = new KitStyle { shell = Mat.DarkMetal, shellDark = Mat.Rust, accent = Mat.Hazard, wall = Mat.StationDark, trim = Mat.Copper, floor = Mat.DarkMetal, aisle = Mat.Grating, ceiling = Mat.DarkMetal, counter = Mat.StationAccent, top = Mat.DarkMetal, strip = Mat.GlowAmber, lamp = "#FF9A50", task = "#FFD0A0", power = 0.9f, window = slit, armour = 0.4f, armourMat = Mat.Ceramic, pipes = true };
            All["assembly"] = new KitStyle { shell = Mat.StationAccent, shellDark = Mat.StationDark, accent = Mat.Hazard, wall = Mat.White, trim = Mat.StationAccent, floor = Mat.Concrete, aisle = Mat.Hazard, ceiling = Mat.BareMetal, counter = Mat.StationAccent, top = Mat.BareMetal, strip = Mat.GlowWarm, lamp = "#FFF2DC", task = "#FFFFFF", power = 1.05f, window = wide, pipes = true };
            // Gliese 1061, YZ Ceti, Teegarden's Star: a garden, a shelter, a stove
            All["garden"] = new KitStyle { shell = Mat.White, shellDark = Mat.PaintGreen, accent = Mat.PaintGreen, wall = Mat.White, trim = Mat.Laminate, floor = Mat.Laminate, aisle = Mat.PaintGreen, ceiling = Mat.CabinPanel, counter = Mat.Laminate, top = Mat.White, strip = Mat.GlowWarm, lamp = "#FFF4E2", task = "#FFF4E2", power = 1.0f, window = wide, plants = true, skylight = true };
            All["vault"] = new KitStyle { shell = Mat.Concrete, shellDark = Mat.RockDark, accent = Mat.Copper, wall = Mat.Concrete, trim = Mat.Foil, floor = Mat.StationDark, aisle = Mat.Rubber, ceiling = Mat.Foil, counter = Mat.Copper, top = Mat.Ceramic, strip = Mat.CellGlow, lamp = "#D8FFF0", task = "#FFE6C4", power = 0.85f, window = slit, armour = 0.6f, armourMat = Mat.Concrete, cells = true };
            All["lodge"] = new KitStyle { shell = Mat.StationAccent, shellDark = Mat.HullDark, accent = Mat.ClothRed, wall = Mat.Laminate, trim = Mat.Leather, floor = Mat.Laminate, aisle = Mat.ClothRed, ceiling = Mat.CabinPanel, counter = Mat.Laminate, top = Mat.Leather, strip = Mat.GlowWarm, lamp = "#FFC07A", task = "#FFD9A8", power = 0.9f, window = round, armour = 0.5f, armourMat = Mat.ClothGrey, frost = true, plants = true };
            // Wolf 1061 and Gliese 876
            All["claims"] = new KitStyle { shell = Mat.StationDark, shellDark = Mat.Rust, accent = Mat.PaintGreen, wall = Mat.Rust, trim = Mat.DarkMetal, floor = Mat.Grating, aisle = Mat.CabinFloor, ceiling = Mat.DarkMetal, counter = Mat.PaintGreen, top = Mat.BareMetal, strip = Mat.GlowWarm, lamp = "#FFB870", task = "#FFD9A8", power = 0.85f, window = slit, pipes = true, litShare = 0.7f };
            All["quay"] = new KitStyle { shell = Mat.BareMetal, shellDark = Mat.HullDark, accent = Mat.PaintBlue, wall = Mat.ClothGrey, trim = Mat.PaintBlue, floor = Mat.CabinFloor, aisle = Mat.Rubber, ceiling = Mat.HullDark, counter = Mat.PaintBlue, top = Mat.BareMetal, strip = Mat.GlowCool, lamp = "#A9C4E6", task = "#FFC890", power = 0.65f, window = round, armour = 0.3f, armourMat = Mat.ClothGrey, frost = true, pipes = true, litShare = 0.6f };
            All["mill"] = new KitStyle { shell = Mat.HullPaint, shellDark = Mat.PaintBlue, accent = Mat.StationAccent, wall = Mat.HullPaint, trim = Mat.Copper, floor = Mat.StationDark, aisle = Mat.StationAccent, ceiling = Mat.HullPaint, counter = Mat.PaintBlue, top = Mat.Copper, strip = Mat.GlowGreen, lamp = "#FFEAD0", task = "#FFF0DC", power = 0.95f, window = wide, pipes = true, skylight = true };
        }
        public static KitStyle Get(string id) => All.TryGetValue(id ?? "", out var s) ? s : throw new ArgumentException("Unknown kit style '" + id + "'");
        public static IEnumerable<string> Ids => All.Keys;
    }

    /// <summary>
    /// The modular settlement interior. Concourse space: the docking tunnel enters at the origin and runs along +Z, floor at
    /// y = 0, X across the aisle. A settlement is a list of bays per side; every bay, window, counter, lamp and shell piece
    /// comes from this one kit. As in the ships, rooms are carved from the solid shell, so inside and outside always agree.
    /// </summary>
    public static class ConcourseKit
    {
        public const float LockLength = 6, DoorZ = 6.2f, HallStart = 6.4f, BayLength = 4, Aisle = 2.5f, Back = 5.2f, NaveHeight = 3.9f, BayHeight = 2.9f, CounterFront = 2.62f, CounterBack = 3.2f, CounterHeight = 1.05f;
        public static float HallEnd(int bays) => HallStart + bays * BayLength;
        public static string ModelId(string site) => "hall_" + site;
        public static float BayCentre(int i) => HallStart + (i + 0.5f) * BayLength;
        public static int Bays(SettlementDefinition s) => Math.Max(s.left.Length, s.right.Length);

        public static void Register(SettlementDefinition s) => ModelLibrary.Register(ModelId(s.id), new ModelLibrary.Entry { make = () => Build("hall_" + s.id, KitStyle.Get(s.KitStyle), s.left, s.right, s.marketSeed), cell = 0.05f, lods = 3, ship = true });

        /// <summary>One side of the hall. Coordinates are given for the +X side and flipped when needed.</summary>
        readonly struct Side
        {
            public readonly VoxelRecipe r; public readonly float s, z; public Side(VoxelRecipe r, float s, float z) { this.r = r; this.s = s; this.z = z; }
            public float3 P(float x, float y, float dz) => float3(x * s, y, z + dz);
            public void Box(Mat m, float x0, float y0, float z0, float x1, float y1, float z1, float round = 0, OpMode mode = OpMode.Add) { float3 a = P(x0, y0, z0), b = P(x1, y1, z1); r.Box(m, min(a, b), max(a, b), round, mode); }
            public void Paint(Mat m, float x0, float y0, float z0, float x1, float y1, float z1) => Box(m, x0, y0, z0, x1, y1, z1, 0, OpMode.Paint);
            public void Cut(float x0, float y0, float z0, float x1, float y1, float z1, float round = 0) => Box(Mat.Air, x0, y0, z0, x1, y1, z1, round, OpMode.Cut);
            public void Cyl(Mat m, float x, float y0, float y1, float dz, float rad, float r1 = -1) => r.Cyl(m, P(x, y0, dz), P(x, y1, dz), rad, r1);
            public void Light(float x, float y, float dz, string hex, float power, float range, float size = 0.15f) => r.Light(P(x, y, dz), hex, power, range, size);
        }

        public static VoxelRecipe Build(string name, KitStyle k, BayDefinition[] left, BayDefinition[] right, int seed)
        {
            var r = new VoxelRecipe(name); int n = Math.Max(left.Length, right.Length); float end = HallEnd(n), t = k.armour;
            Shell(r, k, n, end, t);
            Lock(r, k);
            // Nave and its finishes
            float3 lo = float3(-Aisle, 0, HallStart), hi = float3(Aisle, NaveHeight, end);
            r.Paint(k.wall, lo - float3(0.12f, 0.15f, 0.12f), hi + float3(0.12f, 0.15f, 0.12f)); r.Paint(k.ceiling, float3(-Aisle - 0.1f, 3.3f, HallStart), float3(Aisle + 0.1f, 4.2f, end));
            r.Loft(Mat.Air, HallStart, float4(Aisle, NaveHeight / 2, 0, NaveHeight / 2), 0.7f, end, float4(Aisle, NaveHeight / 2, 0, NaveHeight / 2), 0.7f, OpMode.Cut); r.Cut(lo, float3(Aisle, 2, end));
            for (int side = 0; side < 2; side++)
            {
                var list = side == 0 ? left : right;
                for (int i = 0; i < n; i++) Bay(new Side(r, side == 0 ? -1 : 1, HallStart + i * BayLength), k, i < list.Length ? list[i] : new BayDefinition { kind = BayKind.Utility }, seed + i * 7 + side * 31);
            }
            // Floors last, so no bay can leave another surface underfoot
            r.Paint(k.floor, float3(-Back, -0.2f, HallStart), float3(Back, 0, end)); r.Paint(k.aisle, float3(-1.3f, -0.2f, HallStart), float3(1.3f, 0, end));
            r.Mirrored(() => r.Paint(Mat.Hazard, float3(1.3f, -0.2f, HallStart), float3(1.4f, 0, end)));
            Ribs(r, k, n, seed); EndWall(r, k, end, t);
            return r;
        }

        // ------------------------------------------------------------------ shell and airlock
        static void Shell(VoxelRecipe r, KitStyle k, int n, float end, float t)
        {
            float z0 = 5.9f, z1 = end + 0.35f + t;
            r.Loft(k.shell, z0, float4(5.55f + t, 2.75f + t * 0.5f, 0, 1.95f), 0.9f, z1, float4(5.55f + t, 2.75f + t * 0.5f, 0, 1.95f), 0.9f);
            r.Loft(k.shellDark, z0, float4(2.9f, 0.5f, 0, 4.7f + t * 0.5f), 0.3f, z1, float4(2.9f, 0.5f, 0, 4.7f + t * 0.5f), 0.3f); // raised roof spine
            r.Paint(k.shellDark, float3(-9, -2, z0), float3(9, 0.1f, z1)); r.Paint(k.accent, float3(-9, 3.1f, z0), float3(9, 3.45f, z1));
            for (int i = 0; i <= n; i++) // outer frames mark the module joints
            {
                float z = HallStart + i * BayLength; if (i == n) z -= 0.35f;
                r.Mirrored(() => { r.Box(k.shellDark, float3(5.4f + t, -0.6f, z - 0.05f), float3(5.75f + t, 4.0f, z + 0.35f), 0.05f); r.Box(k.shellDark, float3(2.8f, 4.5f, z - 0.05f), float3(5.0f + t, 4.8f + t * 0.5f, z + 0.35f), 0.05f); });
            }
            if (t > 0.2f) // armour and insulation: quilted blocks between the frames
                for (int i = 0; i < n; i++) for (int row = 0; row < 3; row++)
                    { float z = HallStart + i * BayLength + 0.45f, y = -0.4f + row * 1.25f; r.Mirrored(() => { r.Box(row == 1 ? k.shell : k.armourMat, float3(5.4f + t, y, z), float3(5.66f + t, y + 1.12f, z + 1.6f), 0.08f); r.Box(row == 1 ? k.armourMat : k.shell, float3(5.4f + t, y, z + 1.7f), float3(5.66f + t, y + 1.12f, z + 3.2f), 0.08f); }); }
            // Roof plant: coolers, tanks and conduit
            for (int i = 0; i < n; i++)
            {
                float z = HallStart + i * BayLength + 1.0f; float s = i % 2 == 0 ? 1 : -1;
                r.Box(Mat.DarkMetal, float3(3.2f * s - 0.9f, 4.6f, z), float3(3.2f * s + 0.9f, 5.3f, z + 1.9f), 0.06f); for (int j = 0; j < 6; j++) r.Cut(float3(3.2f * s - 0.75f, 5.2f, z + 0.15f + j * 0.28f), float3(3.2f * s + 0.75f, 5.4f, z + 0.27f + j * 0.28f));
                r.Cyl(k.accent, float3(-3.6f * s, 4.9f, z), float3(-3.6f * s, 4.9f, z + 2.2f), 0.42f);
            }
            r.Mirrored(() => { r.Pipe(Mat.BareMetal, 0.11f, float3(2.6f, 5.25f, z0 + 0.4f), float3(2.6f, 5.25f, z1 - 0.5f)); r.Pipe(k.pipes ? Mat.Copper : Mat.DarkMetal, 0.08f, float3(2.3f, 5.28f, z0 + 0.4f), float3(2.3f, 5.28f, z1 - 0.5f)); });
        }

        static void Lock(VoxelRecipe r, KitStyle k)
        {
            // The docking tunnel telescopes into this passage, so it is a little wider than the tunnel.
            r.Box(k.shell, float3(-1.3f, -0.6f, 0), float3(1.3f, 2.95f, LockLength + 0.2f), 0.1f); r.Paint(k.accent, float3(-1.4f, 2.5f, 0), float3(1.4f, 2.75f, LockLength));
            for (int i = 0; i < 4; i++) r.Box(k.shellDark, float3(-1.4f, -0.7f, 0.1f + i * 1.75f), float3(1.4f, 3.05f, 0.4f + i * 1.75f), 0.05f);
            r.Paint(k.trim, float3(-1.0f, -0.1f, -0.1f), float3(1.0f, 2.6f, LockLength)); r.Cut(float3(-0.85f, -0.05f, -0.1f), float3(0.85f, 2.42f, 5.9f)); r.Paint(Mat.Grating, float3(-0.9f, -0.2f, 0), float3(0.9f, 0, LockLength + 0.4f)); r.Paint(Mat.Hazard, float3(-0.9f, -0.2f, 0), float3(0.9f, 0, 0.35f)); // floor one voxel low, so the retracted tunnel never shares its surface
            // Frame and doorway to the hall; the door leaves are separate moving parts
            r.Box(k.trim, float3(-1.0f, 0, DoorZ - 0.3f), float3(1.0f, 2.6f, DoorZ + 0.32f), 0.02f); r.Cut(float3(-0.48f, 0, DoorZ - 0.5f), float3(0.48f, 2.0f, DoorZ + 0.5f)); r.Paint(Mat.Hazard, float3(-0.6f, 2.0f, DoorZ - 0.35f), float3(0.6f, 2.12f, DoorZ + 0.35f));
            r.Mirrored(() => { r.Box(Mat.GlowCool, float3(0.78f, 2.2f, 0.6f), float3(0.88f, 2.28f, 5.2f)); r.Pipe(Mat.BareMetal, 0.03f, float3(0.78f, 0.95f, 0.4f), float3(0.78f, 0.95f, 5.5f)); });
            for (int i = 0; i < 3; i++) r.Light(float3(0, 2.2f, 1.1f + i * 1.9f), "#CFE2FF", 0.75f, 3.6f, 0.2f);
        }

        // ------------------------------------------------------------------ hall structure
        static void Ribs(VoxelRecipe r, KitStyle k, int n, int seed)
        {
            for (int i = 0; i <= n; i++)
            {
                float z = HallStart + i * BayLength;
                r.Mirrored(() =>
                {
                    float a = max(z - 0.15f, HallStart), b = min(z + 0.15f, HallEnd(n));
                    r.Box(k.trim, float3(Aisle - 0.18f, 0, a), float3(Aisle + 0.1f, 3.3f, b), 0.03f); r.Box(k.accent, float3(Aisle - 0.2f, 0, a + 0.02f), float3(Aisle, 0.18f, b - 0.02f)); // columns
                    r.BoxRot(k.trim, float3(2.1f, 3.45f, (a + b) / 2), float3(1.1f, 0.16f, b - a), float3(0, 0, -45), 0.02f);
                });
                r.Box(k.trim, float3(-1.9f, 3.68f, max(z - 0.15f, HallStart)), float3(1.9f, 3.95f, min(z + 0.15f, HallEnd(n))), 0.02f);
            }
            for (int i = 0; i < n; i++)
            {
                float z = HallStart + i * BayLength + 0.5f; bool lit = hash(int2(i, seed)) % 100 < k.litShare * 100 || i == 0;
                // Two light troughs per module, and services above the aisle
                r.Mirrored(() => { r.Box(k.trim, float3(1.0f, 3.66f, z), float3(1.4f, 3.92f, z + 3), 0.02f); r.Box(lit ? Mat.GlowWindow : Mat.ScreenGlass, float3(1.08f, 3.62f, z + 0.1f), float3(1.32f, 3.7f, z + 2.9f)); });
                if (lit) r.Mirrored(() => { r.Light(float3(1.2f, 3.5f, z + 0.8f), k.lamp, 5.2f * k.power, 7.5f, 0.3f); r.Light(float3(1.2f, 3.5f, z + 2.3f), k.lamp, 5.2f * k.power, 7.5f, 0.3f); });
                if (k.pipes) { r.Pipe(Mat.Copper, 0.06f, float3(0.35f, 3.72f, z - 0.4f), float3(0.35f, 3.72f, z + 3.5f)); r.Pipe(Mat.DarkMetal, 0.09f, float3(-0.4f, 3.7f, z - 0.4f), float3(-0.4f, 3.7f, z + 3.5f)); r.Pipe(Mat.BareMetal, 0.04f, float3(0.6f, 3.76f, z - 0.4f), float3(0.6f, 3.76f, z + 3.5f)); }
                if (k.skylight && i % 2 == 1) { r.Cut(float3(-0.75f, 3.7f, z + 0.3f), float3(0.75f, 6, z + 2.7f)); r.Box(Mat.Glass, float3(-0.8f, 5.0f, z + 0.25f), float3(0.8f, 5.06f, z + 2.75f)); r.Box(k.trim, float3(-0.05f, 4.9f, z + 0.3f), float3(0.05f, 5.1f, z + 2.7f)); r.Paint(k.wall, float3(-0.9f, 3.9f, z + 0.15f), float3(0.9f, 5.0f, z + 2.85f)); }
            }
            // Wall between the lock and the hall
            r.Mirrored(() => { r.Box(k.accent, float3(0.62f, 2.15f, HallStart - 0.05f), float3(1.6f, 2.35f, HallStart + 0.06f), 0.02f); r.Box(Mat.GlowGreen, float3(0.66f, 1.35f, HallStart - 0.02f), float3(0.74f, 1.45f, HallStart + 0.05f)); });
        }

        static void EndWall(VoxelRecipe r, KitStyle k, float end, float t)
        {
            float outer = end + 0.6f + t;
            if (k.window == KitStyle.WindowKind.Slits)
            {
                // Heat-resistant viewport: three deep slots, layered glass, shutters half down
                for (int i = -1; i <= 1; i++)
                {
                    float x = i * 1.55f; r.Box(Mat.DarkMetal, float3(x - 0.72f, 0.75f, end - 0.1f), float3(x + 0.72f, 3.05f, end + 0.12f), 0.05f); r.Box(k.armourMat, float3(x - 0.85f, 0.6f, end + 0.25f), float3(x + 0.85f, 3.2f, outer), 0.08f);
                    r.Cut(float3(x - 0.55f, 0.95f, end - 0.3f), float3(x + 0.55f, 2.8f, outer + 0.3f)); r.Paint(Mat.Copper, float3(x - 0.65f, 0.85f, end + 0.05f), float3(x + 0.65f, 2.9f, outer)); r.Box(Mat.Glass, float3(x - 0.6f, 0.9f, end + 0.12f), float3(x + 0.6f, 2.85f, end + 0.17f)); r.Box(Mat.Glass, float3(x - 0.6f, 0.9f, end + 0.55f), float3(x + 0.6f, 2.85f, end + 0.6f));
                    r.Box(Mat.Ceramic, float3(x - 0.6f, 2.55f, outer - 0.12f), float3(x + 0.6f, 3.1f, outer + 0.08f), 0.02f);
                }
            }
            else
            {
                float w = k.window == KitStyle.WindowKind.Portholes ? 1.6f : 2.2f; r.Box(k.trim, float3(-w - 0.25f, 0.45f, end - 0.1f), float3(w + 0.25f, 3.6f, end + 0.12f), 0.05f); r.Box(k.shellDark, float3(-w - 0.3f, 0.35f, end + 0.2f), float3(w + 0.3f, 3.7f, outer), 0.1f);
                r.Loft(Mat.Air, end - 0.3f, float4(w, 1.4f, 0, 2.05f), 0.35f, outer + 0.2f, float4(w + 0.1f, 1.5f, 0, 2.05f), 0.35f, OpMode.Cut); r.Loft(Mat.Glass, end + 0.18f, float4(w + 0.08f, 1.5f, 0, 2.05f), 0.35f, end + 0.23f, float4(w + 0.08f, 1.5f, 0, 2.05f), 0.35f);
                foreach (float x in w > 2 ? new[] { -0.74f, 0.74f } : new[] { 0f }) r.Box(k.trim, float3(x - 0.05f, 0.6f, end + 0.05f), float3(x + 0.05f, 3.5f, end + 0.32f), 0.01f);
            }
            // Bench along the view
            r.Box(k.trim, float3(-1.5f, 0, end - 1.15f), float3(1.5f, 0.38f, end - 0.75f), 0.03f); r.Box(Mat.Leather, float3(-1.55f, 0.38f, end - 1.2f), float3(1.55f, 0.48f, end - 0.68f), 0.04f);
            r.Mirrored(() => { r.Box(k.accent, float3(2.45f, 0.0f, end - 0.12f), float3(4.9f, 2.6f, end + 0.05f), 0.02f); });
        }

        // ------------------------------------------------------------------ bays
        static void Bay(Side b, KitStyle k, BayDefinition d, int seed)
        {
            const float L = BayLength; bool frost = k.frost;
            b.Paint(k.wall, Aisle - 0.1f, -0.1f, 0.05f, Back + 0.12f, BayHeight + 0.12f, L - 0.05f); b.Cut(Aisle - 0.2f, 0, 0.15f, Back, BayHeight, L - 0.15f);
            // Header over every bay, the place for signs
            b.Box(k.trim, Aisle - 0.02f, 2.42f, 0.1f, Aisle + 0.24f, 3.05f, L - 0.1f, 0.02f); b.Box(d.kind == BayKind.Counter ? Mat.ScreenGlass : k.accent, Aisle - 0.06f, 2.5f, 0.45f, Aisle, 2.95f, L - 0.45f);
            b.Box(k.trim, Back - 0.12f, 0, 0.15f, Back, 0.16f, L - 0.15f); b.Box(k.accent, Back - 0.03f, 1.12f, 0.15f, Back + 0.02f, 1.2f, L - 0.15f);
            if (frost) { for (int i = 0; i < 7; i++) { uint h = hash(int2(i, seed)); b.r.Ball(Mat.Frost, b.P(Back - 0.02f, (h % 20) * 0.02f + (i % 2) * 2.6f, 0.4f + (h / 32 % 32) * 0.1f), float3(0.06f, 0.16f + (h / 1024 % 8) * 0.02f, 0.3f)); } }
            switch (d.kind)
            {
                case BayKind.Window: Window(b, k); break;
                case BayKind.Utility: Utility(b, k, seed); break;
                case BayKind.Door: Service(b, k); break;
                default: Counter(b, k, d, seed); break;
            }
        }

        static void Window(Side b, KitStyle k)
        {
            float t = k.armour, outer = Back + 1.2f + t;
            if (k.window == KitStyle.WindowKind.Slits)
                for (int i = 0; i < 2; i++)
                {
                    // Two slots through the armour. The reveal widens outwards, so the ground shows from anywhere in the bay.
                    float z = 0.62f + i * 1.5f; b.Box(Mat.DarkMetal, Back - 0.08f, 0.85f, z - 0.14f, Back + 0.1f, 2.6f, z + 1.4f, 0.03f); b.Box(k.armourMat, Back + 0.3f, 0.7f, z - 0.3f, Back + 0.6f + t, 2.75f, z + 1.56f, 0.05f); b.Cut(Back - 0.3f, 1.0f, z, outer, 2.45f, z + 1.26f);
                    b.Cut(Back + 0.35f, 0.9f, z - 0.12f, outer, 2.55f, z + 1.38f); b.Cut(Back + 0.7f, 0.78f, z - 0.22f, outer, 2.65f, z + 1.48f); b.Paint(Mat.Copper, Back + 0.05f, 0.7f, z - 0.3f, outer, 2.75f, z + 1.56f); b.Box(Mat.Glass, Back + 0.12f, 0.95f, z - 0.05f, Back + 0.17f, 2.5f, z + 1.31f);
                }
            else if (k.window == KitStyle.WindowKind.Portholes) for (int i = 0; i < 2; i++) { float z = 1.2f + i * 1.6f; b.r.Cyl(k.trim, b.P(Back - 0.08f, 1.65f, z), b.P(Back + 0.75f + t, 1.65f, z), 0.72f); b.r.Cyl(Mat.Air, b.P(Back - 0.3f, 1.65f, z), b.P(outer, 1.65f, z), 0.56f, -1, 0, OpMode.Cut); b.r.Cyl(Mat.Glass, b.P(Back + 0.15f, 1.65f, z), b.P(Back + 0.2f, 1.65f, z), 0.6f); }
            else { b.Box(k.trim, Back - 0.08f, 0.62f, 0.38f, Back + 0.1f, 2.72f, 3.62f, 0.04f); b.Box(k.shellDark, Back + 0.25f, 0.55f, 0.32f, Back + 0.6f + t, 2.8f, 3.68f, 0.06f); b.Cut(Back - 0.3f, 0.78f, 0.55f, outer, 2.58f, 3.45f, 0.12f); b.Box(Mat.Glass, Back + 0.14f, 0.72f, 0.5f, Back + 0.19f, 2.64f, 3.5f); b.Box(k.trim, Back + 0.05f, 0.7f, 1.95f, Back + 0.28f, 2.65f, 2.05f); }
            // Seating
            b.Box(k.trim, Back - 0.75f, 0, 0.45f, Back - 0.12f, 0.36f, 3.55f, 0.03f); b.Box(Mat.Leather, Back - 0.8f, 0.36f, 0.42f, Back - 0.14f, 0.47f, 3.58f, 0.04f); b.Box(k.strip, Back - 0.78f, 0.05f, 0.5f, Back - 0.74f, 0.09f, 3.5f); b.Light(Back - 1.0f, 0.2f, 2, k.task, 0.25f, 2.0f);
            b.Box(k.trim, Aisle + 0.5f, BayHeight - 0.1f, 1.2f, Aisle + 0.7f, BayHeight, 2.8f, 0.02f); b.Box(k.strip, Aisle + 0.54f, BayHeight - 0.12f, 1.3f, Aisle + 0.66f, BayHeight - 0.08f, 2.7f); b.Light(Aisle + 0.6f, BayHeight - 0.3f, 2, k.lamp, 0.55f, 3.6f, 0.3f); // dim, so the view wins
            if (k.plants) { b.Cyl(Mat.White, 3.0f, 0, 0.5f, 0.55f, 0.24f, 0.3f); for (int i = 0; i < 14; i++) { float a = i * 2.4f, q = 0.1f + i % 5 * 0.06f; b.r.Ball(Mat.Plant, b.P(3.0f + cos(a) * q, 0.65f + i * 0.05f, 0.55f + sin(a) * q), float3(0.14f, 0.05f, 0.14f)); } }
        }

        static void Utility(Side b, KitStyle k, int seed)
        {
            // Closed off by a rail; machinery behind it
            b.Box(k.trim, 2.62f, 0, 0.15f, 2.72f, 0.12f, 3.85f); b.r.Pipe(Mat.Hazard, 0.03f, b.P(2.67f, 0.95f, 0.15f), b.P(2.67f, 0.95f, 3.85f)); b.r.Pipe(Mat.Hazard, 0.03f, b.P(2.67f, 0.52f, 0.15f), b.P(2.67f, 0.52f, 3.85f)); for (int i = 0; i < 4; i++) b.r.Pipe(Mat.DarkMetal, 0.03f, b.P(2.67f, 0, 0.3f + i * 1.13f), b.P(2.67f, 0.95f, 0.3f + i * 1.13f));
            if (k.cells)
            {
                // Battery wall: charged cells in racks
                b.Box(Mat.HullDark, 3.9f, 0, 0.3f, Back, 2.8f, 3.7f, 0.03f);
                for (int y = 0; y < 5; y++) for (int z = 0; z < 6; z++) { float zz = 0.5f + z * 0.53f, yy = 0.18f + y * 0.52f; b.Cut(3.8f, yy, zz, 4.1f, yy + 0.42f, zz + 0.43f); b.Box(Mat.BareMetal, 3.95f, yy + 0.05f, zz + 0.07f, 4.1f, yy + 0.37f, zz + 0.36f, 0.02f); b.Box(hash(int3(y, z, seed)) % 7 == 0 ? Mat.GlowAmber : Mat.CellGlow, 3.9f, yy + 0.1f, zz + 0.13f, 3.97f, yy + 0.32f, zz + 0.3f); }
                b.Light(3.5f, 1.4f, 1.2f, "#58FFC4", 0.9f, 3.2f, 0.4f); b.Light(3.5f, 1.4f, 2.8f, "#58FFC4", 0.9f, 3.2f, 0.4f);
            }
            else
            {
                b.Cyl(k.shell, 4.3f, 0.1f, 2.3f, 1.0f, 0.62f); b.Cyl(k.accent, 4.3f, 1.3f, 1.55f, 1.0f, 0.65f); b.r.Ball(k.shell, b.P(4.3f, 2.3f, 1.0f), float3(0.62f, 0.25f, 0.62f)); b.Cyl(Mat.DarkMetal, 4.3f, 0, 0.15f, 1.0f, 0.75f);
                b.Box(Mat.DarkMetal, 3.7f, 0, 1.95f, Back, 1.9f, 3.6f, 0.04f); b.Box(Mat.ScreenGlass, 3.66f, 1.15f, 2.15f, 3.72f, 1.65f, 2.95f); for (int i = 0; i < 6; i++) b.Box(i % 3 == 0 ? Mat.GlowAmber : i % 3 == 1 ? Mat.GlowGreen : Mat.BareMetal, 3.65f, 1.2f + i % 3 * 0.14f, 3.1f + i / 3 * 0.16f, 3.71f, 1.27f + i % 3 * 0.14f, 3.17f + i / 3 * 0.16f); for (int i = 0; i < 5; i++) b.Cut(3.6f, 0.2f + i * 0.14f, 2.2f, 3.8f, 0.27f + i * 0.14f, 3.4f);
                b.r.Pipe(Mat.Copper, 0.08f, b.P(4.3f, 2.4f, 1.0f), b.P(4.3f, 2.75f, 1.0f), b.P(4.3f, 2.75f, 3.7f)); b.r.Pipe(Mat.BareMetal, 0.06f, b.P(3.9f, 1.9f, 2.4f), b.P(3.9f, 2.6f, 2.4f), b.P(3.9f, 2.6f, 0.2f)); b.r.Pipe(Mat.PaintBlue, 0.09f, b.P(5.0f, 0.4f, 0.2f), b.P(5.0f, 0.4f, 1.8f)); if (k.armour > 0.4f) b.r.Pipe(Mat.Frost, 0.1f, b.P(3.55f, 0.3f, 0.3f), b.P(3.55f, 0.3f, 1.7f), b.P(3.55f, 2.6f, 1.7f));
                b.Light(3.4f, 2.5f, 2.0f, k.task, 1.6f, 4, 0.2f);
            }
        }

        static void Service(Side b, KitStyle k)
        {
            b.Box(k.trim, 3.5f, 0, 0.15f, Back, 2.9f, 3.85f); b.Box(k.wall, 3.4f, 0, 0.15f, 3.55f, 2.9f, 3.85f); b.Box(Mat.DarkMetal, 3.32f, 0, 1.1f, 3.5f, 2.3f, 2.9f, 0.03f); b.Box(k.shell, 3.28f, 0.08f, 1.2f, 3.4f, 2.15f, 1.97f, 0.03f); b.Box(k.shell, 3.28f, 0.08f, 2.03f, 3.4f, 2.15f, 2.8f, 0.03f); b.Paint(Mat.Hazard, 3.2f, 0.9f, 1.15f, 3.45f, 1.05f, 2.85f); b.Box(Mat.GlowRed, 3.3f, 1.4f, 3.05f, 3.38f, 1.52f, 3.12f); b.Light(3.0f, 2.5f, 2.0f, k.lamp, 1.2f, 3.5f, 0.2f); b.Light(3.1f, 1.45f, 3.08f, "#FF3A1E", 0.1f, 1.2f, 0.03f);
        }

        static void Counter(Side b, KitStyle k, BayDefinition d, int seed)
        {
            const float F = CounterFront, H = CounterHeight, B = CounterBack;
            // Counter with a recessed front, a glowing kick strip and a worktop
            b.Box(k.trim, F + 0.06f, 0, 0.3f, B, H - 0.04f, 3.7f, 0.02f); for (int i = 0; i < 4; i++) b.Box(k.counter, F + 0.02f, 0.18f, 0.4f + i * 0.82f, F + 0.1f, H - 0.14f, 1.14f + i * 0.82f, 0.02f);
            b.Box(k.strip, F + 0.05f, 0.05f, 0.35f, F + 0.09f, 0.1f, 3.65f); b.Box(k.top, F - 0.06f, H - 0.05f, 0.25f, B + 0.08f, H + 0.03f, 3.75f, 0.02f); b.Light(F - 0.15f, 0.12f, 2, k.task, 0.18f, 1.8f, 0.2f);
            // Terminal for the clerk and a public screen
            b.Box(Mat.DarkMetal, B - 0.2f, H, 2.55f, B - 0.05f, H + 0.05f, 3.05f); b.Box(Mat.DarkMetal, B - 0.16f, H, 2.76f, B - 0.1f, H + 0.2f, 2.84f); b.r.BoxRot(Mat.DarkMetal, b.P(B - 0.13f, H + 0.32f, 2.8f), float3(0.05f, 0.34f, 0.56f), float3(0, 0, 0), 0.01f); b.Box(Mat.GlowCool, B - 0.105f, H + 0.18f, 2.57f, B - 0.09f, H + 0.46f, 3.03f);
            b.Light(B + 0.25f, H + 0.35f, 2.8f, "#A8D4FF", 0.22f, 1.4f, 0.1f);
            // Pendant lamps over the counter keep the clerk readable whatever the hall lights do
            b.Box(k.trim, 3.05f, 2.72f, 0.8f, 3.4f, 2.92f, 3.2f, 0.02f); b.Box(Mat.GlowWindow, 3.12f, 2.68f, 0.9f, 3.33f, 2.74f, 3.1f); b.Light(3.15f, 2.55f, 1.3f, k.task, 1.55f, 3.8f, 0.2f); b.Light(3.15f, 2.55f, 2.7f, k.task, 1.55f, 3.8f, 0.2f);
            // Shelving on the back wall; what stands on it depends on the trade
            b.Box(k.trim, Back - 0.5f, 0, 0.2f, Back - 0.05f, 0.75f, 3.8f, 0.02f); for (int i = 0; i < 4; i++) { b.Cut(Back - 0.52f, 0.12f, 0.3f + i * 0.88f, Back - 0.45f, 0.66f, 1.08f + i * 0.88f); b.Box(k.counter, Back - 0.5f, 0.14f, 0.32f + i * 0.88f, Back - 0.44f, 0.64f, 1.06f + i * 0.88f, 0.01f); }
            Mat[] stock = { Mat.StationAccent, Mat.PaintBlue, Mat.StationPaint, Mat.HullDark, Mat.PaintGreen, Mat.Laminate };
            void Shelf(float y) => b.Box(Mat.BareMetal, Back - 0.42f, y, 0.3f, Back - 0.02f, y + 0.04f, 3.7f);
            void Boxes(float y, float h, int count) { for (int i = 0; i < count; i++) { uint q = hash(int3(i, (int)(y * 100), seed)); float z = 0.38f + i * (3.2f / count), w = 3.2f / count * (0.62f + q % 30 * 0.01f); b.Box(stock[q / 32 % (uint)stock.Length], Back - 0.38f + q % 5 * 0.02f, y, z, Back - 0.06f, y + h * (0.6f + q / 256 % 40 * 0.01f), z + w, 0.015f); } }
            switch (d.service)
            {
                case ServiceKind.ShipBroker:
                    b.Box(Mat.DarkMetal, Back - 0.1f, 0.95f, 0.45f, Back, 2.5f, 3.55f, 0.03f); b.Box(Mat.ScreenGlass, Back - 0.13f, 1.05f, 0.55f, Back - 0.08f, 2.4f, 3.45f);
                    b.Cyl(Mat.DarkMetal, F + 0.2f, H, H + 0.06f, 0.8f, 0.16f); b.r.Pipe(Mat.BareMetal, 0.012f, b.P(F + 0.2f, H, 0.8f), b.P(F + 0.2f, H + 0.22f, 0.8f)); b.Box(Mat.HullPaint, F + 0.11f, H + 0.2f, 0.55f, F + 0.29f, H + 0.31f, 1.05f, 0.04f); b.Box(Mat.HullAccent, F + 0.04f, H + 0.2f, 0.58f, F + 0.36f, H + 0.27f, 0.82f, 0.02f); // ship model
                    break;
                case ServiceKind.Commodities:
                    Shelf(1.35f); Shelf(1.95f); Boxes(1.39f, 0.45f, 7); Boxes(1.99f, 0.45f, 6); Boxes(0.75f, 0.5f, 5); b.Box(Mat.StationAccent, F + 0.05f, H + 0.03f, 0.45f, F + 0.4f, H + 0.3f, 0.95f, 0.02f); b.Box(Mat.CellGlow, F + 0.03f, H + 0.1f, 0.55f, F + 0.07f, H + 0.2f, 0.85f);
                    break;
                case ServiceKind.Mercenary:
                    b.Box(Mat.HullDark, Back - 0.08f, 0.9f, 0.4f, Back, 2.5f, 3.6f, 0.02f); for (int i = 0; i < 4; i++) { float z = 0.75f + i * 0.78f; b.r.Pipe(Mat.DarkMetal, 0.035f, b.P(Back - 0.16f, 1.0f, z), b.P(Back - 0.16f, 2.1f, z + 0.12f)); b.Box(Mat.Rubber, Back - 0.22f, 1.05f, z - 0.05f, Back - 0.1f, 1.4f, z + 0.1f, 0.02f); b.Box(Mat.BareMetal, Back - 0.2f, 1.5f, z - 0.03f, Back - 0.12f, 1.8f, z + 0.13f, 0.02f); } b.Box(Mat.GlowRed, Back - 0.1f, 2.32f, 0.5f, Back - 0.06f, 2.37f, 3.5f); b.Light(Back - 0.4f, 2.2f, 2, "#FF5A3C", 0.5f, 2.2f);
                    break;
                case ServiceKind.Mining:
                    Shelf(1.35f); Shelf(1.95f); for (int i = 0; i < 6; i++) { b.r.RockBody(i % 2 == 0 ? Mat.Ore : i % 3 == 0 ? Mat.Ice : Mat.Rock, b.P(Back - 0.22f, 1.5f, 0.6f + i * 0.55f), float3(0.13f, 0.11f, 0.15f), float4(i + seed, 1, 0.4f, 0.4f), 0); } b.r.Cyl(Mat.BareMetal, b.P(Back - 0.22f, 2.12f, 0.6f), b.P(Back - 0.22f, 2.12f, 1.5f), 0.12f, 0.03f); b.r.Ball(Mat.StationAccent, b.P(Back - 0.22f, 2.08f, 2.2f), float3(0.17f, 0.15f, 0.2f)); b.r.Ball(Mat.StationAccent, b.P(Back - 0.22f, 2.08f, 2.9f), float3(0.17f, 0.15f, 0.2f)); Boxes(0.75f, 0.4f, 4);
                    break;
                case ServiceKind.Engineer:
                    b.Box(Mat.DarkMetal, Back - 0.06f, 0.95f, 0.4f, Back, 2.5f, 3.6f); for (int i = 0; i < 9; i++) { float z = 0.6f + i * 0.34f, y = 1.3f + i % 3 * 0.2f; b.Box(i % 2 == 0 ? Mat.BareMetal : Mat.HullAccent, Back - 0.12f, y, z, Back - 0.05f, y + 0.45f, z + 0.06f, 0.01f); b.Box(Mat.BareMetal, Back - 0.13f, y + 0.4f, z - 0.05f, Back - 0.05f, y + 0.5f, z + 0.11f, 0.01f); }
                    b.r.Cyl(Mat.Copper, b.P(F + 0.25f, H + 0.17f, 0.45f), b.P(F + 0.25f, H + 0.17f, 0.95f), 0.13f, 0.08f); b.r.Ring(Mat.BareMetal, b.P(F + 0.25f, H + 0.17f, 0.6f), float3(0, 0, 1), 0.14f, 0.025f); Boxes(0.75f, 0.35f, 5);
                    break;
                case ServiceKind.Freight:
                    for (int i = 0; i < 3; i++) { b.Box(Mat.DarkMetal, Back - 0.95f, 0.02f, 0.4f + i * 1.1f, Back - 0.06f, 0.95f, 1.4f + i * 1.1f, 0.02f); b.Box(stock[(i + seed) % 3], Back - 0.98f, 0.08f, 0.46f + i * 1.1f, Back - 0.03f, 0.89f, 1.34f + i * 1.1f); } for (int i = 0; i < 2; i++) { b.Box(Mat.DarkMetal, Back - 0.85f, 0.95f, 0.8f + i * 1.2f, Back - 0.06f, 1.7f, 1.7f + i * 1.2f, 0.02f); b.Box(stock[(i + seed + 1) % 3], Back - 0.88f, 1.01f, 0.86f + i * 1.2f, Back - 0.03f, 1.64f, 1.64f + i * 1.2f); }
                    break;
                default: // administration
                    b.Box(k.accent, Back - 0.05f, 1.35f, 1.2f, Back, 2.4f, 2.8f, 0.02f); b.r.Ring(Mat.BareMetal, b.P(Back - 0.07f, 1.88f, 2), float3(1, 0, 0), 0.34f, 0.03f); b.r.Ball(Mat.GlowAmber, b.P(Back - 0.07f, 1.88f, 2), float3(0.03f, 0.1f, 0.1f)); Boxes(0.75f, 0.4f, 9);
                    b.Cyl(Mat.Rust, F + 0.25f, H, H + 0.14f, 0.6f, 0.08f, 0.1f); for (int i = 0; i < 9; i++) { float a = i * 2.4f; b.r.Ball(Mat.Plant, b.P(F + 0.25f + cos(a) * 0.08f, H + 0.2f + i * 0.02f, 0.6f + sin(a) * 0.08f), float3(0.06f, 0.025f, 0.06f)); }
                    break;
            }
        }
    }
}
