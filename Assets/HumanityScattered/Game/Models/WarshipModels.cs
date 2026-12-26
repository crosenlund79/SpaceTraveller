using HumanityScattered.Voxels;
using Unity.Mathematics;
using static Unity.Mathematics.math;

namespace HumanityScattered.Models
{
    /// <summary>
    /// Building blocks of large ships. Sections join at a common cross section, 10 m half width and 6 m half height, so a
    /// hull is a list of them. Bows reach forward from z 0, the stern backwards from z 0, the middle is 36 m long around 0.
    /// The hardware sits on mounts and is made in full size, except the medium guns, which small ships can carry too.
    /// </summary>
    public static class WarshipModels
    {
        const float W = 10, H = 6;

        /// <summary>Plates, trenches and lights along one side of a section, so large surfaces have something to measure them by.</summary>
        static void Skin(VoxelRecipe r, float z0, float z1, Mat plate, uint seed)
        {
            var q = new Random(seed); for (float z = z0 + 1; z < z1 - 3; z += q.NextFloat(3.2f, 6.5f))
            {
                float l = q.NextFloat(2.2f, 5.0f), y = q.NextFloat(-3.2f, 2.0f); foreach (int s in new[] { 1, -1 }) { r.Box(q.NextBool() ? plate : Mat.HullDark, float3(s > 0 ? W - 0.3f : -W - 0.35f, y, z), float3(s > 0 ? W + 0.35f : -W + 0.3f, y + q.NextFloat(1.2f, 2.8f), z + l), 0.12f); if (q.NextFloat() < 0.5f) r.Box(Mat.GlowWindow, float3(s > 0 ? W - 0.2f : -W - 0.5f, y - 0.9f, z + 0.4f), float3(s > 0 ? W + 0.5f : -W + 0.2f, y - 0.55f, z + 1.9f)); }
                float x = q.NextFloat(-5.5f, 3.5f); r.Box(q.NextBool() ? plate : Mat.DarkMetal, float3(x, H - 0.3f, z), float3(x + q.NextFloat(1.5f, 3.4f), H + q.NextFloat(0.25f, 0.8f), z + l), 0.1f); r.Box(Mat.DarkMetal, float3(-x - 2, -H - q.NextFloat(0.25f, 0.7f), z), float3(-x, -H + 0.3f, z + l * 0.8f), 0.1f);
            }
            r.Mirrored(() => { r.Pipe(Mat.Copper, 0.22f, float3(7.8f, H - 0.2f, z0 + 1), float3(7.8f, H - 0.2f, z1 - 1)); r.Cut(float3(W - 0.55f, -0.5f, z0 + 0.8f), float3(W + 0.6f, 0.5f, z1 - 0.8f)); });
        }

        /// <summary>A long armoured beak for ships that go in head first.</summary>
        public static VoxelRecipe Ram()
        {
            var r = new VoxelRecipe("war_s_ram"); r.Loft(Mat.HullDark, 0, float4(W, H, 0, 0), 2.4f, 14, float4(8.4f, 5.4f, 0, -0.2f), 2.2f); r.Loft(Mat.HullDark, 14, float4(8.4f, 5.4f, 0, -0.2f), 2.2f, 32, float4(3.6f, 3.0f, 0, -1.2f), 1.2f); r.Loft(Mat.BareMetal, 30, float4(3.9f, 2.2f, 0, -1.6f), 0.8f, 43, float4(0.8f, 0.7f, 0, -2.2f), 0.3f); r.Paint(Mat.ClothRed, float3(-12, -8, 26), float3(12, 8, 28.4f)); r.Paint(Mat.Rust, float3(-12, -8, 5), float3(12, -2.6f, 30));
            r.Mirrored(() => { r.BoxRot(Mat.HullDark, float3(7.4f, 1.2f, 21), float3(0.8f, 5.2f, 15), float3(0, -15, -10), 0.2f); r.Cyl(Mat.DarkMetal, float3(3.0f, -3.6f, 24), float3(3.0f, -4.2f, 33), 0.8f, 0.6f); r.Cut(float3(2.0f, 3.4f, 16), float3(4.6f, 6.0f, 23)); r.Box(Mat.GlowRed, float3(2.4f, 3.2f, 17), float3(4.2f, 3.5f, 22)); r.Box(Mat.GlowWindow, float3(8.0f, 2.6f, 4), float3(9.9f, 3.0f, 10)); }); Skin(r, 0, 13, Mat.Rust, 5); return r;
        }

        /// <summary>A flat face with a trench, behind which the big guns sit.</summary>
        public static VoxelRecipe Blunt()
        {
            var r = new VoxelRecipe("war_s_blunt"); r.Loft(Mat.HullDark, 0, float4(W, H, 0, 0), 2.4f, 18, float4(9.4f, 5.6f, 0, 0), 2.6f); r.Loft(Mat.StationPaint, 18, float4(9.4f, 5.6f, 0, 0), 2.6f, 26, float4(6.8f, 3.6f, 0, -0.6f), 1.8f); r.Cut(float3(-7, -1.0f, 23.0f), float3(7, 0.6f, 28)); r.Box(Mat.GlowAmber, float3(-6, -0.5f, 22.6f), float3(6, 0.1f, 23.1f)); r.Paint(Mat.Hazard, float3(-12, 3.4f, 18), float3(12, 4.2f, 27));
            r.Mirrored(() => { r.Box(Mat.BareMetal, float3(7.2f, -4.4f, 12), float3(10.6f, 4.4f, 20), 0.6f); r.Cut(float3(9.9f, -3.2f, 13.2f), float3(11, 3.2f, 13.9f)); r.Cut(float3(9.9f, -3.2f, 17.8f), float3(11, 3.2f, 18.5f)); r.Cyl(Mat.DarkMetal, float3(4.4f, -2.8f, 24), float3(4.4f, -2.8f, 29), 0.7f); }); Skin(r, 0, 12, Mat.StationPaint, 11); return r;
        }

        public static VoxelRecipe Mid()
        {
            var r = new VoxelRecipe("war_s_mid"); r.Loft(Mat.HullDark, -18, float4(W, H, 0, 0), 2.4f, 18, float4(W, H, 0, 0), 2.4f); foreach (float z in new[] { -17.4f, -6.0f, 6.0f, 16.4f }) r.Loft(Mat.DarkMetal, z, float4(W + 0.5f, H + 0.5f, 0, 0), 2.5f, z + 1.0f, float4(W + 0.5f, H + 0.5f, 0, 0), 2.5f); r.Paint(Mat.Rust, float3(-12, -7, -15), float3(12, -3.4f, 15));
            r.Mirrored(() => { r.Cyl(Mat.Foil, float3(11.0f, -3.0f, -5), float3(11.0f, -3.0f, 5.4f), 1.5f); r.Cut(float3(8.6f, 2.2f, -14), float3(11, 4.4f, -8)); r.Box(Mat.GlowWindow, float3(8.4f, 2.8f, -13.4f), float3(8.9f, 3.6f, -8.6f)); }); Skin(r, -17, 17, Mat.StationPaint, 23); return r;
        }

        /// <summary>Reactor block with radiators; three sockets for the drive.</summary>
        public static VoxelRecipe Stern()
        {
            var r = new VoxelRecipe("war_s_stern"); r.Loft(Mat.HullDark, -26, float4(9.2f, 5.4f, 0, 0), 1.8f, 0, float4(W, H, 0, 0), 2.4f); r.Loft(Mat.DarkMetal, -29, float4(8.2f, 4.4f, 0, 0), 1.4f, -26, float4(9.2f, 5.4f, 0, 0), 1.8f); foreach (float x in new[] { -5.6f, 0, 5.6f }) r.Cyl(Mat.BareMetal, float3(x, 0, -30), float3(x, 0, -28.6f), 2.5f);
            r.Mirrored(() => { r.BoxRot(Mat.BareMetal, float3(9.6f, 6.6f, -15), float3(0.5f, 8.6f, 14), float3(0, 0, -36), 0.1f); r.BoxRot(Mat.BareMetal, float3(9.6f, -6.2f, -15), float3(0.5f, 6.6f, 12), float3(0, 0, 36), 0.1f); for (int i = 0; i < 6; i++) r.Box(Mat.GlowAmber, float3(9.3f, -1.6f, -24.4f + i * 1.4f), float3(10.1f, 1.6f, -24.0f + i * 1.4f)); }); Skin(r, -14, -1, Mat.Rust, 31); return r;
        }

        /// <summary>A side bastion: gives a ship guns that bear where the deck guns cannot. Joined at x 0, reaching out along +X.</summary>
        public static VoxelRecipe Sponson()
        {
            var r = new VoxelRecipe("war_s_sponson"); r.Loft(Mat.HullDark, -9, float4(2.6f, 3.0f, 2.4f, 0), 0.8f, 9, float4(2.6f, 3.0f, 2.4f, 0), 0.8f); r.Loft(Mat.StationPaint, 9, float4(2.6f, 3.0f, 2.4f, 0), 0.8f, 14, float4(1.0f, 1.4f, 1.2f, 0), 0.4f); r.Loft(Mat.HullDark, -14, float4(1.0f, 1.4f, 1.2f, 0), 0.4f, -9, float4(2.6f, 3.0f, 2.4f, 0), 0.8f); r.Paint(Mat.Hazard, float3(-1, -4, 7.4f), float3(6, 4, 8.2f)); r.Box(Mat.DarkMetal, float3(4.6f, -2.2f, -7.4f), float3(5.4f, 2.2f, -2.4f), 0.2f); r.Box(Mat.DarkMetal, float3(4.6f, -2.2f, 2.4f), float3(5.4f, 2.2f, 7.4f), 0.2f); r.Box(Mat.GlowWindow, float3(4.8f, 0.8f, -0.9f), float3(5.2f, 1.2f, 0.9f)); return r;
        }

        /// <summary>Bridge tower. Stands on the deck, y 0.</summary>
        public static VoxelRecipe Tower()
        {
            var r = new VoxelRecipe("war_s_tower"); r.Box(Mat.HullDark, float3(-3.6f, -0.4f, -5), float3(3.6f, 3.0f, 5), 0.8f); r.Box(Mat.StationPaint, float3(-2.6f, 2.6f, -3.6f), float3(2.6f, 6.0f, 3.2f), 0.7f); r.Paint(Mat.Glass, float3(-3, 4.4f, 1.6f), float3(3, 5.3f, 4)); r.Paint(Mat.GlowWindow, float3(-3, 3.4f, -3), float3(3, 3.7f, 1)); r.Box(Mat.DarkMetal, float3(-4.4f, 5.4f, -1.8f), float3(4.4f, 5.9f, -0.6f), 0.1f); r.Cyl(Mat.BareMetal, float3(1.6f, 6, -2.4f), float3(1.6f, 10, -2.4f), 0.18f); r.Cyl(Mat.BareMetal, float3(-1.4f, 6, -1.4f), float3(-1.4f, 8.4f, -1.4f), 0.14f); r.Box(Mat.GlowRed, float3(1.4f, 9.8f, -2.6f), float3(1.8f, 10.3f, -2.2f)); return r;
        }

        // ------------------------------------------------------------------ hardware
        /// <summary>Drive bell, front at the mount, 6 m long.</summary>
        public static VoxelRecipe Engine()
        {
            var r = new VoxelRecipe("war_engine"); r.Cyl(Mat.DarkMetal, float3(0, 0, -1.6f), float3(0, 0, 0.4f), 2.1f); r.Cyl(Mat.BareMetal, float3(0, 0, -5.6f), float3(0, 0, -1.4f), 2.5f, 1.7f, 1.35f); r.Ring(Mat.Copper, float3(0, 0, -2.2f), float3(0, 0, 1), 2.0f, 0.24f); r.Ring(Mat.DarkMetal, float3(0, 0, -4.2f), float3(0, 0, 1), 2.35f, 0.22f); r.Cyl(Mat.GlowEngine, float3(0, 0, -2.4f), float3(0, 0, -1.9f), 1.25f); for (int i = 0; i < 6; i++) { math.sincos(i * PI / 3, out float s, out float c); r.Pipe(Mat.Copper, 0.14f, float3(c * 1.9f, s * 1.9f, 0), float3(c * 2.3f, s * 2.3f, -3.2f)); } return r;
        }
        /// <summary>Heat outlet of the reactor: louvres that glow while they work. Faces up from the mount.</summary>
        public static VoxelRecipe Vent()
        {
            var r = new VoxelRecipe("war_vent"); r.Box(Mat.DarkMetal, float3(-1.7f, -0.3f, -2.4f), float3(1.7f, 1.3f, 2.4f), 0.25f); r.Cut(float3(-1.3f, 0.5f, -2.0f), float3(1.3f, 1.6f, 2.0f)); r.Box(Mat.GlowAmber, float3(-1.3f, 0.3f, -2.0f), float3(1.3f, 0.6f, 2.0f)); for (int i = 0; i < 6; i++) r.BoxRot(Mat.BareMetal, float3(0, 1.0f, -1.7f + i * 0.68f), float3(2.7f, 0.9f, 0.16f), float3(28, 0, 0)); r.Paint(Mat.Hazard, float3(-1.8f, 1.05f, -2.5f), float3(-1.4f, 1.4f, 2.5f)); r.Paint(Mat.Hazard, float3(1.4f, 1.05f, -2.5f), float3(1.8f, 1.4f, 2.5f)); return r;
        }
        public static VoxelRecipe Sensor()
        {
            var r = new VoxelRecipe("war_sensor"); r.Cyl(Mat.DarkMetal, float3(0, -0.3f, 0), float3(0, 0.6f, 0), 1.5f, 1.2f); r.Cyl(Mat.BareMetal, float3(0, 0.4f, 0), float3(0, 1.6f, 0), 0.4f); r.Ball(Mat.White, float3(0, 2.3f, 0), 1.15f); r.Mirrored(() => { r.BoxRot(Mat.BareMetal, float3(1.9f, 1.6f, 0), float3(1.6f, 0.14f, 1.4f), float3(0, 0, 24)); r.Cyl(Mat.BareMetal, float3(1.0f, 0.4f, 0.9f), float3(1.0f, 3.2f, 0.9f), 0.07f); }); r.Paint(Mat.PaintBlue, float3(-1.3f, 2.1f, -1.3f), float3(1.3f, 2.4f, 1.3f)); r.Box(Mat.GlowCool, float3(-0.2f, 3.3f, -0.2f), float3(0.2f, 3.6f, 0.2f)); return r;
        }
        public static VoxelRecipe Shield()
        {
            var r = new VoxelRecipe("war_shield"); r.Box(Mat.DarkMetal, float3(-1.8f, -0.3f, -1.8f), float3(1.8f, 0.8f, 1.8f), 0.3f); r.Cyl(Mat.HullDark, float3(0, 0.6f, 0), float3(0, 2.4f, 0), 0.9f, 0.6f); foreach (float y in new[] { 1.1f, 1.7f, 2.3f }) r.Ring(Mat.Copper, float3(0, y, 0), float3(0, 1, 0), 1.35f - (y - 1.1f) * 0.25f, 0.16f); r.Ball(Mat.GlowCool, float3(0, 2.7f, 0), 0.45f); r.Mirrored(() => r.Pipe(Mat.Copper, 0.12f, float3(1.5f, 0.7f, 1.3f), float3(0.9f, 1.4f, 0.7f))); return r;
        }
        public static VoxelRecipe Barbette() { var r = new VoxelRecipe("war_barbette"); r.Cyl(Mat.DarkMetal, float3(0, -0.4f, 0), float3(0, 0.7f, 0), 2.7f, 2.4f); r.Ring(Mat.Hazard, float3(0, 0.5f, 0), float3(0, 1, 0), 2.4f, 0.14f); return r; }
        /// <summary>Gun house of a large turret, open in front for the barrels. Turns; the guns sit 1.1 m above its floor.</summary>
        public static VoxelRecipe House()
        {
            var r = new VoxelRecipe("war_house"); r.Cyl(Mat.DarkMetal, float3(0, 0, 0), float3(0, 0.3f, 0), 2.3f); r.Loft(Mat.HullDark, -2.6f, float4(1.7f, 0.8f, 0, 1.15f), 0.3f, 2.0f, float4(2.1f, 0.95f, 0, 1.2f), 0.4f); r.Cut(float3(-1.35f, 0.6f, 0.6f), float3(1.35f, 2.6f, 2.6f)); r.Box(Mat.Rust, float3(-2.2f, 1.5f, -1.6f), float3(-1.7f, 2.0f, 0.6f), 0.08f); r.Box(Mat.GlowRed, float3(-0.3f, 2.0f, -2.0f), float3(0.3f, 2.2f, -1.7f)); return r;
        }
        public static VoxelRecipe Battery()
        {
            var r = new VoxelRecipe("weapon_battery"); r.Box(Mat.DarkMetal, float3(-1.2f, -0.45f, -0.9f), float3(1.2f, 0.5f, 1.2f), 0.15f); foreach (float x in new[] { -0.62f, 0.62f }) { r.Cyl(Mat.HullDark, float3(x, 0, 1.0f), float3(x, 0, 3.0f), 0.42f, 0.34f); r.Cyl(Mat.BareMetal, float3(x, 0, 2.8f), float3(x, 0, 6.6f), 0.26f, 0.22f, 0.12f); r.Cyl(Mat.DarkMetal, float3(x, 0, 6.3f), float3(x, 0, 7.0f), 0.36f, 0.36f, 0.14f); } return r;
        }
        public static VoxelRecipe Flak()
        {
            var r = new VoxelRecipe("weapon_flak"); r.Box(Mat.DarkMetal, float3(-0.42f, -0.24f, -0.55f), float3(0.42f, 0.26f, 0.4f), 0.06f); r.Cyl(Mat.Hazard, float3(-0.62f, 0, -0.35f), float3(-0.42f, 0, -0.35f), 0.26f); r.Cyl(Mat.Hazard, float3(0.42f, 0, -0.35f), float3(0.62f, 0, -0.35f), 0.26f); foreach (float x in new[] { -0.26f, 0.26f }) foreach (float y in new[] { -0.12f, 0.12f }) { r.Cyl(Mat.BareMetal, float3(x, y, 0.35f), float3(x, y, 1.45f), 0.05f); r.Cyl(Mat.DarkMetal, float3(x, y, 1.3f), float3(x, y, 1.5f), 0.075f); } return r;
        }
        public static VoxelRecipe Chain()
        {
            var r = new VoxelRecipe("weapon_chain"); r.Box(Mat.HullDark, float3(-0.34f, -0.24f, -0.7f), float3(0.34f, 0.26f, 0.5f), 0.07f); foreach (float x in new[] { -0.18f, 0.18f }) { r.Cyl(Mat.BareMetal, float3(x, 0, 0.45f), float3(x, 0, 1.8f), 0.075f); r.Box(Mat.DarkMetal, float3(x - 0.12f, -0.12f, 0.5f), float3(x + 0.12f, 0.12f, 0.95f), 0.03f); r.Cyl(Mat.DarkMetal, float3(x, 0, 1.65f), float3(x, 0, 1.9f), 0.12f); } r.Box(Mat.StationAccent, float3(-0.36f, 0.1f, -0.5f), float3(0.36f, 0.2f, 0.1f)); return r;
        }
        /// <summary>What is left where something used to stand.</summary>
        public static VoxelRecipe Ruin()
        {
            var r = new VoxelRecipe("war_ruin"); r.Cyl(Mat.DarkMetal, float3(0, -0.4f, 0), float3(0, 0.35f, 0), 1.7f, 1.4f); r.Cut(float3(-0.7f, 0.0f, -0.9f), float3(1.0f, 1, 0.8f)); r.Box(Mat.GlowAmber, float3(-0.5f, -0.2f, -0.6f), float3(0.7f, 0.05f, 0.5f)); var q = new Random(9); for (int i = 0; i < 9; i++) { math.sincos(i * 0.7f, out float s, out float c); r.BoxRot(i % 3 == 0 ? Mat.Rust : Mat.DarkMetal, float3(c * 1.3f, q.NextFloat(0.4f, 0.9f), s * 1.3f), float3(0.16f, q.NextFloat(0.8f, 1.9f), q.NextFloat(0.4f, 0.9f)), q.NextFloat3(-40, 40)); } return r;
        }
    }
}
