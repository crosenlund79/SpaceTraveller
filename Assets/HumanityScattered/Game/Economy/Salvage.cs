using System.Collections.Generic;
using System.Linq;
using HumanityScattered.Data;
using Unity.Mathematics;
using Random = Unity.Mathematics.Random;

namespace HumanityScattered.Economy
{
    /// <summary>One thing found at a wreck: goods, or a working module.</summary>
    public struct SalvageFind { public int index; public string label; public CommodityDefinition commodity; public int units; public ModuleDefinition module; public float work; public UnityEngine.Vector3 position; public string Name => module ? module.displayName : $"{units} {commodity.displayName}"; }

    /// <summary>
    /// What a wreck holds. The contents follow from the site and the number of times it has been emptied, so scanning,
    /// leaving and loading never change them, and nothing can be taken twice.
    /// </summary>
    public static class Salvage
    {
        public static List<SalvageFind> Contents(SalvageSiteDefinition site, int cycle)
        {
            var list = new List<SalvageFind>(); for (int i = 0; i < site.items.Length; i++)
            {
                var it = site.items[i]; var r = new Random(math.hash(new int4(site.seed, cycle, i, 91)) | 1); float roll = r.NextFloat(); bool module = it.modules != null && it.modules.Length > 0;
                if (roll > it.chance) continue; var f = new SalvageFind { index = i, label = it.label, position = it.position, work = it.work <= 0 ? 1 : it.work };
                if (module) f.module = it.modules[r.NextInt(it.modules.Length)]; else { f.commodity = it.commodity; f.units = r.NextInt(it.least, it.most + 1); } if (module || f.units > 0) list.Add(f);
            }
            return list;
        }
        public static List<SalvageFind> Left(SaveData s, SalvageSiteDefinition site) { var w = s.Wreck(site.id); return Contents(site, w?.cycle ?? 0).Where(f => w == null || !w.taken.Contains(f.index)).ToList(); }
        public static WreckRecord Discover(SaveData s, SalvageSiteDefinition site) { var w = s.Wreck(site.id); if (w == null) s.wrecks.Add(w = new WreckRecord { site = site.id }); return w; }

        /// <summary>Goods that survive the recovery: a rough beam breaks some of them, but never all.</summary>
        public static int Survives(in SalvageFind f, ModuleDefinition beam) => math.max(1, (int)math.round(f.units * math.saturate(beam.efficiency)));

        /// <summary>Takes one thing aboard. Goods need free space in the hold; a module goes to the equipment store.</summary>
        public static bool Take(SaveData s, SalvageSiteDefinition site, in SalvageFind f, ModuleDefinition beam, int capacity)
        {
            var w = Discover(s, site); int index = f.index; if (w.taken.Contains(index)) return false;
            if (f.module) Equipment.Store(s, f.module); else { int n = Survives(f, beam); if (s.CargoUnits + n > capacity) return false; s.Add(f.commodity.id, n, 0, 0, n); }
            w.taken.Add(index); if (Left(s, site).Count == 0) w.emptied = s.clock; return true;
        }

        /// <summary>Emptied sites gather new debris after a while. Returns true when this one just has.</summary>
        public static bool Restock(SaveData s, SalvageSiteDefinition site) { var w = s.Wreck(site.id); if (site.restockHours <= 0 || w == null || Left(s, site).Count > 0 || s.clock < w.emptied + site.restockHours) return false; w.cycle++; w.taken.Clear(); w.scanned = false; return true; }
    }
}
