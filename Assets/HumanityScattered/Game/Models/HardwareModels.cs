using HumanityScattered.Voxels;
using Unity.Mathematics;
using static Unity.Mathematics.math;

namespace HumanityScattered.Models
{
    /// <summary>
    /// Interchangeable hardware. Every part has its attachment interface at the local origin, facing its parent along -Y
    /// (turret parts) or +Z (engines), so any ship mount or parent joint can carry it.
    /// </summary>
    public static class HardwareModels
    {
        /// <summary>Ship-side plate plus locking ring. 0.55 m standard interface.</summary>
        public static VoxelRecipe TurretAdapter()
        {
            var r = new VoxelRecipe("turret_adapter");
            r.Cyl(Mat.DarkMetal, float3(0, 0, 0), float3(0, 0.1f, 0), 0.52f);
            r.Cyl(Mat.Hazard, float3(0, 0.04f, 0), float3(0, 0.08f, 0), 0.535f);
            r.Cyl(Mat.BareMetal, float3(0, 0.1f, 0), float3(0, 0.15f, 0), 0.44f, 0.42f);
            for (int i = 0; i < 8; i++)
            {
                float a = i * PI / 4 + PI / 8; float3 c = float3(cos(a) * 0.48f, 0, sin(a) * 0.48f);
                r.Cyl(Mat.BareMetal, c + float3(0, 0.08f, 0), c + float3(0, 0.13f, 0), 0.03f);
            }
            return r;
        }

        /// <summary>Rotating yoke (yaw). Trunnion axis 0.42 m above its origin.</summary>
        public static VoxelRecipe TurretYoke()
        {
            var r = new VoxelRecipe("turret_yoke");
            r.Cyl(Mat.HullDark, float3(0, 0, 0), float3(0, 0.14f, 0), 0.42f, 0.38f);
            r.Mirrored(() =>
            {
                r.Loft(Mat.HullPaint, -0.3f, float4(0.075f, 0.3f, 0.35f, 0.38f), 0.03f, 0.18f, float4(0.075f, 0.26f, 0.35f, 0.34f), 0.03f);
                r.Cyl(Mat.BareMetal, float3(0.4f, 0.42f, 0), float3(0.47f, 0.42f, 0), 0.13f, 0.11f);
                r.Cyl(Mat.HullAccent, float3(0.46f, 0.42f, 0), float3(0.49f, 0.42f, 0), 0.05f);
                r.Box(Mat.DarkMetal, float3(0.29f, 0.12f, -0.42f), float3(0.41f, 0.3f, -0.28f), 0.02f);
            });
            r.Box(Mat.DarkMetal, float3(-0.22f, 0.12f, -0.4f), float3(0.22f, 0.32f, -0.22f), 0.03f);
            r.Box(Mat.GlowGreen, float3(-0.18f, 0.24f, -0.415f), float3(-0.12f, 0.27f, -0.39f));
            r.Pipe(Mat.Rubber, 0.025f, float3(0.15f, 0.2f, -0.38f), float3(0.24f, 0.12f, -0.42f), float3(0.3f, 0.05f, -0.3f));
            return r;
        }

        /// <summary>Twin autocannon weapon assembly. Origin on the trunnion axis; muzzles at (+-0.13, 0.02, 1.35).</summary>
        public static VoxelRecipe TwinCannon()
        {
            var r = new VoxelRecipe("weapon_autocannon");
            r.Box(Mat.HullPaint, float3(-0.25f, -0.15f, -0.36f), float3(0.25f, 0.18f, 0.32f), 0.05f);
            r.Box(Mat.HullAccent, float3(-0.255f, 0.02f, -0.2f), float3(0.255f, 0.08f, 0.2f));
            r.Box(Mat.DarkMetal, float3(-0.2f, -0.11f, 0.3f), float3(0.2f, 0.13f, 0.46f), 0.03f);
            r.Mirrored(() =>
            {
                r.Cyl(Mat.DarkMetal, float3(0.13f, 0.02f, 0.4f), float3(0.13f, 0.02f, 0.85f), 0.07f, 0.06f);
                r.Cyl(Mat.BareMetal, float3(0.13f, 0.02f, 0.8f), float3(0.13f, 0.02f, 1.28f), 0.04f);
                r.Cyl(Mat.DarkMetal, float3(0.13f, 0.02f, 1.2f), float3(0.13f, 0.02f, 1.38f), 0.06f, 0.06f, 0.028f);
                for (int i = 0; i < 4; i++) r.Ring(Mat.BareMetal, float3(0.13f, 0.02f, 0.5f + i * 0.09f), float3(0, 0, 1), 0.07f, 0.014f);
                r.Box(Mat.DarkMetal, float3(0.05f, 0.16f, -0.3f), float3(0.2f, 0.23f, -0.08f), 0.02f);
            });
            r.Box(Mat.DarkMetal, float3(-0.08f, 0.17f, -0.02f), float3(0.08f, 0.3f, 0.24f), 0.03f); // targeting optics
            r.Box(Mat.ScreenGlass, float3(-0.05f, 0.2f, 0.23f), float3(0.05f, 0.27f, 0.25f));
            r.Box(Mat.GlowRed, float3(-0.012f, 0.225f, 0.24f), float3(0.012f, 0.25f, 0.255f));
            return r;
        }

        /// <summary>Mining beam emitter, same interface as the autocannon. Muzzle at (0, 0.02, 1.2).</summary>
        public static VoxelRecipe MiningBeam()
        {
            var r = new VoxelRecipe("weapon_mining_beam");
            r.Box(Mat.StationAccent, float3(-0.24f, -0.17f, -0.4f), float3(0.24f, 0.2f, 0.25f), 0.06f);
            r.Box(Mat.DarkMetal, float3(-0.25f, -0.08f, -0.3f), float3(0.25f, 0.02f, 0.15f));
            r.Cyl(Mat.DarkMetal, float3(0, 0.02f, 0.2f), float3(0, 0.02f, 0.62f), 0.17f, 0.13f);
            r.Cyl(Mat.Copper, float3(0, 0.02f, 0.6f), float3(0, 0.02f, 1.05f), 0.075f);
            for (int i = 0; i < 6; i++) r.Ring(Mat.Copper, float3(0, 0.02f, 0.62f + i * 0.07f), float3(0, 0, 1), 0.095f, 0.022f);
            for (int i = 0; i < 3; i++)
            {
                float a = i * PI * 2 / 3 + PI / 2; float3 d = float3(cos(a), sin(a), 0) * 0.15f + float3(0, 0.02f, 0);
                r.Pipe(Mat.BareMetal, 0.022f, d + float3(0, 0, 0.5f), d * 0.9f + float3(0, 0, 1.12f));
            }
            r.Cyl(Mat.DarkMetal, float3(0, 0.02f, 1.02f), float3(0, 0.02f, 1.2f), 0.13f, 0.1f, 0.055f);
            r.Cyl(Mat.GlowAmber, float3(0, 0.02f, 1.05f), float3(0, 0.02f, 1.1f), 0.06f);
            r.Cyl(Mat.Foil, float3(-0.12f, 0.22f, -0.35f), float3(-0.12f, 0.22f, 0.1f), 0.08f);
            r.Cyl(Mat.Foil, float3(0.12f, 0.22f, -0.35f), float3(0.12f, 0.22f, 0.1f), 0.08f);
            return r;
        }

        /// <summary>Main drive. Interface at origin, body extends along -Z.</summary>
        public static VoxelRecipe MainEngine(string id = "engine_main", Mat accent = Mat.HullAccent, bool vanes = false)
        {
            var r = new VoxelRecipe(id);
            r.Cyl(Mat.DarkMetal, float3(0, 0, 0), float3(0, 0, -0.55f), 0.72f, 0.82f);
            r.Loft(Mat.HullDark, -1.0f, float4(0.98f, 0.86f, 0, 0), 0.4f, -0.5f, float4(0.9f, 0.8f, 0, 0), 0.4f);
            r.Loft(Mat.DarkMetal, -1.55f, float4(1.05f, 0.9f, 0, 0), 0.35f, -1.0f, float4(0.94f, 0.82f, 0, 0), 0.4f);
            r.Loft(Mat.Air, -1.7f, float4(0.96f, 0.81f, 0, 0), 0.32f, -0.95f, float4(0.62f, 0.52f, 0, 0), 0.25f, OpMode.Cut);
            r.Loft(Mat.GlowEngine, -1.0f, float4(0.6f, 0.5f, 0, 0), 0.25f, -0.93f, float4(0.6f, 0.5f, 0, 0), 0.25f);
            for (int i = -2; i <= 2; i++) r.Box(Mat.DarkMetal, float3(-0.85f, i * 0.24f - 0.025f, -1.4f), float3(0.85f, i * 0.24f + 0.025f, -1.05f));
            r.Mirrored(() =>
            {
                r.Pipe(Mat.Copper, 0.05f, float3(0.5f, 0.75f, -0.1f), float3(0.62f, 0.86f, -0.5f), float3(0.62f, 0.9f, -1.2f));
                r.Pipe(Mat.BareMetal, 0.04f, float3(0.75f, -0.5f, -0.1f), float3(0.95f, -0.55f, -0.5f), float3(1.0f, -0.55f, -1.2f));
                r.Box(accent, float3(0.9f, -0.2f, -0.95f), float3(1.04f, 0.2f, -0.6f), 0.02f);
                if (vanes) { r.BoxRot(accent, float3(0.75f, 0.85f, -1.2f), float3(0.08f, 0.5f, 0.7f), float3(-20, 0, -35), 0.02f); r.BoxRot(accent, float3(0.75f, -0.85f, -1.2f), float3(0.08f, 0.5f, 0.7f), float3(20, 0, 35), 0.02f); }
            });
            if (vanes) r.Loft(accent, -0.72f, float4(1.0f, 0.88f, 0, 0), 0.4f, -0.62f, float4(1.0f, 0.88f, 0, 0), 0.4f);
            return r;
        }

        /// <summary>Freight torch: round, ribbed and longer than the standard engine, on the same interface plate.</summary>
        public static VoxelRecipe HeavyEngine(string id = "engine_heavy", Mat accent = Mat.HullAccent)
        {
            var r = new VoxelRecipe(id);
            r.Cyl(Mat.DarkMetal, float3(0, 0, 0), float3(0, 0, -0.5f), 0.8f, 0.95f); r.Cyl(Mat.HullDark, float3(0, 0, -0.45f), float3(0, 0, -1.15f), 1.05f, 1.0f); r.Cyl(Mat.DarkMetal, float3(0, 0, -1.1f), float3(0, 0, -2.1f), 0.86f, 1.12f);
            r.Cyl(Mat.Air, float3(0, 0, -1.2f), float3(0, 0, -2.3f), 0.62f, 1.02f, 0, OpMode.Cut); r.Cyl(Mat.GlowEngine, float3(0, 0, -1.16f), float3(0, 0, -1.24f), 0.58f);
            for (int i = 0; i < 4; i++) r.Ring(i % 2 == 0 ? Mat.Copper : Mat.BareMetal, float3(0, 0, -1.25f - i * 0.22f), float3(0, 0, 1), 0.92f + i * 0.055f, 0.045f);
            for (int i = 0; i < 6; i++) { float a = i * PI / 3 + 0.3f; float3 d = float3(cos(a), sin(a), 0); r.Pipe(i % 2 == 0 ? Mat.Rust : Mat.BareMetal, 0.05f, d * 0.8f + float3(0, 0, -0.05f), d * 1.1f + float3(0, 0, -0.4f), d * 1.08f + float3(0, 0, -1.5f)); }
            r.Ring(accent, float3(0, 0, -0.8f), float3(0, 0, 1), 1.03f, 0.07f);
            return r;
        }

        /// <summary>Side booster. Interface plate faces the ship (-X for the starboard unit); nacelle runs along Z.</summary>
        public static VoxelRecipe Booster(string id = "engine_booster", Mat accent = Mat.HullAccent)
        {
            var r = new VoxelRecipe(id);
            r.At(float3(0.62f, 0, 0), () =>
            {
                r.Box(Mat.BareMetal, float3(-0.62f, -0.28f, -0.7f), float3(-0.4f, 0.28f, 0.7f), 0.03f);
                r.Cyl(Mat.HullPaint, float3(0, 0, -1.2f), float3(0, 0, 1.0f), 0.56f);
                r.Cyl(Mat.HullPaint, float3(0, 0, 1.0f), float3(0, 0, 1.75f), 0.56f, 0.40f);
                r.Cyl(Mat.DarkMetal, float3(0, 0, 1.7f), float3(0, 0, 1.82f), 0.42f, 0.38f);
                r.Cyl(Mat.Air, float3(0, 0, 1.55f), float3(0, 0, 1.9f), 0.3f, 0.34f, 0, OpMode.Cut);
                r.Cyl(Mat.DarkMetal, float3(0, 0, 1.4f), float3(0, 0, 1.78f), 0.14f, 0.03f);
                for (int i = 0; i < 6; i++) { float a = i * PI / 3; r.BoxRot(Mat.DarkMetal, float3(cos(a) * 0.2f, sin(a) * 0.2f, 1.58f), float3(0.32f, 0.03f, 0.12f), float3(0, 0, degrees(a)), 0); }
                r.Cyl(accent, float3(0, 0, 0.35f), float3(0, 0, 0.6f), 0.575f);
                r.Cyl(Mat.DarkMetal, float3(0, 0, -0.62f), float3(0, 0, -0.5f), 0.585f);
                r.Cyl(Mat.DarkMetal, float3(0, 0, -1.85f), float3(0, 0, -1.15f), 0.44f, 0.52f);
                r.Cyl(Mat.Air, float3(0, 0, -1.95f), float3(0, 0, -1.35f), 0.38f, 0.26f, 0, OpMode.Cut);
                r.Cyl(Mat.GlowEngine, float3(0, 0, -1.42f), float3(0, 0, -1.32f), 0.27f);
                r.Hard(() =>
                {
                    r.Box(Mat.DarkMetal, float3(-0.15f, 0.5f, -0.4f), float3(0.15f, 0.62f, 0.25f));
                    r.Box(Mat.DarkMetal, float3(0.48f, -0.15f, -0.35f), float3(0.62f, 0.15f, 0.2f));
                });
                for (int i = 0; i < 5; i++) r.Cut(float3(0.55f, -0.12f, -0.3f + i * 0.1f), float3(0.7f, 0.12f, -0.25f + i * 0.1f));
            });
            return r;
        }

        /// <summary>Single long-barrelled gun for medium mounts. Muzzle at (0, 0.03, 2.1).</summary>
        public static VoxelRecipe LongGun()
        {
            var r = new VoxelRecipe("weapon_longgun"); r.Box(Mat.HullPaint, float3(-0.26f, -0.18f, -0.55f), float3(0.26f, 0.22f, 0.4f), 0.05f); r.Box(Mat.PaintBlue, float3(-0.265f, 0.05f, -0.4f), float3(0.265f, 0.11f, 0.25f)); r.Cyl(Mat.DarkMetal, float3(0, 0.03f, 0.35f), float3(0, 0.03f, 1.0f), 0.14f, 0.11f); r.Cyl(Mat.BareMetal, float3(0, 0.03f, 0.9f), float3(0, 0.03f, 1.95f), 0.065f); r.Cyl(Mat.DarkMetal, float3(0, 0.03f, 1.85f), float3(0, 0.03f, 2.1f), 0.1f, 0.1f, 0.045f);
            for (int i = 0; i < 4; i++) r.Ring(Mat.BareMetal, float3(0, 0.03f, 0.5f + i * 0.13f), float3(0, 0, 1), 0.14f, 0.018f); r.Mirrored(() => r.Pipe(Mat.BareMetal, 0.03f, float3(0.17f, 0.03f, 0.3f), float3(0.13f, 0.03f, 1.3f))); r.Box(Mat.DarkMetal, float3(-0.1f, 0.2f, -0.2f), float3(0.1f, 0.36f, 0.2f), 0.03f); r.Box(Mat.ScreenGlass, float3(-0.06f, 0.24f, 0.19f), float3(0.06f, 0.32f, 0.21f)); r.Box(Mat.DarkMetal, float3(0.24f, -0.12f, -0.45f), float3(0.4f, 0.14f, 0.05f), 0.03f); return r;
        }

        /// <summary>Heavier mining heads on the turret interface: one, three or, for the prototype, a ring of small lenses. Muzzle at (0, 0.02, 1.5).</summary>
        public static VoxelRecipe Cutter(string id, int lenses)
        {
            var r = new VoxelRecipe(id); bool proto = lenses == 0; Mat body = proto ? Mat.White : Mat.StationAccent; r.Box(body, float3(-0.3f, -0.2f, -0.55f), float3(0.3f, 0.26f, 0.3f), 0.07f); r.Box(Mat.DarkMetal, float3(-0.31f, -0.1f, -0.45f), float3(0.31f, 0.0f, 0.2f)); r.Cyl(Mat.DarkMetal, float3(0, 0.02f, 0.25f), float3(0, 0.02f, 0.75f), 0.22f, 0.18f); if (lenses > 1) r.Box(Mat.Hazard, float3(-0.305f, 0.12f, -0.4f), float3(0.305f, 0.18f, 0.15f));
            int n = proto ? 6 : lenses; float spread = n == 1 ? 0 : proto ? 0.13f : 0.11f; for (int i = 0; i < n; i++) { float a = i * 2 * PI / n + PI / 2; float3 c = float3(cos(a) * spread, 0.02f + sin(a) * spread, 0); float w = n == 1 ? 0.11f : proto ? 0.045f : 0.075f; r.Cyl(proto ? Mat.BareMetal : Mat.Copper, c + float3(0, 0, 0.7f), c + float3(0, 0, 1.38f), w * 0.8f); r.Cyl(Mat.DarkMetal, c + float3(0, 0, 1.32f), c + float3(0, 0, 1.5f), w * 1.35f, w * 1.1f, w * 0.55f); r.Cyl(proto ? Mat.GlowCool : Mat.GlowAmber, c + float3(0, 0, 1.35f), c + float3(0, 0, 1.4f), w * 0.6f); for (int k = 0; k < 5; k++) r.Ring(proto ? Mat.PaintBlue : Mat.Copper, c + float3(0, 0, 0.8f + k * 0.1f), float3(0, 0, 1), w, 0.022f); }
            r.Mirrored(() => { r.Cyl(Mat.Foil, float3(0.17f, 0.3f, -0.45f), float3(0.17f, 0.3f, 0.2f), 0.1f); r.Pipe(Mat.Rubber, 0.03f, float3(0.24f, 0.1f, 0.25f), float3(0.3f, 0.16f, 0.5f), float3(0.17f, 0.1f, 0.75f)); }); return r;
        }

        /// <summary>Survey array: flat panels on a post, more of them for the better one.</summary>
        public static VoxelRecipe Array(string id, int panels)
        {
            var r = new VoxelRecipe(id); r.Cyl(Mat.DarkMetal, 0, float3(0, 0.12f, 0), 0.3f, 0.26f); r.Cyl(Mat.BareMetal, float3(0, 0.1f, 0), float3(0, 0.75f, 0), 0.08f); r.Box(Mat.DarkMetal, float3(-0.14f, 0.3f, -0.14f), float3(0.14f, 0.5f, 0.14f), 0.03f); for (int i = 0; i < panels; i++) { float a = (i - (panels - 1) / 2f) * 0.6f; float3 c = float3(sin(a) * 0.34f, 0.72f, cos(a) * 0.34f - 0.1f); r.BoxRot(Mat.HullPaint, c, float3(0.3f, 0.46f, 0.05f), float3(-12, degrees(a), 0), 0.02f); r.BoxRot(Mat.SolarCell, c + float3(sin(a), 0, cos(a)) * 0.035f, float3(0.25f, 0.4f, 0.03f), float3(-12, degrees(a), 0), 0.01f); }
            r.Ball(Mat.GlowCool, float3(0, 0.82f, 0), 0.05f); r.Pipe(Mat.BareMetal, 0.018f, float3(0, 0.75f, -0.05f), float3(0, 1.25f, -0.12f)); return r;
        }

        /// <summary>Equipment of the last class: a black body without screws or seams, and one pale light that is always on. 0 keel, 1 listener, 2 lantern.</summary>
        public static VoxelRecipe Anomaly(string id, int kind)
        {
            var r = new VoxelRecipe(id); r.Cyl(Mat.DarkMetal, 0, float3(0, 0.1f, 0), 0.32f, 0.3f); r.Cyl(Mat.BareMetal, float3(0, 0.08f, 0), float3(0, 0.2f, 0), 0.12f);
            if (kind == 0) { r.Box(Mat.ScreenGlass, float3(-0.13f, 0.18f, -0.5f), float3(0.13f, 0.72f, 0.5f), 0.1f); r.Box(Mat.GlowCool, float3(-0.14f, 0.44f, -0.4f), float3(0.14f, 0.46f, 0.4f)); r.Box(Mat.Air, float3(-0.2f, 0.52f, -0.12f), float3(0.2f, 0.8f, 0.12f), 0.05f, OpMode.Cut); r.Ball(Mat.GlowCool, float3(0, 0.6f, 0), 0.05f); }
            else if (kind == 1) { r.Ball(Mat.ScreenGlass, float3(0, 0.5f, 0), float3(0.3f, 0.34f, 0.3f)); r.Cyl(Mat.Air, float3(0, 0.5f, 0.1f), float3(0, 0.5f, 0.5f), 0.05f, 0.2f, 0, OpMode.Cut); r.Ball(Mat.GlowCool, float3(0, 0.5f, 0.08f), 0.05f); for (int i = 0; i < 5; i++) { float a = i * 2 * PI / 5; r.Pipe(Mat.ScreenGlass, 0.018f, float3(cos(a) * 0.2f, 0.7f, sin(a) * 0.2f), float3(cos(a) * 0.36f, 1.05f, sin(a) * 0.36f)); } }
            else { for (int i = 0; i < 6; i++) { float a = i * PI / 3; r.Pipe(Mat.ScreenGlass, 0.035f, float3(cos(a) * 0.24f, 0.18f, sin(a) * 0.24f), float3(cos(a) * 0.28f, 0.5f, sin(a) * 0.28f), float3(cos(a) * 0.1f, 0.86f, sin(a) * 0.1f)); } r.Ball(Mat.ScreenGlass, float3(0, 0.88f, 0), 0.13f); r.Ball(Mat.GlowCool, float3(0, 0.48f, 0), 0.07f); }
            return r;
        }

        /// <summary>Recovery beam: a short boom with a ring emitter and three guide claws.</summary>
        public static VoxelRecipe Recovery(string id, Mat paint)
        {
            var r = new VoxelRecipe(id); r.Cyl(Mat.DarkMetal, 0, float3(0, 0.14f, 0), 0.32f, 0.28f); r.Box(paint, float3(-0.18f, 0.1f, -0.3f), float3(0.18f, 0.5f, 0.2f), 0.05f); r.Cyl(Mat.BareMetal, float3(0, 0.42f, 0.1f), float3(0, 0.52f, 0.62f), 0.09f); r.Ring(Mat.Copper, float3(0, 0.53f, 0.7f), float3(0, 0.15f, 1), 0.2f, 0.05f); r.Cyl(Mat.GlowCool, float3(0, 0.52f, 0.62f), float3(0, 0.53f, 0.7f), 0.1f); for (int i = 0; i < 3; i++) { float a = i * 2 * PI / 3 + PI / 2; float3 d = float3(cos(a), sin(a), 0); r.Pipe(Mat.BareMetal, 0.032f, float3(0, 0.52f, 0.6f) + d * 0.16f, float3(0, 0.54f, 0.85f) + d * 0.3f, float3(0, 0.56f, 1.05f) + d * 0.16f); } r.Cyl(Mat.Foil, float3(-0.24f, 0.3f, -0.25f), float3(-0.24f, 0.3f, 0.15f), 0.08f); r.Box(Mat.Hazard, float3(-0.185f, 0.2f, -0.1f), float3(0.185f, 0.28f, 0.1f)); return r;
        }

        /// <summary>Overhead nets and shelves for a ship's hold. Hangs from its origin, on both sides of the aisle.</summary>
        public static VoxelRecipe HoldRack()
        {
            var r = new VoxelRecipe("hold_rack"); r.Mirrored(() => { r.Box(Mat.BareMetal, float3(1.42f, -0.42f, -1.3f), float3(1.47f, 0, 1.3f)); r.Box(Mat.Grating, float3(1.42f, -0.42f, -1.3f), float3(2.1f, -0.38f, 1.3f)); foreach (float z in new[] { -1.3f, 0f, 1.25f }) r.Box(Mat.DarkMetal, float3(1.42f, -0.42f, z), float3(2.1f, 0, z + 0.05f)); r.Box(Mat.Fabric, float3(1.52f, -0.38f, -1.1f), float3(2.0f, -0.08f, -0.2f), 0.06f); r.Box(Mat.StationPaint, float3(1.52f, -0.38f, 0.15f), float3(2.0f, -0.1f, 0.7f), 0.02f); r.Box(Mat.PaintGreen, float3(1.55f, -0.38f, 0.78f), float3(1.95f, -0.14f, 1.15f), 0.02f); }); return r;
        }

        /// <summary>Survey scanner for the utility mount.</summary>
        public static VoxelRecipe Scanner()
        {
            var r = new VoxelRecipe("utility_scanner");
            r.Cyl(Mat.DarkMetal, float3(0, 0, 0), float3(0, 0.12f, 0), 0.3f, 0.26f);
            r.Cyl(Mat.BareMetal, float3(0, 0.1f, 0), float3(0, 0.45f, 0), 0.07f);
            r.Cyl(Mat.HullPaint, float3(0, 0.5f, 0.0f), float3(0, 0.62f, 0.22f), 0.16f, 0.48f);
            r.Cyl(Mat.Air, float3(0, 0.55f, 0.09f), float3(0, 0.645f, 0.266f), 0.1f, 0.48f, 0, OpMode.Cut);
            r.Pipe(Mat.BareMetal, 0.02f, float3(0, 0.52f, 0.04f), float3(0, 0.7f, 0.37f));
            r.Ball(Mat.GlowAmber, float3(0, 0.71f, 0.39f), 0.035f);
            r.Box(Mat.DarkMetal, float3(-0.12f, 0.4f, -0.2f), float3(0.12f, 0.58f, 0.0f), 0.03f);
            return r;
        }

        /// <summary>Reactor for the interior bay in engineering.</summary>
        public static VoxelRecipe Reactor()
        {
            var r = new VoxelRecipe("reactor");
            r.Cyl(Mat.DarkMetal, float3(0, 0, 0), float3(0, 0.35f, 0), 0.5f, 0.42f);
            r.Cyl(Mat.BareMetal, float3(0, 0.3f, 0), float3(0, 1.65f, 0), 0.34f);
            r.Cyl(Mat.DarkMetal, float3(0, 1.55f, 0), float3(0, 1.93f, 0), 0.4f, 0.48f);
            for (int i = 0; i < 3; i++)
            {
                float y = 0.62f + i * 0.3f;
                r.Cyl(Mat.GlowEngine, float3(0, y - 0.035f, 0), float3(0, y + 0.035f, 0), 0.35f);
                r.Ring(Mat.DarkMetal, float3(0, y + 0.09f, 0), float3(0, 1, 0), 0.37f, 0.045f);
                r.Ring(Mat.DarkMetal, float3(0, y - 0.09f, 0), float3(0, 1, 0), 0.37f, 0.045f);
            }
            for (int i = 0; i < 4; i++)
            {
                float a = i * PI / 2 + PI / 4; float3 d = float3(cos(a) * 0.45f, 0, sin(a) * 0.45f);
                r.Pipe(Mat.Copper, 0.04f, d + float3(0, 0.1f, 0), d + float3(0, 1.8f, 0));
            }
            r.Box(Mat.Hazard, float3(-0.2f, 1.62f, -0.5f), float3(0.2f, 1.8f, 0.5f));
            return r;
        }
    }
}
