using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace HumanityScattered.Economy
{
    [Serializable] public sealed class CargoLot { public string id; public int units; [Tooltip("What the units cost in total, for the profit display")] public long paid; }
    [Serializable] public sealed class MountRecord { public string mount, module; public string[] components = new string[0]; }
    [Serializable] public sealed class OwnedShip { public string id; public List<MountRecord> hardware = new List<MountRecord>(); }
    [Serializable] public sealed class MarketState { public string site; public double clock; public List<string> ids = new List<string>(); public List<double> stock = new List<double>(); }

    [Serializable] public sealed class SkyRecord { public string site; public double hours; }

    /// <summary>
    /// The whole persistent state of a game. The running game works on this object directly, so what is saved is what is
    /// played. Times are game hours.
    /// </summary>
    [Serializable]
    public sealed class SaveData
    {
        public const int Version = 1; public const long StartCredits = 2500;
        public int version = Version; public double clock = 8; public long credits = StartCredits, earned; public int trades, jumps;
        public string activeShip; public List<OwnedShip> ships = new List<OwnedShip>(); public List<CargoLot> cargo = new List<CargoLot>(); public List<MarketState> markets = new List<MarketState>();
        // Place: docked at a site, or free in space
        public string system, dockedAt = ""; public double x, y, z; public float qx, qy, qz, qw = 1; public List<SkyRecord> skies = new List<SkyRecord>();
        public string target = "", lastDock = "";

        public static SaveData New(string ship, string system) { var s = new SaveData { activeShip = ship, system = system }; s.ships.Add(new OwnedShip { id = ship }); return s; }
        public OwnedShip Ship(string id) => ships.Find(s => s.id == id);
        public int CargoUnits { get { int n = 0; foreach (var c in cargo) n += c.units; return n; } }
        public int Units(string id) { var c = cargo.Find(x => x.id == id); return c == null ? 0 : c.units; }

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
            if (qx * qx + qy * qy + qz * qz + qw * qw < 0.5f) { qx = qy = qz = 0; qw = 1; }
            return !(double.IsNaN(x) || double.IsNaN(y) || double.IsNaN(z));
        }
    }
}
