using System.Collections.Generic;
using HumanityScattered.Data;
using HumanityScattered.Ships;
using Unity.Mathematics;
using UnityEngine;

namespace HumanityScattered.Combat
{
    /// <summary>Anything that can be shot at and shoots back: the player's ship or a vessel of the traffic, near or far.</summary>
    public interface IFighter
    {
        string Name { get; } Side Side { get; } Combatant Body { get; } bool Alive { get; }
        double3 At { get; } float3 Speed { get; } float Radius { get; }
        /// <summary>A round has hit. by: who fired it, or null.</summary>
        void Struck(in Blow blow, Vector3 point, Vector3 normal, IFighter by, InstalledModule part);
    }

    /// <summary>Which collider belongs to whom, so a round knows what it hit.</summary>
    public static class HitBoxes
    {
        public const int VesselLayer = 9; /// <summary>World, player and vessels.</summary>
        public const int ShotMask = 1 | 1 << PlayerShip.ShipLayer | 1 << VesselLayer;
        struct Box { public IFighter owner; public InstalledModule part; } static readonly Dictionary<Collider, Box> boxes = new Dictionary<Collider, Box>();
        public static void Add(Collider c, IFighter owner, InstalledModule part = null) => boxes[c] = new Box { owner = owner, part = part };
        public static void Remove(Collider c) { if (!ReferenceEquals(c, null)) boxes.Remove(c); }
        public static IFighter Owner(Collider c, out InstalledModule part) { if (c && boxes.TryGetValue(c, out var b)) { part = b.part; return b.owner; } part = null; return null; }
        public static void Clear() => boxes.Clear();
    }

    /// <summary>The modules of a hull without a single object in the scene: for ships far away and for shop windows.</summary>
    public static class Loadout
    {
        public static List<InstalledModule> Of(ShipDefinition d)
        {
            var list = new List<InstalledModule>(); foreach (var m in d.mounts)
            {
                if (!m.defaultModule) { list.Add(null); continue; } var i = new InstalledModule { def = m.defaultModule }; foreach (var p in m.defaultModule.parts) i.parts.Add(new ModulePartInstance { def = p, component = string.IsNullOrEmpty(p.slot) ? null : System.Array.Find(m.defaultModule.defaultComponents, c => c && c.slot == p.slot) }); list.Add(i);
            }
            return list;
        }
        public static float Dps(IEnumerable<InstalledModule> modules) { float sum = 0; foreach (var m in modules) if (m != null && m.online && m.def.role == ModuleRole.Turret) sum += Combatant.Dps(m.Slot("weapon")?.component); return sum; }
        public static float PowerShare(IEnumerable<InstalledModule> modules) { float have = 0, need = 0; foreach (var m in modules) if (m != null) { have += math.max(0, m.Power); need -= math.min(0, m.Power); } return HumanityScattered.Economy.FitSheet.Share(have, need); }
    }
}
