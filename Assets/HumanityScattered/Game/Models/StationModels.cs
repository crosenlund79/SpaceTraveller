using System.Collections.Generic;
using HumanityScattered.Voxels;
using Unity.Mathematics;
using UnityEngine;
using static Unity.Mathematics.math;

namespace HumanityScattered.Models
{
    /// <summary>"Kessler 7": reusable industrial modules and the layout that assembles them into an outpost.</summary>
    public static class StationModels
    {
        public struct Placement { public string model; public Vector3 position; public Vector3 euler; public bool ring; public bool collide; }

        public const float RingRadius = 36, RingHeight = 17;
        /// <summary>Centre of the pad deck surface, station space. Ships land facing the control tower (-Z).</summary>
        public static readonly Vector3 PadCenter = new Vector3(0, -8, 58);
        public static readonly Vector3 HoldPoint = new Vector3(0, 6, 118);

        public static void Register()
        {
            void Add(string id, System.Func<VoxelRecipe> make, float cell, int lods) => ModelLibrary.Register(id, new ModelLibrary.Entry { make = make, cell = cell, lods = lods });
            Add("st_core", Core, 0.2f, 3); Add("st_pad", Pad, 0.125f, 3); Add("st_truss", Truss, 0.15f, 3); Add("st_silo", Silo, 0.2f, 3);
            Add("st_refinery", Refinery, 0.2f, 3); Add("st_ring", RingSegment, 0.2f, 3); Add("st_spoke", Spoke, 0.2f, 2); Add("st_radiator", Radiator, 0.2f, 2);
            Add("st_rig", MiningRig, 0.2f, 3); Add("st_container", Container, 0.1f, 2); Add("st_mast", Mast, 0.15f, 2); Add("st_gangway", Gangway, 0.05f, 2);
            Add("st_anchor_rock", AnchorRock, 0.036f, 3);
        }

        public static List<Placement> Layout()
        {
            var l = new List<Placement>();
            void P(string m, float x, float y, float z, float yaw = 0, float pitch = 0, float roll = 0, bool collide = true) => l.Add(new Placement { model = m, position = new Vector3(x, y, z), euler = new Vector3(pitch, yaw, roll), collide = collide });
            P("st_core", 0, 0, 0);
            P("st_mast", 0, 33, 0);
            // Docking arm
            P("st_truss", 0, -11, 9); P("st_truss", 0, -11, 25);
            P("st_pad", PadCenter.x, PadCenter.y, PadCenter.z);
            // Ore silos in two rows
            for (int i = 0; i < 3; i++) { P("st_silo", -20 - i * 13.5f, -14, 7.5f); P("st_silo", -20 - i * 13.5f, -14, -7.5f); }
            P("st_truss", -9, -2, 0, -90); P("st_truss", -25, -2, 0, -90); P("st_truss", -41, -2, 0, -90);
            // Processing
            P("st_refinery", 0, -8, -26);
            // Radiators
            P("st_truss", 9, -6, 0, 90); P("st_truss", 25, -6, 0, 90);
            for (int i = 0; i < 3; i++) { P("st_radiator", 18 + i * 10, -6, 2.5f, 0); P("st_radiator", 18 + i * 10, -6, -2.5f, 180); }
            // Habitat ring: twelve identical segments, spun slowly
            for (int i = 0; i < 12; i++) l.Add(new Placement { model = "st_ring", position = Quaternion.Euler(0, i * 30, 0) * new Vector3(0, 0, RingRadius), euler = new Vector3(0, i * 30, 0), ring = true, collide = true });
            for (int i = 0; i < 4; i++) l.Add(new Placement { model = "st_spoke", position = Vector3.zero, euler = new Vector3(0, i * 90, 0), ring = true, collide = true });
            // Mining rigs reaching into the captured rock below
            P("st_rig", 13, -44, 10, 40); P("st_rig", -15, -44, 6, -70); P("st_rig", 2, -44, -17, 180);
            // Freight waiting for pickup
            int k = 0;
            for (int y = 0; y < 2; y++) for (int z = 0; z < 4; z++) { if ((k++ * 7) % 5 == 1) continue; P("st_container", -10.6f - y * 0.1f, PadCenter.y + 0.05f + y * 2.65f, PadCenter.z - 9 + z * 6.3f, 0); }
            return l;
        }

        static void Windows(VoxelRecipe r, float3 lo, float3 step, int n, float3 size, int seed)
        {
            for (int i = 0; i < n; i++)
            {
                float3 p = lo + step * i; bool lit = hash(int2(i, seed)) % 5 != 0;
                r.Paint(Mat.StationDark, p - 0.2f, p + size + 0.2f); r.Paint(lit ? Mat.GlowWindow : Mat.ScreenGlass, p, p + size);
            }
        }

        static VoxelRecipe Core()
        {
            var r = new VoxelRecipe("st_core");
            r.Cyl(Mat.StationPaint, float3(0, -30, 0), float3(0, 26, 0), 6.4f);
            r.Cyl(Mat.StationDark, float3(0, -34, 0), float3(0, -30, 0), 5.0f, 6.4f);
            r.Cyl(Mat.StationDark, float3(0, 26, 0), float3(0, 31, 0), 6.4f, 4.0f);
            r.Cyl(Mat.StationPaint, float3(0, 31, 0), float3(0, 34, 0), 3.4f);
            // Collars
            foreach (float y in new[] { -28f, -18f, -2f, 8f, 24f }) { r.Cyl(Mat.StationDark, float3(0, y, 0), float3(0, y + 1.6f, 0), 7.2f); r.Cyl(Mat.StationAccent, float3(0, y + 0.6f, 0), float3(0, y + 1.0f, 0), 7.3f); }
            // Hub for the rotating ring
            r.Cyl(Mat.DarkMetal, float3(0, 13, 0), float3(0, 21, 0), 7.6f); r.Cyl(Mat.BareMetal, float3(0, 13.8f, 0), float3(0, 14.4f, 0), 7.9f); r.Cyl(Mat.BareMetal, float3(0, 19.6f, 0), float3(0, 20.2f, 0), 7.9f);
            // Command deck
            r.Loft(Mat.StationPaint, 4.5f, float4(6.5f, 2.6f, 0, 4.2f), 1.0f, 10.5f, float4(4.6f, 1.8f, 0, 4.0f), 0.8f);
            r.Paint(Mat.GlowWindow, float3(-4.2f, 3.6f, 10.0f), float3(4.2f, 4.8f, 10.8f)); for (int i = -3; i <= 3; i++) r.Paint(Mat.StationDark, float3(i * 1.2f - 0.1f, 3.4f, 9.8f), float3(i * 1.2f + 0.1f, 5, 11));
            // Equipment blocks around the drum
            for (int i = 0; i < 8; i++)
            {
                float a = i * PI / 4 + 0.39f; float3 d = float3(cos(a), 0, sin(a)); float y = -25 + (i * 5 % 3) * 2.2f;
                r.BoxRot(i % 3 == 0 ? Mat.StationAccent : Mat.StationDark, d * 6.6f + float3(0, y, 0), float3(2.2f, 5, 3.0f), float3(0, -degrees(a), 0), 0.2f);
                r.BoxRot(Mat.BareMetal, d * 7.7f + float3(0, y + 1, 0), float3(0.6f, 1.4f, 1.8f), float3(0, -degrees(a), 0), 0.1f);
                r.Pipe(i % 2 == 0 ? Mat.Rust : Mat.BareMetal, 0.3f, d * 6.7f + float3(0, -17, 0), d * 6.7f + float3(0, -2, 0));
            }
            // Window bands: rows of cabins, some dark
            for (int band = 0; band < 3; band++)
                for (int i = 0; i < 28; i++)
                {
                    float a = i * PI * 2 / 28; float3 d = float3(cos(a), 0, sin(a)) * 6.4f + float3(0, 1.2f + band * 2.1f + (band == 2 ? 6 : 0), 0);
                    bool lit = hash(int2(i, band + 11)) % 4 != 0;
                    r.Box(lit ? Mat.GlowWindow : Mat.ScreenGlass, d - 0.42f, d + 0.42f, 0, OpMode.Paint);
                }
            for (int i = 0; i < 4; i++) { float a = i * PI / 2 + 0.78f; float3 d = float3(cos(a), 0, sin(a)); r.Box(Mat.GlowFlood, d * 7.2f + float3(-0.3f, -1.6f, -0.3f), d * 7.2f + float3(0.3f, -1.2f, 0.3f)); r.Spot(d * 8.0f + float3(0, -1.8f, 0), float3(-d.x * 0.25f, -1, -d.z * 0.25f), "#FFE2B8", 60, 30, 110, 0.3f); }
            r.Light(float3(0, 7.6f, 9), "#FFD9A0", 16, 12, 0.4f);
            return r;
        }

        static VoxelRecipe Pad()
        {
            var r = new VoxelRecipe("st_pad");
            // Deck, 26 x 30 m, surface at y = 0
            r.Box(Mat.StationDark, float3(-13, -1.6f, -15), float3(13, 0, 15), 0.1f);
            r.Box(Mat.StationPaint, float3(-9, -0.25f, -11), float3(9, 0, 13));
            r.Paint(Mat.StationDark, float3(-7.6f, -0.3f, -9.6f), float3(7.6f, 0.1f, 11.6f));
            r.Paint(Mat.Hazard, float3(-9, -0.3f, 12.4f), float3(9, 0.1f, 13)); r.Paint(Mat.Hazard, float3(-9, -0.3f, -11), float3(9, 0.1f, -10.4f));
            r.Mirrored(() => r.Paint(Mat.Hazard, float3(8.4f, -0.3f, -11), float3(9, 0.1f, 13)));
            // Centre line and landing cross
            for (int i = 0; i < 6; i++) r.Paint(Mat.White, float3(-0.15f, -0.2f, 2 + i * 1.6f), float3(0.15f, 0.1f, 3 + i * 1.6f));
            r.Paint(Mat.White, float3(-2.2f, -0.2f, -0.15f), float3(2.2f, 0.1f, 0.15f)); r.Paint(Mat.White, float3(-0.15f, -0.2f, -2.2f), float3(0.15f, 0.1f, 1.2f));
            for (int i = 0; i < 5; i++) r.Cut(float3(-7, -0.12f, -8 + i * 4f), float3(7, 0.1f, -7.8f + i * 4f));
            // Clamps the skids rest on
            r.Mirrored(() => { r.Box(Mat.BareMetal, float3(1.1f, 0, 1.0f), float3(1.9f, 0.05f, 4.4f)); r.Box(Mat.BareMetal, float3(1.1f, 0, -3.6f), float3(1.9f, 0.05f, 0.2f)); });
            // Edge beams with recessed lights
            r.Mirrored(() =>
            {
                r.Box(Mat.StationAccent, float3(12.2f, -1.2f, -15), float3(13.4f, 0.5f, 15), 0.1f);
                for (int i = 0; i < 9; i++) { float z = -14 + i * 3.4f; r.Box(Mat.GlowAmber, float3(12.05f, 0.05f, z), float3(12.25f, 0.3f, z + 0.5f)); r.Light(float3(11.7f, 0.35f, z + 0.25f), "#FF9A2E", 1.2f, 4.5f, 0.1f); }
                // Floodlight gantries
                r.Box(Mat.DarkMetal, float3(12.3f, 0.4f, 10), float3(13, 8.6f, 10.7f), 0.08f); r.Box(Mat.DarkMetal, float3(12.3f, 0.4f, -7), float3(13, 8.6f, -6.3f), 0.08f);
                r.Pipe(Mat.DarkMetal, 0.14f, float3(12.65f, 0.6f, 9.8f), float3(12.65f, 8.2f, -6)); r.Pipe(Mat.DarkMetal, 0.14f, float3(12.65f, 8.2f, 9.8f), float3(12.65f, 0.6f, -6));
                r.Box(Mat.DarkMetal, float3(12.3f, 8.2f, -7), float3(13, 8.8f, 10.7f), 0.08f);
                foreach (float z in new[] { 8.5f, 1.8f, -5f })
                {
                    r.Box(Mat.DarkMetal, float3(11.3f, 8.0f, z - 0.7f), float3(12.5f, 8.7f, z + 0.7f), 0.1f); r.Box(Mat.GlowFlood, float3(11.35f, 7.9f, z - 0.55f), float3(12.3f, 8.05f, z + 0.55f));
                    r.Spot(float3(11.6f, 7.6f, z), float3(-0.75f, -1, 0), "#FFE9CC", 72, 24, 105, 0.3f);
                }
            });
            // Control tower and end wall
            r.Box(Mat.StationPaint, float3(-11, -0.2f, -15), float3(11, 7, -11.6f), 0.15f);
            r.Box(Mat.StationDark, float3(-11.2f, 3.4f, -15), float3(11.2f, 3.9f, -11.4f)); r.Paint(Mat.StationAccent, float3(-12, 0.8f, -12), float3(12, 1.5f, -11));
            r.Loft(Mat.StationPaint, -15, float4(4.5f, 2.2f, 0, 8.6f), 0.5f, -10.6f, float4(4.0f, 1.7f, 0, 8.6f), 0.5f);
            r.Paint(Mat.GlowWindow, float3(-3.6f, 8.2f, -10.9f), float3(3.6f, 9.5f, -10.4f)); for (int i = -2; i <= 2; i++) r.Paint(Mat.StationDark, float3(i * 1.4f - 0.1f, 8, -11), float3(i * 1.4f + 0.1f, 9.7f, -10));
            r.Light(float3(0, 8.4f, -9.6f), "#FFD9A0", 10, 9, 0.3f);
            // Big cargo door
            r.Cut(float3(-3.2f, 0, -11.75f), float3(3.2f, 5.4f, -11.4f)); r.Box(Mat.StationDark, float3(-3.0f, 0, -12), float3(3.0f, 5.2f, -11.68f)); for (int i = 0; i < 6; i++) r.Cut(float3(-2.9f, 0.7f + i * 0.8f, -11.8f), float3(2.9f, 0.8f + i * 0.8f, -11.6f));
            r.Paint(Mat.Hazard, float3(-3.6f, 0, -11.9f), float3(-3.1f, 5.6f, -11.3f)); r.Paint(Mat.Hazard, float3(3.1f, 0, -11.9f), float3(3.6f, 5.6f, -11.3f)); r.Paint(Mat.Hazard, float3(-3.6f, 5.3f, -11.9f), float3(3.6f, 5.7f, -11.3f));
            // Gangway house on +X: where the ship's port hatch ends up
            r.Box(Mat.StationPaint, float3(8.4f, 0, -3.2f), float3(12.4f, 4.4f, 2.2f), 0.12f); r.Box(Mat.StationDark, float3(8.2f, 0, -1.7f), float3(8.6f, 3.6f, 0.7f), 0.05f); r.Paint(Mat.StationAccent, float3(8.2f, 3.8f, -3.3f), float3(12.6f, 4.2f, 2.3f));
            r.Cut(float3(8.0f, 0.9f, -1.35f), float3(12.0f, 3.5f, 0.25f));
            r.Paint(Mat.GlowWindow, float3(8.2f, 2.6f, 1.2f), float3(8.6f, 3.3f, 1.9f)); r.Paint(Mat.GlowWindow, float3(8.2f, 2.6f, -2.8f), float3(8.6f, 3.3f, -2.1f));
            // Underside structure and pipes
            for (int i = 0; i < 5; i++) r.Box(Mat.DarkMetal, float3(-12, -2.8f, -14 + i * 6.6f), float3(12, -1.5f, -13.2f + i * 6.6f), 0.1f);
            r.Mirrored(() => { r.Box(Mat.DarkMetal, float3(5, -3.2f, -15), float3(6.2f, -1.5f, 14), 0.1f); r.Pipe(Mat.Rust, 0.3f, float3(8.4f, -2.4f, -15), float3(8.4f, -2.4f, 12), float3(8.4f, -1.5f, 12)); });
            r.Cyl(Mat.StationAccent, float3(-9.5f, 0, -9.5f), float3(-9.5f, 2.6f, -9.5f), 0.9f); r.Cyl(Mat.StationPaint, float3(-7.2f, 0, -9.7f), float3(-7.2f, 2.2f, -9.7f), 0.8f);
            r.Box(Mat.StationAccent, float3(6.0f, 0, -10.8f), float3(7.8f, 1.5f, -9.4f), 0.1f);
            return r;
        }

        static VoxelRecipe Truss()
        {
            var r = new VoxelRecipe("st_truss"); const float L = 16, h = 2;
            r.Mirrored(() => { r.Box(Mat.StationDark, float3(h - 0.3f, h - 0.3f, 0), float3(h + 0.15f, h + 0.15f, L)); r.Box(Mat.StationDark, float3(h - 0.3f, -h - 0.15f, 0), float3(h + 0.15f, -h + 0.3f, L)); });
            for (int i = 0; i <= 4; i++) { float z = i * 4; float a = i == 4 ? z - 0.4f : z; r.Box(Mat.StationDark, float3(-h, h - 0.3f, a), float3(h, h + 0.1f, a + 0.4f)); r.Box(Mat.StationDark, float3(-h, -h - 0.1f, a), float3(h, -h + 0.3f, a + 0.4f)); r.Mirrored(() => r.Box(Mat.StationDark, float3(h - 0.3f, -h, a), float3(h + 0.1f, h, a + 0.4f))); }
            for (int i = 0; i < 4; i++) { float z = i * 4 + 0.2f, s = i % 2 == 0 ? 1 : -1; r.Mirrored(() => r.Pipe(Mat.BareMetal, 0.16f, float3(h - 0.05f, -h * s, z), float3(h - 0.05f, h * s, z + 4))); r.Pipe(Mat.BareMetal, 0.16f, float3(-h * s, h, z), float3(h * s, h, z + 4)); }
            r.Pipe(Mat.Rust, 0.38f, float3(-0.7f, -0.9f, 0), float3(-0.7f, -0.9f, L)); r.Pipe(Mat.StationAccent, 0.3f, float3(0.6f, -1.0f, 0), float3(0.6f, -1.0f, L)); r.Pipe(Mat.StationPaint, 0.5f, float3(0.1f, 0.4f, 0), float3(0.1f, 0.4f, L));
            r.Box(Mat.GlowFlood, float3(-0.3f, -h - 0.4f, 7.7f), float3(0.3f, -h - 0.1f, 8.3f)); r.Light(float3(0, 0.0f, 8), "#FFD9A8", 7, 10, 0.3f);
            return r;
        }

        static VoxelRecipe Silo()
        {
            var r = new VoxelRecipe("st_silo");
            r.Cyl(Mat.StationPaint, float3(0, -11, 0), float3(0, 11, 0), 5.6f); r.Ball(Mat.StationPaint, float3(0, 11, 0), float3(5.6f, 2.4f, 5.6f)); r.Cyl(Mat.StationDark, float3(0, -15, 0), float3(0, -11, 0), 2.0f, 5.6f);
            r.Cyl(Mat.StationAccent, float3(0, 5, 0), float3(0, 7.4f, 0), 5.7f); r.Cyl(Mat.Rust, float3(0, -10.4f, 0), float3(0, -8.8f, 0), 5.68f);
            for (int i = 0; i < 5; i++) r.Ring(Mat.StationDark, float3(0, -8 + i * 4.4f, 0), float3(0, 1, 0), 5.7f, 0.22f);
            for (int i = 0; i < 6; i++) { float a = i * PI / 3; float3 d = float3(cos(a), 0, sin(a)); r.Pipe(Mat.StationDark, 0.24f, d * 5.75f + float3(0, -11, 0), d * 5.75f + float3(0, 10.6f, 0)); }
            r.Pipe(Mat.BareMetal, 0.35f, float3(0, 13, 0), float3(0, 14.6f, 0), float3(3, 14.6f, 0), float3(6.4f, 11, 0), float3(6.4f, 2, 0)); r.Cyl(Mat.StationDark, float3(0, 13, 0), float3(0, 14, 0), 1.4f);
            r.Box(Mat.GlowRed, float3(-0.2f, 15.0f, -0.2f), float3(0.2f, 15.4f, 0.2f)); r.Pipe(Mat.DarkMetal, 0.12f, float3(0, 14.6f, 0), float3(0, 15.1f, 0)); r.Light(float3(0, 15.9f, 0), "#FF3A1E", 5, 7, 0.2f);
            r.Box(Mat.GlowFlood, float3(-0.4f, 2.4f, 5.9f), float3(0.4f, 2.8f, 6.3f)); r.Box(Mat.DarkMetal, float3(-0.5f, 2.8f, 5.4f), float3(0.5f, 3.1f, 6.4f)); r.Spot(float3(0, 2.2f, 7.2f), float3(0, -1, -0.45f), "#FFE2B8", 40, 18, 120, 0.3f);
            return r;
        }

        static VoxelRecipe Refinery()
        {
            var r = new VoxelRecipe("st_refinery");
            r.Box(Mat.StationDark, float3(-11, -8, -12), float3(11, -5, 12), 0.2f); r.Box(Mat.StationPaint, float3(-9, -5, -9), float3(2, 6, 6), 0.3f); r.Box(Mat.StationAccent, float3(-9.2f, 3, -9.2f), float3(2.2f, 4.2f, 6.2f), 0.1f);
            r.Box(Mat.StationDark, float3(-7, 6, -7), float3(0, 9, 3), 0.3f); r.Box(Mat.StationPaint, float3(3.5f, -5, -10), float3(10, 0.5f, -1), 0.3f); r.Box(Mat.StationDark, float3(-3, -6, 6), float3(3, 2, 20), 0.3f);
            r.Cyl(Mat.StationPaint, float3(6.5f, -5, 6), float3(6.5f, 9, 6), 3.2f); r.Ball(Mat.StationPaint, float3(6.5f, 9, 6), float3(3.2f, 1.6f, 3.2f)); r.Cyl(Mat.Rust, float3(6.5f, 1, 6), float3(6.5f, 2.4f, 6), 3.3f);
            r.Cyl(Mat.Rust, float3(-6, 9, -5), float3(-6, 19, -5), 1.1f, 0.9f); r.Cyl(Mat.StationDark, float3(-3, 9, -5), float3(-3, 16.5f, -5), 0.9f, 0.7f); r.Cyl(Mat.StationAccent, float3(-6, 16, -5), float3(-6, 17.4f, -5), 1.15f);
            for (int i = 0; i < 6; i++) r.Pipe(i % 2 == 0 ? Mat.Rust : Mat.BareMetal, 0.34f, float3(-8 + i * 1.7f, 0.5f - i * 0.6f, 5.8f), float3(-8 + i * 1.7f, 0.5f - i * 0.6f, 9.2f), float3(-8 + i * 1.7f, -5.4f, 9.2f));
            r.Pipe(Mat.BareMetal, 0.5f, float3(2, 1, -6), float3(6.5f, 1, -6), float3(6.5f, 4, -2), float3(6.5f, 4, 3)); r.Pipe(Mat.Rust, 0.4f, float3(-9.6f, -4, 5), float3(-9.6f, 5, 5), float3(-9.6f, 5, -8), float3(-9.6f, -4, -8));
            // Furnace mouth: the glow that marks the plant from afar
            r.Cut(float3(4.6f, -3.6f, -10.4f), float3(8.9f, -1.0f, -8.8f)); r.Box(Mat.GlowAmber, float3(4.6f, -3.6f, -9.0f), float3(8.9f, -1.0f, -8.7f)); for (int i = 0; i < 4; i++) r.Box(Mat.DarkMetal, float3(5.2f + i, -3.6f, -10.0f), float3(5.4f + i, -1, -9.7f)); r.Light(float3(6.7f, -2.2f, -11.2f), "#FF7A20", 40, 14, 0.8f);
            for (int i = 0; i < 6; i++) { r.Paint(hash(int2(i, 5)) % 3 != 0 ? Mat.GlowWindow : Mat.ScreenGlass, float3(-8 + i * 1.6f, 1, 5.6f), float3(-7.2f + i * 1.6f, 1.8f, 6.2f)); r.Paint(hash(int2(i, 6)) % 3 != 0 ? Mat.GlowWindow : Mat.ScreenGlass, float3(-9.2f, 1, -8 + i * 2.2f), float3(-8.6f, 1.8f, -7 + i * 2.2f)); }
            r.Box(Mat.GlowFlood, float3(-4, 5.2f, 6.1f), float3(-3, 5.5f, 6.6f)); r.Spot(float3(-3.5f, 4.9f, 7.6f), float3(0, -1, -0.35f), "#FFE2B8", 50, 20, 120, 0.3f); r.Spot(float3(-10.8f, 5, -1), float3(0.35f, -1, 0), "#FFE2B8", 50, 20, 120, 0.3f);
            r.Box(Mat.GlowRed, float3(-6.2f, 19.2f, -5.2f), float3(-5.8f, 19.6f, -4.8f)); r.Pipe(Mat.DarkMetal, 0.1f, float3(-6, 18.8f, -5), float3(-6, 19.3f, -5));
            return r;
        }

        static VoxelRecipe RingSegment()
        {
            var r = new VoxelRecipe("st_ring"); float half = RingRadius * tan(PI / 12) + 0.6f;
            r.Box(Mat.StationPaint, float3(-half, -2.6f, -2.4f), float3(half, 2.6f, 2.4f), 0.6f); r.Box(Mat.StationDark, float3(-half, -1.0f, -2.8f), float3(half, 1.0f, 2.8f), 0.2f); r.Box(Mat.StationDark, float3(-0.9f, -2.9f, -2.7f), float3(0.9f, 2.9f, 2.7f), 0.2f);
            r.Box(Mat.StationAccent, float3(-half, 1.7f, -2.5f), float3(half, 2.1f, 2.5f));
            for (int i = 0; i < 9; i++) { float x = -8 + i * 1.9f; if (abs(x) < 1.2f) continue; bool lit = hash(int2(i, 3)) % 3 != 0; r.Paint(lit ? Mat.GlowWindow : Mat.ScreenGlass, float3(x, -0.4f, 2.5f), float3(x + 1.1f, 0.5f, 3)); r.Paint(i % 3 != 1 ? Mat.GlowWindow : Mat.ScreenGlass, float3(x, -0.4f, -3), float3(x + 1.1f, 0.5f, -2.5f)); }
            r.Box(Mat.DarkMetal, float3(3, 2.5f, -1), float3(6, 3.3f, 1), 0.1f); r.Box(Mat.BareMetal, float3(-6, 2.5f, -0.8f), float3(-4, 3.0f, 0.8f), 0.1f);
            return r;
        }

        static VoxelRecipe Spoke()
        {
            var r = new VoxelRecipe("st_spoke");
            r.Box(Mat.StationDark, float3(-1.1f, -1.1f, 7), float3(1.1f, 1.1f, RingRadius - 2), 0.3f); r.Box(Mat.StationPaint, float3(-1.4f, -0.7f, 9), float3(1.4f, 0.7f, RingRadius - 4), 0.2f);
            for (int i = 0; i < 5; i++) r.Box(Mat.StationAccent, float3(-1.5f, -1.2f, 11 + i * 4.5f), float3(1.5f, 1.2f, 11.6f + i * 4.5f), 0.1f);
            r.Pipe(Mat.Rust, 0.25f, float3(1.5f, -0.9f, 7), float3(1.5f, -0.9f, RingRadius - 2)); return r;
        }

        static VoxelRecipe Radiator()
        {
            var r = new VoxelRecipe("st_radiator");
            r.Box(Mat.DarkMetal, float3(-0.5f, -0.5f, 0), float3(0.5f, 0.5f, 30), 0.1f);
            for (int i = 0; i < 5; i++) { float z = 2 + i * 5.6f; r.Box(Mat.White, float3(-4, -0.2f, z), float3(4, 0.2f, z + 5)); for (int k = 0; k < 6; k++) r.Box(Mat.BareMetal, float3(-3.6f + k * 1.4f, -0.4f, z), float3(-3.4f + k * 1.4f, 0.4f, z + 5)); r.Box(Mat.StationDark, float3(-4.1f, -0.3f, z - 0.2f), float3(4.1f, 0.3f, z + 0.2f)); }
            r.Box(Mat.GlowRed, float3(-0.2f, 0.4f, 29.4f), float3(0.2f, 0.8f, 29.8f)); return r;
        }

        static VoxelRecipe MiningRig()
        {
            // Drill derrick; origin at the top bracket, bit reaches 34 m down.
            var r = new VoxelRecipe("st_rig");
            r.Box(Mat.StationDark, float3(-4, -2, -4), float3(4, 2, 4), 0.3f); r.Box(Mat.StationAccent, float3(-4.2f, -0.6f, -4.2f), float3(4.2f, 0.6f, 4.2f), 0.2f); r.Box(Mat.StationPaint, float3(-3, 2, -2), float3(1, 6, 3), 0.3f); r.Paint(Mat.GlowWindow, float3(-2.6f, 4, 2.7f), float3(0.6f, 5, 3.3f));
            r.Mirrored(() => { r.Pipe(Mat.StationDark, 0.45f, float3(3.4f, -2, 3.4f), float3(1.8f, -26, 1.8f)); r.Pipe(Mat.StationDark, 0.45f, float3(3.4f, -2, -3.4f), float3(1.8f, -26, -1.8f)); for (int i = 0; i < 3; i++) { float y = -6 - i * 7, w = 3.1f - i * 0.45f; r.Pipe(Mat.BareMetal, 0.2f, float3(w, y, -w), float3(w - 0.4f, y - 6, w)); } });
            for (int i = 0; i < 4; i++) { float y = -6 - i * 6.5f, w = 3.2f - i * 0.4f; r.Box(Mat.StationDark, float3(-w, y, -w), float3(w, y + 0.5f, -w + 0.5f)); r.Box(Mat.StationDark, float3(-w, y, w - 0.5f), float3(w, y + 0.5f, w)); }
            r.Cyl(Mat.BareMetal, float3(0, -30, 0), float3(0, -2, 0), 0.8f); r.Cyl(Mat.Rust, float3(0, -29, 0), float3(0, -25, 0), 1.8f, 1.5f); r.Cyl(Mat.DarkMetal, float3(0, -34, 0), float3(0, -29, 0), 0.4f, 1.9f);
            r.Box(Mat.GlowFlood, float3(-0.6f, -2.5f, 4), float3(0.6f, -2.0f, 4.6f)); r.Spot(float3(0, -3.2f, 5.4f), float3(0, -1, -0.2f), "#FFE2B8", 110, 36, 90, 0.3f); r.Box(Mat.GlowAmber, float3(-4.4f, 0.8f, 3.6f), float3(-4.0f, 1.2f, 4.0f)); r.Light(float3(0, -24, 3), "#FFB060", 22, 13, 0.3f);
            return r;
        }

        static VoxelRecipe Container()
        {
            var r = new VoxelRecipe("st_container");
            r.Box(Mat.StationDark, float3(-1.25f, 0, 0), float3(1.25f, 2.6f, 6), 0.05f); r.Box(Mat.StationAccent, float3(-1.2f, 0.2f, 0.2f), float3(1.2f, 2.65f, 5.8f)); r.Mirrored(() => { for (int i = 0; i < 14; i++) r.Box(Mat.StationAccent, float3(1.15f, 0.25f, 0.35f + i * 0.4f), float3(1.3f, 2.35f, 0.55f + i * 0.4f)); });
            r.Paint(Mat.White, float3(-1.4f, 1.0f, 2.3f), float3(1.4f, 1.7f, 3.7f)); r.Mirrored(() => { r.Pipe(Mat.BareMetal, 0.05f, float3(0.4f, 0.3f, 6), float3(0.4f, 2.3f, 6)); }); return r;
        }

        static VoxelRecipe Mast()
        {
            var r = new VoxelRecipe("st_mast");
            r.Cyl(Mat.StationDark, float3(0, 0, 0), float3(0, 3, 0), 1.6f, 1.1f); r.Pipe(Mat.BareMetal, 0.35f, float3(0, 2, 0), float3(0, 24, 0)); r.Pipe(Mat.BareMetal, 0.18f, float3(0, 24, 0), float3(0, 30, 0)); r.Box(Mat.GlowRed, float3(-0.3f, 30, -0.3f), float3(0.3f, 30.6f, 0.3f));
            for (int i = 0; i < 5; i++) { float y = 6 + i * 4, w = 4 - i * 0.55f; r.Pipe(Mat.BareMetal, 0.13f, float3(-w, y, 0), float3(w, y, 0)); r.Pipe(Mat.BareMetal, 0.13f, float3(0, y + 1.6f, -w), float3(0, y + 1.6f, w)); }
            r.Cyl(Mat.StationPaint, float3(0, 8, 1), float3(0, 9.2f, 2.8f), 0.6f, 3.0f); r.Cyl(Mat.Air, float3(0, 8.6f, 1.9f), float3(0, 9.4f, 3.1f), 0.5f, 2.9f, 0, OpMode.Cut); r.Pipe(Mat.BareMetal, 0.1f, float3(0, 8.4f, 1.6f), float3(0, 10.4f, 4.6f)); return r;
        }

        /// <summary>Telescoping docking tunnel. Open end at the origin, running along +X; floor surface at y = 0.</summary>
        static VoxelRecipe Gangway()
        {
            var r = new VoxelRecipe("st_gangway");
            r.Box(Mat.StationPaint, float3(0.15f, -0.2f, -0.7f), float3(5.8f, 2.25f, 0.7f), 0.08f); for (int i = 0; i < 6; i++) r.Box(Mat.StationDark, float3(0.4f + i * 0.95f, -0.28f, -0.78f), float3(0.6f + i * 0.95f, 2.33f, 0.78f), 0.05f);
            r.Box(Mat.Rubber, float3(0, -0.15f, -0.62f), float3(0.25f, 2.15f, 0.62f), 0.05f);
            r.Paint(Mat.CabinTrim, float3(0, -0.1f, -0.55f), float3(5.5f, 2.15f, 0.55f)); r.Cut(float3(-0.1f, 0, -0.45f), float3(5.2f, 2.05f, 0.45f)); r.Paint(Mat.Grating, float3(0, -0.15f, -0.5f), float3(5.3f, 0, 0.5f));
            r.Box(Mat.StationDark, float3(5.15f, 0, -0.5f), float3(5.35f, 2.1f, 0.5f)); r.Box(Mat.Hazard, float3(5.1f, 0.85f, -0.45f), float3(5.2f, 1.05f, 0.45f)); r.Box(Mat.GlowRed, float3(5.1f, 1.7f, -0.1f), float3(5.17f, 1.8f, 0.1f)); r.Box(Mat.ScreenGlass, float3(5.1f, 1.25f, -0.25f), float3(5.17f, 1.6f, 0.25f));
            for (int i = 0; i < 3; i++) { float x = 0.9f + i * 1.7f; r.Box(Mat.GlowCool, float3(x, 2.0f, -0.12f), float3(x + 0.6f, 2.06f, 0.12f)); r.Light(float3(x + 0.3f, 1.9f, 0), "#CFE2FF", 0.8f, 3, 0.1f); }
            r.Light(float3(4.9f, 1.7f, 0), "#FF3A1E", 0.12f, 1.5f, 0.04f); return r;
        }

        static VoxelRecipe AnchorRock()
        {
            var r = new VoxelRecipe("st_anchor_rock");
            r.RockBody(Mat.Rock, 0, float3(0.95f, 0.72f, 0.85f), float4(21, 1.1f, 1.1f, 0.7f), 0);
            r.Ball(Mat.RockDark, float3(0.2f, 0.55f, 0.1f), float3(0.45f, 0.3f, 0.4f), OpMode.Paint); r.Ball(Mat.Ore, float3(0.25f, 0.6f, 0.18f), float3(0.13f, 0.2f, 0.13f), OpMode.Paint); r.Ball(Mat.Ore, float3(-0.3f, 0.6f, 0.1f), float3(0.12f, 0.2f, 0.15f), OpMode.Paint); r.Ball(Mat.Ore, float3(0.0f, 0.5f, -0.35f), float3(0.15f, 0.3f, 0.12f), OpMode.Paint);
            r.Ball(Mat.Ice, float3(-0.7f, 0.0f, 0.4f), float3(0.25f, 0.3f, 0.2f), OpMode.Paint); return r;
        }
    }
}
