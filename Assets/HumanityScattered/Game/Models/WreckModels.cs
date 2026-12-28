using HumanityScattered.Voxels;
using Unity.Mathematics;
using static Unity.Mathematics.math;
using Random = Unity.Mathematics.Random;

namespace HumanityScattered.Models
{
    /// <summary>Pieces of dead ships and stations, 8 cm voxels. Wreck sites are put together from these; torn ends are cut with noise.</summary>
    public static class WreckModels
    {
        /// <summary>Tears one end of a piece: overlapping bites instead of a clean cut.</summary>
        static void Tear(VoxelRecipe r, uint seed, float z, float3 half, float side)
        {
            var q = new Random(seed); for (int i = 0; i < 16; i++) { float3 p = float3(q.NextFloat(-1, 1) * half.x, q.NextFloat(-1, 1) * half.y, z + side * q.NextFloat(0, half.z)); r.Ball(Mat.Air, p, q.NextFloat3(0.5f, 1.5f), OpMode.Cut); r.Ball(Mat.Rust, p, q.NextFloat3(1.3f, 2.1f), OpMode.Paint); }
        }

        /// <summary>Cargo hull, torn open at both ends: ribs, plating, an empty hold.</summary>
        public static VoxelRecipe Hull()
        {
            var r = new VoxelRecipe("wreck_hull"); r.Loft(Mat.StationPaint, -9, float4(4.2f, 3.4f, 0, 0), 1.1f, 9, float4(4.6f, 3.6f, 0, 0), 1.1f); r.Loft(Mat.Air, -9.5f, float4(3.7f, 2.9f, 0, 0), 0.9f, 9.5f, float4(4.1f, 3.1f, 0, 0), 0.9f, OpMode.Cut); r.Paint(Mat.Rust, float3(-6, -4, -3), float3(6, -1.6f, 5)); r.Paint(Mat.StationAccent, float3(-6, 1.6f, -9), float3(6, 2.2f, 9)); r.Paint(Mat.DarkMetal, float3(-3.8f, -3.0f, -9), float3(3.8f, 3.0f, 9));
            for (int i = 0; i < 8; i++) { float z = -8 + i * 2.25f; r.Loft(Mat.DarkMetal, z, float4(4.0f, 3.2f, 0, 0), 1.0f, z + 0.3f, float4(4.0f, 3.2f, 0, 0), 1.0f); r.Loft(Mat.Air, z - 0.1f, float4(3.35f, 2.55f, 0, 0), 0.8f, z + 0.4f, float4(3.35f, 2.55f, 0, 0), 0.8f, OpMode.Cut); } r.Box(Mat.Grating, float3(-3.3f, -2.1f, -8.5f), float3(3.3f, -1.9f, 8.5f));
            r.Mirrored(() => { r.Box(Mat.HullDark, float3(4.2f, -0.8f, -5), float3(5.6f, 0.8f, -1), 0.1f); r.Pipe(Mat.Copper, 0.12f, float3(3.4f, 2.4f, -8), float3(3.4f, 2.4f, 2), float3(2.6f, 1.2f, 6)); }); Tear(r, 11, 9, float3(4.8f, 3.8f, 3.2f), -1); Tear(r, 23, -9, float3(4.4f, 3.6f, 2.8f), 1); r.Ball(Mat.Air, float3(3.8f, 1.8f, 1.5f), float3(2.4f, 2.2f, 2.8f), OpMode.Cut); r.Ball(Mat.Rust, float3(3.8f, 1.8f, 1.5f), float3(3.0f, 2.8f, 3.4f), OpMode.Paint); return r;
        }

        /// <summary>Bow with a dead bridge: windows without light.</summary>
        public static VoxelRecipe Bow()
        {
            var r = new VoxelRecipe("wreck_bow"); r.Loft(Mat.StationPaint, -4, float4(4.2f, 3.3f, 0, 0), 1.1f, 1.5f, float4(3.6f, 2.8f, 0, -0.1f), 1.0f); r.Loft(Mat.StationPaint, 1.5f, float4(3.6f, 2.8f, 0, -0.1f), 1.0f, 6.0f, float4(1.7f, 1.2f, 0, -0.8f), 0.6f); r.Loft(Mat.Air, -4.5f, float4(3.7f, 2.8f, 0, 0), 0.9f, 1.0f, float4(3.0f, 2.2f, 0, 0), 0.9f, OpMode.Cut); r.Paint(Mat.StationAccent, float3(-5, 1.3f, -4), float3(5, 1.9f, 1.4f));
            r.Box(Mat.StationDark, float3(-2.2f, 2.0f, -1.6f), float3(2.2f, 3.9f, 1.6f), 0.3f); r.Box(Mat.ScreenGlass, float3(-1.9f, 2.9f, 1.5f), float3(1.9f, 3.5f, 1.7f)); r.Box(Mat.Air, float3(0.4f, 2.8f, 1.2f), float3(1.2f, 3.6f, 1.9f), 0, OpMode.Cut); r.Pipe(Mat.BareMetal, 0.08f, float3(-1.4f, 3.9f, -0.6f), float3(-1.7f, 6.4f, -1.2f)); r.Box(Mat.HullDark, float3(-0.9f, -2.9f, -3), float3(0.9f, -2.3f, 3), 0.1f); Tear(r, 37, -4, float3(4.4f, 3.5f, 2.6f), 1); return r;
        }

        /// <summary>A spherical tank in its cradle, holed.</summary>
        public static VoxelRecipe Tank()
        {
            var r = new VoxelRecipe("wreck_tank"); r.Ball(Mat.White, 0, 3.1f); r.Ball(Mat.Air, 0, 2.75f, OpMode.Cut); r.Ring(Mat.DarkMetal, 0, float3(0, 1, 0), 3.15f, 0.22f); r.Ring(Mat.DarkMetal, 0, float3(1, 0, 0), 3.15f, 0.18f); r.Paint(Mat.PaintBlue, float3(-4, 0.9f, -4), float3(4, 1.4f, 4)); for (int i = 0; i < 4; i++) { float a = i * PI / 2 + PI / 4; r.Pipe(Mat.HullDark, 0.16f, float3(cos(a) * 3.1f, 0, sin(a) * 3.1f), float3(cos(a) * 3.4f, -3.6f, sin(a) * 3.4f)); }
            r.Ball(Mat.Air, float3(2.2f, 1.4f, 0.8f), float3(1.6f, 1.4f, 1.8f), OpMode.Cut); r.Ball(Mat.Rust, float3(2.2f, 1.4f, 0.8f), float3(2.1f, 1.9f, 2.3f), OpMode.Paint); r.Pipe(Mat.Copper, 0.14f, float3(0, 3.0f, 0), float3(0, 4.4f, 0), float3(1.6f, 4.9f, 0.4f)); return r;
        }

        /// <summary>A bent length of truss with torn cables.</summary>
        public static VoxelRecipe Truss()
        {
            var r = new VoxelRecipe("wreck_truss"); float3 P(int i, int k) { float z = -8 + i * 2; float bend = max(0, z) * max(0, z) * 0.045f; float2 c = k == 0 ? float2(-1, -1) : k == 1 ? float2(1, -1) : k == 2 ? float2(1, 1) : float2(-1, 1); return float3(c.x + bend, c.y + bend * 0.35f, z); }
            for (int i = 0; i < 8; i++) for (int k = 0; k < 4; k++) { if (i == 5 && k == 2) continue; r.Pipe(Mat.BareMetal, 0.13f, P(i, k), P(i + 1, k)); r.Pipe(Mat.DarkMetal, 0.08f, P(i, k), P(i, (k + 1) % 4)); if ((i + k) % 3 != 0) r.Pipe(Mat.DarkMetal, 0.07f, P(i, k), P(i + 1, (k + 1) % 4)); }
            r.Pipe(Mat.Rubber, 0.09f, P(8, 2), P(8, 2) + float3(1.2f, 0.9f, 1.4f), P(8, 2) + float3(1.0f, -0.6f, 2.6f)); r.Box(Mat.StationDark, float3(-0.8f, -0.8f, -6), float3(0.8f, 0.8f, -3.6f), 0.1f); r.Box(Mat.Hazard, float3(-0.85f, -0.2f, -5.4f), float3(0.85f, 0.2f, -5.0f)); return r;
        }

        /// <summary>A solar wing, cells broken out.</summary>
        public static VoxelRecipe Panel()
        {
            var r = new VoxelRecipe("wreck_panel"); r.Box(Mat.BareMetal, float3(-6, -0.12f, -2.4f), float3(6, 0.12f, -2.15f)); r.Box(Mat.BareMetal, float3(-6, -0.12f, 2.15f), float3(6, 0.12f, 2.4f)); var q = new Random(7); for (int x = 0; x < 8; x++) for (int z = 0; z < 3; z++) { if (q.NextFloat() < 0.24f) continue; r.BoxRot(Mat.SolarCell, float3(-5.2f + x * 1.5f, 0, -1.45f + z * 1.45f), float3(1.4f, 0.09f, 1.35f), float3(q.NextFloat(-7, 7), 0, q.NextFloat(-9, 9)), 0.02f); }
            for (int x = 0; x < 5; x++) r.Pipe(Mat.DarkMetal, 0.07f, float3(-6 + x * 3, 0, -2.3f), float3(-6 + x * 3, 0, 2.3f)); r.Box(Mat.StationDark, float3(-7.2f, -0.5f, -0.6f), float3(-5.9f, 0.5f, 0.6f), 0.1f); return r;
        }

        /// <summary>A small research station that was closed, not lost: a hexagonal block, a drum, blind windows, and one that is lit. The port belongs at x 6.4.</summary>
        public static VoxelRecipe Facility()
        {
            var r = new VoxelRecipe("facility_hull"); r.Box(Mat.HullDark, float3(-6, -3.4f, -8), float3(6, 3.4f, 8), 0.9f); r.Box(Mat.StationDark, float3(-6.2f, -1.9f, -6.5f), float3(6.4f, 1.9f, 6.5f), 0.4f); r.Cyl(Mat.HullDark, float3(0, 3.2f, -2), float3(0, 7.2f, -2), 4.0f, 3.2f); r.Cyl(Mat.DarkMetal, float3(0, 7.0f, -2), float3(0, 7.8f, -2), 2.0f); r.Cyl(Mat.StationDark, float3(0, -7.4f, 1), float3(0, -3.2f, 1), 1.5f); r.Ball(Mat.HullDark, float3(0, -8.6f, 1), 2.4f);
            for (int i = 0; i < 6; i++) { float z = -5.6f + i * 2.1f; r.Mirrored(() => r.Box(Mat.ScreenGlass, float3(6.0f, 2.2f, z), float3(6.1f, 2.9f, z + 1.2f))); r.Box(Mat.DarkMetal, float3(-6.3f, -2.3f, z + 1.4f), float3(6.3f, 2.3f, z + 1.6f)); } r.Box(Mat.GlowWindow, float3(6.02f, 2.25f, 2.85f), float3(6.14f, 2.85f, 3.95f)); // somebody left a light on
            for (int i = 0; i < 8; i++) { float a = i * PI / 4; r.Box(Mat.DarkMetal, float3(cos(a) * 3.7f - 0.2f, 3.4f, -2 + sin(a) * 3.7f - 0.2f), float3(cos(a) * 3.7f + 0.2f, 6.9f, -2 + sin(a) * 3.7f + 0.2f)); }
            r.Pipe(Mat.BareMetal, 0.14f, float3(0, 7.6f, -2), float3(0, 13, -2)); r.Pipe(Mat.BareMetal, 0.1f, float3(-1.4f, 11, -2), float3(1.4f, 11, -2)); r.Box(Mat.Rust, float3(-3, 3.3f, 3.5f), float3(2.5f, 3.6f, 6.6f), 0.1f); r.Paint(Mat.DarkMetal, float3(-7, -4, -8.5f), float3(7, -2.6f, 8.5f)); return r;
        }

        /// <summary>A relay dish with its mast, long dark.</summary>
        public static VoxelRecipe Dish()
        {
            var r = new VoxelRecipe("wreck_dish"); r.Ball(Mat.White, float3(0, 3.2f, 0), float3(5.2f, 3.2f, 5.2f)); r.Ball(Mat.Air, float3(0, 3.9f, 0), float3(5.1f, 3.5f, 5.1f), OpMode.Cut); r.Box(Mat.Air, float3(-6, 2.4f, -6), float3(6, 8, 6), 0, OpMode.Cut); for (int i = 0; i < 3; i++) { float a = i * 2 * PI / 3; r.Pipe(Mat.BareMetal, 0.1f, float3(cos(a) * 4.2f, 2.0f, sin(a) * 4.2f), float3(0, 5.2f, 0)); } r.Box(Mat.DarkMetal, float3(-0.4f, 4.9f, -0.4f), float3(0.4f, 5.8f, 0.4f), 0.05f);
            r.Cyl(Mat.StationDark, float3(0, -5.5f, 0), float3(0, 0.2f, 0), 0.55f); r.Box(Mat.StationPaint, float3(-1.6f, -7.6f, -1.6f), float3(1.6f, -5.2f, 1.6f), 0.2f); r.Box(Mat.StationAccent, float3(-1.65f, -6.6f, -1.65f), float3(1.65f, -6.2f, 1.65f)); r.Ball(Mat.Air, float3(3.6f, 1.4f, 2.4f), float3(2.2f, 2.4f, 2.0f), OpMode.Cut); return r;
        }
    }
}
