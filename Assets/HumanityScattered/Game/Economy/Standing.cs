using System;
using System.Linq;
using Unity.Mathematics;

namespace HumanityScattered.Economy
{
    /// <summary>What people in one place think of the player. The key is a star system now; a faction would be just another key.</summary>
    [Serializable] public sealed class StandingRecord { public string with; public float value; }

    /// <summary>Local reputation: earned by work and protection, lost by broken promises and violence. There is always a way back.</summary>
    public static class Standing
    {
        public const float Least = -60, Most = 100, Distrusted = -15, Known = 10, Trusted = 35, Honoured = 70;
        public const float Kill = 1.2f, Rescue = 4, Broken = -5, Assault = -4, Murder = -20; /// <summary>What a contract of a difficulty earns.</summary>
        public static float Reward(int difficulty) => 2 + 2 * difficulty; /// <summary>What an office wants to see before it hands out a contract of a difficulty.</summary>
        public static float Needed(int difficulty) => difficulty <= 1 ? Least : difficulty == 2 ? 0 : difficulty == 3 ? Known : Trusted;

        public static float Of(SaveData s, string with) => s.standing.Find(r => r.with == with)?.value ?? 0;
        public static float Add(SaveData s, string with, float by) { var r = s.standing.Find(x => x.with == with); if (r == null) s.standing.Add(r = new StandingRecord { with = with }); return r.value = math.clamp(r.value + by, Least, Most); }
        public static string Name(float v) => v < Distrusted ? "DISTRUSTED" : v < 0 ? "UNEASY" : v < Known ? "UNKNOWN" : v < Trusted ? "KNOWN" : v < Honoured ? "TRUSTED" : "HONOURED";
        public static void Repair(SaveData s) { s.standing = s.standing ?? new System.Collections.Generic.List<StandingRecord>(); s.standing.RemoveAll(r => r == null || string.IsNullOrEmpty(r.with) || float.IsNaN(r.value)); s.standing = s.standing.GroupBy(r => r.with).Select(g => g.First()).ToList(); foreach (var r in s.standing) r.value = math.clamp(r.value, Least, Most); }
    }

    /// <summary>Damage that stays with a ship until an engineer has seen to it, and what being shot down costs.</summary>
    public static class Hull
    {
        public const float CreditsPerPoint = 3, AfterRescue = 0.4f; public const long MostRescueFee = 1500;
        public static long RepairCost(float points) => (long)math.ceil(math.max(0, points) * CreditsPerPoint);
        /// <summary>Repairs what the money is good for. damage: share of the hull that is gone. Returns what it cost.</summary>
        public static long Repair(SaveData s, OwnedShip o, float hullMax)
        {
            float points = o.damage * hullMax; if (points <= 0) return 0; long full = RepairCost(points); if (s.credits >= full) { s.credits -= full; s.earned -= full; o.damage = 0; return full; }
            long pay = s.credits; float fixedPoints = pay / CreditsPerPoint; s.credits = 0; s.earned -= pay; o.damage = math.max(0, (points - fixedPoints) / hullMax); return pay;
        }
        public static long RescueFee(long credits) => Math.Min(MostRescueFee, credits / 10);
        /// <summary>The ship was shot down. Own goods are lost, sealed freight fails, a tug brings the hull home. Ships, equipment and progress stay.</summary>
        public static long Lost(SaveData s, GameAssets a)
        {
            long fee = RescueFee(s.credits); s.credits -= fee; s.earned -= fee; foreach (var c in Contracts.Open(s).Where(c => c.kind == ContractKind.Freight).ToArray()) Contracts.Fail(s, c, "Cargo lost in a fight", a); s.cargo.Clear(); Boardings.Lost(s); s.losses++; var o = s.Ship(s.activeShip); if (o != null) o.damage = 1 - AfterRescue; return fee;
        }
    }
}
