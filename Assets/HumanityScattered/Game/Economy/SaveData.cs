using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace HumanityScattered.Economy
{
    /// <summary>Units of one commodity. Goods under contract are a lot of their own that no market will touch.</summary>
    [Serializable]
    public sealed class CargoLot
    {
        public string id; public int units; [Tooltip("What the units cost in total, for the profit display")] public long paid;
        [Tooltip("How many of the units the player mined personally; mining contracts accept only these")] public int mined; [Tooltip("How many were recovered from wrecks")] public int salvaged;
        [Tooltip("Freight contract these units belong to; empty: the player's own goods")] public string contract = "";
        public bool Own => string.IsNullOrEmpty(contract);
    }
    [Serializable] public sealed class MountRecord { public string mount, module; public string[] components = new string[0]; }
    [Serializable] public sealed class OwnedShip { public string id; [Tooltip("Share of the hull integrity that is missing")] public float damage; public List<MountRecord> hardware = new List<MountRecord>(); }
    /// <summary>Equipment the player owns that is not fitted to a ship.</summary>
    [Serializable] public sealed class StoredModule { public string module; public string[] components = new string[0]; }
    [Serializable] public sealed class MarketState { public string site; public double clock; public List<string> ids = new List<string>(); public List<double> stock = new List<double>(); }
    [Serializable] public sealed class SkyRecord { public string site; public double hours; }
    /// <summary>What has been cut from one asteroid. Untouched rocks need no record: they follow from the belt's seed.</summary>
    [Serializable] public sealed class MinedRock { public string rock; public float taken; }
    /// <summary>What the player knows about a wreck and has taken from it.</summary>
    [Serializable] public sealed class WreckRecord { public string site; public bool scanned; public int cycle; public double emptied; public List<int> taken = new List<int>(); }

    /// <summary>What is left of a ship that was destroyed: somewhere to salvage for a while.</summary>
    [Serializable] public sealed class HulkRecord { public string id, name, system, vessel, cargo = ""; public int units, seed; public double x, y, z, expires; /* large ships: what still works, and whether the crew left her in one piece */ public string[] modules = new string[0]; public bool intact; public float ex, ey, ez; }

    /// <summary>
    /// The whole persistent state of a game. The running game works on this object directly, so what is saved is what is
    /// played. Times are game hours.
    /// </summary>
    [Serializable]
    public sealed class SaveData
    {
        public const int Version = 1; public const long StartCredits = 2500; public const int RockMemory = 800;
        public int version = Version; public double clock = 8; public long credits = StartCredits, earned; public int trades, jumps; [Tooltip("Hour at which freighters last left for other stars; 0 in saves from before M009")] public double lanes;
        public string activeShip; public List<OwnedShip> ships = new List<OwnedShip>(); public List<CargoLot> cargo = new List<CargoLot>(); public List<MarketState> markets = new List<MarketState>();
        // Place: docked at a site, or free in space
        public string system, dockedAt = ""; public double x, y, z; public float qx, qy, qz, qw = 1; public List<SkyRecord> skies = new List<SkyRecord>();
        public string target = "", lastDock = "";
        // Work, since M004. Older saves have none of this and load with empty lists.
        public List<StoredModule> stores = new List<StoredModule>(); public List<Contract> contracts = new List<Contract>(); public string tracked = "";
        public List<MinedRock> rocks = new List<MinedRock>(); public List<WreckRecord> wrecks = new List<WreckRecord>();
        public long fromTrade, fromMining, fromFreight, fromSalvage;
        // Conflict, since M005
        public List<StandingRecord> standing = new List<StandingRecord>(); public List<HulkRecord> hulks = new List<HulkRecord>(); public long fromSecurity; public int kills, losses, hulkSerial;
        // Boarding, since M007
        public List<AboardItem> aboard = new List<AboardItem>(); public List<BoardRecord> boarded = new List<BoardRecord>();
        // Discoveries and the companion, since M008. Older saves have none of this and load with empty lists.
        [Tooltip("Ports whose hall the player has walked into; from then on there is a short way")] public List<string> visited = new List<string>();
        [Tooltip("Discoveries made, by id")] public List<string> found = new List<string>(); [Tooltip("Lines the companion has spoken, newest last")] public List<string> heard = new List<string>(); [Tooltip("Hour at which the echo keel last did what it does")] public double echoUsed;
        [Tooltip("Developer options have been used in this game")] public bool developer;

        public static SaveData New(string ship, string system) { var s = new SaveData { activeShip = ship, system = system }; s.ships.Add(new OwnedShip { id = ship }); return s; }
        public OwnedShip Ship(string id) => ships.Find(s => s.id == id);
        public int CargoUnits { get { int n = 0; foreach (var c in cargo) n += c.units; foreach (var i in aboard) n += i.units; return n; } }

        // ---- the player's own goods; contract goods are never among them ----
        public CargoLot Lot(string id) => cargo.Find(c => c.id == id && c.Own);
        public int Units(string id) => Lot(id)?.units ?? 0;
        public int Mined(string id) => Lot(id)?.mined ?? 0;
        public CargoLot Add(string id, int units, long paid = 0, int mined = 0, int salvaged = 0) { var l = Lot(id); if (l == null) cargo.Add(l = new CargoLot { id = id }); l.units += units; l.paid += paid; l.mined += mined; l.salvaged += salvaged; return l; }
        /// <summary>Takes own goods out of the hold and returns what they had cost. Bought units leave before mined ones, unless mined ones are asked for.</summary>
        public long Take(string id, int units, bool minedFirst = false)
        {
            var l = Lot(id); if (l == null || units <= 0 || units > l.units) throw new InvalidOperationException("Not aboard: " + units + " " + id);
            long cost = l.paid * units / l.units; l.paid -= cost; l.units -= units; if (minedFirst) { int rest = Math.Max(0, units - l.mined); l.mined = Math.Max(0, l.mined - units); l.salvaged = Math.Max(0, Math.Min(l.salvaged, l.salvaged - rest)); }
            else { l.salvaged = Math.Max(0, Math.Min(l.salvaged, l.units - l.mined)); l.mined = Math.Min(l.mined, l.units); }
            if (l.units == 0) cargo.Remove(l); return cost;
        }

        // ---- asteroids and wrecks ----
        public float Taken(string rock) => rocks.Find(r => r.rock == rock)?.taken ?? 0;
        /// <summary>The newest record moves to the end; the oldest is forgotten when the memory is full.</summary>
        public void SetTaken(string rock, float units) { var r = rocks.Find(x => x.rock == rock); if (r != null) rocks.Remove(r); else r = new MinedRock { rock = rock }; r.taken = units; rocks.Add(r); if (rocks.Count > RockMemory) rocks.RemoveAt(0); }
        public WreckRecord Wreck(string site) => wrecks.Find(w => w.site == site);

        /// <summary>Hours of orbital motion a settlement has seen, so its sky is where it was.</summary>
        public double SkyHours(string site) { var r = skies.Find(x => x.site == site); return r == null ? 0 : r.hours; }
        public void SetSky(string site, double hours) { var r = skies.Find(x => x.site == site); if (r == null) skies.Add(r = new SkyRecord { site = site }); r.hours = hours; }

        // ---- file ----
        public static string DefaultPath => Path.Combine(Application.persistentDataPath, "save.json");

        /// <summary>Writes beside the old file first, so a crash never leaves a half-written game.</summary>
        public void Write(string path)
        {
            string temp = path + ".new"; File.WriteAllText(temp, JsonUtility.ToJson(this, true));
            if (File.Exists(path)) File.Replace(temp, path, path + ".bak"); else File.Move(temp, path);
        }

        /// <summary>The saved game, its backup if the file is damaged, or null.</summary>
        public static SaveData Read(string path)
        {
            foreach (var p in new[] { path, path + ".bak" })
            {
                if (!File.Exists(p)) continue;
                try { var s = JsonUtility.FromJson<SaveData>(File.ReadAllText(p)); if (s != null && s.Repair()) return s; Debug.LogWarning("Save file not usable: " + p); }
                catch (Exception e) { Debug.LogWarning("Save file could not be read: " + p + ": " + e.Message); }
            }
            return null;
        }

        /// <summary>Removes impossible values. Returns false when the game cannot be continued.</summary>
        public bool Repair()
        {
            if (version != Version || string.IsNullOrEmpty(system) || ships == null || cargo == null || markets == null) return false;
            var seen = new HashSet<string>(); ships.RemoveAll(s => s == null || string.IsNullOrEmpty(s.id) || !seen.Add(s.id)); if (ships.Count == 0) return false;
            if (Ship(activeShip) == null) activeShip = ships[0].id;
            credits = Math.Max(0, credits); cargo.RemoveAll(c => c == null || c.units <= 0); if (double.IsNaN(clock) || clock < 0) clock = 0; if (skies == null) skies = new List<SkyRecord>(); markets.RemoveAll(m => m == null || m.ids.Count != m.stock.Count);
            stores = stores ?? new List<StoredModule>(); contracts = contracts ?? new List<Contract>(); rocks = rocks ?? new List<MinedRock>(); wrecks = wrecks ?? new List<WreckRecord>(); tracked = tracked ?? "";
            foreach (var s in ships) s.hardware = s.hardware ?? new List<MountRecord>(); stores.RemoveAll(m => m == null || string.IsNullOrEmpty(m.module)); rocks.RemoveAll(r => r == null || string.IsNullOrEmpty(r.rock) || !(r.taken > 0));
            seen.Clear(); wrecks.RemoveAll(w => w == null || string.IsNullOrEmpty(w.site) || !seen.Add(w.site)); foreach (var w in wrecks) w.taken = w.taken ?? new List<int>(); foreach (var c in cargo) { c.contract = c.contract ?? ""; c.mined = Math.Max(0, Math.Min(c.mined, c.units)); c.salvaged = Math.Max(0, Math.Min(c.salvaged, c.units - c.mined)); }
            Standing.Repair(this); hulks = hulks ?? new List<HulkRecord>(); hulks.RemoveAll(h => h == null || string.IsNullOrEmpty(h.id) || string.IsNullOrEmpty(h.system) || h.expires < clock || double.IsNaN(h.x + h.y + h.z)); foreach (var s in ships) s.damage = float.IsNaN(s.damage) ? 0 : Math.Max(0, Math.Min(0.95f, s.damage));
            aboard = aboard ?? new List<AboardItem>(); Contracts.Repair(this); Boardings.Repair(this);
            visited = visited ?? new List<string>(); found = found ?? new List<string>(); heard = heard ?? new List<string>(); visited.RemoveAll(string.IsNullOrEmpty); found.RemoveAll(string.IsNullOrEmpty); if (double.IsNaN(echoUsed) || echoUsed > clock) echoUsed = 0;
            if (qx * qx + qy * qy + qz * qz + qw * qw < 0.5f) { qx = qy = qz = 0; qw = 1; }
            return !(double.IsNaN(x) || double.IsNaN(y) || double.IsNaN(z));
        }
    }
}
