using System;
using System.Linq;
using HumanityScattered.Data;
using Unity.Mathematics;
using Random = Unity.Mathematics.Random;

namespace HumanityScattered.Economy
{
    public enum RockKind { Stony, StonyIron, Metallic, Carbonaceous, Icy }

    /// <summary>What one asteroid is made of. A pure function of the rock, so only what has been taken needs saving.</summary>
    public struct RockContent
    {
        public RockKind kind; /* units in the untouched rock */ public float units; /* 0.6 poor .. 1.6 rich */ public float grade; /* shares of ore, nickel-iron, water, rare earths, platinum metals */ public float[] shares;
        public string Grade => grade < 0.85f ? "POOR" : grade < 1.15f ? "FAIR" : grade < 1.4f ? "GOOD" : "RICH";
    }

    /// <summary>
    /// Composition of asteroids and the rules of cutting them. Five classes, loosely after the real ones: stony (S),
    /// stony-iron, metallic (M), carbonaceous (C) and icy. Names of the classes are real, the numbers are game balance.
    /// </summary>
    public static class Minerals
    {
        public static readonly string[] Ids = { "ore", "nickel_iron", "water", "rare_earths", "platinoids" };
        /// <summary>Cutting on a seam: faster, and richer in the valuable part.</summary>
        public const float SeamSpeed = 1.7f, SeamRare = 2.2f, SeamReach = 24; public const int Seams = 3;
        /// <summary>An emptied rock has lost this share of its radius.</summary>
        public const float Shrink = 0.38f;

        /// <summary>The look of a rock tells its class: these are the eight shapes of the belt.</summary>
        public static RockKind Kind(int variant) => variant switch { 1 => RockKind.StonyIron, 7 => RockKind.StonyIron, 2 => RockKind.Carbonaceous, 4 => RockKind.Carbonaceous, 5 => RockKind.Icy, 6 => RockKind.Metallic, _ => RockKind.Stony };
        /// <summary>The shape a rock gets in a belt with its own mixture. Without one the shape stays as it was drawn, so old belts and the rocks remembered in saved games do not change.</summary>
        public static int Shape(int drawn, uint dice, in BeltMixture m)
        {
            int sum = m.Total; if (sum <= 0) return drawn; int at = (int)(dice % (uint)sum); var kind = at < m.stony ? 0 : at < m.stony + m.stonyIron ? 1 : at < m.stony + m.stonyIron + m.metallic ? 2 : at < m.stony + m.stonyIron + m.metallic + m.carbonaceous ? 3 : 4; return kind == 0 ? 3 * (int)(dice / 977 % 2) : kind == 1 ? 1 + 6 * (int)(dice / 977 % 2) : kind == 2 ? 6 : kind == 3 ? 2 + 2 * (int)(dice / 977 % 2) : 5;
        }
        public static string Name(RockKind k) => k switch { RockKind.Stony => "STONY (S)", RockKind.StonyIron => "STONY-IRON", RockKind.Metallic => "METALLIC (M)", RockKind.Carbonaceous => "CARBONACEOUS (C)", _ => "ICY" };

        static readonly float[][] Typical = // ore, nickel-iron, water, rare earths, platinum metals
        {
            new[] { 0.78f, 0.16f, 0.00f, 0.05f, 0.01f }, new[] { 0.44f, 0.46f, 0.00f, 0.06f, 0.04f }, new[] { 0.18f, 0.66f, 0.00f, 0.04f, 0.12f }, new[] { 0.46f, 0.04f, 0.32f, 0.18f, 0.00f }, new[] { 0.10f, 0.00f, 0.84f, 0.06f, 0.00f }
        };

        public static RockContent Of(ulong id, int variant, float radius, float rich = 0)
        {
            var r = new Random(math.hash(new uint2((uint)id, (uint)(id >> 32))) | 1); var c = new RockContent { kind = Kind(variant), grade = 0.6f + math.pow(r.NextFloat(), 1.5f) + rich, shares = new float[Ids.Length] };
            c.units = math.clamp(0.75f * math.pow(radius, 1.4f) * r.NextFloat(0.85f, 1.15f), 3, 900); var t = Typical[(int)c.kind]; float sum = 0;
            for (int i = 0; i < t.Length; i++) sum += c.shares[i] = t[i] * r.NextFloat(0.6f, 1.4f) * (i >= 3 ? c.grade * c.grade : 1); for (int i = 0; i < t.Length; i++) c.shares[i] /= sum; return c;
        }

        /// <summary>Where the seams are, as directions in the rock's own space.</summary>
        public static float3 Seam(ulong id, int n) => new Random(math.hash(new uint3((uint)id, (uint)(id >> 32), (uint)n + 7)) | 1).NextFloat3Direction();
        /// <summary>Is this place on the rock, as a direction in its own space, on one of the first seams?</summary>
        public static bool OnSeam(ulong id, float3 at, int known = Seams) { for (int i = 0; i < known; i++) if (math.dot(math.normalizesafe(at), Seam(id, i)) > math.cos(math.radians(SeamReach))) return true; return false; }

        /// <summary>Shares in the cut material. On a seam the rare part is larger.</summary>
        public static float Share(in RockContent c, int i, bool seam) { if (!seam) return c.shares[i]; float sum = 0; for (int k = 0; k < c.shares.Length; k++) sum += c.shares[k] * (k >= 3 ? SeamRare : 1); return c.shares[i] * (i >= 3 ? SeamRare : 1) / sum; }

        /// <summary>Average value of a unit at base prices, for sorting and for the survey display.</summary>
        public static float Value(in RockContent c, GameAssets a) { float v = 0; for (int i = 0; i < Ids.Length; i++) v += c.shares[i] * (a.Commodity(Ids[i])?.basePrice ?? 0); return v; }
        public static float Scale(float taken, float units) => 1 - Shrink * math.saturate(taken / math.max(units, 0.01f));
        public static string Key(ulong id) => id.ToString("x16");
    }
}
