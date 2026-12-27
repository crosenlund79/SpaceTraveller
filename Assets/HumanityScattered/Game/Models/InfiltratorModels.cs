using HumanityScattered.Voxels;
using Unity.Mathematics;
using static Unity.Mathematics.math;

namespace HumanityScattered.Models
{
    /// <summary>
    /// "Nightjar" infiltrator: flat facets without a single upright wall, engines sunk into a slot that is open only to the
    /// rear, short drooped blades and a reinforced collar around the port hatch. Same deck and room heights as the other
    /// small ships: deck at y = 0, +Z forward, hatch at deck height.
    /// </summary>
    public static class InfiltratorModels
    {
        public const float HatchZ = 1.4f, Side = 2.6f, GunX = 2.75f;

        public static VoxelRecipe Hull() { var r = new VoxelRecipe("nightjar_hull"); Body(r); Slot(r); Blades(r); Details(r); FighterModels.Rooms(r); Windows(r); ShipModels.CockpitFurniture(r); Living(r); Plant(r); Lights(r); return r; }

        static void Body(VoxelRecipe r)
        {
            r.Loft(Mat.HullDark, -3.4f, float4(2.5f, 1.5f, 0, 0.8f), 1.1f, 0.2f, float4(Side, 1.75f, 0, 0.8f), 1.2f); r.Loft(Mat.HullDark, 0.2f, float4(Side, 1.75f, 0, 0.8f), 1.2f, 3.2f, float4(Side, 1.75f, 0, 0.8f), 1.2f); r.Loft(Mat.HullDark, 3.2f, float4(Side, 1.75f, 0, 0.8f), 1.2f, 5.0f, float4(2.0f, 1.62f, 0, 0.72f), 0.85f); r.Loft(Mat.HullDark, 5.0f, float4(2.0f, 1.62f, 0, 0.72f), 0.85f, 7.3f, float4(1.5f, 0.8f, 0, 0.02f), 0.5f); r.Loft(Mat.DarkMetal, 7.3f, float4(1.5f, 0.8f, 0, 0.02f), 0.5f, 9.8f, float4(0.55f, 0.12f, 0, -0.5f), 0.08f);
            // Chines: a sharp edge all the way round throws radar echoes to the side
            r.Mirrored(() => { r.Loft(Mat.DarkMetal, -3.0f, float4(0.5f, 0.07f, 2.75f, 0.72f), 0.05f, 3.2f, float4(0.45f, 0.07f, 2.7f, 0.72f), 0.05f); r.Loft(Mat.DarkMetal, 3.2f, float4(0.45f, 0.07f, 2.7f, 0.72f), 0.05f, 7.6f, float4(0.3f, 0.07f, 1.45f, 0.0f), 0.05f); });
            r.Paint(Mat.Rubber, float3(-9, -1.2f, -7), float3(9, 0.0f, 10)); r.Paint(Mat.PaintBlue, float3(-1.0f, 2.2f, -3.2f), float3(1.0f, 3.2f, 3.4f));
        }

        /// <summary>Engines sit in a flat duct; plates above and below hide them from everywhere but straight astern.</summary>
        static void Slot(VoxelRecipe r)
        {
            r.Loft(Mat.HullDark, -6.3f, float4(2.45f, 1.18f, 0, 0.75f), 0.5f, -2.9f, float4(2.5f, 1.4f, 0, 0.78f), 0.9f); r.Loft(Mat.Air, -6.6f, float4(2.2f, 0.98f, 0, 0.75f), 0.4f, -3.4f, float4(2.15f, 1.05f, 0, 0.75f), 0.4f, OpMode.Cut); r.Paint(Mat.Ceramic, float3(-2.3f, -0.35f, -6.4f), float3(2.3f, 1.85f, -3.3f)); r.Mirrored(() => { r.Cyl(Mat.DarkMetal, float3(1.05f, 0.75f, -3.5f), float3(1.05f, 0.75f, -3.0f), 0.98f); r.Cyl(Mat.Air, float3(1.05f, 0.75f, -3.7f), float3(1.05f, 0.75f, -3.2f), 0.84f, -1, 0, OpMode.Cut); });
            for (int i = 0; i < 4; i++) r.Cut(float3(-1.9f, 1.84f, -5.9f + i * 0.55f), float3(1.9f, 2.4f, -5.75f + i * 0.55f)); r.Box(Mat.Copper, float3(-0.06f, -0.2f, -6.1f), float3(0.06f, 1.7f, -3.6f));
        }

        static void Blades(VoxelRecipe r)
        {
            r.Mirrored(() =>
            {
                r.BoxRot(Mat.HullDark, float3(3.9f, 0.3f, -2.7f), float3(2.4f, 0.16f, 2.6f), float3(0, 28, -16), 0.04f); r.BoxRot(Mat.DarkMetal, float3(4.9f, -0.05f, -3.5f), float3(1.0f, 0.14f, 1.6f), float3(0, 38, -16), 0.04f); r.BoxRot(Mat.HullDark, float3(1.75f, 2.35f, -5.0f), float3(0.13f, 1.7f, 1.6f), float3(-28, 0, 34), 0.03f);
                r.Cyl(Mat.DarkMetal, float3(GunX, 0.7f, -1.3f), float3(GunX, 1.55f, -1.3f), 0.42f, 0.5f); r.Box(Mat.HullDark, float3(2.6f, -0.1f, -3.4f), float3(3.05f, 0.65f, -1.9f), 0.06f);
            });
        }

        static void Details(VoxelRecipe r)
        {
            r.Mirrored(() =>
            {
                ShipModels.RcsBlock(r, float3(1.75f, 1.75f, 4.35f)); ShipModels.RcsBlock(r, float3(1.35f, -0.45f, 6.9f)); ShipModels.RcsBlock(r, float3(2.35f, 1.55f, -2.6f)); r.Box(Mat.DarkMetal, float3(1.2f, -1.32f, 2.7f), float3(1.5f, -0.8f, 3.1f)); r.Box(Mat.DarkMetal, float3(1.2f, -1.32f, -1.9f), float3(1.5f, -0.7f, -1.5f)); r.Loft(Mat.BareMetal, -2.4f, float4(0.15f, 0.06f, 1.35f, -1.38f), 0.03f, 3.6f, float4(0.15f, 0.06f, 1.35f, -1.38f), 0.03f); r.Box(Mat.GlowFlood, float3(0.75f, -0.42f, 8.3f), float3(0.95f, -0.3f, 8.42f)); r.Box(Mat.DarkMetal, float3(0.7f, -0.5f, 7.9f), float3(1.0f, -0.24f, 8.36f), 0.03f);
                r.Cut(float3(2.55f, 0.35f, 2.35f), float3(2.7f, 1.3f, 2.4f)); r.Cut(float3(2.55f, 0.35f, -0.35f), float3(2.7f, 1.3f, -0.3f));
            });
            foreach (float z in new[] { 2.5f, 1.6f, 0.6f, -0.9f }) { r.Cyl(Mat.DarkMetal, float3(0, 2.35f, z), float3(0, 2.6f, z), 0.44f, 0.4f); r.Cyl(Mat.BareMetal, float3(0, 2.56f, z), float3(0, 2.64f, z), 0.3f); }
            // Boarding collar: thicker than on any other small ship, with its own seal and lamps
            r.Box(Mat.DarkMetal, float3(-2.75f, -0.25f, HatchZ - 0.75f), float3(-1.7f, 2.25f, HatchZ + 0.75f), 0.1f); r.Box(Mat.Hazard, float3(-2.85f, -0.15f, HatchZ - 0.58f), float3(-2.65f, 2.15f, HatchZ + 0.58f)); r.Box(Mat.Rubber, float3(-2.9f, -0.05f, HatchZ - 0.53f), float3(-2.7f, 2.05f, HatchZ + 0.53f)); foreach (float s in new[] { -0.66f, 0.66f }) r.Box(Mat.GlowRed, float3(-2.8f, 1.9f, HatchZ + s - 0.05f), float3(-2.7f, 2.0f, HatchZ + s + 0.05f));
        }

        static void Windows(VoxelRecipe r)
        {
            r.Paint(Mat.Glass, float3(-2.6f, 0.95f, 4.7f), float3(2.6f, 2.6f, 6.9f)); r.Mirrored(() => { r.Paint(Mat.DarkMetal, float3(0.72f, 0.9f, 4.6f), float3(0.9f, 2.6f, 7.1f)); r.Paint(Mat.DarkMetal, float3(1.0f, 0.8f, 5.8f), float3(2.6f, 1.7f, 5.95f)); }); r.Paint(Mat.HullDark, float3(-2.6f, 0.85f, 4.55f), float3(2.6f, 2.6f, 4.7f));
        }

        /// <summary>Half cabin, half break-in kit: a bunk, a plotting table, cutters and cable on the wall beside the hatch.</summary>
        static void Living(VoxelRecipe r)
        {
            r.Paint(Mat.CabinTrim, float3(0.8f, 0, 1.55f), float3(1.9f, 1.9f, 3.65f)); r.Box(Mat.StationDark, float3(0.85f, 0, 1.6f), float3(1.7f, 0.42f, 3.55f), 0.02f); r.Box(Mat.ClothGrey, float3(0.88f, 0.42f, 1.64f), float3(1.72f, 0.56f, 3.5f), 0.05f); r.Box(Mat.ClothBlue, float3(0.86f, 0.44f, 1.62f), float3(1.72f, 0.6f, 2.8f), 0.05f); r.Box(Mat.White, float3(1.0f, 0.54f, 3.0f), float3(1.6f, 0.66f, 3.42f), 0.06f); r.Box(Mat.HullDark, float3(1.0f, 1.45f, 1.6f), float3(1.7f, 1.95f, 3.5f), 0.02f); for (int i = 0; i < 4; i++) r.Box(Mat.BareMetal, float3(0.96f, 1.66f, 1.75f + i * 0.46f), float3(1.02f, 1.7f, 1.95f + i * 0.46f)); r.Box(Mat.GlowRed, float3(1.05f, 1.4f, 1.9f), float3(1.15f, 1.45f, 3.3f));
            r.Box(Mat.DarkMetal, float3(-1.65f, 0, 2.3f), float3(-1.1f, 0.84f, 3.55f), 0.02f); r.Box(Mat.ScreenGlass, float3(-1.62f, 0.84f, 2.35f), float3(-1.12f, 0.9f, 3.5f)); r.Hard(() => { for (int i = 0; i < 5; i++) r.Box(Mat.GlowCool, float3(-1.55f, 0.88f, 2.45f + i * 0.2f), float3(-1.2f, 0.92f, 2.48f + i * 0.2f)); r.Box(Mat.GlowAmber, float3(-1.4f, 0.88f, 2.7f), float3(-1.32f, 0.93f, 2.78f)); }); r.Box(Mat.CabinTrim, float3(-1.68f, 1.35f, 2.3f), float3(-1.45f, 2.0f, 3.55f), 0.02f); r.Box(Mat.GlowCool, float3(-1.47f, 1.5f, 2.45f), float3(-1.42f, 1.85f, 3.4f));
            // Starboard rack: two cutting torches, a coil of cable, seals
            r.Box(Mat.StationDark, float3(1.2f, 0, 0.45f), float3(1.65f, 1.95f, 1.5f), 0.03f); foreach (float z in new[] { 0.65f, 0.9f }) { r.Cyl(Mat.Copper, float3(1.16f, 0.4f, z), float3(1.16f, 1.1f, z), 0.06f); r.Cyl(Mat.BareMetal, float3(1.16f, 1.1f, z), float3(1.16f, 1.45f, z), 0.025f); } r.Ring(Mat.Hazard, float3(1.16f, 1.15f, 1.25f), float3(1, 0, 0), 0.16f, 0.045f); r.Ring(Mat.Rubber, float3(1.16f, 0.6f, 1.25f), float3(1, 0, 0), 0.17f, 0.04f);
            r.Cut(float3(-3.7f, -0.05f, HatchZ - 0.85f), float3(-2.88f, 2.3f, HatchZ + 0.85f)); /* the chine makes room for gangway and sleeve */ r.Cut(float3(-3.1f, 0, HatchZ - 0.4f), float3(-1.55f, 1.9f, HatchZ + 0.4f)); foreach (float s in new[] { -0.45f, 0.45f }) r.Box(Mat.Hazard, float3(-1.72f, 0, HatchZ + s - 0.05f), float3(-1.62f, 2.0f, HatchZ + s + 0.05f)); r.Box(Mat.Hazard, float3(-1.72f, 1.9f, HatchZ - 0.5f), float3(-1.62f, 2.0f, HatchZ + 0.5f)); r.Box(Mat.GlowAmber, float3(-1.66f, 1.35f, HatchZ - 0.62f), float3(-1.6f, 1.45f, HatchZ - 0.56f));
            r.Box(Mat.CabinTrim, float3(-0.3f, 2.06f, 0.4f), float3(0.3f, 2.2f, 3.6f), 0.02f); r.Box(Mat.GlowRed, float3(-0.06f, 2.02f, 0.9f), float3(0.06f, 2.08f, 1.8f)); r.Box(Mat.GlowWarm, float3(-0.1f, 2.02f, 2.5f), float3(0.1f, 2.08f, 3.0f));
        }

        static void Plant(VoxelRecipe r)
        {
            r.Cyl(Mat.DarkMetal, float3(0.85f, 0, -1.35f), float3(0.85f, 0.12f, -1.35f), 0.6f); r.Cyl(Mat.DarkMetal, float3(0.85f, 1.85f, -1.35f), float3(0.85f, 2.1f, -1.35f), 0.42f);
            // The heat of an hour goes into this block instead of into space
            r.Box(Mat.Ceramic, float3(-1.55f, 0, -2.1f), float3(-0.95f, 1.45f, -0.35f), 0.04f); for (int i = 0; i < 6; i++) r.Box(Mat.Copper, float3(-0.99f, 0.15f + i * 0.21f, -2.0f), float3(-0.9f, 0.2f + i * 0.21f, -0.45f)); r.Box(Mat.GlowAmber, float3(-0.94f, 1.3f, -1.3f), float3(-0.89f, 1.36f, -1.1f)); r.Pipe(Mat.Copper, 0.05f, float3(0.1f, 0.05f, -2.2f), float3(0.1f, 1.8f, -2.2f), float3(1.4f, 1.8f, -2.2f)); r.Pipe(Mat.PaintBlue, 0.06f, float3(-1.2f, 1.45f, -1.7f), float3(-1.2f, 1.75f, -1.7f), float3(0.5f, 1.75f, -1.7f));
        }

        static void Lights(VoxelRecipe r)
        {
            r.Light(float3(0, 1.94f, 1.35f), "#FF7050", 1.2f, 3.8f, 0.16f); r.Light(float3(0, 1.94f, 2.75f), "#FFC490", 1.1f, 3.6f, 0.16f); r.Light(float3(-1.3f, 1.25f, 2.9f), "#8FC8FF", 0.6f, 2.0f, 0.1f); r.Light(float3(1.1f, 1.3f, 2.6f), "#FF5030", 0.4f, 1.6f, 0.1f); r.Light(float3(0, 1.95f, 4.6f), "#FF6A50", 0.35f, 3.0f, 0.12f); r.Light(float3(0, 0.86f, 5.95f), "#7FC8E8", 0.30f, 1.9f, 0.1f); r.Mirrored(() => r.Light(float3(0.7f, 0.86f, 5.85f), "#7FC8E8", 0.20f, 1.7f, 0.1f)); r.Light(float3(-0.2f, 1.75f, -1.0f), "#FFA04A", 0.9f, 3.2f, 0.12f); r.Light(float3(0.3f, 1.1f, -1.2f), "#6FC0FF", 0.5f, 2.2f, 0.08f);
        }

        /// <summary>Suppression gear for a small utility mount. 0: engine baffles, 1: heat sink, 2: emission shroud.</summary>
        public static VoxelRecipe Damper(string id, int kind)
        {
            var r = new VoxelRecipe(id); r.Cyl(Mat.DarkMetal, float3(0, 0, 0), float3(0, 0.1f, 0), 0.34f, 0.3f); switch (kind)
            {
                case 0: r.Loft(Mat.HullDark, -0.45f, float4(0.3f, 0.16f, 0, 0.26f), 0.08f, 0.45f, float4(0.2f, 0.1f, 0, 0.22f), 0.06f); for (int i = 0; i < 5; i++) r.Cut(float3(-0.24f, 0.32f, -0.36f + i * 0.13f), float3(0.24f, 0.5f, -0.3f + i * 0.13f)); r.Box(Mat.Copper, float3(-0.12f, 0.14f, -0.5f), float3(0.12f, 0.34f, -0.42f)); break;
                case 1: r.Box(Mat.Ceramic, float3(-0.26f, 0.08f, -0.42f), float3(0.26f, 0.42f, 0.42f), 0.05f); for (int i = 0; i < 6; i++) r.Box(Mat.Copper, float3(-0.29f, 0.12f, -0.36f + i * 0.14f), float3(0.29f, 0.46f, -0.32f + i * 0.14f)); r.Cyl(Mat.PaintBlue, float3(0, 0.25f, 0.4f), float3(0, 0.25f, 0.56f), 0.1f); break;
                default: r.Ball(Mat.Rubber, float3(0, 0.2f, 0), float3(0.36f, 0.24f, 0.36f)); r.Ring(Mat.Copper, float3(0, 0.22f, 0), float3(0, 1, 0), 0.36f, 0.03f); r.Ring(Mat.CellGlow, float3(0, 0.34f, 0), float3(0, 1, 0), 0.22f, 0.02f); r.Cyl(Mat.BareMetal, float3(0, 0.4f, 0), float3(0, 0.56f, 0), 0.03f); break;
            }
            return r;
        }
    }
}
