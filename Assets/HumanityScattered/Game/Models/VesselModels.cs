using HumanityScattered.Voxels;
using Unity.Mathematics;
using static Unity.Mathematics.math;

namespace HumanityScattered.Models
{
    /// <summary>
    /// Hulls of everybody else: outside only, in coarser voxels, with a silhouette that can be told apart from far away.
    /// Freighter: a long spine with containers. Digger: a squat drum with a jaw. Patrol: a white wedge between two pods.
    /// Raider: a crooked dark claw. Brute: a split ram. +Z is forward, engines plug in at the stern.
    /// </summary>
    public static class VesselModels
    {
        public static VoxelRecipe Hauler()
        {
            var r = new VoxelRecipe("hauler_hull");
            // Cab, neck and spine
            r.Loft(Mat.StationPaint, 11.5f, float4(3.0f, 2.8f, 0, 1.0f), 0.9f, 16.0f, float4(2.7f, 2.3f, 0, 0.8f), 0.9f); r.Loft(Mat.StationPaint, 16.0f, float4(2.7f, 2.3f, 0, 0.8f), 0.9f, 18.0f, float4(1.6f, 1.2f, 0, 0.2f), 0.6f); r.Paint(Mat.Glass, float3(-2.9f, 1.6f, 15.4f), float3(2.9f, 2.6f, 17.6f)); r.Paint(Mat.GlowWindow, float3(-3.2f, 1.2f, 12.4f), float3(3.2f, 1.6f, 14.6f)); r.Paint(Mat.HullDark, float3(-4, -2, 11), float3(4, -0.4f, 19)); r.Paint(Mat.StationAccent, float3(-4, 2.6f, 12), float3(4, 3.2f, 14.5f));
            r.Box(Mat.DarkMetal, float3(-0.8f, -0.8f, -12), float3(0.8f, 0.8f, 12), 0.15f); r.Mirrored(() => { r.Pipe(Mat.BareMetal, 0.18f, float3(0.9f, 1.1f, -11.5f), float3(0.9f, 1.1f, 11.6f)); r.Pipe(Mat.Copper, 0.12f, float3(0.9f, -1.1f, -11.5f), float3(0.9f, -1.1f, 11.6f)); });
            // Three pairs of containers, each pair its own colour, between frames
            for (int i = 0; i < 3; i++) { float z = -9.6f + i * 7.0f; var a = i == 0 ? Mat.Rust : i == 1 ? Mat.PaintBlue : Mat.StationAccent; var b = i == 0 ? Mat.StationPaint : i == 1 ? Mat.PaintGreen : Mat.Rust; Container(r, float3(3.0f, 0, z + 3), a); Container(r, float3(-3.0f, 0, z + 3), b); }
            for (int i = 0; i < 4; i++) { float z = -10.2f + i * 7.0f; r.Box(Mat.HullDark, float3(-4.9f, -2.3f, z), float3(4.9f, 2.3f, z + 0.5f), 0.2f); r.Box(Mat.Hazard, float3(-5.0f, -0.5f, z + 0.1f), float3(5.0f, 0.5f, z + 0.4f)); }
            // Drive section with tanks, radiators and the two engine sockets
            r.Loft(Mat.HullDark, -16.5f, float4(3.3f, 2.4f, 0, 0), 0.8f, -10.4f, float4(3.6f, 2.7f, 0, 0), 0.8f); r.Mirrored(() => { r.Cyl(Mat.Foil, float3(4.3f, 0, -15.6f), float3(4.3f, 0, -11.2f), 1.1f); r.BoxRot(Mat.BareMetal, float3(3.4f, 3.6f, -13.4f), float3(0.25f, 3.0f, 4.4f), float3(0, 0, -32)); r.Cyl(Mat.DarkMetal, float3(1.7f, 0, -17.0f), float3(1.7f, 0, -16.3f), 1.45f); r.Cut(float3(3.2f, -1, -13), float3(3.7f, 1, -12.6f)); });
            r.Cyl(Mat.BareMetal, float3(0, 3.6f, 13), float3(0, 5.6f, 13), 0.12f); r.Cyl(Mat.White, float3(-0.9f, 5.0f, 13), float3(0.9f, 5.0f, 13), 0.35f); r.Mirrored(() => r.Box(Mat.GlowFlood, float3(1.3f, -0.4f, 17.1f), float3(1.8f, 0, 17.7f))); return r;
        }

        static void Container(VoxelRecipe r, float3 c, Mat m)
        {
            r.Box(m, c - float3(1.75f, 1.95f, 2.95f), c + float3(1.75f, 1.95f, 2.95f), 0.15f); for (int i = 0; i < 7; i++) foreach (int s in new[] { -1, 1 }) { float z = c.z - 2.5f + i * 0.78f; r.Cut(float3(c.x + s * 1.75f - 0.12f, c.y - 1.6f, z), float3(c.x + s * 1.75f + 0.12f, c.y + 1.6f, z + 0.3f)); } r.Paint(Mat.White, c + float3(-2, 0.4f, -1.2f), c + float3(2, 0.9f, 1.2f));
        }

        public static VoxelRecipe Digger()
        {
            var r = new VoxelRecipe("digger_hull"); r.Loft(Mat.StationAccent, 1.6f, float4(2.0f, 1.8f, 0, 0.6f), 0.4f, 5.2f, float4(1.9f, 1.5f, 0, 0.5f), 0.5f); r.Loft(Mat.StationAccent, 5.2f, float4(1.9f, 1.5f, 0, 0.5f), 0.5f, 6.4f, float4(1.4f, 0.9f, 0, 0.2f), 0.3f); r.Paint(Mat.Glass, float3(-2.2f, 0.9f, 4.7f), float3(2.2f, 1.7f, 6.5f)); r.Paint(Mat.Hazard, float3(-3, -0.1f, 1.5f), float3(3, 0.3f, 7));
            // The drum in the middle, ribs around it
            r.Cyl(Mat.Rust, float3(0, 0.3f, -4.2f), float3(0, 0.3f, 1.7f), 2.9f); for (int i = 0; i < 4; i++) r.Cyl(Mat.DarkMetal, float3(0, 0.3f, -4.0f + i * 1.8f), float3(0, 0.3f, -3.65f + i * 1.8f), 3.1f); r.Loft(Mat.HullDark, -6.6f, float4(1.8f, 1.5f, 0, 0.3f), 0.4f, -4.1f, float4(2.3f, 2.0f, 0, 0.3f), 0.5f); r.Cyl(Mat.DarkMetal, float3(0, 0.3f, -7.0f), float3(0, 0.3f, -6.4f), 1.0f);
            // Two arms with grabs, and the jaw
            r.Mirrored(() => { r.Pipe(Mat.StationAccent, 0.28f, float3(2.4f, -1.2f, 0.5f), float3(3.6f, -1.4f, 3.0f), float3(2.8f, -1.6f, 7.2f)); r.BoxRot(Mat.BareMetal, float3(2.5f, -1.6f, 7.8f), float3(0.3f, 0.9f, 1.3f), float3(0, -24, 0), 0.05f); r.Ball(Mat.DarkMetal, float3(3.6f, -1.4f, 3.0f), 0.5f); r.Box(Mat.GlowFlood, float3(1.2f, 2.2f, 4.7f), float3(1.8f, 2.5f, 5.1f)); r.Box(Mat.DarkMetal, float3(1.1f, 1.9f, 4.3f), float3(1.9f, 2.6f, 4.75f), 0.05f); });
            r.Loft(Mat.DarkMetal, 3.0f, float4(1.3f, 0.5f, 0, -1.6f), 0.1f, 6.8f, float4(1.7f, 0.6f, 0, -1.5f), 0.1f); r.Loft(Mat.GlowAmber, 6.3f, float4(1.2f, 0.25f, 0, -1.5f), 0.05f, 6.85f, float4(1.2f, 0.25f, 0, -1.5f), 0.05f); r.Cyl(Mat.DarkMetal, float3(0, 2.2f, 3.0f), float3(0, 2.6f, 3.0f), 0.7f); return r;
        }

        public static VoxelRecipe Patrol()
        {
            var r = new VoxelRecipe("patrol_hull"); r.Loft(Mat.White, -5.5f, float4(1.9f, 1.3f, 0, 0.3f), 0.5f, 2.0f, float4(1.8f, 1.35f, 0, 0.3f), 0.6f); r.Loft(Mat.White, 2.0f, float4(1.8f, 1.35f, 0, 0.3f), 0.6f, 9.0f, float4(0.45f, 0.35f, 0, -0.2f), 0.15f); r.Paint(Mat.HullDark, float3(-6, -2, -7), float3(6, -0.45f, 10)); r.Paint(Mat.PaintBlue, float3(-6, 0.1f, -4.8f), float3(6, 0.65f, 1.2f)); r.Paint(Mat.PaintBlue, float3(-6, -2, 6.0f), float3(6, 2, 6.7f)); r.Paint(Mat.Glass, float3(-1.4f, 0.85f, 2.4f), float3(1.4f, 2, 5.2f));
            // Pods on short wings: engines behind, a blue lamp in front
            r.Mirrored(() =>
            {
                r.Loft(Mat.White, -4.0f, float4(1.6f, 0.2f, 2.8f, 0.3f), 0.08f, 0.4f, float4(1.4f, 0.2f, 2.6f, 0.3f), 0.08f); r.Loft(Mat.White, -4.6f, float4(1.05f, 1.05f, 4.2f, 0.3f), 0.35f, 2.2f, float4(0.95f, 0.95f, 4.2f, 0.3f), 0.35f); r.Loft(Mat.PaintBlue, 2.2f, float4(0.95f, 0.95f, 4.2f, 0.3f), 0.35f, 4.4f, float4(0.35f, 0.35f, 4.2f, 0.2f), 0.12f); r.Cyl(Mat.DarkMetal, float3(4.2f, 0.3f, -5.0f), float3(4.2f, 0.3f, -4.4f), 1.0f); r.Box(Mat.GlowCool, float3(4.0f, 1.2f, 0.6f), float3(4.4f, 1.45f, 1.4f)); r.BoxRot(Mat.White, float3(1.4f, 2.2f, -4.6f), float3(0.2f, 2.0f, 1.8f), float3(-20, 0, -24), 0.04f); r.Box(Mat.GlowFlood, float3(0.3f, -0.6f, 8.0f), float3(0.6f, -0.35f, 8.7f));
            });
            r.Cyl(Mat.DarkMetal, float3(0, 1.4f, -1.2f), float3(0, 1.85f, -1.2f), 0.75f); r.Cyl(Mat.DarkMetal, float3(0, 1.4f, -3.4f), float3(0, 1.8f, -3.4f), 0.5f); return r;
        }

        /// <summary>Welded together from what was left of three ships. No two sides match.</summary>
        public static VoxelRecipe Raider()
        {
            var r = new VoxelRecipe("raider_hull"); r.Loft(Mat.HullDark, -4.6f, float4(1.6f, 1.2f, 0, 0.2f), 0.4f, 1.5f, float4(1.5f, 1.1f, 0.2f, 0.2f), 0.4f); r.Loft(Mat.Rust, 1.5f, float4(1.3f, 0.95f, 0.5f, 0.2f), 0.3f, 5.4f, float4(0.8f, 0.55f, 0.6f, 0), 0.2f); r.Paint(Mat.Glass, float3(-0.2f, 0.5f, 2.4f), float3(1.6f, 1.4f, 4.4f));
            // The claw: a long blade to port, a short one to starboard
            r.Loft(Mat.HullDark, -1.5f, float4(0.5f, 0.35f, -2.6f, 0.1f), 0.1f, 4.0f, float4(0.45f, 0.3f, -2.7f, 0), 0.1f); r.Loft(Mat.DarkMetal, 4.0f, float4(0.45f, 0.3f, -2.7f, 0), 0.1f, 9.2f, float4(0.1f, 0.12f, -1.9f, -0.1f), 0.03f); r.Loft(Mat.Rust, -2.0f, float4(0.45f, 0.35f, 2.7f, 0.1f), 0.1f, 5.2f, float4(0.12f, 0.12f, 2.9f, 0), 0.03f);
            r.Box(Mat.Rust, float3(-2.7f, -0.05f, -2.4f), float3(2.8f, 0.3f, -0.4f), 0.08f); r.Box(Mat.HullDark, float3(-2.6f, 0.0f, 0.4f), float3(-0.9f, 0.3f, 1.4f), 0.06f); r.BoxRot(Mat.HullDark, float3(-1.4f, 1.8f, -3.6f), float3(0.18f, 2.4f, 1.6f), float3(-24, 0, 22), 0.03f); r.BoxRot(Mat.Rust, float3(1.6f, -1.3f, -3.2f), float3(0.18f, 1.8f, 1.5f), float3(24, 0, 24), 0.03f); r.Paint(Mat.ClothRed, float3(-4, -1, 5.0f), float3(-1, 1, 6.2f)); r.Paint(Mat.ClothRed, float3(-2, 0.6f, -2.2f), float3(2, 2, -1.4f));
            r.Pipe(Mat.Copper, 0.1f, float3(1.6f, 0.9f, -4.0f), float3(1.8f, 1.1f, -1.0f), float3(1.2f, 1.2f, 1.6f)); r.Pipe(Mat.Rubber, 0.12f, float3(-1.5f, -0.7f, -4.0f), float3(-2.4f, -0.5f, -1.0f)); r.Cyl(Mat.DarkMetal, float3(0, 0.2f, -5.0f), float3(0, 0.2f, -4.4f), 1.0f); r.Box(Mat.GlowRed, float3(0.4f, -0.4f, 5.2f), float3(0.8f, -0.2f, 5.5f)); foreach (float x in new[] { -2.6f, 2.7f }) r.Cyl(Mat.DarkMetal, float3(x, 0.3f, 0.2f), float3(x, 0.6f, 0.2f), 0.55f); return r;
        }

        public static VoxelRecipe Brute()
        {
            var r = new VoxelRecipe("brute_hull"); r.Loft(Mat.HullDark, -8.0f, float4(2.8f, 2.0f, 0, 0.3f), 0.7f, 1.0f, float4(3.0f, 2.1f, 0, 0.3f), 0.8f);
            // Two armoured prongs with the gap between them
            r.Mirrored(() =>
            {
                r.Loft(Mat.HullDark, 0.5f, float4(1.15f, 1.7f, 1.9f, 0.2f), 0.4f, 6.5f, float4(1.0f, 1.3f, 2.0f, 0), 0.35f); r.Loft(Mat.Rust, 6.5f, float4(1.0f, 1.3f, 2.0f, 0), 0.35f, 11.0f, float4(0.3f, 0.5f, 1.4f, -0.3f), 0.1f); for (int i = 0; i < 3; i++) r.BoxRot(Mat.BareMetal, float3(3.15f, 0.4f, -5.6f + i * 3.2f), float3(0.35f, 2.6f, 2.7f), float3(0, 0, -8), 0.08f); r.Paint(Mat.ClothRed, float3(2.9f, 0.8f, -4.0f), float3(3.8f, 1.4f, 2.4f)); r.Box(Mat.GlowRed, float3(1.4f, 0.3f, 6.3f), float3(1.8f, 0.55f, 7.8f)); r.BoxRot(Mat.Rust, float3(2.4f, 2.9f, -6.6f), float3(0.3f, 2.6f, 2.4f), float3(-22, 0, -30), 0.05f); r.Cyl(Mat.DarkMetal, float3(1.45f, 0.3f, -8.6f), float3(1.45f, 0.3f, -7.8f), 1.05f); r.Cyl(Mat.DarkMetal, float3(3.0f, 1.4f, -1.0f), float3(3.0f, 1.75f, -1.0f), 0.6f);
            });
            r.Loft(Mat.Rust, -3.0f, float4(1.4f, 0.6f, 0, 2.6f), 0.3f, 1.5f, float4(1.0f, 0.3f, 0, 2.4f), 0.15f); r.Paint(Mat.Glass, float3(-1.2f, 2.4f, 0.4f), float3(1.2f, 3.2f, 1.6f)); r.Cyl(Mat.DarkMetal, float3(0, 2.2f, -5.0f), float3(0, 2.75f, -5.0f), 0.9f); r.Pipe(Mat.Copper, 0.16f, float3(1.8f, 2.3f, -7.4f), float3(1.8f, 2.4f, -1.5f)); r.Box(Mat.DarkMetal, float3(-0.6f, -2.2f, -6.0f), float3(0.6f, -1.6f, 0.0f), 0.1f); return r;
        }
    }

    /// <summary>
    /// "Shrike" fighter: a needle of a nose, one compact room with a bunk, a plant behind it, two engines side by side and
    /// swept wings that carry the guns at their roots. Deck at y = 0, +Z forward, port hatch at deck height.
    /// </summary>
    public static class FighterModels
    {
        public const float HatchZ = 1.4f, WingX = 3.0f;

        public static VoxelRecipe Hull() { var r = new VoxelRecipe("shrike_hull"); Body(r); Wings(r); Details(r); Rooms(r); Windows(r); ShipModels.CockpitFurniture(r); Living(r); Plant(r); Lights(r); return r; }

        static void Body(VoxelRecipe r)
        {
            r.Loft(Mat.PaintGreen, -3.0f, float4(2.05f, 1.35f, 0, 0.8f), 0.5f, 0.2f, float4(2.0f, 1.7f, 0, 0.8f), 0.65f); r.Loft(Mat.PaintGreen, 0.2f, float4(2.0f, 1.7f, 0, 0.8f), 0.65f, 3.6f, float4(2.0f, 1.7f, 0, 0.8f), 0.65f); r.Loft(Mat.PaintGreen, 3.6f, float4(2.0f, 1.7f, 0, 0.8f), 0.65f, 5.0f, float4(1.85f, 1.6f, 0, 0.72f), 0.75f); r.Loft(Mat.PaintGreen, 5.0f, float4(1.85f, 1.6f, 0, 0.72f), 0.75f, 7.3f, float4(1.3f, 0.75f, 0, 0.02f), 0.4f);
            r.Loft(Mat.HullDark, 7.3f, float4(1.3f, 0.75f, 0, 0.02f), 0.4f, 10.6f, float4(0.28f, 0.2f, 0, -0.3f), 0.08f); r.Cyl(Mat.BareMetal, float3(0, -0.3f, 10.5f), float3(0, -0.3f, 12.0f), 0.06f, 0.03f);
            r.Paint(Mat.HullDark, float3(-7, -1.2f, -4), float3(7, -0.2f, 11)); r.Paint(Mat.White, float3(-2.2f, 1.3f, -2.6f), float3(2.2f, 1.5f, 4.2f)); r.Paint(Mat.HullDark, float3(-0.9f, 2.2f, -3.2f), float3(0.9f, 3.2f, 3.6f));
        }

        static void Wings(VoxelRecipe r)
        {
            r.Mirrored(() =>
            {
                // Shoulder blocks take the guns, the blades behind them sweep back and down
                r.Loft(Mat.PaintGreen, -2.8f, float4(0.95f, 0.42f, 2.75f, 0.75f), 0.15f, 0.35f, float4(0.8f, 0.34f, 2.65f, 0.75f), 0.12f); r.BoxRot(Mat.PaintGreen, float3(4.6f, 0.38f, -2.6f), float3(3.6f, 0.2f, 2.3f), float3(0, 24, -13), 0.05f); r.BoxRot(Mat.HullDark, float3(6.0f, -0.05f, -3.7f), float3(1.6f, 0.17f, 1.7f), float3(0, 34, -13), 0.04f); r.BoxRot(Mat.White, float3(4.2f, 0.52f, -2.3f), float3(0.35f, 0.22f, 2.4f), float3(0, 24, -13)); r.BoxRot(Mat.PaintGreen, float3(6.75f, 0.0f, -4.3f), float3(0.14f, 1.0f, 1.9f), float3(-8, 0, -13), 0.03f);
                r.Cyl(Mat.DarkMetal, float3(WingX, 1.05f, -0.9f), float3(WingX, 1.24f, -0.9f), 0.62f, 0.56f); r.Cyl(Mat.BareMetal, float3(WingX, 1.2f, -0.9f), float3(WingX, 1.28f, -0.9f), 0.5f, 0.5f, 0.34f); r.Box(Mat.HullDark, float3(2.9f, -0.3f, -3.0f), float3(3.3f, 0.45f, -1.6f), 0.06f);
                // Tail blades
                r.BoxRot(Mat.PaintGreen, float3(1.65f, 2.65f, -2.7f), float3(0.12f, 2.0f, 1.5f), float3(-30, 0, -20), 0.03f); r.BoxRot(Mat.White, float3(1.93f, 3.4f, -3.12f), float3(0.13f, 0.25f, 1.45f), float3(-30, 0, -20));
            });
        }

        static void Details(VoxelRecipe r)
        {
            r.Mirrored(() =>
            {
                r.Cut(float3(1.95f, -0.8f, 2.2f), float3(2.05f, 2.4f, 2.25f)); r.Cut(float3(1.95f, -0.8f, 3.55f), float3(2.05f, 2.4f, 3.6f)); r.Box(Mat.DarkMetal, float3(1.95f, 0.15f, 3.7f), float3(2.12f, 0.6f, 4.4f), 0.03f); for (int i = 0; i < 6; i++) r.Cut(float3(2.0f, 1.12f, -2.4f + i * 0.25f), float3(3.2f, 1.2f, -2.3f + i * 0.25f));
                ShipModels.RcsBlock(r, float3(1.62f, 1.75f, 4.35f)); ShipModels.RcsBlock(r, float3(1.2f, -0.45f, 6.9f)); ShipModels.RcsBlock(r, float3(1.95f, 1.6f, -2.6f));
                r.Cyl(Mat.DarkMetal, float3(1.05f, 0.75f, -3.35f), float3(1.05f, 0.75f, -2.8f), 0.98f); r.Cyl(Mat.Air, float3(1.05f, 0.75f, -3.6f), float3(1.05f, 0.75f, -3.1f), 0.84f, -1, 0, OpMode.Cut); r.Cyl(Mat.BareMetal, float3(1.05f, 0.75f, -3.15f), float3(1.05f, 0.75f, -3.25f), 0.6f, 0.6f, 0.42f);
                foreach (float z in new[] { 3.0f, -1.6f }) { r.Box(Mat.DarkMetal, float3(1.2f, -1.3f, z - 0.2f), float3(1.5f, -0.7f, z + 0.2f)); } r.Loft(Mat.BareMetal, -2.4f, float4(0.15f, 0.06f, 1.35f, -1.38f), 0.03f, 3.8f, float4(0.15f, 0.06f, 1.35f, -1.38f), 0.03f); r.Box(Mat.DarkMetal, float3(0.55f, -0.5f, 8.0f), float3(0.88f, -0.2f, 8.4f), 0.03f); r.Box(Mat.GlowFlood, float3(0.6f, -0.45f, 8.36f), float3(0.83f, -0.25f, 8.45f)); r.Pipe(Mat.Copper, 0.05f, float3(1.1f, 2.5f, -2.0f), float3(1.1f, 2.5f, 2.6f));
            });
            foreach (float z in new[] { 2.5f, 1.6f, 0.6f, -0.9f }) { r.Cyl(Mat.DarkMetal, float3(0, 2.35f, z), float3(0, 2.6f, z), 0.44f, 0.4f); r.Cyl(Mat.BareMetal, float3(0, 2.56f, z), float3(0, 2.64f, z), 0.3f); }
            r.Box(Mat.DarkMetal, float3(-2.2f, -0.2f, HatchZ - 0.6f), float3(-1.7f, 2.2f, HatchZ + 0.6f), 0.08f); r.Box(Mat.Hazard, float3(-2.25f, -0.15f, HatchZ - 0.55f), float3(-2.1f, 2.15f, HatchZ + 0.55f)); r.Box(Mat.DarkMetal, float3(-2.3f, -0.05f, HatchZ - 0.5f), float3(-2.1f, 2.05f, HatchZ + 0.5f));
        }

        internal static void Rooms(VoxelRecipe r)
        {
            r.Loft(Mat.CabinTrim, 3.75f, float4(1.55f, 1.18f, 0, 1.1f), 0.5f, 5.0f, float4(1.66f, 1.16f, 0, 1.1f), 0.55f, OpMode.Paint); r.Loft(Mat.CabinTrim, 5.0f, float4(1.66f, 1.16f, 0, 1.1f), 0.55f, 7.05f, float4(1.2f, 0.45f, 0, 0.39f), 0.25f, OpMode.Paint); r.Loft(Mat.Air, 3.8f, float4(1.5f, 1.1f, 0, 1.1f), 0.5f, 5.0f, float4(1.6f, 1.1f, 0, 1.1f), 0.55f, OpMode.Cut); r.Loft(Mat.Air, 5.0f, float4(1.6f, 1.1f, 0, 1.1f), 0.55f, 7.0f, float4(1.15f, 0.39f, 0, 0.39f), 0.2f, OpMode.Cut); r.Cut(float3(-1.4f, 0, 3.8f), float3(1.4f, 0.8f, 6.2f));
            ShipModels.Room(r, float3(-1.65f, 0, 0.4f), float3(1.65f, 2.15f, 3.6f), Mat.CabinTrim, 0.35f); ShipModels.Room(r, float3(-1.55f, 0, -2.3f), float3(1.55f, 1.95f, 0.2f), Mat.StationDark, 0.4f); ShipModels.Doorway(r, 3.6f, 3.8f); ShipModels.Doorway(r, 0.2f, 0.4f);
            r.Paint(Mat.CabinFloor, float3(-1.7f, -0.15f, 0.4f), float3(1.7f, 0, 6.6f)); r.Paint(Mat.Grating, float3(-1.6f, -0.15f, -2.4f), float3(1.6f, 0, 0.3f));
        }

        static void Windows(VoxelRecipe r)
        {
            r.Paint(Mat.Glass, float3(-2.2f, 0.9f, 4.6f), float3(2.2f, 2.5f, 7.0f)); r.Mirrored(() => { r.Paint(Mat.DarkMetal, float3(0.66f, 0.9f, 4.6f), float3(0.76f, 2.6f, 7.1f)); r.Paint(Mat.DarkMetal, float3(1.0f, 0.8f, 5.9f), float3(2.3f, 1.62f, 6.0f)); }); r.Paint(Mat.HullDark, float3(-2.2f, 0.85f, 4.5f), float3(2.2f, 2.6f, 4.6f));
        }

        static void Living(VoxelRecipe r)
        {
            // A bunk, a fold-down table with a cooker, lockers in every corner: one person, a few days
            r.Paint(Mat.Laminate, float3(0.8f, 0, 1.55f), float3(1.9f, 1.9f, 3.65f)); r.Cut(float3(0.85f, 0.45f, 1.6f), float3(1.78f, 1.25f, 3.5f), 0.1f); r.Box(Mat.Laminate, float3(0.85f, 0, 1.6f), float3(1.7f, 0.42f, 3.55f), 0.02f); r.Box(Mat.White, float3(0.9f, 0.42f, 1.64f), float3(1.72f, 0.54f, 3.48f), 0.04f); r.Box(Mat.ClothGrey, float3(0.88f, 0.42f, 1.64f), float3(1.72f, 0.59f, 2.75f), 0.05f); r.Box(Mat.Fabric, float3(1.0f, 0.52f, 3.0f), float3(1.6f, 0.66f, 3.4f), 0.06f); r.Box(Mat.GlowWarm, float3(1.66f, 1.0f, 3.1f), float3(1.72f, 1.05f, 3.42f));
            r.Box(Mat.PaintGreen, float3(0.92f, 1.32f, 1.6f), float3(1.7f, 1.95f, 3.5f), 0.02f); for (int i = 0; i < 3; i++) { r.Cut(float3(0.88f, 1.36f, 1.64f + i * 0.64f), float3(0.95f, 1.9f, 1.67f + i * 0.64f)); r.Box(Mat.BareMetal, float3(0.88f, 1.6f, 1.8f + i * 0.64f), float3(0.94f, 1.66f, 1.98f + i * 0.64f)); }
            r.Box(Mat.CabinTrim, float3(-1.65f, 0, 2.3f), float3(-1.15f, 0.86f, 3.55f), 0.02f); r.Box(Mat.Laminate, float3(-1.68f, 0.84f, 2.25f), float3(-1.1f, 0.9f, 3.58f), 0.01f); r.Box(Mat.ScreenGlass, float3(-1.55f, 0.88f, 2.4f), float3(-1.2f, 0.93f, 2.85f)); r.Box(Mat.CabinPanel, float3(-1.68f, 1.4f, 2.3f), float3(-1.32f, 2.0f, 3.55f), 0.02f); r.Box(Mat.GlowWarm, float3(-1.58f, 1.35f, 2.4f), float3(-1.48f, 1.4f, 3.45f));
            // Cargo lockers: eight small boxes' worth
            r.Box(Mat.StationDark, float3(1.05f, 0, 0.45f), float3(1.65f, 1.9f, 1.5f), 0.03f); for (int i = 1; i < 4; i++) r.Cut(float3(1.0f, i * 0.47f - 0.02f, 0.5f), float3(1.08f, i * 0.47f + 0.02f, 1.45f)); r.Box(Mat.Hazard, float3(1.03f, 1.74f, 0.5f), float3(1.07f, 1.82f, 1.45f));
            r.Cut(float3(-2.4f, 0, HatchZ - 0.4f), float3(-1.55f, 1.9f, HatchZ + 0.4f)); foreach (float s in new[] { -0.45f, 0.45f }) r.Box(Mat.Hazard, float3(-1.72f, 0, HatchZ + s - 0.05f), float3(-1.62f, 2.0f, HatchZ + s + 0.05f)); r.Box(Mat.Hazard, float3(-1.72f, 1.9f, HatchZ - 0.5f), float3(-1.62f, 2.0f, HatchZ + 0.5f)); r.Box(Mat.GlowAmber, float3(-1.66f, 1.35f, HatchZ - 0.62f), float3(-1.6f, 1.45f, HatchZ - 0.56f));
            r.Box(Mat.CabinTrim, float3(-0.3f, 2.06f, 0.4f), float3(0.3f, 2.2f, 3.6f), 0.02f); r.Box(Mat.GlowCool, float3(-0.1f, 2.02f, 0.8f), float3(0.1f, 2.08f, 1.7f)); r.Box(Mat.GlowWarm, float3(-0.1f, 2.02f, 2.3f), float3(0.1f, 2.08f, 3.1f));
        }

        static void Plant(VoxelRecipe r)
        {
            r.Cyl(Mat.DarkMetal, float3(0.85f, 0, -1.35f), float3(0.85f, 0.12f, -1.35f), 0.6f); r.Cyl(Mat.DarkMetal, float3(0.85f, 1.85f, -1.35f), float3(0.85f, 2.1f, -1.35f), 0.42f); r.Box(Mat.CabinTrim, float3(-1.55f, 0, -2.1f), float3(-1.05f, 0.85f, -0.3f), 0.02f); r.BoxRot(Mat.DarkMetal, float3(-1.28f, 0.9f, -1.2f), float3(0.5f, 0.1f, 1.7f), float3(0, 0, -16), 0.02f); r.Box(Mat.ScreenGlass, float3(-1.57f, 1.15f, -1.9f), float3(-1.47f, 1.6f, -0.6f)); r.Hard(() => { for (int i = 0; i < 10; i++) r.Box(i % 3 == 0 ? Mat.GlowAmber : i % 4 == 1 ? Mat.GlowGreen : Mat.BareMetal, float3(-1.16f, 0.9f, -1.9f + i * 0.13f), float3(-1.1f, 0.96f, -1.84f + i * 0.13f)); });
            r.Pipe(Mat.Copper, 0.05f, float3(0.1f, 0.05f, -2.2f), float3(0.1f, 1.85f, -2.2f), float3(1.4f, 1.85f, -2.2f), float3(1.4f, 0.1f, -2.2f)); r.Box(Mat.GlowEngine, float3(-0.5f, 0.7f, -2.36f), float3(-0.2f, 1.1f, -2.28f));
        }

        static void Lights(VoxelRecipe r)
        {
            r.Light(float3(0, 1.94f, 1.25f), "#CFE4FF", 1.3f, 3.8f, 0.16f); r.Light(float3(0, 1.94f, 2.7f), "#FFD0A0", 1.4f, 3.8f, 0.16f); r.Light(float3(1.5f, 0.95f, 3.2f), "#FF9E52", 0.25f, 1.4f, 0.05f); r.Light(float3(-1.45f, 1.28f, 2.9f), "#FFC98C", 0.35f, 1.7f, 0.1f); r.Light(float3(0, 1.95f, 4.6f), "#A8C8E8", 0.4f, 3.0f, 0.12f); r.Light(float3(0, 0.86f, 5.95f), "#7FC8E8", 0.30f, 1.9f, 0.1f); r.Mirrored(() => r.Light(float3(0.7f, 0.86f, 5.85f), "#7FC8E8", 0.20f, 1.7f, 0.1f)); r.Light(float3(-0.3f, 1.8f, -1.0f), "#FFA04A", 0.9f, 3.2f, 0.12f); r.Light(float3(0.3f, 1.1f, -1.2f), "#6FC0FF", 0.5f, 2.2f, 0.08f);
        }
    }

    /// <summary>Guns, shield generators and armour.</summary>
    public static class ArmsModels
    {
        /// <summary>A short, cheap gun with a drum magazine.</summary>
        public static VoxelRecipe Repeater() { var r = new VoxelRecipe("weapon_repeater"); r.Box(Mat.HullDark, float3(-0.14f, -0.12f, -0.4f), float3(0.14f, 0.14f, 0.35f), 0.03f); r.Cyl(Mat.BareMetal, float3(0, 0.02f, 0.3f), float3(0, 0.02f, 1.1f), 0.055f, 0.045f); r.Cyl(Mat.DarkMetal, float3(0, 0.02f, 0.92f), float3(0, 0.02f, 1.1f), 0.08f); r.Cyl(Mat.Rust, float3(0.14f, -0.02f, -0.1f), float3(0.3f, -0.02f, -0.1f), 0.2f); return r; }
        /// <summary>A pulse lance: coils around a glowing throat.</summary>
        public static VoxelRecipe Pulse() { var r = new VoxelRecipe("weapon_pulse"); r.Loft(Mat.White, -0.5f, float4(0.2f, 0.18f, 0, 0.02f), 0.05f, 0.35f, float4(0.16f, 0.14f, 0, 0.02f), 0.05f); r.Cyl(Mat.CellGlow, float3(0, 0.02f, 0.3f), float3(0, 0.02f, 1.5f), 0.045f); for (int i = 0; i < 6; i++) r.Ring(Mat.Copper, float3(0, 0.02f, 0.45f + i * 0.18f), float3(0, 0, 1), 0.1f, 0.03f); foreach (int s in new[] { -1, 1 }) r.Box(Mat.DarkMetal, float3(s * 0.13f - 0.025f, -0.02f, 0.3f), float3(s * 0.13f + 0.025f, 0.06f, 1.48f)); return r; }
        /// <summary>The heavy cannon: one very wide barrel with a brake.</summary>
        public static VoxelRecipe Heavy() { var r = new VoxelRecipe("weapon_heavy"); r.Box(Mat.HullDark, float3(-0.3f, -0.22f, -0.8f), float3(0.3f, 0.26f, 0.5f), 0.06f); r.Cyl(Mat.DarkMetal, float3(0, 0.03f, 0.4f), float3(0, 0.03f, 1.9f), 0.17f, 0.14f); r.Cyl(Mat.BareMetal, float3(0, 0.03f, 0.5f), float3(0, 0.03f, 0.95f), 0.21f); r.Box(Mat.BareMetal, float3(-0.24f, -0.11f, 1.75f), float3(0.24f, 0.17f, 2.2f), 0.04f); r.Cyl(Mat.Air, float3(0, 0.03f, 1.4f), float3(0, 0.03f, 2.4f), 0.09f, -1, 0, OpMode.Cut); foreach (float z in new[] { 1.86f, 2.02f }) r.Cut(float3(-0.3f, -0.05f, z), float3(0.3f, 0.11f, z + 0.07f)); foreach (int s in new[] { -1, 1 }) r.Cyl(Mat.BareMetal, float3(s * 0.2f, 0.2f, -0.6f), float3(s * 0.2f, 0.2f, 0.8f), 0.05f); r.Box(Mat.Hazard, float3(-0.31f, 0.0f, -0.7f), float3(0.31f, 0.06f, -0.4f)); return r; }

        public static VoxelRecipe Shield(string id, Mat accent, float s) { var r = new VoxelRecipe(id); r.Cyl(Mat.DarkMetal, float3(0, 0, 0), float3(0, 0.14f * s, 0), 0.42f * s, 0.38f * s); r.Cyl(accent, float3(0, 0.14f * s, 0), float3(0, 0.24f * s, 0), 0.34f * s); r.Ball(Mat.CellGlow, float3(0, 0.3f * s, 0), 0.2f * s); r.Ring(Mat.Copper, float3(0, 0.32f * s, 0), float3(0, 1, 0), 0.3f * s, 0.045f * s); for (int i = 0; i < 4; i++) { float a = i * PI / 2 + 0.78f; r.Pipe(Mat.BareMetal, 0.035f * s, float3(cos(a) * 0.36f, 0.12f, sin(a) * 0.36f) * s, float3(cos(a) * 0.32f, 0.42f, sin(a) * 0.32f) * s, float3(cos(a) * 0.1f, 0.56f, sin(a) * 0.1f) * s); } return r; }
        public static VoxelRecipe Armour(string id, int plates) { var r = new VoxelRecipe(id); for (int i = 0; i < plates; i++) { float z = (i - (plates - 1) * 0.5f) * 0.42f; r.BoxRot(i % 2 == 0 ? Mat.HullDark : Mat.BareMetal, float3(0, 0.14f, z), float3(0.95f, 0.12f, 0.5f), float3(-9, 0, 0), 0.03f); foreach (int s in new[] { -1, 1 }) r.Cyl(Mat.DarkMetal, float3(s * 0.36f, 0.1f, z), float3(s * 0.36f, 0.24f, z), 0.05f); } r.Box(Mat.DarkMetal, float3(-0.4f, 0, -0.24f * plates), float3(0.4f, 0.08f, 0.24f * plates)); return r; }
    }
}
