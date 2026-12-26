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

        public static HulkRecord Leave(SaveData s, string system, string name, string vessel, string cargo, int units, double3 at)
        {
            var h = new HulkRecord { id = "hulk_" + ++s.hulkSerial, name = name, system = system, vessel = vessel, cargo = cargo ?? "", units = units, seed = s.hulkSerial * 7919 + 13, x = at.x, y = at.y, z = at.z, expires = s.clock + Hours }; s.hulks.Add(h); while (s.hulks.Count > Most) Forget(s, s.hulks[0]); return h;
        }
        public static void Forget(SaveData s, HulkRecord h) { s.hulks.Remove(h); s.wrecks.RemoveAll(w => w.site == h.id); }
        public static void Expire(SaveData s) { foreach (var h in s.hulks.Where(h => h.expires < s.clock).ToArray()) Forget(s, h); }

        /// <summary>The salvage site for a hulk: broken hull, cargo that was aboard, scrap, and sometimes equipment that still works.</summary>
        public static SalvageSiteDefinition Site(HulkRecord h, GameAssets a)
        {
            var r = new Random((uint)h.seed | 1); var d = ScriptableObject.CreateInstance<SalvageSiteDefinition>(); d.name = h.id; d.id = h.id; d.displayName = "Wreck of " + h.name; d.kind = "FRESH WRECK"; d.description = "Still warm. Others will come for it, so it will not lie here for long."; d.radius = 70; d.restockHours = 1e6f; d.seed = h.seed; d.euler = r.NextFloat3(0, 360);
            float3 Spot(float near, float far) => r.NextFloat3Direction() * r.NextFloat(near, far); var v = a.Npc(h.vessel) ?? a.starterShip; bool big = v.hullMass > 30000; d.pieces = new[] { new WreckPiece { model = "wreck_hull", position = Vector3.zero, euler = r.NextFloat3(0, 360), scale = big ? 1.3f : 0.7f }, new WreckPiece { model = "wreck_bow", position = Spot(18, 26), euler = r.NextFloat3(0, 360), scale = big ? 1.2f : 0.7f }, new WreckPiece { model = "wreck_panel", position = Spot(22, 38), euler = r.NextFloat3(0, 360), scale = 1 }, new WreckPiece { model = "wreck_truss", position = Spot(24, 40), euler = r.NextFloat3(0, 360), scale = 0.8f } };
            var items = new List<SalvageItem> { new SalvageItem { label = "Hull plating", position = Spot(14, 30), commodity = a.Commodity("metals"), least = 2, most = 5, chance = 1, work = 0.8f, modules = new ModuleDefinition[0] } }; var cargo = a.Commodity(h.cargo); if (cargo && h.units > 0) for (int i = 0; i < 2; i++) items.Add(new SalvageItem { label = "Cargo", position = Spot(16, 36), commodity = cargo, least = math.max(1, h.units / 5), most = math.max(1, h.units / 3), chance = 1, work = 0.7f, modules = new ModuleDefinition[0] }); else items.Add(new SalvageItem { label = "Loose electronics", position = Spot(16, 34), commodity = a.Commodity("electronics"), least = 1, most = 3, chance = 0.7f, work = 0.7f, modules = new ModuleDefinition[0] });
            var gear = v.mounts.Select(m => m.defaultModule).Where(m => m && m.price > 0 && m.role != ModuleRole.MainEngine && a.modules.Contains(m)).Distinct().ToArray(); if (gear.Length > 0) for (int i = 0; i < (big ? 2 : 1); i++) items.Add(new SalvageItem { label = "Equipment", position = Spot(12, 24), modules = gear, chance = 0.45f, work = 1.4f }); d.items = items.ToArray(); return d;
        }
    }
}
