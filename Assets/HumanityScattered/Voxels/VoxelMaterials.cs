using UnityEngine;

namespace HumanityScattered.Voxels
{
    /// <summary>Material stored per voxel. The numeric value is baked into meshes, so append rather than reorder.</summary>
    public enum Mat : byte
    {
        Air = 0,
        HullPaint, HullDark, HullAccent, BareMetal, DarkMetal, Rubber, Foil, Copper,
        CabinPanel, CabinTrim, CabinFloor, Grating, Laminate, Fabric, Leather, Blanket,
        Hazard, White, GlowWarm, GlowCool, GlowRed, GlowGreen, GlowAmber, GlowEngine,
        ScreenGlass, Glass,
        Rock, RockDark, Ice, Ore, Plant, Paper,
        StationPaint, StationDark, StationAccent, Rust, GlowWindow, GlowFlood,
        Ceramic, Insulation, PaintBlue, PaintGreen, SolarCell, CellGlow, Frost, Concrete,
        SkinA, SkinB, SkinC, HairDark, HairGrey, HairRust, ClothBlue, ClothOlive, ClothRed, ClothGrey,
        Count
    }

    public enum Pattern { Plain = 0, Panels = 1, Grating = 2, Weave = 3, Hazard = 4, Foil = 5, Rock = 6, Ribs = 7 }

    /// <summary>The project's single colour source for voxel surfaces. Uploaded once as global shader arrays.</summary>
    public static class VoxelPalette
    {
        public const int Max = 64;
        static readonly Vector4[] A = new Vector4[Max]; // linear rgb, smoothness
        static readonly Vector4[] B = new Vector4[Max]; // metallic, pattern, wear, emission

        static void Set(Mat m, string hex, float smooth, float metal, Pattern p, float wear, float emission = 0)
        {
            ColorUtility.TryParseHtmlString(hex, out var c);
            c = c.linear;
            A[(int)m] = new Vector4(c.r, c.g, c.b, smooth);
            B[(int)m] = new Vector4(metal, (float)p, wear, emission);
        }

        public static Color ColorOf(Mat m) { Init(); var a = A[(int)m]; return new Color(a.x, a.y, a.z).gamma; }
        public static float EmissionOf(Mat m) { Init(); return B[(int)m].w; }

        static bool ready;
        static void Init()
        {
            if (ready) return;
            ready = true;
            Set(Mat.HullPaint,   "#A3A7A8", 0.42f, 0.12f, Pattern.Panels, 0.80f);
            Set(Mat.HullDark,    "#2C3238", 0.40f, 0.35f, Pattern.Panels, 0.70f);
            Set(Mat.HullAccent,  "#9A4A22", 0.44f, 0.10f, Pattern.Panels, 0.90f);
            Set(Mat.BareMetal,   "#8C8F92", 0.58f, 0.90f, Pattern.Plain,  0.45f);
            Set(Mat.DarkMetal,   "#3A3C3F", 0.46f, 0.80f, Pattern.Plain,  0.60f);
            Set(Mat.Rubber,      "#17181A", 0.22f, 0.00f, Pattern.Ribs,   0.10f);
            Set(Mat.Foil,        "#C08A3A", 0.72f, 0.95f, Pattern.Foil,   0.10f);
            Set(Mat.Copper,      "#A65F38", 0.62f, 0.95f, Pattern.Plain,  0.40f);
            Set(Mat.CabinPanel,  "#A9A292", 0.34f, 0.00f, Pattern.Panels, 0.45f);
            Set(Mat.CabinTrim,   "#4C5156", 0.38f, 0.20f, Pattern.Plain,  0.65f);
            Set(Mat.CabinFloor,  "#34363A", 0.30f, 0.25f, Pattern.Ribs,   0.80f);
            Set(Mat.Grating,     "#53575B", 0.42f, 0.70f, Pattern.Grating,0.70f);
            Set(Mat.Laminate,    "#6B4E36", 0.46f, 0.00f, Pattern.Plain,  0.35f);
            Set(Mat.Fabric,      "#5B6350", 0.12f, 0.00f, Pattern.Weave,  0.10f);
            Set(Mat.Leather,     "#4A2F20", 0.36f, 0.00f, Pattern.Plain,  0.30f);
            Set(Mat.Blanket,     "#7A3526", 0.08f, 0.00f, Pattern.Weave,  0.10f);
            Set(Mat.Hazard,      "#D79A1E", 0.38f, 0.00f, Pattern.Hazard, 0.85f);
            Set(Mat.White,       "#D8D5CC", 0.45f, 0.00f, Pattern.Plain,  0.30f);
            Set(Mat.GlowWarm,    "#FFC27A", 0.60f, 0.00f, Pattern.Plain,  0.00f, 3.2f);
            Set(Mat.GlowCool,    "#9CCBFF", 0.60f, 0.00f, Pattern.Plain,  0.00f, 3.0f);
            Set(Mat.GlowRed,     "#FF3A1E", 0.60f, 0.00f, Pattern.Plain,  0.00f, 4.0f);
            Set(Mat.GlowGreen,   "#4DFF9A", 0.60f, 0.00f, Pattern.Plain,  0.00f, 2.6f);
            Set(Mat.GlowAmber,   "#FF9A2E", 0.60f, 0.00f, Pattern.Plain,  0.00f, 3.6f);
            Set(Mat.GlowEngine,  "#7FC4FF", 0.60f, 0.00f, Pattern.Plain,  0.00f, 7.0f);
            Set(Mat.ScreenGlass, "#0A0D10", 0.85f, 0.00f, Pattern.Plain,  0.00f);
            Set(Mat.Glass,       "#1A2226", 0.95f, 0.00f, Pattern.Plain,  0.00f);
            Set(Mat.Rock,        "#6A5D52", 0.12f, 0.00f, Pattern.Rock,   0.00f);
            Set(Mat.RockDark,    "#443D38", 0.14f, 0.00f, Pattern.Rock,   0.00f);
            Set(Mat.Ice,         "#A9BCC6", 0.55f, 0.00f, Pattern.Rock,   0.00f);
            Set(Mat.Ore,         "#8A5C3A", 0.50f, 0.65f, Pattern.Rock,   0.00f);
            Set(Mat.Plant,       "#4F7A3A", 0.25f, 0.00f, Pattern.Plain,  0.00f);
            Set(Mat.Paper,       "#CFC3A4", 0.10f, 0.00f, Pattern.Plain,  0.10f);
            Set(Mat.StationPaint,"#8F918C", 0.34f, 0.20f, Pattern.Panels, 0.95f);
            Set(Mat.StationDark, "#33373C", 0.36f, 0.45f, Pattern.Panels, 0.50f);
            Set(Mat.StationAccent,"#C07A1C",0.36f, 0.10f, Pattern.Panels, 1.00f);
            Set(Mat.Rust,        "#6B3E28", 0.18f, 0.35f, Pattern.Panels, 1.00f);
            Set(Mat.GlowWindow,  "#FFCF93", 0.80f, 0.00f, Pattern.Plain,  0.00f, 1.7f);
            Set(Mat.GlowFlood,   "#F4F1E6", 0.80f, 0.00f, Pattern.Plain,  0.00f, 9.0f);
            Set(Mat.Ceramic,     "#B7AE9E", 0.30f, 0.00f, Pattern.Panels, 0.55f);
            Set(Mat.Insulation,  "#8A7350", 0.30f, 0.10f, Pattern.Foil,   0.20f);
            Set(Mat.PaintBlue,   "#3E6276", 0.40f, 0.10f, Pattern.Panels, 0.70f);
            Set(Mat.PaintGreen,  "#5A7056", 0.38f, 0.05f, Pattern.Panels, 0.60f);
            Set(Mat.SolarCell,   "#101C3C", 0.82f, 0.55f, Pattern.Ribs,   0.05f);
            Set(Mat.CellGlow,    "#58FFC4", 0.60f, 0.00f, Pattern.Plain,  0.00f, 2.4f);
            Set(Mat.Frost,       "#C9D6DD", 0.40f, 0.00f, Pattern.Rock,   0.00f);
            Set(Mat.Concrete,    "#67625B", 0.16f, 0.00f, Pattern.Panels, 0.60f);
            Set(Mat.SkinA,       "#A87556", 0.30f, 0.00f, Pattern.Plain,  0.00f);
            Set(Mat.SkinB,       "#6E4631", 0.32f, 0.00f, Pattern.Plain,  0.00f);
            Set(Mat.SkinC,       "#BC8C70", 0.30f, 0.00f, Pattern.Plain,  0.00f);
            Set(Mat.HairDark,    "#1D1713", 0.30f, 0.00f, Pattern.Weave,  0.00f);
            Set(Mat.HairGrey,    "#8B8781", 0.28f, 0.00f, Pattern.Weave,  0.00f);
            Set(Mat.HairRust,    "#6B3519", 0.30f, 0.00f, Pattern.Weave,  0.00f);
            Set(Mat.ClothBlue,   "#2E4459", 0.12f, 0.00f, Pattern.Weave,  0.05f);
            Set(Mat.ClothOlive,  "#55573A", 0.12f, 0.00f, Pattern.Weave,  0.05f);
            Set(Mat.ClothRed,    "#7A3026", 0.12f, 0.00f, Pattern.Weave,  0.05f);
            Set(Mat.ClothGrey,   "#5A5D61", 0.12f, 0.00f, Pattern.Weave,  0.05f);
        }

        public static void Upload()
        {
            Init();
            Shader.SetGlobalVectorArray("_HsPalA", A);
            Shader.SetGlobalVectorArray("_HsPalB", B);
        }
    }
}
