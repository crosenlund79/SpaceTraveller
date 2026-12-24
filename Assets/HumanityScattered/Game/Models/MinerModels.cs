using HumanityScattered.Voxels;
using Unity.Mathematics;
using static Unity.Mathematics.math;

namespace HumanityScattered.Models
{
    /// <summary>
    /// "Delver" mining vessel: a short, broad hull with a caged cab, an ore jaw under the chin, a laser pod on an arm at
    /// either side of the nose and ore drums along the stern. Same rules as the other ships: deck at y = 0, +Z forward,
    /// rooms carved out of the hull, port hatch at deck height.
    /// </summary>
    public static class MinerModels
    {
        /// <summary>The cab reuses the starter ship's cockpit furniture, moved forward by this much.</summary>
        public const float CabShift = 1.2f, HatchZ = 2.4f, PodX = 3.55f;

        public static VoxelRecipe Hull()
        {
            var r = new VoxelRecipe("delver_hull");
            Body(r); Arms(r); Drums(r); Jaw(r); Details(r); Rooms(r); Windows(r);
            r.At(float3(0, 0, CabShift), () => ShipModels.CockpitFurniture(r));
            Living(r); Hold(r); Plant(r); Lights(r); return r;
        }

        static void Body(VoxelRecipe r)
        {
            // Cab: wide, low and square, with a heavy brow
            r.Loft(Mat.StationAccent, 3.8f, float4(2.35f, 1.95f, 0, 0.95f), 0.35f, 7.6f, float4(2.35f, 1.85f, 0, 0.95f), 0.4f);
            r.Loft(Mat.StationAccent, 7.6f, float4(2.35f, 1.85f, 0, 0.95f), 0.4f, 8.5f, float4(2.05f, 1.3f, 0, 0.65f), 0.35f);
            // Shoulders with the crew quarters, then the broad hold
            r.Loft(Mat.HullDark, 1.2f, float4(2.15f, 1.8f, 0, 0.9f), 0.4f, 4.0f, float4(2.15f, 1.8f, 0, 0.9f), 0.4f);
            r.Loft(Mat.StationAccent, -4.4f, float4(2.75f, 1.95f, 0, 0.95f), 0.6f, 1.45f, float4(2.75f, 1.95f, 0, 0.95f), 0.6f);
            r.Loft(Mat.HullDark, -7.4f, float4(2.35f, 1.65f, 0, 0.9f), 0.45f, -4.3f, float4(2.6f, 1.85f, 0, 0.95f), 0.5f);
            // Colours: worn dark belly, bare metal wear strip, hazard band before the hold
            r.Paint(Mat.HullDark, float3(-5, -1.6f, -8), float3(5, -0.25f, 9)); r.Paint(Mat.DarkMetal, float3(-5, -0.25f, -4.4f), float3(5, 0.0f, 1.45f)); r.Paint(Mat.Hazard, float3(-5, -0.2f, 1.1f), float3(5, 2.4f, 1.4f)); r.Paint(Mat.HullDark, float3(-1.3f, 2.4f, -4.5f), float3(1.3f, 3.2f, 8)); r.Paint(Mat.White, float3(-5, 1.5f, -3.4f), float3(5, 1.75f, 0.6f));
        }

        /// <summary>The two laser pods: arms reaching out from behind the cab, clear of the hatch.</summary>
        static void Arms(VoxelRecipe r)
        {
            r.Mirrored(() =>
            {
                r.Box(Mat.HullDark, float3(1.9f, 0.3f, 4.5f), float3(3.6f, 0.95f, 5.7f), 0.08f); r.Box(Mat.Hazard, float3(2.42f, 0.24f, 4.44f), float3(2.62f, 1.01f, 5.76f)); r.Pipe(Mat.BareMetal, 0.09f, float3(2.2f, -0.55f, 4.9f), float3(3.4f, 0.35f, 5.3f)); r.Pipe(Mat.BareMetal, 0.09f, float3(2.2f, 1.9f, 4.7f), float3(3.3f, 1.0f, 5.0f));
                r.Loft(Mat.StationAccent, 3.95f, float4(0.45f, 0.42f, PodX, 0.62f), 0.15f, 6.3f, float4(0.62f, 0.52f, PodX, 0.66f), 0.15f); r.Loft(Mat.DarkMetal, 6.25f, float4(0.58f, 0.48f, PodX, 0.66f), 0.15f, 7.15f, float4(0.34f, 0.3f, PodX, 0.5f), 0.1f);
                r.Cyl(Mat.DarkMetal, float3(PodX, 1.05f, 5.3f), float3(PodX, 1.26f, 5.3f), 0.62f, 0.56f); r.Cyl(Mat.BareMetal, float3(PodX, 1.22f, 5.3f), float3(PodX, 1.3f, 5.3f), 0.5f, 0.5f, 0.34f);
                r.Box(Mat.GlowAmber, float3(PodX - 0.12f, 0.42f, 7.12f), float3(PodX + 0.12f, 0.52f, 7.2f)); for (int i = 0; i < 6; i++) r.Cut(float3(PodX + 0.5f, 0.35f, 4.3f + i * 0.3f), float3(PodX + 0.8f, 0.9f, 4.42f + i * 0.3f));
                // Hoses from the pod to the ore jaw
                r.Pipe(Mat.Rubber, 0.08f, float3(PodX - 0.2f, 0.25f, 5.9f), float3(2.9f, -0.35f, 6.3f), float3(2.0f, -0.6f, 6.6f)); r.Pipe(Mat.Copper, 0.05f, float3(PodX - 0.35f, 0.25f, 5.6f), float3(2.8f, -0.2f, 5.9f), float3(2.1f, -0.3f, 6.1f));
            });
        }

        /// <summary>Ore drums, three a side, between ribs. The feed pipe runs on top.</summary>
        static void Drums(VoxelRecipe r)
        {
            r.Mirrored(() =>
            {
                for (int i = 0; i < 3; i++)
                {
                    float z = -5.7f + i * 1.95f; r.Cyl(i == 1 ? Mat.Rust : Mat.BareMetal, float3(3.45f, 0.45f, z), float3(3.45f, 0.45f, z + 1.7f), 0.98f); r.Cyl(Mat.DarkMetal, float3(3.45f, 0.45f, z + 0.1f), float3(3.45f, 0.45f, z + 0.25f), 1.03f); r.Cyl(Mat.DarkMetal, float3(3.45f, 0.45f, z + 1.45f), float3(3.45f, 0.45f, z + 1.6f), 1.03f); r.Cyl(Mat.HullDark, float3(3.45f, 1.35f, z + 0.85f), float3(3.45f, 1.62f, z + 0.85f), 0.3f); r.Paint(Mat.White, float3(4.2f, 0.25f, z + 0.55f), float3(4.6f, 0.65f, z + 1.15f));
                }
                for (int i = 0; i < 4; i++) { float z = -5.95f + i * 1.95f; r.Box(Mat.HullDark, float3(2.4f, -0.7f, z), float3(4.55f, 1.55f, z + 0.22f), 0.08f); r.Box(Mat.Hazard, float3(4.5f, -0.2f, z + 0.03f), float3(4.58f, 1.0f, z + 0.19f)); }
                r.Pipe(Mat.StationDark, 0.16f, float3(3.45f, 1.72f, -5.6f), float3(3.45f, 1.72f, 0.0f), float3(2.6f, 1.72f, 0.5f)); r.Pipe(Mat.BareMetal, 0.05f, float3(4.35f, 1.62f, -5.8f), float3(4.35f, 1.62f, 0.0f));
            });
        }

        /// <summary>The jaw under the chin: loose ore is drawn in here.</summary>
        static void Jaw(VoxelRecipe r)
        {
            r.Loft(Mat.DarkMetal, 5.4f, float4(1.6f, 0.4f, 0, -0.85f), 0.12f, 9.0f, float4(2.0f, 0.5f, 0, -0.75f), 0.12f); r.Loft(Mat.Air, 7.2f, float4(1.2f, 0.22f, 0, -0.8f), 0.05f, 9.2f, float4(1.8f, 0.36f, 0, -0.75f), 0.05f, OpMode.Cut); r.Loft(Mat.GlowAmber, 7.15f, float4(1.1f, 0.12f, 0, -0.8f), 0.03f, 7.25f, float4(1.1f, 0.12f, 0, -0.8f), 0.03f);
            for (int i = 0; i < 9; i++) { float x = -1.72f + i * 0.43f; r.BoxRot(Mat.BareMetal, float3(x, -1.18f, 9.05f), float3(0.2f, 0.14f, 0.5f), float3(-18, 0, 0), 0.02f); } r.Paint(Mat.Hazard, float3(-2.2f, -0.35f, 8.7f), float3(2.2f, -0.2f, 9.2f)); r.Mirrored(() => { r.Cyl(Mat.BareMetal, float3(1.95f, -0.75f, 7.2f), float3(2.15f, -0.75f, 7.2f), 0.3f); r.Pipe(Mat.BareMetal, 0.07f, float3(2.1f, -0.75f, 7.2f), float3(2.3f, 0.1f, 6.6f)); });
        }

        static void Details(VoxelRecipe r)
        {
            r.Mirrored(() =>
            {
                foreach (float z in new[] { -3.0f, -1.4f, 0.2f }) r.Cut(float3(1.4f, 2.83f, z), float3(2.5f, 3.05f, z + 0.06f)); r.Cut(float3(2.3f, -0.2f, 6.0f), float3(2.5f, 2.3f, 6.05f));
                // Work lights on the brow, cage in front of the windscreen
                r.Box(Mat.DarkMetal, float3(0.7f, 2.72f, 7.1f), float3(1.6f, 3.0f, 7.5f), 0.04f); r.Box(Mat.GlowFlood, float3(0.78f, 2.77f, 7.46f), float3(1.52f, 2.95f, 7.54f)); r.Pipe(Mat.DarkMetal, 0.05f, float3(1.62f, 2.75f, 7.7f), float3(1.62f, 2.3f, 8.75f), float3(1.62f, 0.5f, 8.95f)); r.Pipe(Mat.DarkMetal, 0.05f, float3(1.62f, 0.5f, 8.95f), float3(1.62f, 0.2f, 8.5f));
                r.Box(Mat.DarkMetal, float3(1.15f, 0.1f, 8.3f), float3(1.75f, 0.45f, 8.65f), 0.04f); r.Box(Mat.GlowFlood, float3(1.23f, 0.18f, 8.6f), float3(1.66f, 0.37f, 8.7f));
                // Booster pylons, legs, engine sockets, manoeuvring blocks
                r.Loft(Mat.HullDark, -6.6f, float4(0.4f, 0.3f, 2.2f, 2.55f), 0.08f, -4.4f, float4(0.4f, 0.3f, 2.2f, 2.55f), 0.08f); Rcs(r, float3(2.35f, 2.2f, 4.35f)); Rcs(r, float3(2.05f, -0.45f, 7.6f)); Rcs(r, float3(2.3f, -0.6f, -6.9f)); Rcs(r, float3(2.3f, 1.7f, -6.95f));
                foreach (float z in new[] { 4.6f, -3.6f }) { r.Box(Mat.DarkMetal, float3(1.5f, -1.2f, z - 0.3f), float3(2.0f, -0.5f, z + 0.3f), 0.04f); r.Cyl(Mat.BareMetal, float3(1.75f, -1.38f, z), float3(1.75f, -0.9f, z), 0.14f); r.Box(Mat.BareMetal, float3(1.35f, -1.44f, z - 0.6f), float3(2.15f, -1.34f, z + 0.6f), 0.04f); }
                r.Cyl(Mat.DarkMetal, float3(1.15f, 0.8f, -7.6f), float3(1.15f, 0.8f, -7.0f), 0.98f); r.Cyl(Mat.Air, float3(1.15f, 0.8f, -7.8f), float3(1.15f, 0.8f, -7.3f), 0.84f, -1, 0, OpMode.Cut); r.Cyl(Mat.BareMetal, float3(1.15f, 0.8f, -7.35f), float3(1.15f, 0.8f, -7.45f), 0.6f, 0.6f, 0.42f);
                r.Box(Mat.DarkMetal, float3(1.35f, 2.78f, -3.9f), float3(2.2f, 3.05f, -1.8f), 0.04f); for (int i = 0; i < 7; i++) r.Cut(float3(1.42f, 2.95f, -3.78f + i * 0.28f), float3(2.12f, 3.1f, -3.64f + i * 0.28f)); r.Pipe(Mat.Copper, 0.06f, float3(1.0f, 2.92f, -6.5f), float3(1.0f, 2.92f, 1.2f), float3(1.0f, 2.72f, 1.9f), float3(1.0f, 2.72f, 3.8f));
            });
            // Roll bar with the navigation lights, utility mounts on the spine, aerials
            r.Mirrored(() => r.Pipe(Mat.StationAccent, 0.11f, float3(0, 3.95f, -4.9f), float3(1.6f, 3.95f, -4.9f), float3(2.3f, 2.5f, -4.9f))); r.Box(Mat.DarkMetal, float3(-0.25f, 3.85f, -5.05f), float3(0.25f, 4.12f, -4.75f), 0.03f);
            foreach (float z in new[] { 2.9f, -0.6f }) { r.Cyl(Mat.DarkMetal, float3(0, 2.6f, z), float3(0, 2.96f, z), 0.44f, 0.4f); r.Cyl(Mat.BareMetal, float3(0, 2.92f, z), float3(0, 3.0f, z), 0.3f); } r.Pipe(Mat.BareMetal, 0.03f, float3(-0.7f, 2.8f, -2.4f), float3(-0.7f, 4.6f, -2.8f)); r.Box(Mat.BareMetal, float3(-0.5f, 2.8f, -3.4f), float3(0.5f, 3.1f, -2.2f), 0.03f);
            r.Box(Mat.Hazard, float3(-0.15f, -0.3f, -7.52f), float3(0.15f, 2.2f, -7.35f)); r.Box(Mat.GlowRed, float3(-0.1f, 2.25f, -7.5f), float3(0.1f, 2.35f, -7.36f));
            // Docking collar, port side
            r.Box(Mat.DarkMetal, float3(-2.36f, -0.2f, HatchZ - 0.6f), float3(-1.85f, 2.2f, HatchZ + 0.6f), 0.08f); r.Box(Mat.Hazard, float3(-2.41f, -0.15f, HatchZ - 0.55f), float3(-2.26f, 2.15f, HatchZ + 0.55f)); r.Box(Mat.DarkMetal, float3(-2.46f, -0.05f, HatchZ - 0.5f), float3(-2.26f, 2.05f, HatchZ + 0.5f));
        }

        static void Rcs(VoxelRecipe r, float3 c)
        {
            r.Box(Mat.DarkMetal, c - float3(0.14f, 0.24f, 0.3f), c + float3(0.24f, 0.24f, 0.3f), 0.03f); r.Cyl(Mat.BareMetal, c + float3(0.22f, 0, 0), c + float3(0.36f, 0, 0), 0.08f, 0.12f, 0.06f); r.Cyl(Mat.BareMetal, c + float3(0.05f, c.y > 1 ? 0.22f : -0.22f, 0), c + float3(0.05f, c.y > 1 ? 0.36f : -0.36f, 0), 0.08f, 0.12f, 0.06f); r.Cyl(Mat.BareMetal, c + float3(0.05f, 0, 0.27f), c + float3(0.05f, 0, 0.42f), 0.08f, 0.12f, 0.06f);
        }

        static void Rooms(VoxelRecipe r)
        {
            r.Loft(Mat.CabinTrim, 4.85f, float4(2.0f, 1.28f, 0, 1.18f), 0.4f, 8.2f, float4(1.75f, 1.2f, 0, 1.1f), 0.4f, OpMode.Paint); r.Loft(Mat.Air, 5.0f, float4(1.9f, 1.18f, 0, 1.18f), 0.4f, 7.8f, float4(1.85f, 1.15f, 0, 1.15f), 0.4f, OpMode.Cut); r.Loft(Mat.Air, 7.8f, float4(1.85f, 1.15f, 0, 1.15f), 0.4f, 8.3f, float4(1.6f, 0.85f, 0, 1.15f), 0.3f, OpMode.Cut); r.Cut(float3(-1.85f, 0, 5.0f), float3(1.85f, 1, 7.6f));
            ShipModels.Room(r, float3(-1.75f, 0, 1.7f), float3(1.75f, 2.25f, 4.7f), Mat.CabinPanel, 0.35f); ShipModels.Room(r, float3(-2.4f, 0, -4.0f), float3(2.4f, 2.45f, 1.4f), Mat.StationDark, 0.35f); ShipModels.Room(r, float3(-2.0f, 0, -6.7f), float3(2.0f, 2.1f, -4.3f), Mat.CabinTrim, 0.55f);
            ShipModels.Doorway(r, 4.7f, 5.0f); ShipModels.Doorway(r, 1.4f, 1.7f); ShipModels.Doorway(r, -4.3f, -4.0f);
            r.Paint(Mat.CabinFloor, float3(-2, -0.15f, 1.6f), float3(2, 0, 8.2f)); r.Paint(Mat.DarkMetal, float3(-2.5f, -0.15f, -4.0f), float3(2.5f, 0, 1.4f)); r.Paint(Mat.Grating, float3(-0.95f, -0.15f, -4.0f), float3(0.95f, 0, 1.4f)); r.Mirrored(() => r.Paint(Mat.Hazard, float3(0.95f, -0.15f, -4.0f), float3(1.05f, 0, 1.4f))); r.Paint(Mat.Grating, float3(-2.1f, -0.15f, -6.8f), float3(2.1f, 0, -4.1f));
        }

        static void Windows(VoxelRecipe r)
        {
            r.Paint(Mat.Glass, float3(-2.6f, 1.0f, 7.65f), float3(2.6f, 2.0f, 8.7f)); r.Mirrored(() => { r.Paint(Mat.Glass, float3(1.7f, 1.05f, 6.2f), float3(2.6f, 1.85f, 7.4f)); r.Paint(Mat.HullDark, float3(1.6f, 0.9f, 7.48f), float3(2.6f, 2.1f, 7.65f)); r.Paint(Mat.DarkMetal, float3(0.96f, 1.78f, 7.6f), float3(2.7f, 2.15f, 8.8f)); });
            r.Paint(Mat.Glass, float3(-0.9f, 2.0f, 6.3f), float3(0.9f, 3.0f, 7.3f)); // a window in the roof, for looking at what hangs above
            r.Box(Mat.DarkMetal, float3(-2.1f, 2.12f, 8.05f), float3(2.1f, 2.3f, 8.75f), 0.05f); // brow
        }

        static void Living(VoxelRecipe r)
        {
            // One bunk, starboard, with lockers above; galley port, forward of the hatch
            r.Paint(Mat.Laminate, float3(0.8f, 0, 2.55f), float3(2.0f, 2.2f, 4.65f)); r.Cut(float3(0.85f, 0.45f, 2.62f), float3(1.85f, 1.25f, 4.6f), 0.1f); r.Box(Mat.Laminate, float3(0.85f, 0, 2.6f), float3(1.75f, 0.42f, 4.62f), 0.02f); r.Box(Mat.White, float3(0.9f, 0.42f, 2.66f), float3(1.8f, 0.54f, 4.58f), 0.04f); r.Box(Mat.ClothOlive, float3(0.88f, 0.42f, 2.66f), float3(1.8f, 0.59f, 3.85f), 0.05f); r.Box(Mat.Fabric, float3(1.0f, 0.52f, 4.15f), float3(1.65f, 0.66f, 4.52f), 0.06f); r.Box(Mat.GlowWarm, float3(1.76f, 1.0f, 4.2f), float3(1.82f, 1.05f, 4.5f));
            r.Box(Mat.StationAccent, float3(0.9f, 1.3f, 2.62f), float3(1.78f, 2.0f, 4.6f), 0.02f); for (int i = 0; i < 3; i++) { r.Cut(float3(0.85f, 1.34f, 2.66f + i * 0.66f), float3(0.93f, 1.96f, 2.69f + i * 0.66f)); r.Box(Mat.BareMetal, float3(0.87f, 1.6f, 2.8f + i * 0.66f), float3(0.92f, 1.66f, 2.98f + i * 0.66f)); }
            r.Box(Mat.CabinTrim, float3(-1.75f, 0, 3.4f), float3(-1.15f, 0.9f, 4.66f), 0.02f); r.Box(Mat.Laminate, float3(-1.78f, 0.88f, 3.35f), float3(-1.1f, 0.94f, 4.66f), 0.01f); r.Box(Mat.ScreenGlass, float3(-1.6f, 0.92f, 3.5f), float3(-1.2f, 0.97f, 4.0f)); r.Box(Mat.CabinPanel, float3(-1.78f, 1.45f, 3.4f), float3(-1.4f, 2.1f, 4.66f), 0.02f); r.Box(Mat.GlowWarm, float3(-1.68f, 1.4f, 3.5f), float3(-1.58f, 1.45f, 4.55f));
            // Hatch opening
            r.Cut(float3(-2.6f, 0, HatchZ - 0.4f), float3(-1.6f, 1.9f, HatchZ + 0.4f)); foreach (float s in new[] { -0.45f, 0.45f }) r.Box(Mat.Hazard, float3(-1.82f, 0, HatchZ + s - 0.05f), float3(-1.72f, 2.0f, HatchZ + s + 0.05f)); r.Box(Mat.Hazard, float3(-1.82f, 1.9f, HatchZ - 0.5f), float3(-1.72f, 2.0f, HatchZ + 0.5f)); r.Box(Mat.GlowAmber, float3(-1.76f, 1.35f, HatchZ + 0.56f), float3(-1.7f, 1.45f, HatchZ + 0.62f));
            r.Box(Mat.CabinTrim, float3(-0.35f, 2.16f, 1.7f), float3(0.35f, 2.3f, 4.7f), 0.02f); r.Box(Mat.GlowWarm, float3(-0.12f, 2.12f, 2.0f), float3(0.12f, 2.18f, 2.9f)); r.Box(Mat.GlowWarm, float3(-0.12f, 2.12f, 3.5f), float3(0.12f, 2.18f, 4.4f));
        }

        static void Hold(VoxelRecipe r)
        {
            r.Mirrored(() =>
            {
                for (int i = 0; i < 6; i++) r.Box(Mat.DarkMetal, float3(2.25f, 0, -3.95f + i * 1.05f), float3(2.45f, 2.4f, -3.8f + i * 1.05f)); for (int i = 0; i < 2; i++) r.Box(Mat.GlowCool, float3(1.7f, 2.38f, -3.3f + i * 2.4f), float3(1.85f, 2.44f, -2.0f + i * 2.4f)); for (int i = 0; i < 4; i++) r.Box(Mat.BareMetal, float3(1.2f, 0, -3.5f + i * 1.0f), float3(2.1f, 0.025f, -3.42f + i * 1.0f)); r.Box(Mat.HullAccent, float3(1.05f, 2.32f, -3.9f), float3(1.2f, 2.45f, 1.3f));
            });
            // Ore sorter: feed drum from the jaw, sorting table, chutes into the drums outside
            r.Box(Mat.StationAccent, float3(1.35f, 0, 0.45f), float3(2.4f, 0.95f, 1.35f), 0.04f); r.Cyl(Mat.BareMetal, float3(1.45f, 1.3f, 0.9f), float3(2.4f, 1.3f, 0.9f), 0.32f); r.Ring(Mat.DarkMetal, float3(1.6f, 1.3f, 0.9f), float3(1, 0, 0), 0.33f, 0.05f); r.Ring(Mat.DarkMetal, float3(2.1f, 1.3f, 0.9f), float3(1, 0, 0), 0.33f, 0.05f); r.Box(Mat.ScreenGlass, float3(1.32f, 0.55f, 0.6f), float3(1.37f, 0.8f, 1.0f)); r.Box(Mat.GlowGreen, float3(1.32f, 0.38f, 0.6f), float3(1.36f, 0.43f, 0.7f)); r.Pipe(Mat.Rust, 0.14f, float3(1.9f, 1.6f, 0.9f), float3(1.9f, 2.4f, 0.9f));
            r.Box(Mat.StationPaint, float3(-2.4f, 0, 0.45f), float3(-1.7f, 1.9f, 1.35f), 0.03f); r.Cut(float3(-1.73f, 0.1f, 0.88f), float3(-1.65f, 1.8f, 0.92f)); r.Box(Mat.Hazard, float3(-1.72f, 0.95f, 0.5f), float3(-1.68f, 1.1f, 1.3f)); // suit locker
        }

        static void Plant(VoxelRecipe r)
        {
            r.Cyl(Mat.DarkMetal, float3(1.1f, 0, -5.55f), float3(1.1f, 0.12f, -5.55f), 0.62f); r.Cyl(Mat.DarkMetal, float3(1.1f, 1.95f, -5.55f), float3(1.1f, 2.3f, -5.55f), 0.45f); r.Box(Mat.CabinTrim, float3(-2.0f, 0, -6.4f), float3(-1.35f, 0.85f, -4.8f), 0.02f); r.BoxRot(Mat.DarkMetal, float3(-1.65f, 0.9f, -5.6f), float3(0.6f, 0.1f, 1.5f), float3(0, 0, -16), 0.02f); r.Box(Mat.ScreenGlass, float3(-2.02f, 1.15f, -6.2f), float3(-1.92f, 1.7f, -4.95f)); r.Hard(() => { for (int i = 0; i < 10; i++) r.Box(i % 3 == 0 ? Mat.GlowAmber : i % 4 == 1 ? Mat.GlowGreen : Mat.BareMetal, float3(-1.52f, 0.9f, -6.2f + i * 0.12f), float3(-1.46f, 0.96f, -6.14f + i * 0.12f)); });
            r.Mirrored(() => { r.Cyl(Mat.HullDark, float3(0.62f, 1.0f, -6.75f), float3(0.62f, 1.0f, -6.55f), 0.4f); r.Cyl(Mat.GlowEngine, float3(0.62f, 1.0f, -6.58f), float3(0.62f, 1.0f, -6.52f), 0.19f); }); r.Pipe(Mat.Copper, 0.06f, float3(0.1f, 0.05f, -6.6f), float3(0.1f, 2.0f, -6.6f), float3(1.8f, 2.0f, -6.6f), float3(1.8f, 0.1f, -6.6f)); r.Pipe(Mat.BareMetal, 0.06f, float3(-1.8f, 1.95f, -6.6f), float3(-1.8f, 1.95f, -4.4f));
        }

        static void Lights(VoxelRecipe r)
        {
            foreach (float z in new[] { 2.45f, 3.95f }) r.Light(float3(0, 2.02f, z), "#FFD0A0", 1.6f, 4.4f, 0.18f); r.Light(float3(-1.5f, 1.35f, 4.0f), "#FFC98C", 0.4f, 1.8f, 0.12f); r.Light(float3(1.6f, 0.95f, 4.3f), "#FF9E52", 0.25f, 1.4f, 0.05f); r.Light(float3(0, 2.0f, 5.6f), "#FFB27A", 0.5f, 3.2f, 0.15f); r.Light(float3(0, 0.86f, 7.15f), "#7FC8E8", 0.30f, 1.9f, 0.1f); r.Mirrored(() => { r.Light(float3(0.7f, 0.86f, 7.05f), "#7FC8E8", 0.20f, 1.7f, 0.1f); r.Light(float3(1.0f, 0.2f, 5.9f), "#FF9A4E", 0.16f, 1.4f, 0.05f); });
            r.Mirrored(() => { for (int i = 0; i < 2; i++) r.Light(float3(1.75f, 2.2f, -2.65f + i * 2.4f), "#F5DDB0", 2.4f, 5.0f, 0.25f); }); r.Light(float3(-0.4f, 1.95f, -5.5f), "#FFA04A", 1.1f, 3.8f, 0.12f); r.Light(float3(0.5f, 1.1f, -5.4f), "#6FC0FF", 0.55f, 2.4f, 0.08f); r.Mirrored(() => r.Light(float3(0.62f, 1.0f, -6.35f), "#7FC4FF", 0.35f, 1.8f, 0.1f));
        }
    }
}
