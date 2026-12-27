using System;
using System.Collections.Generic;
using System.Linq;
using HumanityScattered.Data;
using HumanityScattered.Ships;

namespace HumanityScattered.Economy
{
    public enum FitResult { Ok, NoCredits, NotForSale, NotStored, NoMount, DoesNotFit, MountEmpty, Essential, CargoInTheWay }

    /// <summary>What a ship is worth with the equipment written down for it. Works without a ship in the world.</summary>
    public struct FitSheet
    {
        public float mass, supply, demand, thrust, boost, cruise, mining, miningYield; public int cargo; public ModuleDefinition scanner, salvage;
        public float shield, hull, damage; public float Balance => supply - demand; public float Power => FitSheet.Share(supply, demand);
        /// <summary>1 while the reactor covers everything; below that, tools and engines get their share of what there is.</summary>
        public static float Share(float supply, float demand) => demand <= 0 ? 1 : supply <= 0 ? 0.25f : Math.Max(0.25f, Math.Min(1, supply / demand));
    }

    /// <summary>
    /// Ownership of equipment. Every piece the player owns is written down exactly once: on a mount of one ship, or in the
    /// store. All shop and workshop operations are moves between those places, so nothing can be doubled or lost.
    /// </summary>
    public static class Equipment
    {
        /// <summary>Share of the price an engineer pays for used equipment, and for things that were never sold: those are worth more on a ship.</summary>
        public const double Resale = 0.55, WithoutPapers = 0.3;
        /// <summary>A ship cannot leave without these, so they are exchanged but never just taken out.</summary>
        public static bool Essential(MountType t) => t == MountType.MainEngine || t == MountType.InteriorReactor;
        public static long ResaleValue(ModuleDefinition m) => (long)(m.price * (m.forSale ? Resale : WithoutPapers));

        /// <summary>The written fit of an owned ship. A mount without a record, as in a new ship or an older save, carries what the yard fits.</summary>
        public static List<MountRecord> Fit(SaveData s, ShipDefinition d)
        {
            var o = s.Ship(d.id); if (o == null) return null;
            foreach (var m in d.mounts) if (o.hardware.All(r => r.mount != m.id)) o.hardware.Add(Record(m.id, m.defaultModule));
            return o.hardware;
        }
        static MountRecord Record(string mount, ModuleDefinition m) => new MountRecord { mount = mount, module = m ? m.id : "", components = Components(m) };
        public static string[] Components(ModuleDefinition m) => m && m.defaultComponents != null ? m.defaultComponents.Where(c => c).Select(c => c.id).ToArray() : new string[0];
        static MountRecord On(SaveData s, ShipDefinition d, string mount) => Fit(s, d)?.Find(r => r.mount == mount);

        public static int Stored(SaveData s, string module) => s.stores.Count(m => m.module == module);
        /// <summary>How many of a module the player owns, fitted anywhere or stored.</summary>
        public static int Owned(SaveData s, GameAssets a, string module) => Stored(s, module) + s.ships.Sum(o => { var d = a.Ship(o.id); return d ? Fit(s, d).Count(r => r.module == module) : 0; });

        public static FitSheet Sheet(SaveData s, ShipDefinition d, GameAssets a, string replaceMount = null, ModuleDefinition with = null)
        {
            var f = new FitSheet { mass = d.hullMass, hull = d.hullPoints, cargo = d.cargoCapacity }; int engines = 0, boosters = d.mounts.Count(m => m.type == MountType.Booster); float yield = 0;
            foreach (var r in Fit(s, d))
            {
                bool swap = r.mount == replaceMount; var m = swap ? with : a.Module(r.module); if (!m) continue; var parts = (swap ? Components(m) : r.components ?? new string[0]).Select(a.Component).Where(c => c).ToArray();
                f.mass += m.mass + parts.Sum(c => c.mass); foreach (float p in parts.Select(c => c.power).Prepend(m.power)) if (p > 0) f.supply += p; else f.demand -= p; f.cargo += m.cargoUnits; f.shield += m.shield; f.hull += m.armour;
                switch (m.role)
                {
                    case ModuleRole.MainEngine: engines++; f.thrust += m.thrust; f.cruise += m.performance; break;
                    case ModuleRole.Booster: f.boost += m.performance / Math.Max(1, boosters); break;
                    case ModuleRole.Scanner: if (!f.scanner || m.scanRange > f.scanner.scanRange) f.scanner = m; break;
                    case ModuleRole.Salvage: if (!f.salvage || m.salvageRate > f.salvage.salvageRate) f.salvage = m; break;
                    case ModuleRole.Turret: foreach (var c in parts) if (c.damage > 0) f.damage += c.damage * c.shotsPerSecond; else if (c.weapon == WeaponKind.Beam) { f.mining += c.mining; yield += c.mining * c.efficiency; } break;
                }
            }
            if (engines > 0) f.cruise /= engines; if (f.mining > 0) f.miningYield = yield / f.mining; return f;
        }

        public static int Capacity(SaveData s, ShipDefinition d, GameAssets a) => s.Ship(d.id) == null ? d.cargoCapacity : Sheet(s, d, a).cargo;

        // ------------------------------------------------------------------ shop
        public static FitResult CanBuy(SaveData s, ModuleDefinition m, bool inStock) => !inStock || !m.forSale ? FitResult.NotForSale : s.credits < m.price ? FitResult.NoCredits : FitResult.Ok;
        /// <summary>Buys one piece into the store.</summary>
        public static FitResult Buy(SaveData s, ModuleDefinition m, bool inStock) { var r = CanBuy(s, m, inStock); if (r != FitResult.Ok) return r; s.credits -= m.price; Store(s, m); return r; }
        /// <summary>Sells one piece out of the store. Fitted equipment has to be taken off first.</summary>
        public static FitResult Sell(SaveData s, ModuleDefinition m) { var x = s.stores.Find(q => q.module == m.id); if (x == null) return FitResult.NotStored; s.stores.Remove(x); s.credits += ResaleValue(m); if (!m.forSale) { s.fromSalvage += ResaleValue(m); s.earned += ResaleValue(m); } return FitResult.Ok; }
        /// <summary>Puts a new piece in the store without paying: recovered salvage, or the developer panel.</summary>
        public static void Store(SaveData s, ModuleDefinition m) => s.stores.Add(new StoredModule { module = m.id, components = Components(m) });

        // ------------------------------------------------------------------ workshop
        /// <summary>Fits a stored piece. What was on the mount goes into the store: an exchange, never a loss.</summary>
        public static FitResult Install(SaveData s, ShipDefinition d, GameAssets a, string mount, ModuleDefinition m)
        {
            var r = CanInstall(s, d, a, mount, m); if (r != FitResult.Ok) return r; var x = s.stores.Find(q => q.module == m.id); if (x == null) return FitResult.NotStored;
            s.stores.Remove(x); var on = On(s, d, mount); if (!string.IsNullOrEmpty(on.module)) s.stores.Add(new StoredModule { module = on.module, components = on.components }); on.module = x.module; on.components = x.components; return FitResult.Ok;
        }

        /// <summary>Whether a module could go there, wherever it comes from.</summary>
        public static FitResult CanInstall(SaveData s, ShipDefinition d, GameAssets a, string mount, ModuleDefinition m)
        {
            int i = d.FindMount(mount); if (i < 0 || On(s, d, mount) == null) return FitResult.NoMount; if (!ShipHardware.Compatible(d.mounts[i], m, out _)) return FitResult.DoesNotFit;
            return Cramped(s, d, a, mount, m) ? FitResult.CargoInTheWay : FitResult.Ok;
        }
        static bool Cramped(SaveData s, ShipDefinition d, GameAssets a, string mount, ModuleDefinition with) => s.activeShip == d.id && s.CargoUnits > Sheet(s, d, a, mount, with).cargo;

        public static FitResult Remove(SaveData s, ShipDefinition d, GameAssets a, string mount)
        {
            int i = d.FindMount(mount); var on = On(s, d, mount); if (i < 0 || on == null) return FitResult.NoMount; if (string.IsNullOrEmpty(on.module)) return FitResult.MountEmpty;
            if (Essential(d.mounts[i].type)) return FitResult.Essential; if (Cramped(s, d, a, mount, null)) return FitResult.CargoInTheWay;
            s.stores.Add(new StoredModule { module = on.module, components = on.components }); on.module = ""; on.components = new string[0]; return FitResult.Ok;
        }

        /// <summary>Buys and fits in one step, or does nothing at all.</summary>
        public static FitResult BuyAndInstall(SaveData s, ShipDefinition d, GameAssets a, string mount, ModuleDefinition m, bool inStock)
        {
            var r = CanInstall(s, d, a, mount, m); if (r == FitResult.Ok) r = Buy(s, m, inStock); return r == FitResult.Ok ? Install(s, d, a, mount, m) : r;
        }

        public static string Explain(FitResult r) => r switch
        {
            FitResult.NoCredits => "Not enough credits", FitResult.NotForSale => "Not on the shelf here", FitResult.NotStored => "You have none in store", FitResult.NoMount => "No such mount", FitResult.DoesNotFit => "Does not fit this mount",
            FitResult.MountEmpty => "Nothing is fitted there", FitResult.Essential => "The ship cannot fly without it. Fit a replacement instead", FitResult.CargoInTheWay => "Your cargo needs that space. Sell or deliver some first", _ => ""
        };
        public static string Explain(EquipmentTier t) => t switch
        {
            EquipmentTier.Standard => "Yard stock, spare parts everywhere", EquipmentTier.Enhanced => "Yard stock, reworked by a good engineer", EquipmentTier.Advanced => "New industrial design, sold at a few ports", EquipmentTier.Prototype => "Never went into production. Found, not bought",
            EquipmentTier.Legacy => "Built before the Collapse, by people nobody can ask", _ => "Works, and no one can say why"
        };
    }
}
