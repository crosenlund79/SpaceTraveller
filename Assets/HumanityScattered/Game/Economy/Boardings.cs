using System;
using System.Collections.Generic;
using System.Linq;
using HumanityScattered.Data;
using Random = Unity.Mathematics.Random;

namespace HumanityScattered.Economy
{
    /// <summary>Equipment taken out of another ship and not yet unloaded. It fills the hold until the next port.</summary>
    [Serializable] public sealed class AboardItem { public string module; public string[] components = new string[0]; /* the contract it belongs to; empty: the player's own */ public string contract = ""; public int units = 1; }
    /// <summary>What the player has already done inside a ship, so nothing can be taken twice. key: the contract, or the wreck she became.</summary>
    [Serializable] public sealed class BoardRecord { public string key; public bool taken, records; public int cut; }

    /// <summary>The bookkeeping of boarding: what lies in the cradle of a ship, and what becomes of recovered equipment.</summary>
    public static class Boardings
    {
        /// <summary>Units of hold a module fills while it is carried as loot.</summary>
        public static int Units(ModuleDefinition m) => m.size == MountSize.Small ? 1 : m.size == MountSize.Medium ? 3 : 6;
        /// <summary>Paid by the wardens for the papers of a pirate nobody had asked about.</summary>
        public const long Papers = 450;

        public static BoardRecord Record(SaveData s, string key) { var r = s.boarded.Find(x => x.key == key); if (r == null) s.boarded.Add(r = new BoardRecord { key = key }); return r; }

        static uint Seed(string text) { uint h = 2166136261; foreach (char c in text) h = (h ^ c) * 16777619; return h | 1; }
        /// <summary>Equipment nobody sells: the reason to go inside.</summary>
        public static ModuleDefinition[] Rare(GameAssets a, EquipmentTier tier) => a.modules.Where(m => m && m.tier == tier && !m.forSale && m.price > 0).OrderBy(m => m.id, StringComparer.Ordinal).ToArray();

        /// <summary>What is in the cradle of a ship. Follows from the key alone, so loading a game never changes it.</summary>
        public static ModuleDefinition Prize(GameAssets a, string key, bool abandoned)
        {
            var r = new Random(Seed("cradle " + key)); r.NextUInt(); var legacy = Rare(a, EquipmentTier.Legacy); var proto = Rare(a, EquipmentTier.Prototype); var pool = legacy.Length > 0 && r.NextFloat() < (abandoned ? 0.5f : 0.25f) ? legacy : proto; return pool.Length == 0 ? null : pool[r.NextInt(pool.Length)];
        }

        public static bool CanStow(SaveData s, ModuleDefinition m, int capacity) => s.CargoUnits + Units(m) <= capacity;
        /// <summary>Puts recovered equipment into the hold, once per ship.</summary>
        public static bool Stow(SaveData s, BoardRecord r, ModuleDefinition m, string contract, int capacity)
        {
            if (r.taken || !CanStow(s, m, capacity)) return false; r.taken = true; s.aboard.Add(new AboardItem { module = m.id, components = Equipment.Components(m), contract = contract ?? "", units = Units(m) }); return true;
        }

        /// <summary>In port: the player's own finds go into the equipment store. Returns them.</summary>
        public static List<AboardItem> Unload(SaveData s) { var own = s.aboard.Where(i => string.IsNullOrEmpty(i.contract)).ToList(); foreach (var i in own) { s.aboard.Remove(i); s.stores.Add(new StoredModule { module = i.module, components = i.components }); } return own; }

        /// <summary>Is this contract ready to be handed in at a port?</summary>
        public static bool Ready(SaveData s, Contract c, string site) => c.Open && c.Boarding && c.kind != ContractKind.Sabotage && c.step > 0 && c.origin == site && (c.kind == ContractKind.Intelligence || s.aboard.Exists(i => i.contract == c.id));
        /// <summary>Hands in what the client wanted. Pays once.</summary>
        public static bool HandIn(SaveData s, GameAssets a, Contract c, string site) { if (!Ready(s, c, site) || !Contracts.Complete(s, a, c, "Delivered")) return false; s.aboard.RemoveAll(i => i.contract == c.id); s.boarded.RemoveAll(r => r.key == c.id); return true; }

        /// <summary>The ship was shot down: what was aboard is lost. Contracts are not: the client knows where another one is, so they start again.</summary>
        public static void Lost(SaveData s) { s.aboard.Clear(); foreach (var c in Contracts.Open(s)) if (c.Boarding && c.step > 0) { c.step = 0; s.boarded.RemoveAll(r => r.key == c.id); } }

        /// <summary>After loading, and whenever a contract has been closed.</summary>
        public static void Repair(SaveData s)
        {
            s.aboard = s.aboard ?? new List<AboardItem>(); s.boarded = s.boarded ?? new List<BoardRecord>(); s.aboard.RemoveAll(i => i == null || string.IsNullOrEmpty(i.module)); foreach (var i in s.aboard) { i.contract = i.contract ?? ""; i.components = i.components ?? new string[0]; i.units = Math.Max(1, i.units); }
            s.aboard.RemoveAll(i => i.contract != "" && Contracts.Find(s, i.contract)?.Open != true); var seen = new HashSet<string>(); s.boarded.RemoveAll(r => r == null || string.IsNullOrEmpty(r.key) || !seen.Add(r.key) || Contracts.Find(s, r.key)?.Open != true && !s.hulks.Exists(h => h.id == r.key) && !r.key.StartsWith(Discoveries.Place));
            foreach (var c in Contracts.Open(s)) { if (c.step < 0) c.step = 0; if (c.step > 0 && (c.kind == ContractKind.Retrieval || c.kind == ContractKind.Recovery) && !s.aboard.Exists(i => i.contract == c.id)) { c.step = 0; s.boarded.RemoveAll(r => r.key == c.id); } }
        }
    }
}
