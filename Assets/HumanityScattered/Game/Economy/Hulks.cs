using System.Collections.Generic;
using System.Linq;
using HumanityScattered.Data;
using Unity.Mathematics;
using UnityEngine;
using Random = Unity.Mathematics.Random;

namespace HumanityScattered.Economy
{
    /// <summary>
    /// Ships that were destroyed become places to salvage for a day. A hulk is written down as a few numbers; from those the
    /// same salvage site grows every time, so the existing salvage rules apply unchanged and nothing can be taken twice.
    /// </summary>
    public static class Hulks
    {
        public const int Most = 6; public const double Hours = 30;

        public static HulkRecord Leave(SaveData s, string system, string name, string vessel, string cargo, int units, double3 at, string[] modules = null, bool intact = false, float3 euler = default)
        {
            var h = new HulkRecord { id = "hulk_" + ++s.hulkSerial, name = name, system = system, vessel = vessel, cargo = cargo ?? "", units = units, seed = s.hulkSerial * 7919 + 13, x = at.x, y = at.y, z = at.z, expires = s.clock + Hours, modules = modules ?? new string[0], intact = intact, ex = euler.x, ey = euler.y, ez = euler.z }; s.hulks.Add(h); while (s.hulks.Count > Most) Forget(s, s.hulks[0]); return h;
        }
        public static void Forget(SaveData s, HulkRecord h) { s.hulks.Remove(h); s.wrecks.RemoveAll(w => w.site == h.id); }
        public static void Expire(SaveData s) { foreach (var h in s.hulks.Where(h => h.expires < s.clock).ToArray()) Forget(s, h); }

        /// <summary>The salvage site for a hulk: broken hull, cargo that was aboard, scrap, and sometimes equipment that still works.</summary>
        public static SalvageSiteDefinition Site(HulkRecord h, GameAssets a)
        {
            var r = new Random((uint)h.seed | 1); var d = ScriptableObject.CreateInstance<SalvageSiteDefinition>(); d.name = h.id; d.id = h.id; d.displayName = "Wreck of " + h.name; d.kind = "FRESH WRECK"; d.description = "Still warm. Others will come for it, so it will not lie here for long."; d.radius = 70; d.restockHours = 1e6f; d.seed = h.seed; d.euler = r.NextFloat3(0, 360);
            if (a.Npc(h.vessel) is ShipDefinition big0 && big0.Capital) return Large(h, a, big0, d, r);
            float3 Spot(float near, float far) => r.NextFloat3Direction() * r.NextFloat(near, far); var v = a.Npc(h.vessel) ?? a.starterShip; bool big = v.hullMass > 30000; d.pieces = new[] { new WreckPiece { model = "wreck_hull", position = Vector3.zero, euler = r.NextFloat3(0, 360), scale = big ? 1.3f : 0.7f }, new WreckPiece { model = "wreck_bow", position = Spot(18, 26), euler = r.NextFloat3(0, 360), scale = big ? 1.2f : 0.7f }, new WreckPiece { model = "wreck_panel", position = Spot(22, 38), euler = r.NextFloat3(0, 360), scale = 1 }, new WreckPiece { model = "wreck_truss", position = Spot(24, 40), euler = r.NextFloat3(0, 360), scale = 0.8f } };
            var items = new List<SalvageItem> { new SalvageItem { label = "Hull plating", position = Spot(14, 30), commodity = a.Commodity("metals"), least = 2, most = 5, chance = 1, work = 0.8f, modules = new ModuleDefinition[0] } }; var cargo = a.Commodity(h.cargo); if (cargo && h.units > 0) for (int i = 0; i < 2; i++) items.Add(new SalvageItem { label = "Cargo", position = Spot(16, 36), commodity = cargo, least = math.max(1, h.units / 5), most = math.max(1, h.units / 3), chance = 1, work = 0.7f, modules = new ModuleDefinition[0] }); else items.Add(new SalvageItem { label = "Loose electronics", position = Spot(16, 34), commodity = a.Commodity("electronics"), least = 1, most = 3, chance = 0.7f, work = 0.7f, modules = new ModuleDefinition[0] });
            var gear = v.mounts.Select(m => m.defaultModule).Where(m => m && m.price > 0 && m.role != ModuleRole.MainEngine && a.modules.Contains(m)).Distinct().ToArray(); if (gear.Length > 0) for (int i = 0; i < (big ? 2 : 1); i++) items.Add(new SalvageItem { label = "Equipment", position = Spot(12, 24), modules = gear, chance = 0.45f, work = 1.4f }); d.items = items.ToArray(); return d;
        }

        /// <summary>
        /// What is left of a large ship: her own hull sections, whole where the crew gave up and torn apart where she blew up, and
        /// on it the modules that still worked. The list was written down when it happened, so precise shooting pays here.
        /// </summary>
        static SalvageSiteDefinition Large(HulkRecord h, GameAssets a, ShipDefinition v, SalvageSiteDefinition d, Random r)
        {
            d.displayName = (h.intact ? "Abandoned " : "Wreck of ") + h.name; d.kind = h.intact ? "ABANDONED WARSHIP" : "FRESH WRECK"; d.description = h.intact ? "The crew is gone and the reactor is cold. What was not shot off still works." : "She broke her back when the reactor went. Some of what she carried came through it."; d.radius = 95; d.euler = new Vector3(h.ex, h.ey, h.ez); float3 Torn(float by) => h.intact ? 0 : r.NextFloat3Direction() * r.NextFloat(by * 0.4f, by);
            var pieces = new List<WreckPiece>(); foreach (var q in v.sections) { float3 off = Torn(16); pieces.Add(new WreckPiece { model = q.modelId, position = q.position * (h.intact ? 1 : 1.25f) + (Vector3)off, euler = new Vector3(0, q.yaw, 0) + (h.intact ? Vector3.zero : (Vector3)(r.NextFloat3(-28, 28))), scale = q.scale <= 0 ? 1 : q.scale }); } if (h.intact) foreach (var m in v.mounts) if (m.defaultModule && m.defaultModule.role == ModuleRole.Port) pieces.Add(new WreckPiece { model = "war_port", position = m.position, euler = m.euler, scale = 1 }); d.pieces = pieces.ToArray();
            float3 Spot() { var b = v.collision[0]; float3 p = r.NextFloat3Direction(); return (float3)b.center + new float3(p.x * (b.extents.x + 7), p.y * (b.extents.y + 7), r.NextFloat(-1, 1) * b.extents.z); } SalvageItem Goods(string label, string id, int least, int most) => new SalvageItem { label = label, position = Spot(), commodity = a.Commodity(id), least = least, most = most, chance = 1, work = 0.9f, modules = new ModuleDefinition[0] };
            var items = new List<SalvageItem> { Goods("Armour plate", "metals", 4, 9), Goods("Fire control", "electronics", 2, 5), Goods("Hull plating", "metals", 3, 7) }; var used = new List<string>(); foreach (var id in h.modules) { var m = a.Module(id); if (!m) continue; used.Add(id); var mounts = v.mounts.Where(p => p.defaultModule == m).ToArray(); int n = used.Count(u => u == id) - 1; Vector3 at = n < mounts.Length ? mounts[n].position + Quaternion.Euler(mounts[n].euler) * new Vector3(0, 4, 0) : (Vector3)Spot(); items.Add(new SalvageItem { label = m.displayName, position = at * (h.intact ? 1 : 1.3f), modules = new[] { m }, chance = 1, work = 1.8f }); } d.items = items.ToArray(); return d;
        }

        /// <summary>Which modules of a large ship can still be used. Shot out of action: none. Blown up with the ship: only some of the rest.</summary>
        public static string[] Surviving(Combat.ShipSystems s, bool intact, uint seed) { var r = new Random(seed | 1); return s.all.Where(x => x.Working && x.module.def.price > 0 && x.Condition > 0.25f && (intact || r.NextFloat() < 0.35f)).Select(x => x.module.def.id).ToArray(); }
    }
}
