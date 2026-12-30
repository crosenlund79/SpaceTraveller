using HumanityScattered.Voxels;
using static Unity.Mathematics.math;
using float3 = Unity.Mathematics.float3;

namespace HumanityScattered.Models
{
    /// <summary>
    /// Counter staff, 1.75 m tall, facing +Z. Body, head and arms are separate models so idle movement is three rotations
    /// and nothing else. Ids: npc_body_3, npc_seated_3, npc_head_3, npc_armr_3, npc_arml_3; the number picks the look.
    /// </summary>
    public static class PeopleModels
    {
        public const int Looks = 7; public const float Cell = 0.0175f;
        public static readonly float3 Neck = float3(0, 1.45f, 0.01f), Shoulder = float3(0.205f, 1.36f, 0);

        struct Look { public Mat skin, hair, cloth, trim, legs; public int cut; public bool cap, headset, apron; }
        static readonly Look[] All =
        {
            new Look { skin = Mat.SkinA, hair = Mat.HairDark, cloth = Mat.HullAccent, trim = Mat.CabinTrim, legs = Mat.ClothGrey, cut = 0, headset = true },
            new Look { skin = Mat.SkinB, hair = Mat.HairDark, cloth = Mat.ClothBlue, trim = Mat.StationAccent, legs = Mat.ClothGrey, cut = 1, apron = true },
            new Look { skin = Mat.SkinC, hair = Mat.HairRust, cloth = Mat.ClothRed, trim = Mat.HullDark, legs = Mat.HullDark, cut = 0 },
            new Look { skin = Mat.SkinC, hair = Mat.HairGrey, cloth = Mat.ClothOlive, trim = Mat.Leather, legs = Mat.ClothOlive, cut = 0, cap = true },
            new Look { skin = Mat.SkinB, hair = Mat.HairGrey, cloth = Mat.StationAccent, trim = Mat.Rubber, legs = Mat.ClothBlue, cut = 0, cap = true, apron = true },
            new Look { skin = Mat.SkinA, hair = Mat.HairRust, cloth = Mat.ClothGrey, trim = Mat.PaintBlue, legs = Mat.ClothBlue, cut = 1, headset = true },
            new Look { skin = Mat.SkinA, hair = Mat.HairDark, cloth = Mat.Paper, trim = Mat.PaintGreen, legs = Mat.HullDark, cut = 1 },
        };

        public static VoxelRecipe Make(string id)
        {
            var p = id.Split('_'); var l = All[int.Parse(p[2]) % Looks]; var r = new VoxelRecipe(id);
            switch (p[1])
            {
                case "body": Legs(r, l); Torso(r, l); break;
                case "seated": Stool(r, l); r.At(float3(0, -0.28f, 0), () => Torso(r, l)); break;
                case "head": Head(r, l); break;
                case "armr": Arm(r, l, 1); break;
                default: Arm(r, l, -1); break;
            }
            return r;
        }

        static void Torso(VoxelRecipe r, Look l)
        {
            r.Loft(l.cloth, -0.10f, float4(0.15f, 0.27f, 0, 1.15f), 0.06f, 0.10f, float4(0.145f, 0.26f, 0, 1.15f), 0.07f); // trunk
            r.Box(l.cloth, float3(-0.215f, 1.24f, -0.085f), float3(0.215f, 1.42f, 0.085f), 0.07f); // shoulders
            r.Box(l.trim, float3(-0.155f, 0.90f, -0.108f), float3(0.155f, 0.95f, 0.112f), 0.02f); // belt
            r.Mirrored(() => { r.Paint(l.trim, float3(0.17f, 1.36f, -0.1f), float3(0.23f, 1.45f, 0.1f)); r.Box(l.trim, float3(0.045f, 1.12f, 0.098f), float3(0.115f, 1.2f, 0.116f)); });
            r.Cyl(l.skin, float3(0, 1.38f, 0.005f), float3(0, 1.5f, 0.012f), 0.055f); r.Ring(l.trim, float3(0, 1.415f, 0.005f), float3(0, 1, 0.1f), 0.07f, 0.02f); // neck and collar
            if (l.apron) { r.Box(Mat.Leather, float3(-0.12f, 0.86f, 0.095f), float3(0.12f, 1.3f, 0.122f), 0.02f); r.Pipe(Mat.Leather, 0.014f, float3(0.1f, 1.28f, 0.11f), float3(0.08f, 1.42f, 0.05f)); r.Pipe(Mat.Leather, 0.014f, float3(-0.1f, 1.28f, 0.11f), float3(-0.08f, 1.42f, 0.05f)); }
            else r.Paint(l.trim, float3(-0.012f, 0.95f, 0.06f), float3(0.012f, 1.4f, 0.2f));
            r.Box(Mat.White, float3(-0.115f, 1.24f, 0.09f), float3(-0.055f, 1.275f, 0.108f)); // name tag
        }

        static void Legs(VoxelRecipe r, Look l) => r.Mirrored(() =>
        {
            r.Cyl(l.legs, float3(0.085f, 0.08f, -0.01f), float3(0.08f, 0.93f, 0), 0.062f, 0.082f); r.Box(Mat.Leather, float3(0.035f, 0, -0.075f), float3(0.135f, 0.1f, 0.15f), 0.03f);
        });

        static void Stool(VoxelRecipe r, Look l)
        {
            r.Cyl(Mat.DarkMetal, float3(0, 0, -0.02f), float3(0, 0.04f, -0.02f), 0.22f); r.Cyl(Mat.BareMetal, float3(0, 0, -0.02f), float3(0, 0.52f, -0.02f), 0.035f); r.Cyl(Mat.Leather, float3(0, 0.5f, -0.02f), float3(0, 0.58f, -0.02f), 0.2f); r.Box(Mat.Leather, float3(-0.17f, 0.75f, -0.24f), float3(0.17f, 1.02f, -0.19f), 0.03f); r.Pipe(Mat.BareMetal, 0.018f, float3(0, 0.52f, -0.15f), float3(0, 0.85f, -0.23f));
            r.Mirrored(() => { r.Cyl(l.legs, float3(0.085f, 0.64f, 0), float3(0.1f, 0.64f, 0.36f), 0.078f, 0.065f); r.Cyl(l.legs, float3(0.1f, 0.66f, 0.36f), float3(0.1f, 0.14f, 0.34f), 0.062f, 0.05f); r.Box(Mat.Leather, float3(0.05f, 0.06f, 0.27f), float3(0.15f, 0.16f, 0.5f), 0.03f); });
        }

        /// <summary>Origin at the neck joint.</summary>
        static void Head(VoxelRecipe r, Look l)
        {
            r.Ball(l.skin, float3(0, 0.155f, 0.01f), float3(0.082f, 0.108f, 0.095f)); r.Box(l.skin, float3(-0.055f, 0.045f, -0.03f), float3(0.055f, 0.13f, 0.088f), 0.035f); // skull and jaw
            r.Box(l.skin, float3(-0.013f, 0.115f, 0.09f), float3(0.013f, 0.16f, 0.122f), 0.008f); r.Mirrored(() => { r.Box(l.skin, float3(0.075f, 0.12f, -0.015f), float3(0.095f, 0.175f, 0.02f), 0.008f); });
            // Hair: a cap larger than the skull with the face cut free
            var h = new float3(0.093f, 0.112f, 0.106f); r.Ball(l.hair, float3(0, 0.168f, -0.006f), h); r.Box(l.skin, float3(-0.074f, 0.06f, 0.028f), float3(0.074f, 0.205f, 0.1f), 0.03f); r.Box(l.skin, float3(-0.013f, 0.115f, 0.09f), float3(0.013f, 0.16f, 0.122f), 0.008f);
            r.Cut(float3(-0.07f, -0.02f, -0.12f), float3(0.07f, 0.03f, 0.12f));
            if (l.cut == 1) { r.Ball(l.hair, float3(0, 0.2f, -0.115f), float3(0.045f, 0.045f, 0.045f)); r.Mirrored(() => r.Box(l.hair, float3(0.066f, 0.08f, -0.06f), float3(0.095f, 0.2f, 0.035f), 0.02f)); }
            r.Hard(() =>
            {
                r.Mirrored(() => { r.Box(Mat.StationPaint, float3(0.018f, 0.152f, 0.094f), float3(0.052f, 0.170f, 0.106f)); r.Box(Mat.Rubber, float3(0.026f, 0.152f, 0.098f), float3(0.043f, 0.170f, 0.109f)); r.Box(l.hair, float3(0.014f, 0.182f, 0.096f), float3(0.056f, 0.192f, 0.108f)); });
                r.Box(Mat.Blanket, float3(-0.026f, 0.082f, 0.090f), float3(0.026f, 0.092f, 0.102f));
            });
            if (l.cap) { r.Ball(l.trim, float3(0, 0.215f, -0.004f), float3(0.1f, 0.075f, 0.108f)); r.Box(l.trim, float3(-0.075f, 0.205f, 0.06f), float3(0.075f, 0.222f, 0.17f), 0.01f); }
            if (l.headset) { r.Ring(Mat.Rubber, float3(0, 0.165f, 0), float3(0, 0, 1), 0.105f, 0.012f); r.Cyl(Mat.Rubber, float3(0.085f, 0.15f, 0), float3(0.112f, 0.15f, 0), 0.034f); r.Pipe(Mat.Rubber, 0.007f, float3(0.1f, 0.14f, 0), float3(0.085f, 0.085f, 0.09f), float3(0.04f, 0.08f, 0.115f)); r.Box(Mat.GlowGreen, float3(0.112f, 0.145f, -0.006f), float3(0.12f, 0.157f, 0.006f)); }
        }

        /// <summary>Origin at the shoulder. The forearm is bent forward, ready to rest on a counter.</summary>
        static void Arm(VoxelRecipe r, Look l, float s)
        {
            r.Ball(l.cloth, float3(0.01f * s, -0.01f, 0), float3(0.066f, 0.07f, 0.07f)); r.Cyl(l.cloth, float3(0.012f * s, 0, 0), float3(0.035f * s, -0.27f, 0.03f), 0.056f, 0.046f); r.Ball(l.cloth, float3(0.035f * s, -0.27f, 0.03f), 0.048f);
            r.Cyl(l.cloth, float3(0.035f * s, -0.27f, 0.03f), float3(-0.03f * s, -0.25f, 0.24f), 0.046f, 0.038f); r.Cyl(l.trim, float3(-0.022f * s, -0.25f, 0.215f), float3(-0.03f * s, -0.25f, 0.245f), 0.043f); r.Box(l.skin, float3(-0.035f * s - 0.036f, -0.275f, 0.24f), float3(-0.035f * s + 0.036f, -0.24f, 0.345f), 0.015f);
        }
    }

    /// <summary>Cargo as it stands in a hold: one container per few units, coloured by commodity.</summary>
    public static class CargoModels
    {
        public static VoxelRecipe Make(string id)
        {
            var r = new VoxelRecipe(id);
            void Frame(Mat body, Mat band) { r.Box(Mat.DarkMetal, float3(-0.42f, 0, -0.45f), float3(0.42f, 0.8f, 0.45f), 0.02f); r.Box(body, float3(-0.44f, 0.06f, -0.39f), float3(0.44f, 0.74f, 0.39f)); r.Box(body, float3(-0.36f, 0.06f, -0.47f), float3(0.36f, 0.74f, 0.47f)); r.Box(body, float3(-0.36f, 0.06f, -0.39f), float3(0.36f, 0.83f, 0.39f)); r.Paint(band, float3(-0.5f, 0.5f, -0.5f), float3(0.5f, 0.6f, 0.5f)); }
            switch (id)
            {
                case "cargo_cells":
                    r.Box(Mat.DarkMetal, float3(-0.42f, 0, -0.45f), float3(0.42f, 0.08f, 0.45f), 0.02f); r.Box(Mat.DarkMetal, float3(-0.42f, 0.72f, -0.45f), float3(0.42f, 0.8f, 0.45f), 0.02f); foreach (float x in new[] { -0.39f, 0.39f }) foreach (float z in new[] { -0.42f, 0.42f }) r.Box(Mat.DarkMetal, float3(x - 0.03f, 0, z - 0.03f), float3(x + 0.03f, 0.8f, z + 0.03f));
                    for (int x = 0; x < 3; x++) for (int z = 0; z < 3; z++) { float3 c = float3(-0.25f + x * 0.25f, 0.08f, -0.27f + z * 0.27f); r.Cyl(Mat.PaintBlue, c, c + float3(0, 0.64f, 0), 0.105f); r.Cyl(Mat.CellGlow, c + float3(0, 0.24f, 0), c + float3(0, 0.44f, 0), 0.11f); r.Cyl(Mat.BareMetal, c + float3(0, 0.6f, 0), c + float3(0, 0.66f, 0), 0.06f); }
                    break;
                case "cargo_ore": r.Box(Mat.Rust, float3(-0.43f, 0, -0.46f), float3(0.43f, 0.6f, 0.46f), 0.03f); r.Cut(float3(-0.37f, 0.2f, -0.4f), float3(0.37f, 0.7f, 0.4f)); for (int i = 0; i < 9; i++) r.RockBody(i % 3 == 0 ? Mat.Ore : Mat.Rock, float3(-0.24f + i % 3 * 0.24f, 0.45f + i % 2 * 0.08f, -0.27f + i / 3 * 0.27f), float3(0.16f, 0.14f, 0.16f), float4(i, 1, 0.3f, 0.5f), 0); break;
                case "cargo_metal": r.Box(Mat.DarkMetal, float3(-0.42f, 0, -0.45f), float3(0.42f, 0.06f, 0.45f)); for (int y = 0; y < 5; y++) for (int i = 0; i < 4; i++) { bool a = y % 2 == 0; float c = -0.31f + i * 0.207f, h = 0.08f + y * 0.12f; if (a) r.Box(Mat.BareMetal, float3(c - 0.09f, h, -0.42f), float3(c + 0.09f, h + 0.1f, 0.42f), 0.02f); else r.Box(Mat.BareMetal, float3(-0.4f, h, c * 1.08f - 0.09f), float3(0.4f, h + 0.1f, c * 1.08f + 0.09f), 0.02f); } break;
                case "cargo_food": Frame(Mat.PaintGreen, Mat.White); break;
                case "cargo_electronics": Frame(Mat.White, Mat.PaintBlue); r.Box(Mat.GlowGreen, float3(-0.3f, 0.3f, 0.46f), float3(-0.24f, 0.36f, 0.485f)); break;
                case "cargo_ice": r.Cyl(Mat.White, float3(0, 0.05f, 0), float3(0, 0.7f, 0), 0.4f); r.Ball(Mat.White, float3(0, 0.7f, 0), float3(0.4f, 0.14f, 0.4f)); r.Cyl(Mat.PaintBlue, float3(0, 0.3f, 0), float3(0, 0.45f, 0), 0.415f); r.Box(Mat.DarkMetal, float3(-0.42f, 0, -0.42f), float3(0.42f, 0.07f, 0.42f)); break;
                case "cargo_nickel": Frame(Mat.StationDark, Mat.BareMetal); for (int i = 0; i < 6; i++) r.Ball(Mat.BareMetal, float3(-0.2f + i % 3 * 0.2f, 0.82f, -0.12f + i / 3 * 0.25f), float3(0.11f, 0.07f, 0.11f)); break;
                case "cargo_rare": Frame(Mat.PaintGreen, Mat.GlowAmber); r.Box(Mat.ScreenGlass, float3(-0.2f, 0.25f, 0.46f), float3(0.2f, 0.45f, 0.485f)); break;
                case "cargo_platinum": r.Box(Mat.DarkMetal, float3(-0.42f, 0, -0.45f), float3(0.42f, 0.1f, 0.45f), 0.02f); r.Box(Mat.White, float3(-0.34f, 0.1f, -0.36f), float3(0.34f, 0.62f, 0.36f), 0.06f); r.Box(Mat.PaintBlue, float3(-0.35f, 0.3f, -0.37f), float3(0.35f, 0.4f, 0.37f)); r.Box(Mat.BareMetal, float3(-0.12f, 0.62f, -0.05f), float3(0.12f, 0.7f, 0.05f), 0.02f); r.Box(Mat.GlowCool, float3(-0.05f, 0.45f, 0.35f), float3(0.05f, 0.5f, 0.375f)); break;
                case "cargo_machinery": r.Box(Mat.DarkMetal, float3(-0.42f, 0, -0.45f), float3(0.42f, 0.08f, 0.45f), 0.02f); foreach (float x in new[] { -0.39f, 0.39f }) foreach (float z in new[] { -0.42f, 0.42f }) r.Box(Mat.Hazard, float3(x - 0.03f, 0, z - 0.03f), float3(x + 0.03f, 0.8f, z + 0.03f)); r.Box(Mat.StationAccent, float3(-0.28f, 0.08f, -0.34f), float3(0.28f, 0.36f, 0.34f), 0.04f); r.Cyl(Mat.BareMetal, float3(0, 0.46f, -0.32f), float3(0, 0.46f, 0.12f), 0.2f); r.Cyl(Mat.DarkMetal, float3(0, 0.46f, 0.12f), float3(0, 0.46f, 0.32f), 0.12f, 0.08f); r.Pipe(Mat.Copper, 0.04f, float3(0.24f, 0.3f, -0.2f), float3(0.24f, 0.62f, -0.2f), float3(0, 0.68f, -0.1f)); break;
                case "cargo_gas": r.Box(Mat.DarkMetal, float3(-0.42f, 0, -0.45f), float3(0.42f, 0.08f, 0.45f), 0.02f); r.Box(Mat.DarkMetal, float3(-0.42f, 0.5f, -0.45f), float3(0.42f, 0.55f, 0.45f)); for (int x = 0; x < 2; x++) for (int z = 0; z < 2; z++) { float3 c = float3(-0.2f + x * 0.4f, 0.06f, -0.21f + z * 0.42f); r.Cyl((x + z) % 2 == 0 ? Mat.StationAccent : Mat.PaintGreen, c, c + float3(0, 0.6f, 0), 0.17f); r.Ball(Mat.White, c + float3(0, 0.6f, 0), float3(0.17f, 0.09f, 0.17f)); r.Cyl(Mat.BareMetal, c + float3(0, 0.66f, 0), c + float3(0, 0.78f, 0), 0.05f); } break;
                case "cargo_cultures": Frame(Mat.White, Mat.PaintGreen); r.Box(Mat.GlowGreen, float3(-0.28f, 0.2f, 0.46f), float3(0.28f, 0.42f, 0.485f)); for (int i = 0; i < 4; i++) r.Box(Mat.DarkMetal, float3(-0.22f + i * 0.14f, 0.2f, 0.47f), float3(-0.19f + i * 0.14f, 0.42f, 0.5f)); break;
                case "cargo_relics": r.Box(Mat.Laminate, float3(-0.42f, 0, -0.45f), float3(0.42f, 0.72f, 0.45f), 0.02f); foreach (float y in new[] { 0.12f, 0.5f }) r.Box(Mat.Leather, float3(-0.44f, y, -0.47f), float3(0.44f, y + 0.08f, 0.47f)); r.Box(Mat.Paper, float3(-0.18f, 0.28f, 0.44f), float3(0.18f, 0.44f, 0.475f)); r.Box(Mat.ClothRed, float3(-0.05f, 0.7f, -0.46f), float3(0.05f, 0.74f, 0.46f)); break;
                case "cargo_pharma": Frame(Mat.White, Mat.ClothRed); break;
                case "cargo_shielding": Frame(Mat.Ceramic, Mat.Copper); break;
                default: Frame(Mat.StationPaint, Mat.StationAccent); break;
            }
            return r;
        }
    }
}
