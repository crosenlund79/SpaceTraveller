using System.Collections.Generic;
using HumanityScattered.Voxels;
using Unity.Mathematics;
using UnityEngine;
using static Unity.Mathematics.math;

namespace HumanityScattered.Models
{
    /// <summary>
    /// Reusable exterior modules and the layouts that assemble them. Every settlement has the same landing pad, docking
    /// tunnel and concourse position; what stands around them depends on its layout.
    /// </summary>
    public static class StationModels
    {
        public struct Placement { public string model; public Vector3 position; public Vector3 euler; public bool ring; public bool collide; [Tooltip("Follows the star")] public Track track; }
        /// <summary>Dish: +Y points at the star. Wing: stays on its own +Z axis and turns its +Y face towards the star.</summary>
        public enum Track { None, Dish, Wing }
        public sealed class Assembly { public readonly List<Placement> parts = new List<Placement>(); public readonly List<Vector3> beacons = new List<Vector3>(); public Vector3 hold = HoldPoint; public bool rock; }

        public const float RingRadius = 36, RingHeight = 17;
        /// <summary>Centre of the pad deck surface, station space. Ships land facing the control tower (-Z).</summary>
        public static readonly Vector3 PadCenter = new Vector3(0, -8, 58);
        public static readonly Vector3 HoldPoint = new Vector3(0, 6, 118);
        /// <summary>Where the concourse begins, relative to the pad centre. It runs along the station's +X axis.</summary>
        public static readonly Vector3 HallOffset = new Vector3(8.2f, 1.44f, -0.55f);
        /// <summary>Height of the ground below a surface settlement, station space.</summary>
        public const float GroundY = -11;

        public static void Register()
        {
            void Add(string id, System.Func<VoxelRecipe> make, float cell, int lods) => ModelLibrary.Register(id, new ModelLibrary.Entry { make = make, cell = cell, lods = lods });
            Add("st_core", Core, 0.2f, 3); Add("st_pad", Pad, 0.125f, 3); Add("st_truss", Truss, 0.15f, 3); Add("st_silo", Silo, 0.2f, 3);
            Add("st_refinery", Refinery, 0.2f, 3); Add("st_ring", RingSegment, 0.2f, 3); Add("st_spoke", Spoke, 0.2f, 2); Add("st_radiator", Radiator, 0.2f, 2);
            Add("st_rig", MiningRig, 0.2f, 3); Add("st_container", Container, 0.1f, 2); Add("st_mast", Mast, 0.15f, 2); Add("st_gangway", Gangway, 0.05f, 2);
            Add("st_anchor_rock", AnchorRock, 0.036f, 3);
            Add("st_solar", SolarWing, 0.2f, 2); Add("st_battery", BatteryBank, 0.2f, 3); Add("st_collector", Collector, 0.2f, 3); Add("st_drum", Drum, 0.2f, 3);
            Add("st_cooling", CoolingTower, 0.2f, 3); Add("st_shield", HeatShield, 0.2f, 3); Add("st_plinth", Plinth, 0.2f, 2); Add("st_tank", CoolantTank, 0.2f, 3);
        }

        public static readonly string[] Layouts = { "kessler", "anvil", "depot", "farlight" };

        public static Assembly Layout(string id)
        {
            var r = new Assembly(); var l = r.parts;
            void P(string m, float x, float y, float z, float yaw = 0, float pitch = 0, float roll = 0) => l.Add(new Placement { model = m, position = new Vector3(x, y, z), euler = new Vector3(pitch, yaw, roll), collide = true });
            void Turning(string m, Track t, float x, float y, float z, float pitch = 0) => l.Add(new Placement { model = m, position = new Vector3(x, y, z), euler = new Vector3(pitch, 0, 0), collide = true, track = t });
            P("st_pad", PadCenter.x, PadCenter.y, PadCenter.z); r.beacons.Add(PadCenter + new Vector3(13, 8.9f, 15)); r.beacons.Add(PadCenter + new Vector3(-13, 8.9f, 15));
            // Freight waiting for pickup, clear of the concourse side
            int k = 0; for (int y = 0; y < 2; y++) for (int z = 0; z < 4; z++) { if ((k++ * 7) % 5 == 1) continue; P("st_container", -10.6f - y * 0.1f, PadCenter.y + 0.05f + y * 2.65f, PadCenter.z - 9 + z * 6.3f); }
            switch (id)
            {
                case "kessler":
                    P("st_core", 0, 0, 0); P("st_mast", 0, 33, 0); P("st_truss", 0, -11, 9); P("st_truss", 0, -11, 25);
                    for (int i = 0; i < 3; i++) { P("st_silo", -20 - i * 13.5f, -14, 7.5f); P("st_silo", -20 - i * 13.5f, -14, -7.5f); }
                    P("st_truss", -9, -2, 0, -90); P("st_truss", -25, -2, 0, -90); P("st_truss", -41, -2, 0, -90);
                    P("st_refinery", 0, -8, -26);
                    P("st_truss", 9, -6, 0, 90); P("st_truss", 25, -6, 0, 90); for (int i = 0; i < 3; i++) { P("st_radiator", 18 + i * 10, -6, 2.5f, 0); P("st_radiator", 18 + i * 10, -6, -2.5f, 180); }
                    // Habitat ring: twelve identical segments, spun slowly
                    for (int i = 0; i < 12; i++) l.Add(new Placement { model = "st_ring", position = Quaternion.Euler(0, i * 30, 0) * new Vector3(0, 0, RingRadius), euler = new Vector3(0, i * 30, 0), ring = true, collide = true });
                    for (int i = 0; i < 4; i++) l.Add(new Placement { model = "st_spoke", position = Vector3.zero, euler = new Vector3(0, i * 90, 0), ring = true, collide = true });
                    P("st_rig", 13, -44, 10, 40); P("st_rig", -15, -44, 6, -70); P("st_rig", 2, -44, -17, 180);
                    // Legs down to the captured rock, and booms carrying the drill rigs
                    P("st_truss", 0, -34, 0, 0, 90); P("st_truss", 0, -50, 0, 0, 90); P("st_truss", 0, -40, 0, 52); P("st_truss", 0, -40, 0, -68); P("st_truss", 0, -40, 0, 173);
                    Hall(P, false); r.rock = true;
                    r.beacons.AddRange(new[] { new Vector3(0, 63.6f, 0), new Vector3(-6, 11.4f, -31), new Vector3(-47, 1.4f, 7.5f), new Vector3(-47, 1.4f, -7.5f) });
                    break;

                case "depot": // solar wings, stellar concentrators and battery banks around a spine
                    for (int i = 0; i < 5; i++) P("st_truss", 0, -11, 41 - (i + 1) * 16);
                    for (int i = 0; i < 4; i++) { P("st_battery", 7.5f, -11, 24 - i * 13); P("st_battery", -7.5f, -11, 24 - i * 13, 180); }
                    foreach (int s in new[] { 1, -1 }) { for (int i = 0; i < 4; i++) P("st_truss", 2 * s + i * 16 * s, -11, -44, 90 * s); for (int i = 0; i < 4; i++) { Turning("st_solar", Track.Wing, (14 + i * 15.5f) * s, -8.6f, -44, -90); Turning("st_solar", Track.Wing, (14 + i * 15.5f) * s, -13.4f, -44, 90); } }
                    foreach (float z in new[] { -10f, -29f }) { P("st_truss", 0, -9, z, 0, -90); Turning("st_collector", Track.Dish, 0, 8.6f, z); } P("st_drum", -16, -11, 40, 90); P("st_mast", 0, -9, 14); Hall(P, false);
                    r.beacons.AddRange(new[] { new Vector3(0, 21.6f, 14), new Vector3(66, -9, -44), new Vector3(-66, -9, -44) });
                    break;

                case "farlight": // small, closed, saving heat
                    P("st_truss", 0, -11, 25); P("st_truss", 0, -11, 9); P("st_drum", 0, -11, 9, 180); P("st_drum", 0, -11, -18, 180); P("st_drum", 17, -11, -4, 0); P("st_truss", 1, -11, -4, 90);
                    P("st_mast", 0, -3, -8); P("st_mast", 0, -3, -34, 90); P("st_tank", -14, -11, 14); P("st_tank", -14, -11, -2); P("st_truss", -1, -11, 6, -90); P("st_battery", -8.5f, -11, -22, 180); P("st_radiator", 0, -11, -46, 180); P("st_container", 8, -8, 20, 90); P("st_container", 8, -8, 24, 90); Hall(P, false);
                    r.beacons.AddRange(new[] { new Vector3(0, 27.6f, -8), new Vector3(0, 27.6f, -34) });
                    break;

                case "anvil": // surface foundry behind heat shields
                    foreach (var q in new[] { new Vector2(-10, 47), new Vector2(10, 47), new Vector2(-10, 69), new Vector2(10, 69), new Vector2(0, 58) }) P("st_plinth", q.x, GroundY, q.y);
                    P("st_refinery", -2, GroundY + 8, 8); P("st_refinery", 30, GroundY + 8, 6, 90); P("st_cooling", -34, GroundY, 30); P("st_cooling", -34, GroundY, 2); P("st_cooling", -34, GroundY, -26);
                    P("st_tank", -20, GroundY + 8, 34); P("st_tank", -20, GroundY + 8, 48); for (int i = 0; i < 2; i++) P("st_truss", -22, GroundY + 3, 42 - i * 16, 180); P("st_truss", -6, GroundY + 3, 26, -90);
                    // Armour between the pad and the star: the evening sun stands towards +X
                    for (int i = 0; i < 4; i++) P("st_shield", 52, GroundY, 30 - i * 15, 90); for (int i = 0; i < 3; i++) P("st_shield", 44, GroundY, 76 + i * 15, 78);
                    P("st_mast", 14, GroundY + 0.5f, 34); P("st_truss", 66, GroundY - 1, 112, 0, -90); P("st_plinth", 66, GroundY, 112); Turning("st_collector", Track.Dish, 66, GroundY + 16.4f, 112); P("st_silo", -46, GroundY + 10.6f, 52); P("st_silo", -46, GroundY + 10.6f, 66); Hall(P, true);
                    r.beacons.AddRange(new[] { new Vector3(14, GroundY + 31, 34), new Vector3(-34, GroundY + 22, 2) });
                    break;
                default: throw new System.ArgumentException("Unknown layout '" + id + "'");
            }
            return r;
        }

        /// <summary>What carries the concourse: plinths on the ground, girders in space.</summary>
        static void Hall(System.Action<string, float, float, float, float, float, float> p, bool ground)
        {
            float y = PadCenter.y + HallOffset.y, z = PadCenter.z + HallOffset.z;
            if (ground) for (int i = 0; i < 3; i++) p("st_plinth", 18.5f + i * 8, GroundY, z, 0, 0, 0);
            else { p("st_truss", 11, y - 3.2f, z - 3, 90, 0, 0); p("st_truss", 11, y - 3.2f, z + 3, 90, 0, 0); p("st_truss", 24, y - 3.2f, z, 90, 0, 0); }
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
                r.Box(Mat.DarkMetal, float3(12.3f, 8.2f, -7), float3(13, 8.8f, 10.7f), 0.08f);
                foreach (float z in new[] { 8.5f, 1.8f, -5f })
                {
                    r.Box(Mat.DarkMetal, float3(11.3f, 8.0f, z - 0.7f), float3(12.5f, 8.7f, z + 0.7f), 0.1f); r.Box(Mat.GlowFlood, float3(11.35f, 7.9f, z - 0.55f), float3(12.3f, 8.05f, z + 0.55f));
                    r.Spot(float3(11.6f, 7.6f, z), float3(-0.75f, -1, 0), "#FFE9CC", 72, 24, 105, 0.3f);
                }
            });
            r.Pipe(Mat.DarkMetal, 0.14f, float3(-12.65f, 0.6f, 9.8f), float3(-12.65f, 8.2f, -6)); r.Pipe(Mat.DarkMetal, 0.14f, float3(-12.65f, 8.2f, 9.8f), float3(-12.65f, 0.6f, -6)); // bracing, only away from the airlock
            // Control tower and end wall
            r.Box(Mat.StationPaint, float3(-11, -0.2f, -15), float3(11, 7, -11.6f), 0.15f);
            r.Box(Mat.StationDark, float3(-11.2f, 3.4f, -15), float3(11.2f, 3.9f, -11.4f)); r.Paint(Mat.StationAccent, float3(-12, 0.8f, -12), float3(12, 1.5f, -11));
            r.Loft(Mat.StationPaint, -15, float4(4.5f, 2.2f, 0, 8.6f), 0.5f, -10.6f, float4(4.0f, 1.7f, 0, 8.6f), 0.5f);
            r.Paint(Mat.GlowWindow, float3(-3.6f, 8.2f, -10.9f), float3(3.6f, 9.5f, -10.4f)); for (int i = -2; i <= 2; i++) r.Paint(Mat.StationDark, float3(i * 1.4f - 0.1f, 8, -11), float3(i * 1.4f + 0.1f, 9.7f, -10));
            r.Light(float3(0, 8.4f, -9.6f), "#FFD9A0", 10, 9, 0.3f);
            // Big cargo door
            r.Cut(float3(-3.2f, 0, -11.75f), float3(3.2f, 5.4f, -11.4f)); r.Box(Mat.StationDark, float3(-3.0f, 0, -12), float3(3.0f, 5.2f, -11.68f)); for (int i = 0; i < 6; i++) r.Cut(float3(-2.9f, 0.7f + i * 0.8f, -11.8f), float3(2.9f, 0.8f + i * 0.8f, -11.6f));
            r.Paint(Mat.Hazard, float3(-3.6f, 0, -11.9f), float3(-3.1f, 5.6f, -11.3f)); r.Paint(Mat.Hazard, float3(3.1f, 0, -11.9f), float3(3.6f, 5.6f, -11.3f)); r.Paint(Mat.Hazard, float3(-3.6f, 5.3f, -11.9f), float3(3.6f, 5.7f, -11.3f));
            // Collar on +X where the concourse airlock meets the deck
            r.Box(Mat.StationDark, float3(7.7f, 0, -2.0f), float3(8.35f, 0.9f, 0.9f), 0.08f); r.Paint(Mat.Hazard, float3(7.6f, 0.6f, -2.1f), float3(8.4f, 0.95f, 1.0f));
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
            r.Box(Mat.StationPaint, float3(0.15f, -0.2f, -0.7f), float3(6.0f, 2.25f, 0.7f), 0.08f); for (int i = 0; i < 6; i++) r.Box(Mat.StationDark, float3(0.4f + i * 1.0f, -0.28f, -0.78f), float3(0.6f + i * 1.0f, 2.33f, 0.78f), 0.05f);
            r.Box(Mat.Rubber, float3(0, -0.15f, -0.62f), float3(0.25f, 2.15f, 0.62f), 0.05f);
            r.Paint(Mat.CabinTrim, float3(0, -0.1f, -0.55f), float3(6.1f, 2.15f, 0.55f)); r.Cut(float3(-0.1f, 0, -0.45f), float3(6.2f, 2.05f, 0.45f)); r.Paint(Mat.Grating, float3(0, -0.15f, -0.5f), float3(6.1f, 0, 0.5f));
            r.Paint(Mat.Hazard, float3(5.7f, -0.15f, -0.5f), float3(6.1f, 0, 0.5f));
            for (int i = 0; i < 3; i++) { float x = 0.9f + i * 1.8f; r.Box(Mat.GlowCool, float3(x, 2.0f, -0.12f), float3(x + 0.6f, 2.06f, 0.12f)); r.Light(float3(x + 0.3f, 1.9f, 0), "#CFE2FF", 0.8f, 3, 0.1f); }
            return r;
        }

        /// <summary>Solar wing, 14 x 30 m, from its root at the origin along +Z. Cells face up and down.</summary>
        static VoxelRecipe SolarWing()
        {
            var r = new VoxelRecipe("st_solar");
            r.Cyl(Mat.DarkMetal, float3(0, 0, -1), float3(0, 0, 3), 0.8f); r.Box(Mat.DarkMetal, float3(-0.4f, -0.4f, 0), float3(0.4f, 0.4f, 33), 0.1f);
            for (int i = 0; i < 6; i++)
            {
                float z = 3.4f + i * 4.9f; r.Box(Mat.BareMetal, float3(-7, -0.3f, z), float3(7, 0.3f, z + 4.7f));
                for (int k = 0; k < 4; k++) { float x = -6.8f + k * 3.45f; r.Box(Mat.SolarCell, float3(x, -0.4f, z + 0.2f), float3(x + 3.2f, 0.4f, z + 4.5f)); }
            }
            r.Box(Mat.GlowRed, float3(-0.3f, 0.4f, 32.4f), float3(0.3f, 0.9f, 33)); return r;
        }

        /// <summary>Rack of storage cells the size of a house. The glow shows the charge.</summary>
        static VoxelRecipe BatteryBank()
        {
            var r = new VoxelRecipe("st_battery");
            r.Box(Mat.HullDark, float3(-2.6f, -5, -5.4f), float3(4.6f, 5, 5.4f), 0.3f); r.Box(Mat.HullPaint, float3(-2.8f, 4.4f, -5.6f), float3(4.8f, 5.6f, 5.6f), 0.3f); r.Box(Mat.HullPaint, float3(-2.8f, -5.6f, -5.6f), float3(4.8f, -4.4f, 5.6f), 0.3f); r.Paint(Mat.PaintBlue, float3(-3, 4.8f, -6), float3(5, 5.2f, 6));
            for (int y = 0; y < 3; y++) for (int z = 0; z < 4; z++)
            {
                float yy = -4 + y * 2.8f, zz = -5 + z * 2.6f; r.Cut(float3(4.0f, yy, zz), float3(5, yy + 2.2f, zz + 2.2f)); r.Box(Mat.PaintBlue, float3(3.8f, yy + 0.2f, zz + 0.2f), float3(4.4f, yy + 2.0f, zz + 2.0f), 0.1f); r.Box(hash(int2(y, z)) % 6 == 0 ? Mat.GlowAmber : Mat.CellGlow, float3(4.3f, yy + 0.6f, zz + 0.6f), float3(4.6f, yy + 1.6f, zz + 1.6f));
            }
            for (int z = 0; z < 4; z++) r.Light(float3(6.2f, 0, -3.9f + z * 2.6f), "#58FFC4", 14, 10, 0.4f);
            for (int i = 0; i < 3; i++) { r.Pipe(Mat.Copper, 0.25f, float3(-2.5f, 5.8f, -4 + i * 4), float3(1, 6.4f, -4 + i * 4), float3(4, 5.8f, -4 + i * 4)); r.Box(Mat.White, float3(-1.5f, 5.5f, -4.8f + i * 3.6f), float3(3.2f, 6.0f, -2.6f + i * 3.6f), 0.1f); }
            return r;
        }

        /// <summary>Concentrator: a mirror bowl that focuses starlight on a boiler. Opens towards +Y; the station keeps that on the star.</summary>
        static VoxelRecipe Collector()
        {
            var r = new VoxelRecipe("st_collector");
            r.Ball(Mat.DarkMetal, float3(0, 0, 0), float3(2.2f, 1.8f, 2.2f));
            for (int i = 0; i < 6; i++) { float y = 0.8f + i * i * 0.17f, w = 2.2f + i * 1.7f; r.Cyl(Mat.BareMetal, float3(0, y, 0), float3(0, y + 0.18f + i * 0.34f, 0), w, w + 1.7f); }
            for (int i = 0; i < 6; i++) { float y = 1.1f + i * i * 0.17f, w = 2.0f + i * 1.7f; r.Cyl(Mat.Air, float3(0, y, 0), float3(0, y + 0.22f + i * 0.34f, 0), w, w + 1.72f, 0, OpMode.Cut); }
            for (int i = 0; i < 3; i++) { float a = i * PI * 2 / 3; float3 d = float3(cos(a), 0, sin(a)); r.Pipe(Mat.DarkMetal, 0.2f, d * 10.4f + float3(0, 5.6f, 0), d * 1.2f + float3(0, 11, 0)); }
            r.Cyl(Mat.Ceramic, float3(0, 10, 0), float3(0, 13, 0), 1.5f); r.Cyl(Mat.GlowAmber, float3(0, 9.6f, 0), float3(0, 10.1f, 0), 1.2f); r.Light(float3(0, 8.6f, 0), "#FFB060", 50, 14, 0.8f); return r;
        }

        /// <summary>Insulated habitat drum, 26 m along -Z from the origin, few windows.</summary>
        static VoxelRecipe Drum()
        {
            var r = new VoxelRecipe("st_drum");
            r.Cyl(Mat.StationDark, float3(0, 0, 0), float3(0, 0, -1.4f), 3.4f, 6.2f); r.Cyl(Mat.ClothGrey, float3(0, 0, -1.4f), float3(0, 0, -22), 6.6f); r.Cyl(Mat.StationDark, float3(0, 0, -22), float3(0, 0, -24), 6.2f, 3.4f);
            for (int i = 0; i < 6; i++) { r.Ring(Mat.StationDark, float3(0, 0, -1.6f - i * 4.05f), float3(0, 0, 1), 6.65f, 0.28f); if (i < 5) for (int k = 0; k < 10; k++) { float a = k * PI / 5 + 0.3f; r.BoxRot(k % 3 == 0 ? Mat.Insulation : Mat.ClothGrey, float3(cos(a) * 6.6f, sin(a) * 6.6f, -3.6f - i * 4.05f), float3(0.7f, 3.4f, 3.3f), float3(0, 0, degrees(a)), 0.3f); } }
            for (int i = 0; i < 5; i++) foreach (float s in new[] { 1f, -1f }) { bool lit = hash(int2(i, (int)s + 5)) % 3 == 0; float z = -4 - i * 4.05f; r.Box(Mat.StationDark, float3(s * 6.8f - 0.6f, 0.2f, z - 0.2f), float3(s * 6.8f + 0.6f, 1.8f, z + 1.6f), 0.1f); r.Box(lit ? Mat.GlowWindow : Mat.ScreenGlass, float3(s * 7.0f - 0.5f, 0.6f, z + 0.1f), float3(s * 7.0f + 0.5f, 1.4f, z + 1.3f)); if (lit) r.Light(float3(s * 8.4f, 1, z + 0.7f), "#FFC890", 6, 6, 0.3f); }
            r.Paint(Mat.PaintGreen, float3(-8, -8, -13), float3(8, 8, -12)); r.Pipe(Mat.Copper, 0.25f, float3(2, 7.2f, -1.5f), float3(2, 7.2f, -22)); r.Pipe(Mat.BareMetal, 0.2f, float3(-2.2f, 7.1f, -1.5f), float3(-2.2f, 7.1f, -22)); return r;
        }

        static VoxelRecipe CoolingTower()
        {
            var r = new VoxelRecipe("st_cooling");
            r.Cyl(Mat.Concrete, float3(0, 0, 0), float3(0, 2, 0), 9.5f); for (int i = 0; i < 16; i++) { float a = i * PI / 8; float3 d = float3(cos(a), 0, sin(a)); r.Pipe(Mat.Concrete, 0.4f, d * 8.6f + float3(0, 1.8f, 0), d * 7.9f + float3(0, 4.4f, 0)); }
            r.Cyl(Mat.Ceramic, float3(0, 4, 0), float3(0, 13, 0), 8.2f, 5.6f); r.Cyl(Mat.Ceramic, float3(0, 13, 0), float3(0, 21, 0), 5.6f, 6.4f); r.Cyl(Mat.Air, float3(0, 3.6f, 0), float3(0, 13, 0), 7.6f, 5.0f, 0, OpMode.Cut); r.Cyl(Mat.Air, float3(0, 13, 0), float3(0, 21.6f, 0), 5.0f, 5.9f, 0, OpMode.Cut);
            r.Cyl(Mat.StationAccent, float3(0, 19.4f, 0), float3(0, 20.4f, 0), 6.5f); r.Cyl(Mat.Air, float3(0, 19, 0), float3(0, 21.6f, 0), 5.7f, 5.9f, 0, OpMode.Cut); for (int i = 0; i < 3; i++) r.Ring(Mat.StationDark, float3(0, 6 + i * 4.2f, 0), float3(0, 1, 0), 7.75f - i * 0.95f, 0.25f);
            r.Pipe(Mat.Copper, 0.5f, float3(9, 1, 3), float3(9, 5, 3), float3(6.8f, 7, 3)); r.Pipe(Mat.Frost, 0.4f, float3(9, 1, -3), float3(9, 4, -3), float3(7, 6, -3));
            r.Box(Mat.GlowRed, float3(6, 21, -0.3f), float3(6.6f, 21.6f, 0.3f)); r.Light(float3(0, 5, 0), "#FF8A40", 20, 14, 0.8f); return r;
        }

        /// <summary>Tile armour on buttresses: 15 m wide, 15 m high, hot face towards +Z.</summary>
        static VoxelRecipe HeatShield()
        {
            var r = new VoxelRecipe("st_shield");
            r.Box(Mat.Concrete, float3(-7.6f, 0, -3), float3(7.6f, 1.2f, 1.6f), 0.2f); r.Box(Mat.StationDark, float3(-7.4f, 1, -0.4f), float3(7.4f, 15, 0.4f)); r.Box(Mat.Insulation, float3(-7.2f, 1.2f, 0.4f), float3(7.2f, 14.8f, 0.8f));
            for (int y = 0; y < 5; y++) for (int x = 0; x < 5; x++) r.Box(hash(int2(x, y)) % 5 == 0 ? Mat.Rust : Mat.Ceramic, float3(-7.1f + x * 2.86f, 1.3f + y * 2.7f, 0.8f), float3(-4.4f + x * 2.86f, 3.85f + y * 2.7f, 1.4f), 0.15f);
            foreach (float x in new[] { -5.5f, 0, 5.5f }) { r.Pipe(Mat.StationDark, 0.4f, float3(x, 1, -2.8f), float3(x, 12, -0.4f)); r.Pipe(Mat.Copper, 0.22f, float3(x + 1, 1, -0.7f), float3(x + 1, 14.5f, -0.7f)); }
            r.Box(Mat.StationAccent, float3(-7.5f, 14.6f, -0.6f), float3(7.5f, 15.4f, 1.0f), 0.1f); return r;
        }

        static VoxelRecipe Plinth()
        {
            var r = new VoxelRecipe("st_plinth");
            r.Box(Mat.Concrete, float3(-3.4f, -4, -3.4f), float3(3.4f, 0.6f, 3.4f), 0.3f); r.Box(Mat.Concrete, float3(-2.2f, 0.4f, -2.2f), float3(2.2f, 2.6f, 2.2f), 0.2f); r.Box(Mat.Insulation, float3(-2.4f, 1.0f, -2.4f), float3(2.4f, 1.6f, 2.4f), 0.1f); r.Box(Mat.StationDark, float3(-2.6f, 2.2f, -2.6f), float3(2.6f, 3.0f, 2.6f), 0.1f); return r;
        }

        static VoxelRecipe CoolantTank()
        {
            var r = new VoxelRecipe("st_tank");
            r.Ball(Mat.White, float3(0, 0, 0), float3(5.4f, 5.4f, 5.4f)); r.Ring(Mat.PaintBlue, float3(0, 0, 0), float3(0, 1, 0), 5.4f, 0.5f); for (int i = 0; i < 6; i++) { float a = i * PI / 3; float3 d = float3(cos(a), 0, sin(a)); r.Pipe(Mat.StationDark, 0.35f, d * 5.5f, d * 5.9f + float3(0, -8, 0)); }
            r.Cyl(Mat.StationDark, float3(0, 5, 0), float3(0, 6.2f, 0), 1.1f); r.Pipe(Mat.Frost, 0.35f, float3(0, 5.8f, 0), float3(3, 6.2f, 0), float3(6.2f, 3.4f, 0), float3(6.2f, -8, 0)); r.Pipe(Mat.Copper, 0.25f, float3(-1, 5.4f, 0), float3(-6, 3, 0), float3(-6, -8, 0)); return r;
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
