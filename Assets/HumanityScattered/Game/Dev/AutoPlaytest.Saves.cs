using System.Collections;
using System.IO;
using System.Linq;
using HumanityScattered.Economy;
using HumanityScattered.Ships;
using UnityEngine;

namespace HumanityScattered.Dev
{
    /// <summary>-hsSaves: loads the saved games of earlier releases one after the other, compares, plays on, saves and reads again. Folder: HS_SAVES, by default Tools/saves of the project.</summary>
    public sealed partial class AutoPlaytest
    {
        static string[] oldSaves;
        static string[] OldSaves() { if (oldSaves != null) return oldSaves; var d = System.Environment.GetEnvironmentVariable("HS_SAVES"); oldSaves = !string.IsNullOrEmpty(d) && Directory.Exists(d) ? Directory.GetFiles(d, "*.json", SearchOption.AllDirectories).OrderBy(f => f).ToArray() : new string[0]; return oldSaves; }

        /// <summary>Puts a copy where the game looks for its own save. The original is never opened for writing.</summary>
        void PlaceOldSave() { var all = OldSaves(); if (stage < all.Length) { File.Copy(all[stage], Path.Combine(dir, "playtest-save.json"), true); File.Delete(Path.Combine(dir, "playtest-save.json.bak")); } }

        /// <summary>The first line of an old file that is missing in the new text, in order; null when everything is still there. New fields may stand in between.</summary>
        public static string Lost(string old, string now)
        {
            string Clean(string l) => l.Trim().TrimEnd(','); var have = now.Split('\n').Select(Clean).ToArray(); int k = 0;
            foreach (var raw in old.Split('\n')) { var l = Clean(raw); if (l.Length < 2 || l.EndsWith("[]") || l.EndsWith("[") || l.EndsWith("{")) continue; while (k < have.Length && !Same(have[k], l)) k++; if (k++ >= have.Length) return l; }
            return null;
        }

        /// <summary>Reading and writing a number of 17 digits may change the last one; that is the file format, not a loss.</summary>
        static bool Same(string a, string b)
        {
            if (a == b) return true; int i = a.LastIndexOf(": ") + 1, j = b.LastIndexOf(": ") + 1; if (a.Substring(0, i) != b.Substring(0, j)) return false; var any = System.Globalization.NumberStyles.Float; var inv = System.Globalization.CultureInfo.InvariantCulture;
            return double.TryParse(a.Substring(i), any, inv, out double x) && double.TryParse(b.Substring(j), any, inv, out double y) && System.Math.Abs(x - y) <= 1e-12 * System.Math.Max(1, System.Math.Abs(y));
        }

        IEnumerator Saves()
        {
            var all = OldSaves(); if (all.Length == 0) { Check("There are old saved games to load", false, "HS_SAVES names no folder with .json files"); yield break; }
            string name = Path.GetFileNameWithoutExtension(all[stage]), text = File.ReadAllText(all[stage]); var old = JsonUtility.FromJson<SaveData>(text); string lost = Lost(text, JsonUtility.ToJson(g.save, true));
            Check($"{name}: everything in the file is in the game", hadOld && lost == null, lost == null ? $"{old.ships.Count} ships, {old.credits} credits, {old.contracts.Count} contracts, {old.stores.Count} stored modules" : "lost: " + lost);
            Check($"{name}: same ship and place", g.system.id == old.system && g.ship.def.id == old.activeShip && (string.IsNullOrEmpty(old.dockedAt) ? !g.Docked : g.Docked && g.station.site.id == old.dockedAt), $"{g.ship.def.displayName} in {g.system.displayName}, {(g.Docked ? "docked at " + g.station.site.displayName : "in space")}");
            var fit = old.Ship(old.activeShip).hardware; Check($"{name}: same equipment", fit.All(r => (g.ship.hardware.mounts.FirstOrDefault(m => m.point.id == r.mount)?.module?.def.id ?? "") == r.module), $"{fit.Count} mounts");
            next.any = true; yield return Wait(1.5f); g.SitDown(); yield return Wait(1.3f); if (g.Docked) { next.dock = true; yield return WaitFor(() => g.docking.State == DockState.None, 40); }
            yield return Throttle(0.5f); yield return Fly(3); Check($"{name}: flies on", g.Seated && g.ship.Speed > 20, $"{g.ship.Speed:0} m/s"); g.Save(); var again = SaveData.Read(g.SavePath);
            Check($"{name}: saved and read again", again != null && again.credits >= old.credits && again.ships.Count == old.ships.Count && again.stores.Count == old.stores.Count && again.contracts.Count >= old.contracts.Count && again.wrecks.Count >= old.wrecks.Count && again.clock > old.clock, again == null ? "nothing readable" : $"clock {old.clock:0.00} to {again.clock:0.00}");
            if (stage + 1 < all.Length) { stage++; reloading = true; Application.logMessageReceived -= OnLog; g.Reload(); }
        }
        bool hadOld => File.Exists(Path.Combine(dir, "playtest-save.json"));
    }
}
