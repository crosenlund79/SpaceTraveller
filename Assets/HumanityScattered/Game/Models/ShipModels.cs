using HumanityScattered.Voxels;
using Unity.Mathematics;
using static Unity.Mathematics.math;

namespace HumanityScattered.Models
{
    /// <summary>
    /// "Wayfarer" starter ship. Metres, +Z forward, deck floor at y = 0. Hull and rooms come from the same recipe:
    /// the hull is a solid, the rooms are carved out of it, so exterior and interior can never disagree.
    /// </summary>
    public static class ShipModels
    {
        public static VoxelRecipe Hull()
        {
            var r = new VoxelRecipe("wayfarer_hull");
            HullBody(r);
            Exterior(r);
            Rooms(r);
            Canopy(r);
            CockpitFurniture(r);
            Cabin(r);
            Cargo(r);
            Engineering(r);
            InteriorLights(r);
            return r;
        }

        static void HullBody(VoxelRecipe r)
        {
            // Fuselage sections: half width, half height, centre x, centre y.
            r.Loft(Mat.HullPaint, -7.0f, float4(1.55f, 1.35f, 0, 0.75f), 0.55f, -5.0f, float4(2.0f, 1.7f, 0, 0.8f), 0.7f);
            r.Loft(Mat.HullPaint, -5.0f, float4(2.0f, 1.7f, 0, 0.8f), 0.7f, 3.4f, float4(2.0f, 1.75f, 0, 0.8f), 0.7f);
            r.Loft(Mat.HullPaint, 3.4f, float4(2.0f, 1.75f, 0, 0.8f), 0.7f, 5.0f, float4(1.85f, 1.625f, 0, 0.725f), 0.75f);
            r.Loft(Mat.HullPaint, 5.0f, float4(1.85f, 1.625f, 0, 0.725f), 0.75f, 7.2f, float4(1.35f, 0.775f, 0, 0.025f), 0.4f);
            r.Loft(Mat.HullPaint, 7.2f, float4(1.35f, 0.775f, 0, 0.025f), 0.4f, 8.2f, float4(0.95f, 0.45f, 0, -0.1f), 0.28f);
            // Cargo sponsons
            r.Mirrored(() =>
            {
                r.Loft(Mat.HullPaint, -4.6f, float4(1.5f, 1.35f, 1.5f, 0.85f), 0.45f, -0.2f, float4(1.5f, 1.35f, 1.5f, 0.85f), 0.45f);
                r.Loft(Mat.HullPaint, -0.2f, float4(1.5f, 1.35f, 1.5f, 0.85f), 0.45f, 1.0f, float4(0.9f, 0.75f, 1.1f, 0.7f), 0.3f);
                r.Loft(Mat.HullPaint, -5.4f, float4(1.0f, 0.9f, 1.4f, 0.8f), 0.3f, -4.6f, float4(1.5f, 1.35f, 1.5f, 0.85f), 0.45f);
            });
            // Paint scheme: dark belly and engine end, worn orange band.
            r.Paint(Mat.HullDark, float3(-4, -1.2f, -8), float3(4, -0.3f, 9));
            r.Paint(Mat.HullDark, float3(-4, -1.2f, -8), float3(4, 3, -6.1f));
            r.Paint(Mat.HullDark, float3(-1.1f, 2.2f, -5.2f), float3(1.1f, 3, 3.6f));
            r.Paint(Mat.HullAccent, float3(-4, 1.25f, -4.3f), float3(4, 1.6f, -1.9f));
            r.Paint(Mat.HullAccent, float3(-4, 0.55f, 1.35f), float3(4, 0.8f, 4.0f));
            r.Paint(Mat.HullAccent, float3(-4, -1, 7.45f), float3(4, 1.5f, 7.75f));
            r.Paint(Mat.HullPaint, float3(-0.18f, -0.25f, 7.4f), float3(0.18f, 1.5f, 7.8f));
        }

        static void Exterior(VoxelRecipe r)
        {
            // Recessed panel seams, one or two voxels deep.
            r.Mirrored(() =>
            {
                r.Cut(float3(2.95f, -0.6f, -3.35f), float3(3.05f, 2.3f, -3.25f));
                r.Cut(float3(2.95f, -0.6f, -1.55f), float3(3.05f, 2.3f, -1.45f));
                r.Cut(float3(2.95f, 0.35f, -4.5f), float3(3.05f, 0.4f, -0.3f));
                r.Cut(float3(1.95f, -0.9f, 1.3f), float3(2.05f, 2.4f, 1.35f));
                r.Cut(float3(1.95f, -0.9f, 3.35f), float3(2.05f, 2.4f, 3.4f));
                r.Cut(float3(1.1f, 2.5f, -4.8f), float3(1.15f, 2.6f, 3.3f));
                // Louvred radiators on the sponson roof
                r.Box(Mat.DarkMetal, float3(1.75f, 2.1f, -4.1f), float3(2.5f, 2.3f, -2.3f));
                for (int i = 0; i < 9; i++) r.Cut(float3(1.85f, 2.2f, -4.0f + i * 0.2f), float3(2.4f, 2.35f, -3.9f + i * 0.2f));
                // Side greebles
                r.Hard(() =>
                {
                    r.Box(Mat.DarkMetal, float3(2.95f, -0.15f, -2.9f), float3(3.1f, 0.25f, -2.0f));
                    r.Box(Mat.BareMetal, float3(3.0f, 0.75f, -4.2f), float3(3.1f, 1.05f, -3.7f));
                    r.Box(Mat.DarkMetal, float3(3.0f, 1.7f, -1.2f), float3(3.1f, 1.95f, -0.5f));
                    r.Box(Mat.DarkMetal, float3(1.95f, 1.75f, 2.0f), float3(2.1f, 1.95f, 3.0f));
                });
                // Conduits along the shoulder
                r.Pipe(Mat.Copper, 0.05f, float3(1.25f, 2.55f, -4.7f), float3(1.25f, 2.55f, -0.4f), float3(1.5f, 2.4f, 0.1f), float3(1.5f, 2.38f, 3.0f));
                r.Pipe(Mat.DarkMetal, 0.075f, float3(1.42f, 2.48f, -4.7f), float3(1.42f, 2.48f, 2.6f));
                // Pylons to the booster mounts
                r.Loft(Mat.HullDark, -5.3f, float4(0.45f, 0.22f, 3.05f, 0.6f), 0.08f, -3.3f, float4(0.45f, 0.22f, 3.05f, 0.6f), 0.08f);
                r.Loft(Mat.HullDark, -3.3f, float4(0.45f, 0.22f, 3.05f, 0.6f), 0.08f, -2.7f, float4(0.1f, 0.1f, 2.95f, 0.6f), 0.03f);
                r.Box(Mat.Hazard, float3(3.3f, 0.35f, -5.0f), float3(3.45f, 0.85f, -3.6f));
                // Manoeuvring thruster blocks
                RcsBlock(r, float3(1.62f, 1.75f, 4.35f));
                RcsBlock(r, float3(2.15f, 1.65f, -5.05f));
                RcsBlock(r, float3(1.2f, -0.55f, 6.9f));
                // Landing skids
                r.Box(Mat.DarkMetal, float3(1.35f, -1.3f, 2.2f), float3(1.6f, -0.8f, 2.6f));
                r.Box(Mat.DarkMetal, float3(1.35f, -1.3f, -4.0f), float3(1.6f, -0.8f, -3.6f));
                r.Loft(Mat.BareMetal, -4.6f, float4(0.18f, 0.07f, 1.47f, -1.37f), 0.04f, 3.2f, float4(0.18f, 0.07f, 1.47f, -1.37f), 0.04f);
                r.Loft(Mat.BareMetal, 3.2f, float4(0.18f, 0.07f, 1.47f, -1.37f), 0.04f, 3.7f, float4(0.12f, 0.05f, 1.47f, -1.2f), 0.03f);
                // Tail fins carry the navigation lights
                r.BoxRot(Mat.HullPaint, float3(1.75f, 2.65f, -5.7f), float3(0.12f, 1.5f, 1.3f), float3(-18, 0, -28), 0.03f);
                r.BoxRot(Mat.HullAccent, float3(2.05f, 3.2f, -5.95f), float3(0.13f, 0.3f, 1.12f), float3(-18, 0, -28), 0.03f);
                r.Cyl(Mat.BareMetal, float3(1.15f, 2.2f, -5.7f), float3(1.6f, 2.35f, -5.7f), 0.16f);
                // Headlight housings on the nose
                r.Box(Mat.DarkMetal, float3(0.55f, -0.42f, 7.9f), float3(0.9f, -0.12f, 8.25f), 0.03f);
                r.Box(Mat.GlowFlood, float3(0.62f, -0.36f, 8.2f), float3(0.83f, -0.18f, 8.3f));
                // Engine bay flanks
                r.Box(Mat.DarkMetal, float3(1.45f, 0.1f, -6.9f), float3(1.65f, 1.4f, -6.0f), 0.04f);
                r.Pipe(Mat.BareMetal, 0.06f, float3(1.7f, 0.3f, -6.8f), float3(1.8f, 0.3f, -5.6f), float3(1.95f, 0.3f, -4.9f));
                r.Pipe(Mat.Copper, 0.05f, float3(1.7f, 0.5f, -6.8f), float3(1.8f, 0.5f, -5.6f), float3(1.95f, 0.5f, -4.9f));
            });

            // Dorsal spine with the weapon and utility mounts
            r.Loft(Mat.HullDark, -4.6f, float4(0.55f, 0.08f, 0, 2.58f), 0.05f, 2.9f, float4(0.55f, 0.08f, 0, 2.6f), 0.05f);
            r.Loft(Mat.HullDark, 2.9f, float4(0.55f, 0.08f, 0, 2.6f), 0.05f, 3.6f, float4(0.35f, 0.02f, 0, 2.52f), 0.02f);
            r.Cyl(Mat.DarkMetal, float3(0, 2.5f, 1.6f), float3(0, 2.75f, 1.6f), 0.7f, 0.62f);
            r.Cyl(Mat.BareMetal, float3(0, 2.7f, 1.6f), float3(0, 2.8f, 1.6f), 0.55f, 0.55f, 0.35f);
            foreach (float z in new[] { -3.2f, -2.1f }) r.Cyl(Mat.DarkMetal, float3(0, 2.5f, z), float3(0, 2.75f, z), 0.42f, 0.38f);
            r.Hard(() =>
            {
                r.Box(Mat.BareMetal, float3(-0.35f, 2.6f, -1.6f), float3(0.35f, 2.75f, -0.8f));
                r.Box(Mat.DarkMetal, float3(-0.25f, 2.6f, -0.6f), float3(-0.05f, 2.85f, -0.2f));
                r.Box(Mat.HullAccent, float3(0.1f, 2.6f, -0.55f), float3(0.35f, 2.75f, -0.25f));
                r.Box(Mat.BareMetal, float3(-0.4f, 2.6f, -2.5f), float3(0.4f, 2.7f, -2.0f));
            });
            // Whip antennas and sensor nose
            r.Pipe(Mat.BareMetal, 0.03f, float3(-0.45f, 2.6f, 0.3f), float3(-0.45f, 3.6f, 0.05f));
            r.Pipe(Mat.BareMetal, 0.03f, float3(-0.35f, 2.6f, 0.45f), float3(-0.35f, 3.2f, 0.3f));
            r.Cyl(Mat.DarkMetal, float3(0.3f, -0.1f, 8.1f), float3(0.3f, -0.1f, 8.75f), 0.07f, 0.05f);
            r.Cyl(Mat.BareMetal, float3(0.3f, -0.1f, 8.7f), float3(0.3f, -0.1f, 9.0f), 0.03f);
            r.Box(Mat.DarkMetal, float3(-0.4f, 0.05f, 7.85f), float3(0.4f, 0.32f, 8.25f), 0.04f);
            r.Box(Mat.ScreenGlass, float3(-0.32f, 0.1f, 8.2f), float3(0.32f, 0.25f, 8.3f));
            // Belly: tanks and cargo doors
            r.Mirrored(() => r.Cyl(Mat.Foil, float3(0.62f, -0.95f, -3.4f), float3(0.62f, -0.95f, 1.8f), 0.3f));
            r.Box(Mat.DarkMetal, float3(-1.1f, -1.1f, -1.1f), float3(1.1f, -0.9f, -0.9f));
            r.Box(Mat.DarkMetal, float3(-1.1f, -1.1f, 0.6f), float3(1.1f, -0.9f, 0.8f));
            // Main engine bay: an open socket the engine module plugs into
            r.Cut(float3(-1.15f, -0.25f, -7.1f), float3(1.15f, 1.75f, -6.55f));
            r.Paint(Mat.DarkMetal, float3(-1.3f, -0.4f, -7.1f), float3(1.3f, 1.9f, -6.45f));
            r.Cyl(Mat.BareMetal, float3(0, 0.75f, -6.6f), float3(0, 0.75f, -6.75f), 0.7f, 0.7f, 0.5f);
            // Docking recess: the port sponson ends square here, leaving room for the collar and the gangway's end frame.
            r.Cut(float3(-3.6f, -1.0f, -0.24f), float3(-2.0f, 2.6f, 1.4f));
            // Docking hatch collar, port side
            r.Box(Mat.DarkMetal, float3(-2.2f, -0.2f, -0.05f), float3(-1.7f, 2.2f, 1.15f), 0.08f);
            r.Box(Mat.Hazard, float3(-2.25f, -0.15f, 0.0f), float3(-2.1f, 2.15f, 1.1f));
            r.Box(Mat.DarkMetal, float3(-2.3f, -0.05f, 0.05f), float3(-2.1f, 2.05f, 1.05f));
        }

        internal static void RcsBlock(VoxelRecipe r, float3 c)
        {
            r.Box(Mat.DarkMetal, c - float3(0.12f, 0.2f, 0.25f), c + float3(0.22f, 0.2f, 0.25f), 0.03f);
            r.Cyl(Mat.BareMetal, c + float3(0.2f, 0, 0), c + float3(0.32f, 0, 0), 0.07f, 0.1f, 0.05f);
            r.Cyl(Mat.BareMetal, c + float3(0.05f, 0.18f, 0), c + float3(0.05f, 0.3f, 0), 0.07f, 0.1f, 0.05f);
            r.Cyl(Mat.BareMetal, c + float3(0.05f, 0, 0.22f), c + float3(0.05f, 0, 0.35f), 0.07f, 0.1f, 0.05f);
        }

        /// <summary>Walkable volumes. ShipLayout repeats the names for gameplay (footsteps, ambience).</summary>
        static void Rooms(VoxelRecipe r)
        {
            // Cockpit follows the nose taper
            r.Loft(Mat.CabinPanel, 3.75f, float4(1.55f, 1.18f, 0, 1.1f), 0.5f, 5.0f, float4(1.66f, 1.16f, 0, 1.1f), 0.55f, OpMode.Paint);
            r.Loft(Mat.CabinTrim, 5.0f, float4(1.66f, 1.16f, 0, 1.1f), 0.55f, 7.05f, float4(1.2f, 0.45f, 0, 0.39f), 0.25f, OpMode.Paint);
            r.Loft(Mat.Air, 3.8f, float4(1.5f, 1.1f, 0, 1.1f), 0.5f, 5.0f, float4(1.6f, 1.1f, 0, 1.1f), 0.55f, OpMode.Cut);
            r.Loft(Mat.Air, 5.0f, float4(1.6f, 1.1f, 0, 1.1f), 0.55f, 7.0f, float4(1.15f, 0.39f, 0, 0.39f), 0.2f, OpMode.Cut);
            r.Cut(float3(-1.4f, 0, 3.8f), float3(1.4f, 0.8f, 6.2f));
            // Cabin, hold, engineering
            Room(r, float3(-1.65f, 0, -0.2f), float3(1.65f, 2.2f, 3.6f), Mat.CabinPanel, 0.35f);
            Room(r, float3(-2.6f, 0, -4.0f), float3(2.6f, 2.1f, -0.4f), Mat.StationDark, 0.3f);
            Room(r, float3(-1.6f, 0, -6.2f), float3(1.6f, 2.05f, -4.2f), Mat.CabinTrim, 0.75f);
            // Doorways with frames
            Doorway(r, 3.6f, 3.8f); Doorway(r, -0.4f, -0.2f); Doorway(r, -4.2f, -4.0f);
            // Deck
            r.Paint(Mat.CabinFloor, float3(-1.7f, -0.15f, -0.5f), float3(1.7f, 0, 6.6f));
            r.Paint(Mat.Grating, float3(-0.6f, -0.15f, -4.0f), float3(0.6f, 0, -0.4f));
            r.Paint(Mat.DarkMetal, float3(-2.7f, -0.15f, -4.0f), float3(-0.6f, 0, -0.4f));
            r.Paint(Mat.DarkMetal, float3(0.6f, -0.15f, -4.0f), float3(2.7f, 0, -0.4f));
            r.Paint(Mat.Hazard, float3(-0.7f, -0.15f, -4.0f), float3(-0.6f, 0, -0.4f));
            r.Paint(Mat.Hazard, float3(0.6f, -0.15f, -4.0f), float3(0.7f, 0, -0.4f));
            r.Paint(Mat.Grating, float3(-1.7f, -0.15f, -6.3f), float3(1.7f, 0, -4.0f));
        }

        internal static void Room(VoxelRecipe r, float3 lo, float3 hi, Mat wall, float ch)
        {
            float cx = (lo.x + hi.x) / 2, hw = (hi.x - lo.x) / 2, hh = (hi.y - lo.y) / 2, cy = (hi.y + lo.y) / 2;
            r.Paint(wall, lo - 0.1f, hi + 0.1f);
            r.Loft(Mat.Air, lo.z, float4(hw, hh, cx, cy), ch, hi.z, float4(hw, hh, cx, cy), ch, OpMode.Cut);
            r.Cut(lo, float3(hi.x, lo.y + hh, hi.z));
        }

        internal static void Doorway(VoxelRecipe r, float z0, float z1)
        {
            r.Box(Mat.CabinTrim, float3(-0.65f, 0, z0 - 0.05f), float3(0.65f, 2.15f, z1 + 0.05f), 0.02f);
            r.Cut(float3(-0.48f, 0, z0 - 0.2f), float3(0.48f, 2.0f, z1 + 0.2f));
            r.Paint(Mat.Hazard, float3(-0.55f, -0.1f, z0 - 0.05f), float3(0.55f, 0, z1 + 0.05f));
        }

        static void Canopy(VoxelRecipe r)
        {
            r.Paint(Mat.Glass, float3(-2.2f, 0.9f, 5.1f), float3(2.2f, 2.5f, 6.95f));
            r.Paint(Mat.Glass, float3(1.4f, 1.0f, 4.35f), float3(2.2f, 1.65f, 5.0f));
            r.Paint(Mat.Glass, float3(-2.2f, 1.0f, 4.35f), float3(-1.4f, 1.65f, 5.0f));
            r.Mirrored(() =>
            {
                r.Paint(Mat.Rubber, float3(0.72f, 0.9f, 5.0f), float3(0.82f, 2.6f, 7.0f));    // canopy bars
                r.Paint(Mat.Rubber, float3(1.0f, 0.8f, 5.85f), float3(2.3f, 1.62f, 5.95f));    // side pillar
            });
            r.Paint(Mat.HullDark, float3(-2.2f, 0.85f, 5.0f), float3(2.2f, 2.6f, 5.1f));
        }

        internal static void CockpitFurniture(VoxelRecipe r)
        {
            // Instrument panel: base, cowl and three tilted display housings
            r.Loft(Mat.CabinTrim, 6.3f, float4(1.25f, 0.36f, 0, 0.36f), 0.05f, 6.95f, float4(1.15f, 0.39f, 0, 0.39f), 0.05f);
            r.BoxRot(Mat.DarkMetal, float3(0, 0.42f, 6.28f), float3(2.3f, 0.34f, 0.5f), float3(-32, 0, 0), 0.05f);
            r.BoxRot(Mat.Rubber, float3(0, 0.80f, 6.62f), float3(2.2f, 0.12f, 0.55f), float3(3, 0, 0), 0.05f);
            r.BoxRot(Mat.CabinTrim, float3(0, 0.76f, 6.22f), float3(0.72f, 0.40f, 0.10f), float3(28, 0, 0), 0.03f);
            r.BoxRot(Mat.CabinTrim, float3(-0.72f, 0.73f, 6.14f), float3(0.60f, 0.38f, 0.10f), float3(28, -22, 0), 0.03f);
            r.BoxRot(Mat.CabinTrim, float3(0.72f, 0.73f, 6.14f), float3(0.60f, 0.38f, 0.10f), float3(28, 22, 0), 0.03f);
            r.Cut(float3(-0.35f, 0, 5.6f), float3(0.35f, 0.48f, 6.6f)); // knee room
            r.Mirrored(() =>
            {
                // Side consoles
                r.Box(Mat.CabinTrim, float3(0.72f, 0, 4.9f), float3(1.5f, 0.55f, 6.15f), 0.04f);
                r.Box(Mat.DarkMetal, float3(0.78f, 0.5f, 5.0f), float3(1.2f, 0.62f, 6.0f), 0.03f);
                r.Hard(() =>
                {
                    for (int i = 0; i < 7; i++)
                        for (int k = 0; k < 4; k++)
                        {
                            int h = (i * 7 + k * 13) % 9;
                            Mat m = h == 0 ? Mat.GlowAmber : h == 3 ? Mat.GlowGreen : h == 5 ? Mat.GlowCool : Mat.BareMetal;
                            float3 b = float3(0.85f + k * 0.1f, 0.6f, 5.1f + i * 0.1f);
                            r.Box(m, b, b + 0.05f);
                        }
                });
                // Rear wall lockers and handholds
                r.Box(Mat.CabinTrim, float3(0.75f, 0, 3.8f), float3(1.45f, 1.7f, 4.15f), 0.03f);
                r.Cut(float3(0.8f, 0.1f, 4.1f), float3(1.4f, 0.8f, 4.2f));
                r.Cut(float3(0.8f, 0.9f, 4.1f), float3(1.4f, 1.6f, 4.2f));
                r.Paint(Mat.HullAccent, float3(0.85f, 1.2f, 4.0f), float3(1.35f, 1.3f, 4.2f));
                r.Pipe(Mat.Copper, 0.04f, float3(1.3f, 2.0f, 3.8f), float3(1.3f, 2.0f, 5.0f));
            });
            // Overhead switch panel
            r.Box(Mat.CabinTrim, float3(-0.45f, 2.05f, 4.25f), float3(0.45f, 2.25f, 5.0f), 0.03f);
            r.Hard(() =>
            {
                for (int i = 0; i < 6; i++)
                    for (int k = 0; k < 7; k++)
                    {
                        int h = (i * 5 + k * 11) % 13;
                        Mat m = h == 0 ? Mat.GlowRed : h == 4 ? Mat.GlowAmber : h == 7 ? Mat.GlowGreen : Mat.DarkMetal;
                        r.Box(m, float3(-0.35f + k * 0.1f, 2.0f, 4.35f + i * 0.1f), float3(-0.3f + k * 0.1f, 2.05f, 4.4f + i * 0.1f));
                    }
            });
            // Slot reserved for a future AI interface, between centre and right displays
            r.Cyl(Mat.DarkMetal, float3(0.39f, 0.72f, 6.32f), float3(0.39f, 0.93f, 6.24f), 0.05f);
        }

        static void Cabin(VoxelRecipe r)
        {
            // --- Berth, starboard ---
            r.Paint(Mat.Laminate, float3(0.75f, 0.0f, 1.4f), float3(1.88f, 1.9f, 3.7f));
            r.Loft(Mat.Air, 1.5f, float4(0.55f, 0.6f, 1.25f, 1.1f), 0.15f, 3.5f, float4(0.55f, 0.6f, 1.25f, 1.1f), 0.15f, OpMode.Cut);
            r.Box(Mat.Laminate, float3(0.8f, 0, 1.45f), float3(1.8f, 0.45f, 3.55f), 0.02f);
            r.Cut(float3(0.75f, 0.08f, 1.6f), float3(0.85f, 0.38f, 2.45f)); r.Box(Mat.CabinTrim, float3(0.83f, 0.1f, 1.62f), float3(0.9f, 0.36f, 2.43f));
            r.Cut(float3(0.75f, 0.08f, 2.55f), float3(0.85f, 0.38f, 3.4f)); r.Box(Mat.CabinTrim, float3(0.83f, 0.1f, 2.57f), float3(0.9f, 0.36f, 3.38f));
            r.Box(Mat.BareMetal, float3(0.78f, 0.25f, 1.9f), float3(0.85f, 0.3f, 2.15f)); r.Box(Mat.BareMetal, float3(0.78f, 0.25f, 2.85f), float3(0.85f, 0.3f, 3.1f));
            r.Box(Mat.White, float3(0.85f, 0.45f, 1.5f), float3(1.78f, 0.6f, 3.5f), 0.06f);
            r.Box(Mat.Blanket, float3(0.82f, 0.45f, 1.5f), float3(1.79f, 0.66f, 2.75f), 0.07f);
            r.BoxRot(Mat.Blanket, float3(1.15f, 0.68f, 2.6f), float3(0.6f, 0.12f, 0.45f), float3(4, 18, 6), 0.06f);
            r.BoxRot(Mat.Fabric, float3(1.35f, 0.68f, 3.2f), float3(0.7f, 0.17f, 0.42f), float3(-10, 4, 0), 0.08f);
            r.Box(Mat.CabinTrim, float3(1.45f, 1.45f, 1.5f), float3(1.85f, 1.5f, 3.5f)); // shelf
            r.Cut(float3(1.7f, 0.95f, 2.1f), float3(2.1f, 1.3f, 2.8f)); r.Box(Mat.Glass, float3(1.85f, 0.95f, 2.1f), float3(1.9f, 1.3f, 2.8f)); // porthole
            r.Paint(Mat.BareMetal, float3(1.78f, 0.88f, 2.03f), float3(1.83f, 1.37f, 2.87f));

            // --- Galley, port ---
            r.Box(Mat.CabinTrim, float3(-1.65f, 0, 1.75f), float3(-1.1f, 0.88f, 3.6f), 0.02f);
            r.Box(Mat.Laminate, float3(-1.7f, 0.86f, 1.7f), float3(-1.05f, 0.92f, 3.6f), 0.01f);
            r.Cut(float3(-1.12f, 0.1f, 1.8f), float3(-1.05f, 0.8f, 1.85f)); r.Cut(float3(-1.12f, 0.1f, 2.4f), float3(-1.05f, 0.8f, 2.45f)); r.Cut(float3(-1.12f, 0.1f, 3.0f), float3(-1.05f, 0.8f, 3.05f));
            r.Cut(float3(-1.5f, 0.75f, 2.95f), float3(-1.2f, 1.0f, 3.4f)); r.Paint(Mat.BareMetal, float3(-1.55f, 0.7f, 2.9f), float3(-1.15f, 0.93f, 3.45f));
            r.Pipe(Mat.BareMetal, 0.03f, float3(-1.57f, 0.9f, 3.15f), float3(-1.57f, 1.2f, 3.15f), float3(-1.4f, 1.2f, 3.15f));
            r.Box(Mat.ScreenGlass, float3(-1.55f, 0.9f, 2.0f), float3(-1.15f, 0.95f, 2.6f)); // hob
            r.Ring(Mat.GlowRed, float3(-1.35f, 0.94f, 2.18f), float3(0, 1, 0), 0.09f, 0.02f);
            r.Box(Mat.CabinPanel, float3(-1.7f, 1.45f, 1.75f), float3(-1.32f, 2.1f, 3.6f), 0.02f);
            r.Cut(float3(-1.35f, 1.5f, 2.35f), float3(-1.25f, 2.05f, 2.4f)); r.Cut(float3(-1.35f, 1.5f, 2.95f), float3(-1.25f, 2.05f, 3.0f));
            r.Box(Mat.GlowWarm, float3(-1.6f, 1.4f, 1.9f), float3(-1.5f, 1.45f, 3.45f)); // strip under the cupboards
            r.Paint(Mat.White, float3(-1.8f, 0.92f, 1.75f), float3(-1.62f, 1.4f, 3.6f)); // splashback

            // --- Dinette, starboard aft ---
            r.Box(Mat.CabinTrim, float3(1.2f, 0, -0.2f), float3(1.65f, 0.4f, 1.3f), 0.02f);
            r.Box(Mat.Leather, float3(1.17f, 0.4f, -0.18f), float3(1.62f, 0.52f, 1.28f), 0.04f);
            r.Box(Mat.Leather, float3(1.52f, 0.55f, -0.18f), float3(1.66f, 1.05f, 1.28f), 0.04f);
            r.Cyl(Mat.BareMetal, float3(0.92f, 0, 0.55f), float3(0.92f, 0.7f, 0.55f), 0.05f);
            r.Box(Mat.Laminate, float3(0.7f, 0.68f, 0.15f), float3(1.15f, 0.74f, 0.95f), 0.02f);
            // --- Suit locker, port ---
            r.Box(Mat.CabinTrim, float3(-1.65f, 0, 1.2f), float3(-1.15f, 2.0f, 1.7f), 0.02f);
            r.Cut(float3(-1.2f, 0.1f, 1.25f), float3(-1.1f, 1.9f, 1.65f));
            r.Box(Mat.HullAccent, float3(-1.25f, 0.15f, 1.3f), float3(-1.18f, 1.85f, 1.6f));
            // --- Docking hatch opening (door is a separate moving part) ---
            r.Cut(float3(-2.4f, 0, 0.15f), float3(-1.55f, 1.9f, 0.95f));
            r.Box(Mat.Hazard, float3(-1.72f, 0, 0.05f), float3(-1.62f, 2.0f, 0.15f)); r.Box(Mat.Hazard, float3(-1.72f, 0, 0.95f), float3(-1.62f, 2.0f, 1.05f));
            r.Box(Mat.Hazard, float3(-1.72f, 1.9f, 0.05f), float3(-1.62f, 2.0f, 1.05f));
            r.Box(Mat.GlowAmber, float3(-1.66f, 1.35f, -0.05f), float3(-1.6f, 1.45f, 0.0f));
            // Ceiling: light troughs, ducts, cable tray
            r.Box(Mat.CabinTrim, float3(-0.35f, 2.12f, -0.2f), float3(0.35f, 2.25f, 3.6f), 0.02f);
            r.Box(Mat.GlowWarm, float3(-0.12f, 2.08f, 0.3f), float3(0.12f, 2.14f, 1.1f));
            r.Box(Mat.GlowWarm, float3(-0.12f, 2.08f, 2.2f), float3(0.12f, 2.14f, 3.0f));
            r.Pipe(Mat.DarkMetal, 0.06f, float3(0.55f, 2.12f, -0.2f), float3(0.55f, 2.12f, 3.6f));
            r.Pipe(Mat.Copper, 0.03f, float3(0.7f, 2.12f, -0.2f), float3(0.7f, 2.12f, 3.6f));
            r.Box(Mat.GlowWarm, float3(1.2f, 1.4f, 3.42f), float3(1.4f, 1.44f, 3.48f)); // reading lamp
        }

        static void Cargo(VoxelRecipe r)
        {
            r.Mirrored(() =>
            {
                for (int i = 0; i < 5; i++) // structural ribs
                    r.Box(Mat.DarkMetal, float3(2.45f, 0, -3.95f + i * 0.85f), float3(2.62f, 2.0f, -3.85f + i * 0.85f));
                r.Pipe(Mat.BareMetal, 0.035f, float3(2.4f, 0.95f, -3.9f), float3(2.4f, 0.95f, -0.5f));
                r.Pipe(Mat.BareMetal, 0.035f, float3(2.4f, 1.55f, -3.9f), float3(2.4f, 1.55f, -0.5f));
                r.Box(Mat.GlowCool, float3(1.5f, 2.06f, -3.4f), float3(1.6f, 2.12f, -2.5f));
                r.Box(Mat.GlowCool, float3(1.5f, 2.06f, -1.7f), float3(1.6f, 2.12f, -0.9f));
                r.Pipe(Mat.DarkMetal, 0.08f, float3(1.1f, 2.0f, -4.0f), float3(1.1f, 2.0f, -0.4f));
            });
            r.Box(Mat.HullAccent, float3(-0.1f, 2.0f, -4.0f), float3(0.1f, 2.12f, -0.4f)); // crane rail
            r.Box(Mat.DarkMetal, float3(-0.2f, 1.88f, -2.9f), float3(0.2f, 2.05f, -2.5f), 0.02f);
            // Containers and loose freight, strapped to the deck
            Crate(r, float3(-2.35f, 0, -3.7f), float3(1.2f, 0.9f, 1.3f), Mat.HullAccent);
            Crate(r, float3(-2.3f, 0.92f, -3.55f), float3(1.05f, 0.75f, 0.95f), Mat.StationPaint);
            Crate(r, float3(-2.35f, 0, -2.2f), float3(1.15f, 0.7f, 0.9f), Mat.StationDark);
            Crate(r, float3(1.25f, 0, -3.75f), float3(1.1f, 0.75f, 1.0f), Mat.StationPaint);
            Crate(r, float3(1.3f, 0.77f, -3.65f), float3(0.95f, 0.6f, 0.8f), Mat.HullAccent);
            Crate(r, float3(1.35f, 0, -1.6f), float3(1.0f, 1.0f, 1.0f), Mat.HullDark);
            r.Cyl(Mat.HullAccent, float3(1.75f, 0, -2.25f), float3(1.75f, 0.85f, -2.25f), 0.28f);
            r.Cyl(Mat.HullDark, float3(-1.75f, 0, -0.9f), float3(-1.75f, 0.85f, -0.9f), 0.28f);
            r.Cyl(Mat.StationPaint, float3(-2.25f, 0, -1.05f), float3(-2.25f, 0.85f, -1.05f), 0.24f);
            r.Ring(Mat.BareMetal, float3(1.75f, 0.42f, -2.25f), float3(0, 1, 0), 0.28f, 0.025f);
            r.Ring(Mat.BareMetal, float3(-1.75f, 0.42f, -0.9f), float3(0, 1, 0), 0.28f, 0.025f);
        }

        static void Crate(VoxelRecipe r, float3 lo, float3 size, Mat body)
        {
            float3 hi = lo + size;
            r.Box(Mat.DarkMetal, lo, hi, 0.02f);
            r.Box(body, lo + float3(0.05f, 0.05f, -0.0f), hi - float3(0.05f, 0.05f, 0.0f));
            r.Box(body, lo + float3(-0.0f, 0.05f, 0.05f), hi - float3(0.0f, 0.05f, 0.05f));
            r.Box(Mat.Rubber, float3(lo.x - 0.03f, lo.y, lo.z + size.z * 0.28f), float3(hi.x + 0.03f, hi.y + 0.03f, lo.z + size.z * 0.28f + 0.06f));
            r.Box(Mat.Rubber, float3(lo.x - 0.03f, lo.y, lo.z + size.z * 0.68f), float3(hi.x + 0.03f, hi.y + 0.03f, lo.z + size.z * 0.68f + 0.06f));
        }

        static void Engineering(VoxelRecipe r)
        {
            // Reactor stands in its own interior bay (starboard); the module is ReactorModel, this is the socket.
            r.Cyl(Mat.DarkMetal, float3(0.95f, 0, -5.45f), float3(0.95f, 0.12f, -5.45f), 0.62f);
            r.Cyl(Mat.DarkMetal, float3(0.95f, 1.95f, -5.45f), float3(0.95f, 2.2f, -5.45f), 0.45f);
            // Control desk, port
            r.Box(Mat.CabinTrim, float3(-1.6f, 0, -5.6f), float3(-1.05f, 0.8f, -4.5f), 0.02f);
            r.BoxRot(Mat.DarkMetal, float3(-1.32f, 0.86f, -5.05f), float3(0.55f, 0.1f, 1.05f), float3(0, 0, -18), 0.02f);
            r.Box(Mat.DarkMetal, float3(-1.62f, 1.05f, -5.5f), float3(-1.5f, 1.65f, -4.6f), 0.02f);
            r.Box(Mat.ScreenGlass, float3(-1.52f, 1.1f, -5.45f), float3(-1.47f, 1.6f, -4.65f));
            r.Hard(() =>
            {
                for (int i = 0; i < 8; i++)
                    r.Box(i % 3 == 0 ? Mat.GlowAmber : i % 4 == 1 ? Mat.GlowGreen : Mat.BareMetal, float3(-1.2f, 0.85f, -5.45f + i * 0.1f), float3(-1.15f, 0.92f, -5.4f + i * 0.1f));
            });
            // Pipework
            r.Pipe(Mat.Copper, 0.07f, float3(0.45f, 0.1f, -6.1f), float3(0.45f, 1.95f, -6.1f), float3(-1.4f, 1.95f, -6.1f), float3(-1.4f, 0.0f, -6.1f));
            r.Pipe(Mat.BareMetal, 0.05f, float3(0.25f, 0.1f, -6.12f), float3(0.25f, 1.78f, -6.12f), float3(-1.2f, 1.78f, -6.12f), float3(-1.2f, 0.0f, -6.12f));
            r.Pipe(Mat.DarkMetal, 0.09f, float3(1.45f, 0.2f, -6.0f), float3(1.45f, 0.2f, -4.3f));
            r.Pipe(Mat.Copper, 0.05f, float3(1.5f, 1.2f, -6.1f), float3(1.5f, 1.2f, -4.3f));
            r.Cyl(Mat.HullAccent, float3(-0.95f, 1.78f, -6.05f), float3(-0.95f, 1.78f, -5.92f), 0.13f, 0.13f, 0.08f); // valve wheel
            // Engine access: inspection window onto the main engine bay
            r.Box(Mat.Hazard, float3(-0.85f, 0.45f, -6.25f), float3(0.05f, 1.45f, -6.15f));
            r.Box(Mat.DarkMetal, float3(-0.78f, 0.52f, -6.28f), float3(-0.02f, 1.38f, -6.12f), 0.02f);
            r.Box(Mat.GlowEngine, float3(-0.6f, 0.85f, -6.15f), float3(-0.2f, 1.15f, -6.1f));
            r.Box(Mat.BareMetal, float3(-0.7f, 0.65f, -6.12f), float3(-0.1f, 0.7f, -6.05f));
            // Tool rack
            r.Box(Mat.CabinTrim, float3(-1.62f, 0.9f, -4.45f), float3(-1.5f, 1.7f, -4.22f));
        }

        static void InteriorLights(VoxelRecipe r)
        {
            // Cabin: warm strips
            r.Light(float3(0, 1.98f, 0.7f), "#FFD0A0", 1.4f, 4.5f, 0.18f);
            r.Light(float3(0, 1.98f, 2.6f), "#FFD0A0", 1.4f, 4.5f, 0.18f);
            r.Light(float3(-1.42f, 1.36f, 2.2f), "#FFC98C", 0.35f, 1.8f, 0.12f);
            r.Light(float3(-1.42f, 1.36f, 3.1f), "#FFC98C", 0.35f, 1.8f, 0.12f);
            r.Light(float3(1.3f, 1.3f, 3.3f), "#FF9E52", 0.35f, 1.8f, 0.05f);
            r.Light(float3(-1.35f, 1.05f, 2.18f), "#FF3A1E", 0.05f, 0.8f, 0.03f);
            r.Light(float3(-1.5f, 1.4f, 0.0f), "#FF9A2E", 0.06f, 1.0f, 0.03f);
            // Cockpit: low light, so the view outside dominates
            r.Light(float3(0, 1.9f, 4.4f), "#FFB27A", 0.42f, 3.0f, 0.15f);
            r.Light(float3(0, 0.86f, 5.95f), "#7FC8E8", 0.30f, 1.9f, 0.1f);
            r.Mirrored(() => r.Light(float3(0.7f, 0.86f, 5.85f), "#7FC8E8", 0.20f, 1.7f, 0.1f));
            r.Mirrored(() => r.Light(float3(1.0f, 0.2f, 4.7f), "#FF9A4E", 0.16f, 1.4f, 0.05f));
            // Hold: cool work lights
            r.Mirrored(() =>
            {
                r.Light(float3(1.55f, 1.95f, -2.95f), "#CFE0F5", 2.0f, 4.6f, 0.2f);
                r.Light(float3(1.55f, 1.95f, -1.3f), "#CFE0F5", 2.0f, 4.6f, 0.2f);
            });
            // Engineering: amber with reactor and engine glow
            r.Light(float3(-0.4f, 1.9f, -5.1f), "#FFA04A", 0.95f, 3.6f, 0.12f);
            r.Light(float3(0.4f, 1.1f, -5.2f), "#6FC0FF", 0.55f, 2.4f, 0.08f);
            r.Light(float3(-0.4f, 1.0f, -5.9f), "#7FC4FF", 0.35f, 1.8f, 0.1f);
        }

        // ---------------------------------------------------------------- moving and separate parts

        /// <summary>One leaf of a sliding interior door, 0.5 x 2.0 x 0.06 m, origin bottom centre of the doorway.</summary>
        public static VoxelRecipe DoorLeaf()
        {
            var r = new VoxelRecipe("door_leaf");
            r.Box(Mat.CabinTrim, float3(0, 0, -0.04f), float3(0.48f, 2.0f, 0.04f), 0.01f);
            r.Box(Mat.HullPaint, float3(0.06f, 0.1f, -0.05f), float3(0.42f, 0.85f, 0.05f), 0.02f);
            r.Box(Mat.HullPaint, float3(0.06f, 1.05f, -0.05f), float3(0.42f, 1.9f, 0.05f), 0.02f);
            r.Box(Mat.HullAccent, float3(0, 0.9f, -0.046f), float3(0.48f, 0.98f, 0.046f));
            r.Box(Mat.DarkMetal, float3(0, 0.92f, -0.06f), float3(0.08f, 1.08f, 0.06f), 0.01f);
            r.Cut(float3(0.14f, 1.3f, -0.1f), float3(0.34f, 1.7f, 0.1f), 0.04f);
            r.Box(Mat.Glass, float3(0.13f, 1.29f, -0.015f), float3(0.35f, 1.71f, 0.015f));
            return r;
        }

        /// <summary>Docking hatch, slides up into the hull. Origin bottom centre, thickness along X.</summary>
        public static VoxelRecipe HatchDoor()
        {
            var r = new VoxelRecipe("hatch_door");
            r.Box(Mat.HullPaint, float3(-0.08f, 0, -0.4f), float3(0.08f, 1.9f, 0.4f), 0.03f);
            r.Box(Mat.DarkMetal, float3(-0.1f, 0.15f, -0.3f), float3(0.1f, 0.75f, 0.3f), 0.03f);
            r.Box(Mat.Hazard, float3(-0.09f, 0.85f, -0.4f), float3(0.09f, 1.0f, 0.4f));
            r.Ring(Mat.BareMetal, float3(0.1f, 1.38f, 0), float3(1, 0, 0), 0.2f, 0.035f);
            r.Ring(Mat.BareMetal, float3(-0.1f, 1.38f, 0), float3(1, 0, 0), 0.2f, 0.035f);
            r.Cyl(Mat.Air, float3(-0.2f, 1.38f, 0), float3(0.2f, 1.38f, 0), 0.17f, -1, 0, OpMode.Cut);
            r.Cyl(Mat.Glass, float3(-0.02f, 1.38f, 0), float3(0.02f, 1.38f, 0), 0.18f);
            r.Pipe(Mat.BareMetal, 0.02f, float3(0.13f, 0.55f, -0.18f), float3(0.13f, 0.55f, 0.18f));
            return r;
        }

        public static VoxelRecipe PilotSeat()
        {
            var r = new VoxelRecipe("pilot_seat");
            r.Cyl(Mat.DarkMetal, float3(0, 0, 0), float3(0, 0.06f, 0), 0.28f);
            r.Cyl(Mat.BareMetal, float3(0, 0, 0), float3(0, 0.36f, 0), 0.09f);
            r.Box(Mat.CabinTrim, float3(-0.27f, 0.32f, -0.25f), float3(0.27f, 0.4f, 0.28f), 0.03f);
            r.Box(Mat.Leather, float3(-0.25f, 0.38f, -0.22f), float3(0.25f, 0.5f, 0.3f), 0.05f);
            r.BoxRot(Mat.CabinTrim, float3(0, 0.82f, -0.33f), float3(0.54f, 0.95f, 0.08f), float3(-10, 0, 0), 0.03f);
            r.BoxRot(Mat.Leather, float3(0, 0.80f, -0.26f), float3(0.46f, 0.72f, 0.1f), float3(-10, 0, 0), 0.05f);
            r.BoxRot(Mat.HullAccent, float3(0, 0.95f, -0.225f), float3(0.12f, 0.4f, 0.06f), float3(-10, 0, 0), 0.02f);
            r.BoxRot(Mat.Leather, float3(0, 1.32f, -0.35f), float3(0.3f, 0.2f, 0.12f), float3(-10, 0, 0), 0.05f);
            r.Mirrored(() =>
            {
                r.Box(Mat.CabinTrim, float3(0.27f, 0.4f, -0.2f), float3(0.32f, 0.62f, -0.1f));
                r.Box(Mat.Rubber, float3(0.25f, 0.6f, -0.22f), float3(0.35f, 0.65f, 0.25f), 0.02f);
                r.BoxRot(Mat.Rubber, float3(0.15f, 0.88f, -0.2f), float3(0.05f, 0.7f, 0.02f), float3(-10, 0, 8), 0.01f);
            });
            // Stick and throttle
            r.Cyl(Mat.DarkMetal, float3(0.30f, 0.64f, 0.18f), float3(0.30f, 0.7f, 0.18f), 0.045f);
            r.Pipe(Mat.Rubber, 0.022f, float3(0.30f, 0.68f, 0.18f), float3(0.30f, 0.82f, 0.2f));
            r.Ball(Mat.GlowRed, float3(0.30f, 0.845f, 0.2f), 0.012f);
            r.Box(Mat.DarkMetal, float3(-0.35f, 0.64f, 0.05f), float3(-0.25f, 0.68f, 0.26f), 0.01f);
            r.Pipe(Mat.BareMetal, 0.015f, float3(-0.30f, 0.66f, 0.18f), float3(-0.30f, 0.76f, 0.21f));
            r.Box(Mat.Rubber, float3(-0.34f, 0.75f, 0.18f), float3(-0.26f, 0.79f, 0.24f), 0.015f);
            return r;
        }

        // ---- lived-in clutter, modelled at 1-2 cm ----
        public static VoxelRecipe Prop(string id)
        {
            var r = new VoxelRecipe("prop_" + id);
            switch (id)
            {
                case "mug":
                    r.Cyl(Mat.HullAccent, float3(0, 0, 0), float3(0, 0.1f, 0), 0.042f); r.Cyl(Mat.Air, float3(0, 0.015f, 0), float3(0, 0.12f, 0), 0.033f, -1, 0, OpMode.Cut);
                    r.Cyl(Mat.Leather, float3(0, 0.01f, 0), float3(0, 0.075f, 0), 0.034f); r.Ring(Mat.HullAccent, float3(0.05f, 0.05f, 0), float3(0, 0, 1), 0.024f, 0.007f);
                    break;
                case "plant":
                    r.Cyl(Mat.Rust, float3(0, 0, 0), float3(0, 0.12f, 0), 0.06f, 0.08f); r.Cyl(Mat.RockDark, float3(0, 0.1f, 0), float3(0, 0.125f, 0), 0.068f);
                    for (int i = 0; i < 11; i++)
                    {
                        float a = i * 2.4f, t = 0.05f + (i % 4) * 0.028f;
                        float3 tip = float3(cos(a) * t * 1.5f, 0.2f + (i % 5) * 0.035f, sin(a) * t * 1.5f);
                        r.Pipe(Mat.Plant, 0.007f, float3(0, 0.11f, 0), tip); r.Ball(Mat.Plant, tip, float3(0.032f, 0.014f, 0.032f));
                    }
                    break;
                case "books":
                    Mat[] m = { Mat.Blanket, Mat.Fabric, Mat.Paper, Mat.HullDark, Mat.HullAccent, Mat.Leather };
                    for (int i = 0; i < 6; i++)
                    {
                        float h = 0.17f + (i * 7 % 5) * 0.015f, x = i * 0.042f;
                        r.Box(m[i], float3(x, 0, 0), float3(x + 0.036f, h, 0.13f)); r.Box(Mat.Paper, float3(x + 0.008f, 0.006f, 0.006f), float3(x + 0.028f, h - 0.006f, 0.137f));
                    }
                    break;
                case "photo":
                    r.Box(Mat.Laminate, float3(-0.09f, 0, 0), float3(0.09f, 0.14f, 0.02f)); r.Box(Mat.Paper, float3(-0.075f, 0.015f, 0.015f), float3(0.075f, 0.125f, 0.025f));
                    r.Box(Mat.GlowAmber, float3(-0.06f, 0.075f, 0.02f), float3(0.06f, 0.08f, 0.027f)); r.Box(Mat.HullDark, float3(-0.06f, 0.03f, 0.02f), float3(0.06f, 0.07f, 0.027f));
                    break;
                case "boots":
                    r.Mirrored(() =>
                    {
                        r.Box(Mat.Rubber, float3(0.03f, 0, -0.08f), float3(0.12f, 0.03f, 0.18f), 0.01f); r.Box(Mat.Leather, float3(0.035f, 0.025f, -0.075f), float3(0.115f, 0.1f, 0.17f), 0.03f);
                        r.Box(Mat.Leather, float3(0.035f, 0.05f, -0.075f), float3(0.115f, 0.26f, 0.04f), 0.03f); r.Cut(float3(0.05f, 0.2f, -0.06f), float3(0.1f, 0.3f, 0.025f), 0.02f);
                    });
                    break;
                case "toolbox":
                    r.Box(Mat.GlowRed, float3(-0.01f, 0.1f, 0.1f), float3(0.01f, 0.11f, 0.112f));
                    r.Box(Mat.HullAccent, float3(-0.24f, 0, -0.11f), float3(0.24f, 0.2f, 0.11f), 0.015f); r.Cut(float3(-0.3f, 0.13f, -0.2f), float3(0.3f, 0.14f, 0.2f));
                    r.Pipe(Mat.BareMetal, 0.01f, float3(-0.1f, 0.2f, 0), float3(-0.1f, 0.25f, 0), float3(0.1f, 0.25f, 0), float3(0.1f, 0.2f, 0));
                    r.Box(Mat.BareMetal, float3(-0.15f, 0.1f, 0.1f), float3(-0.1f, 0.17f, 0.12f)); r.Box(Mat.BareMetal, float3(0.1f, 0.1f, 0.1f), float3(0.15f, 0.17f, 0.12f));
                    break;
                case "duffel":
                    r.Cyl(Mat.Fabric, float3(-0.3f, 0.16f, 0), float3(0.3f, 0.16f, 0), 0.16f); r.Ring(Mat.Leather, float3(-0.15f, 0.16f, 0), float3(1, 0, 0), 0.16f, 0.012f); r.Ring(Mat.Leather, float3(0.15f, 0.16f, 0), float3(1, 0, 0), 0.16f, 0.012f);
                    r.Box(Mat.Fabric, float3(-0.28f, 0, -0.12f), float3(0.28f, 0.12f, 0.12f), 0.05f);
                    break;
                case "jacket":
                    r.Box(Mat.BareMetal, float3(-0.02f, 0.55f, -0.02f), float3(0.02f, 0.6f, 0.06f)); r.Box(Mat.Leather, float3(-0.2f, 0, 0), float3(0.2f, 0.55f, 0.09f), 0.05f);
                    r.Box(Mat.Leather, float3(-0.28f, 0.08f, 0.01f), float3(-0.18f, 0.5f, 0.09f), 0.04f); r.Box(Mat.Leather, float3(0.18f, 0.08f, 0.01f), float3(0.28f, 0.5f, 0.09f), 0.04f);
                    r.Box(Mat.HullAccent, float3(-0.285f, 0.34f, 0.005f), float3(-0.18f, 0.4f, 0.095f), 0.01f); r.Cut(float3(-0.006f, 0, 0.08f), float3(0.006f, 0.5f, 0.12f));
                    break;
                case "extinguisher":
                    r.Cyl(Mat.HullAccent, float3(0, 0, 0), float3(0, 0.4f, 0), 0.075f); r.Ball(Mat.HullAccent, float3(0, 0.4f, 0), float3(0.075f, 0.05f, 0.075f)); r.Cyl(Mat.DarkMetal, float3(0, 0.42f, 0), float3(0, 0.5f, 0), 0.025f);
                    r.Pipe(Mat.Rubber, 0.012f, float3(0, 0.48f, 0), float3(0.09f, 0.42f, 0), float3(0.1f, 0.15f, 0)); r.Box(Mat.White, float3(-0.05f, 0.16f, 0.05f), float3(0.05f, 0.28f, 0.08f));
                    break;
                case "wrench":
                    r.Box(Mat.BareMetal, float3(-0.012f, 0, 0), float3(0.012f, 0.26f, 0.012f)); r.Cyl(Mat.BareMetal, float3(0, 0.28f, 0), float3(0, 0.28f, 0.014f), 0.035f, -1, 0.016f);
                    break;
                case "hammer":
                    r.Box(Mat.Laminate, float3(-0.012f, 0, 0), float3(0.012f, 0.26f, 0.02f)); r.Box(Mat.DarkMetal, float3(-0.06f, 0.24f, -0.008f), float3(0.06f, 0.285f, 0.028f), 0.005f);
                    break;
                case "bobble": // small figure on the dash
                    r.Cyl(Mat.DarkMetal, float3(0, 0, 0), float3(0, 0.015f, 0), 0.03f); r.Ball(Mat.HullAccent, float3(0, 0.045f, 0), float3(0.022f, 0.032f, 0.02f));
                    r.Ball(Mat.White, float3(0, 0.095f, 0), 0.03f); r.Box(Mat.ScreenGlass, float3(-0.02f, 0.085f, -0.032f), float3(0.02f, 0.108f, -0.015f), 0.005f);
                    break;
                default: r.Box(Mat.Hazard, 0, 0.1f); break;
            }
            return r;
        }
    }
}
