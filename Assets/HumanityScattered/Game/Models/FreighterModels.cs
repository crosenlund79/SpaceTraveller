using HumanityScattered.Voxels;
using Unity.Mathematics;
using static Unity.Mathematics.math;

namespace HumanityScattered.Models
{
    /// <summary>
    /// "Drayhorse" light freighter: a blunt cab in front of a long cargo spine with containers clamped to its flanks.
    /// Same rules as the starter ship: deck at y = 0, +Z forward, rooms carved out of the hull, port hatch at deck height.
    /// </summary>
    public static class FreighterModels
    {
        /// <summary>The cab reuses the starter ship's cockpit furniture, moved forward by this much.</summary>
        public const float CabShift = 3.0f, HatchZ = 4.4f;

        public static VoxelRecipe Hull()
        {
            var r = new VoxelRecipe("drayhorse_hull");
            Body(r); Racks(r); Details(r); Rooms(r); Windows(r);
            r.At(float3(0, 0, CabShift), () => ShipModels.CockpitFurniture(r));
            Living(r); Hold(r); Plant(r); Lights(r);
            return r;
        }

        static void Body(VoxelRecipe r)
        {
            // Cab: tall and blunt, with a chin
            r.Loft(Mat.HullPaint, 5.6f, float4(2.35f, 1.95f, 0, 0.95f), 0.5f, 9.6f, float4(2.3f, 1.8f, 0, 0.95f), 0.55f);
            r.Loft(Mat.HullPaint, 9.6f, float4(2.3f, 1.8f, 0, 0.95f), 0.55f, 10.4f, float4(1.95f, 1.35f, 0, 0.7f), 0.5f);
            r.Loft(Mat.HullDark, 8.2f, float4(1.7f, 0.35f, 0, -0.95f), 0.2f, 10.5f, float4(1.3f, 0.25f, 0, -0.7f), 0.15f);
            // Neck with the crew quarters, then the spine
            r.Loft(Mat.HullPaint, 2.2f, float4(2.15f, 1.8f, 0, 0.9f), 0.5f, 5.8f, float4(2.15f, 1.8f, 0, 0.9f), 0.5f);
            r.Loft(Mat.HullPaint, -7.4f, float4(2.95f, 2.0f, 0, 1.0f), 0.45f, 2.3f, float4(2.95f, 2.0f, 0, 1.0f), 0.45f);
            r.Loft(Mat.HullDark, -10.6f, float4(2.5f, 1.75f, 0, 0.95f), 0.5f, -7.3f, float4(2.8f, 1.9f, 0, 1.0f), 0.5f);
            // Colours: dark belly, teal cab band, number panel on the shoulder
            r.Paint(Mat.HullDark, float3(-5, -1.6f, -11), float3(5, -0.35f, 11)); r.Paint(Mat.PaintBlue, float3(-5, 1.9f, 5.6f), float3(5, 2.35f, 11)); r.Paint(Mat.PaintBlue, float3(-5, 2.55f, -7.4f), float3(5, 3.2f, 2.3f)); r.Paint(Mat.HullPaint, float3(-1.2f, 2.5f, -7.5f), float3(1.2f, 3.2f, 2.4f)); r.Paint(Mat.PaintBlue, float3(-5, -0.2f, 2.6f), float3(5, 0.05f, 5.5f)); r.Paint(Mat.HullAccent, float3(-5, 0.55f, -8.4f), float3(5, 0.95f, -7.8f));
        }

        static void Racks(VoxelRecipe r)
        {
            // Outer cargo racks: three containers a side between heavy frames
            r.Mirrored(() =>
            {
                Mat[] paint = { Mat.StationAccent, Mat.PaintGreen, Mat.StationPaint };
                for (int i = 0; i < 3; i++)
                {
                    float z = -6.7f + i * 2.9f; r.Box(Mat.DarkMetal, float3(2.9f, -0.55f, z), float3(4.35f, 1.95f, z + 2.5f), 0.06f); r.Box(paint[i], float3(2.95f, -0.45f, z - 0.02f), float3(4.38f, 1.85f, z + 2.52f)); r.Box(paint[i], float3(3.0f, -0.58f, z + 0.1f), float3(4.25f, 1.99f, z + 2.4f));
                    for (int k = 0; k < 7; k++) r.Cut(float3(4.33f, -0.3f, z + 0.25f + k * 0.32f), float3(4.45f, 1.7f, z + 0.37f + k * 0.32f)); r.Paint(Mat.White, float3(4.2f, 0.9f, z + 0.8f), float3(4.5f, 1.3f, z + 1.7f));
                }
                for (int i = 0; i < 4; i++) { float z = -7.05f + i * 2.9f; r.Box(Mat.HullDark, float3(2.6f, -0.85f, z), float3(4.55f, -0.55f, z + 0.3f), 0.04f); r.Box(Mat.HullDark, float3(4.3f, -0.85f, z), float3(4.6f, 2.2f, z + 0.3f), 0.04f); r.Box(Mat.HullDark, float3(2.6f, 1.98f, z), float3(4.6f, 2.25f, z + 0.3f), 0.04f); r.Box(Mat.Hazard, float3(4.56f, 0.2f, z + 0.04f), float3(4.63f, 1.2f, z + 0.26f)); }
                r.Box(Mat.HullDark, float3(3.4f, -0.88f, -7), float3(3.8f, -0.6f, 2.0f), 0.04f); r.Pipe(Mat.BareMetal, 0.06f, float3(4.45f, 2.3f, -7), float3(4.45f, 2.3f, 1.9f));
            });
        }

        static void Details(VoxelRecipe r)
        {
            r.Mirrored(() =>
            {
                // Panel seams
                foreach (float z in new[] { -5.0f, -2.6f, -0.2f }) r.Cut(float3(1.3f, 2.93f, z), float3(2.6f, 3.1f, z + 0.06f)); r.Cut(float3(2.1f, -0.3f, 2.55f), float3(2.3f, 2.3f, 2.6f)); r.Cut(float3(2.2f, -0.4f, 7.2f), float3(2.5f, 2.4f, 7.25f));
                // Booster pylons high on the stern, radiators above the spine
                r.Loft(Mat.HullDark, -9.9f, float4(0.65f, 0.28f, 3.0f, 1.9f), 0.08f, -7.6f, float4(0.65f, 0.28f, 3.0f, 1.9f), 0.08f); r.Box(Mat.Hazard, float3(3.45f, 1.6f, -9.6f), float3(3.6f, 2.2f, -8.0f));
                r.Box(Mat.DarkMetal, float3(1.35f, 2.95f, -6.6f), float3(2.35f, 3.25f, -3.4f), 0.04f); for (int i = 0; i < 11; i++) r.Cut(float3(1.45f, 3.15f, -6.45f + i * 0.27f), float3(2.25f, 3.3f, -6.32f + i * 0.27f));
                // Manoeuvring blocks
                Rcs(r, float3(2.35f, 2.25f, 6.2f)); Rcs(r, float3(1.75f, -0.75f, 9.4f)); Rcs(r, float3(2.7f, 2.1f, -7.9f)); Rcs(r, float3(2.55f, -0.65f, -7.9f));
                // Landing legs on broad feet, same deck height as the smaller ship
                foreach (float z in new[] { 6.9f, -5.2f }) { r.Box(Mat.DarkMetal, float3(1.3f, -1.2f, z - 0.3f), float3(1.75f, -0.6f, z + 0.3f), 0.04f); r.Cyl(Mat.BareMetal, float3(1.52f, -1.38f, z), float3(1.52f, -0.9f, z), 0.12f); r.Box(Mat.BareMetal, float3(1.2f, -1.44f, z - 0.55f), float3(1.85f, -1.34f, z + 0.55f), 0.04f); }
                // Headlights either side of the chin, handrails up the cab
                r.Box(Mat.DarkMetal, float3(1.15f, -0.45f, 10.15f), float3(1.75f, -0.05f, 10.5f), 0.04f); r.Box(Mat.GlowFlood, float3(1.23f, -0.36f, 10.45f), float3(1.66f, -0.14f, 10.55f));
                r.Pipe(Mat.BareMetal, 0.03f, float3(2.42f, 0.0f, 9.1f), float3(2.42f, 1.7f, 9.1f)); r.Pipe(Mat.BareMetal, 0.03f, float3(2.42f, 0.0f, 9.45f), float3(2.42f, 1.7f, 9.45f));
                // Tail fins with the navigation lights
                r.BoxRot(Mat.HullPaint, float3(2.0f, 3.35f, -9.3f), float3(0.14f, 1.5f, 1.9f), float3(-14, 0, -16), 0.03f); r.BoxRot(Mat.PaintBlue, float3(2.2f, 4.0f, -9.5f), float3(0.16f, 0.35f, 1.6f), float3(-14, 0, -16), 0.03f);
                r.Pipe(Mat.Copper, 0.06f, float3(1.1f, 3.05f, -7.2f), float3(1.1f, 3.05f, 1.6f), float3(1.1f, 2.75f, 2.6f), float3(1.1f, 2.72f, 5.4f)); r.Cyl(Mat.Foil, float3(0.8f, -1.05f, -6.5f), float3(0.8f, -1.05f, -0.5f), 0.34f);
                // Engine sockets
                r.Cyl(Mat.DarkMetal, float3(1.25f, 0.9f, -10.9f), float3(1.25f, 0.9f, -10.2f), 1.12f); r.Cyl(Mat.Air, float3(1.25f, 0.9f, -11.1f), float3(1.25f, 0.9f, -10.55f), 0.98f, -1, 0, OpMode.Cut); r.Cyl(Mat.BareMetal, float3(1.25f, 0.9f, -10.6f), float3(1.25f, 0.9f, -10.7f), 0.7f, 0.7f, 0.5f);
            });
            // Spine: weapon mount over the neck, utility mount and antennas
            r.Cyl(Mat.DarkMetal, float3(0, 2.6f, 4.0f), float3(0, 2.95f, 4.0f), 0.75f, 0.66f); r.Cyl(Mat.BareMetal, float3(0, 2.9f, 4.0f), float3(0, 3.0f, 4.0f), 0.55f, 0.55f, 0.35f);
            r.Loft(Mat.HullDark, -7.0f, float4(0.7f, 0.12f, 0, 3.08f), 0.05f, 1.8f, float4(0.7f, 0.12f, 0, 3.08f), 0.05f); foreach (float z in new[] { -1.0f, -2.6f }) r.Cyl(Mat.DarkMetal, float3(0, 3.1f, z), float3(0, 3.3f, z), 0.42f, 0.38f);
            r.Box(Mat.BareMetal, float3(-0.45f, 3.15f, -5.4f), float3(0.45f, 3.4f, -4.2f), 0.03f); r.Box(Mat.HullAccent, float3(-0.35f, 3.15f, -3.8f), float3(0.35f, 3.32f, -3.2f), 0.02f); r.Pipe(Mat.BareMetal, 0.035f, float3(-0.5f, 3.1f, 1.2f), float3(-0.5f, 4.5f, 0.8f)); r.Pipe(Mat.BareMetal, 0.03f, float3(-0.3f, 3.1f, 1.4f), float3(-0.3f, 3.9f, 1.2f));
            r.Box(Mat.DarkMetal, float3(-0.9f, -0.05f, 10.25f), float3(0.9f, 0.2f, 10.6f), 0.04f); r.Box(Mat.ScreenGlass, float3(-0.8f, 0.0f, 10.55f), float3(0.8f, 0.14f, 10.65f));
            // Stern loading door
            r.Box(Mat.Hazard, float3(-0.18f, -0.4f, -10.75f), float3(0.18f, 2.3f, -10.5f)); r.Box(Mat.GlowRed, float3(-0.1f, 2.35f, -10.75f), float3(0.1f, 2.45f, -10.62f));
            // Docking collar, port side, clear of the racks
            r.Box(Mat.DarkMetal, float3(-2.36f, -0.2f, HatchZ - 0.6f), float3(-1.85f, 2.2f, HatchZ + 0.6f), 0.08f); r.Box(Mat.Hazard, float3(-2.41f, -0.15f, HatchZ - 0.55f), float3(-2.26f, 2.15f, HatchZ + 0.55f)); r.Box(Mat.DarkMetal, float3(-2.46f, -0.05f, HatchZ - 0.5f), float3(-2.26f, 2.05f, HatchZ + 0.5f));
        }

        static void Rcs(VoxelRecipe r, float3 c)
        {
            r.Box(Mat.DarkMetal, c - float3(0.14f, 0.24f, 0.3f), c + float3(0.24f, 0.24f, 0.3f), 0.03f); r.Cyl(Mat.BareMetal, c + float3(0.22f, 0, 0), c + float3(0.36f, 0, 0), 0.08f, 0.12f, 0.06f); r.Cyl(Mat.BareMetal, c + float3(0.05f, c.y > 1 ? 0.22f : -0.22f, 0), c + float3(0.05f, c.y > 1 ? 0.36f : -0.36f, 0), 0.08f, 0.12f, 0.06f); r.Cyl(Mat.BareMetal, c + float3(0.05f, 0, 0.27f), c + float3(0.05f, 0, 0.42f), 0.08f, 0.12f, 0.06f);
        }

        static void Rooms(VoxelRecipe r)
        {
            // Cab
            r.Loft(Mat.CabinTrim, 6.65f, float4(2.0f, 1.28f, 0, 1.18f), 0.4f, 10.0f, float4(1.75f, 1.2f, 0, 1.1f), 0.4f, OpMode.Paint); r.Loft(Mat.Air, 6.8f, float4(1.9f, 1.18f, 0, 1.18f), 0.4f, 9.6f, float4(1.85f, 1.15f, 0, 1.15f), 0.4f, OpMode.Cut); r.Loft(Mat.Air, 9.6f, float4(1.85f, 1.15f, 0, 1.15f), 0.4f, 10.1f, float4(1.6f, 0.85f, 0, 1.15f), 0.3f, OpMode.Cut); r.Cut(float3(-1.85f, 0, 6.8f), float3(1.85f, 1, 9.4f));
            ShipModels.Room(r, float3(-1.75f, 0, 2.8f), float3(1.75f, 2.25f, 6.5f), Mat.CabinPanel, 0.35f);
            ShipModels.Room(r, float3(-2.6f, 0, -6.8f), float3(2.6f, 2.55f, 2.5f), Mat.StationDark, 0.3f);
            ShipModels.Room(r, float3(-2.1f, 0, -9.7f), float3(2.1f, 2.2f, -7.1f), Mat.CabinTrim, 0.6f);
            ShipModels.Doorway(r, 6.5f, 6.8f); ShipModels.Doorway(r, 2.5f, 2.8f); ShipModels.Doorway(r, -7.1f, -6.8f);
            r.Paint(Mat.CabinFloor, float3(-2, -0.15f, 2.6f), float3(2, 0, 10)); r.Paint(Mat.DarkMetal, float3(-2.7f, -0.15f, -6.8f), float3(2.7f, 0, 2.5f)); r.Paint(Mat.Grating, float3(-1.1f, -0.15f, -6.8f), float3(1.1f, 0, 2.5f)); r.Mirrored(() => r.Paint(Mat.Hazard, float3(1.1f, -0.15f, -6.8f), float3(1.2f, 0, 2.5f))); r.Paint(Mat.Grating, float3(-2.2f, -0.15f, -9.8f), float3(2.2f, 0, -6.9f));
        }

        static void Windows(VoxelRecipe r)
        {
            // One wide windscreen wrapped around the cab, split by two posts
            r.Paint(Mat.Glass, float3(-2.6f, 1.0f, 9.45f), float3(2.6f, 2.0f, 10.6f)); r.Paint(Mat.Glass, float3(1.7f, 1.05f, 7.9f), float3(2.6f, 1.85f, 9.3f)); r.Paint(Mat.Glass, float3(-2.6f, 1.05f, 7.9f), float3(-1.7f, 1.85f, 9.3f));
            r.Mirrored(() => { r.Paint(Mat.Rubber, float3(0.86f, 0.9f, 9.4f), float3(0.96f, 2.1f, 10.7f)); r.Paint(Mat.HullDark, float3(1.6f, 0.9f, 9.28f), float3(2.6f, 2.1f, 9.45f)); });
            r.Mirrored(() => r.Paint(Mat.DarkMetal, float3(0.96f, 1.78f, 9.4f), float3(2.7f, 2.15f, 10.7f))); // straight header where the roof starts to slope
            r.Box(Mat.PaintBlue, float3(-1.95f, 2.12f, 9.9f), float3(1.95f, 2.26f, 10.65f), 0.05f); // visor
        }

        static void Living(VoxelRecipe r)
        {
            // Two bunks, starboard; galley and lockers, port, forward of the hatch
            r.Paint(Mat.Laminate, float3(0.8f, 0, 4.2f), float3(2.0f, 2.2f, 6.4f)); r.Cut(float3(0.85f, 0.45f, 4.3f), float3(1.85f, 1.15f, 6.3f), 0.1f); r.Cut(float3(0.85f, 1.3f, 4.3f), float3(1.85f, 2.0f, 6.3f), 0.1f);
            r.Box(Mat.Laminate, float3(0.85f, 0, 4.25f), float3(1.75f, 0.42f, 6.35f), 0.02f); r.Box(Mat.Laminate, float3(0.85f, 1.18f, 4.25f), float3(1.8f, 1.3f, 6.35f), 0.02f); foreach (float y in new[] { 0.42f, 1.3f }) { r.Box(Mat.White, float3(0.9f, y, 4.32f), float3(1.8f, y + 0.12f, 6.3f), 0.04f); r.Box(y > 1 ? Mat.ClothBlue : Mat.Blanket, float3(0.88f, y, 4.32f), float3(1.8f, y + 0.17f, 5.5f), 0.05f); r.Box(Mat.Fabric, float3(1.0f, y + 0.1f, 5.85f), float3(1.65f, y + 0.24f, 6.22f), 0.06f); r.Box(Mat.GlowWarm, float3(1.76f, y + 0.5f, 5.9f), float3(1.82f, y + 0.55f, 6.2f)); }
            r.Pipe(Mat.BareMetal, 0.025f, float3(0.84f, 0.1f, 4.35f), float3(0.84f, 1.6f, 4.35f)); r.Pipe(Mat.BareMetal, 0.025f, float3(0.84f, 0.1f, 4.7f), float3(0.84f, 1.6f, 4.7f)); for (int i = 0; i < 4; i++) r.Pipe(Mat.BareMetal, 0.02f, float3(0.84f, 0.35f + i * 0.32f, 4.35f), float3(0.84f, 0.35f + i * 0.32f, 4.7f));
            r.Box(Mat.CabinTrim, float3(-1.75f, 0, 5.2f), float3(-1.15f, 0.9f, 6.45f), 0.02f); r.Box(Mat.Laminate, float3(-1.78f, 0.88f, 5.15f), float3(-1.1f, 0.94f, 6.45f), 0.01f); r.Box(Mat.ScreenGlass, float3(-1.6f, 0.92f, 5.3f), float3(-1.2f, 0.97f, 5.8f)); r.Box(Mat.CabinPanel, float3(-1.78f, 1.45f, 5.2f), float3(-1.4f, 2.1f, 6.45f), 0.02f); r.Box(Mat.GlowWarm, float3(-1.68f, 1.4f, 5.3f), float3(-1.58f, 1.45f, 6.35f));
            r.Box(Mat.CabinTrim, float3(1.2f, 0, 2.85f), float3(1.75f, 0.42f, 4.0f), 0.02f); r.Box(Mat.Leather, float3(1.16f, 0.42f, 2.87f), float3(1.72f, 0.54f, 3.98f), 0.04f); r.Box(Mat.Leather, float3(1.62f, 0.56f, 2.87f), float3(1.76f, 1.05f, 3.98f), 0.04f);
            r.Box(Mat.PaintBlue, float3(-1.75f, 0, 2.85f), float3(-1.25f, 2.0f, 3.65f), 0.02f); r.Cut(float3(-1.3f, 0.1f, 3.22f), float3(-1.2f, 1.9f, 3.26f));
            // Hatch opening
            r.Cut(float3(-2.6f, 0, HatchZ - 0.4f), float3(-1.6f, 1.9f, HatchZ + 0.4f)); foreach (float s in new[] { -0.45f, 0.45f }) r.Box(Mat.Hazard, float3(-1.82f, 0, HatchZ + s - 0.05f), float3(-1.72f, 2.0f, HatchZ + s + 0.05f)); r.Box(Mat.Hazard, float3(-1.82f, 1.9f, HatchZ - 0.5f), float3(-1.72f, 2.0f, HatchZ + 0.5f)); r.Box(Mat.GlowAmber, float3(-1.76f, 1.35f, HatchZ - 0.62f), float3(-1.7f, 1.45f, HatchZ - 0.56f));
            r.Box(Mat.CabinTrim, float3(-0.35f, 2.16f, 2.8f), float3(0.35f, 2.3f, 6.5f), 0.02f); r.Box(Mat.GlowWarm, float3(-0.12f, 2.12f, 3.1f), float3(0.12f, 2.18f, 4.1f)); r.Box(Mat.GlowWarm, float3(-0.12f, 2.12f, 5.0f), float3(0.12f, 2.18f, 6.0f));
        }

        static void Hold(VoxelRecipe r)
        {
            r.Mirrored(() =>
            {
                for (int i = 0; i < 9; i++) r.Box(Mat.DarkMetal, float3(2.45f, 0, -6.75f + i * 1.13f), float3(2.65f, 2.5f, -6.6f + i * 1.13f));
                r.Pipe(Mat.BareMetal, 0.035f, float3(2.4f, 1.0f, -6.7f), float3(2.4f, 1.0f, 2.4f)); r.Pipe(Mat.BareMetal, 0.035f, float3(2.4f, 1.9f, -6.7f), float3(2.4f, 1.9f, 2.4f)); r.Box(Mat.HullAccent, float3(1.25f, 2.42f, -6.7f), float3(1.45f, 2.55f, 2.4f)); // crane rails
                for (int i = 0; i < 3; i++) r.Box(Mat.GlowCool, float3(1.8f, 2.48f, -6.0f + i * 3), float3(1.95f, 2.54f, -4.6f + i * 3));
                for (int i = 0; i < 8; i++) r.Box(Mat.BareMetal, float3(1.45f, 0, -6.3f + i * 1.1f), float3(2.3f, 0.025f, -6.22f + i * 1.1f)); // tie-down rails
            });
            r.Box(Mat.DarkMetal, float3(-1.5f, 2.3f, 1.2f), float3(1.5f, 2.46f, 1.6f), 0.02f); r.Box(Mat.DarkMetal, float3(-0.2f, 2.08f, 1.22f), float3(0.2f, 2.4f, 1.58f), 0.03f); r.Pipe(Mat.DarkMetal, 0.08f, float3(0.6f, 2.45f, -6.8f), float3(0.6f, 2.45f, 2.5f));
        }

        static void Plant(VoxelRecipe r)
        {
            r.Cyl(Mat.DarkMetal, float3(1.2f, 0, -8.5f), float3(1.2f, 0.12f, -8.5f), 0.62f); r.Cyl(Mat.DarkMetal, float3(1.2f, 1.95f, -8.5f), float3(1.2f, 2.4f, -8.5f), 0.45f);
            r.Box(Mat.CabinTrim, float3(-2.1f, 0, -9.4f), float3(-1.45f, 0.85f, -7.6f), 0.02f); r.BoxRot(Mat.DarkMetal, float3(-1.75f, 0.9f, -8.5f), float3(0.6f, 0.1f, 1.7f), float3(0, 0, -16), 0.02f); r.Box(Mat.ScreenGlass, float3(-2.12f, 1.15f, -9.2f), float3(-2.02f, 1.75f, -7.8f)); r.Hard(() => { for (int i = 0; i < 12; i++) r.Box(i % 3 == 0 ? Mat.GlowAmber : i % 4 == 1 ? Mat.GlowGreen : Mat.BareMetal, float3(-1.62f, 0.9f, -9.2f + i * 0.12f), float3(-1.56f, 0.96f, -9.14f + i * 0.12f)); });
            r.Mirrored(() => { r.Cyl(Mat.HullDark, float3(0.62f, 1.0f, -9.75f), float3(0.62f, 1.0f, -9.55f), 0.42f); r.Cyl(Mat.GlowEngine, float3(0.62f, 1.0f, -9.58f), float3(0.62f, 1.0f, -9.52f), 0.2f); r.Pipe(Mat.Copper, 0.07f, float3(0.2f, 0.05f, -9.6f), float3(0.2f, 2.1f, -9.6f), float3(1.9f, 2.1f, -9.6f), float3(1.9f, 0.1f, -9.6f)); });
            r.Pipe(Mat.BareMetal, 0.06f, float3(-1.9f, 2.05f, -9.6f), float3(-1.9f, 2.05f, -7.2f)); r.Pipe(Mat.Copper, 0.05f, float3(1.95f, 1.2f, -9.6f), float3(1.95f, 1.2f, -7.2f));
        }

        static void Lights(VoxelRecipe r)
        {
            foreach (float z in new[] { 3.6f, 5.5f }) r.Light(float3(0, 2.02f, z), "#FFD0A0", 1.6f, 4.8f, 0.18f); r.Light(float3(-1.5f, 1.35f, 5.8f), "#FFC98C", 0.4f, 1.8f, 0.12f); foreach (float y in new[] { 0.9f, 1.78f }) r.Light(float3(1.6f, y, 6.05f), "#FF9E52", 0.25f, 1.4f, 0.05f);
            r.Light(float3(0, 2.0f, 7.4f), "#FFB27A", 0.5f, 3.2f, 0.15f); r.Light(float3(0, 0.86f, 8.95f), "#7FC8E8", 0.30f, 1.9f, 0.1f); r.Mirrored(() => { r.Light(float3(0.7f, 0.86f, 8.85f), "#7FC8E8", 0.20f, 1.7f, 0.1f); r.Light(float3(1.0f, 0.2f, 7.7f), "#FF9A4E", 0.16f, 1.4f, 0.05f); });
            r.Mirrored(() => { for (int i = 0; i < 3; i++) r.Light(float3(1.85f, 2.3f, -5.3f + i * 3), "#CFE0F5", 2.6f, 5.2f, 0.25f); });
            r.Light(float3(-0.4f, 2.0f, -8.4f), "#FFA04A", 1.1f, 4.0f, 0.12f); r.Light(float3(0.6f, 1.1f, -8.3f), "#6FC0FF", 0.55f, 2.4f, 0.08f); r.Mirrored(() => r.Light(float3(0.62f, 1.0f, -9.35f), "#7FC4FF", 0.35f, 1.8f, 0.1f));
        }
    }
}
