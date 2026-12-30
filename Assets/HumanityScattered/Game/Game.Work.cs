using System.Collections.Generic;
using System.Linq;
using HumanityScattered.Data;
using HumanityScattered.Economy;
using HumanityScattered.Ships;
using HumanityScattered.Space;
using HumanityScattered.UI;
using Unity.Mathematics;
using UnityEngine;

namespace HumanityScattered
{
    /// <summary>What to do next for a contract: one line, and where it leads.</summary>
    public struct WorkStep { public string key, text, detail; public NavTarget target; public StarSystemDefinition system; }

    /// <summary>Earning a living: contracts and their guidance, equipment, wrecks, and the developer options.</summary>
    public sealed partial class Game
    {
        [System.NonSerialized] public ShipTools tools; float nextWork; string stepKey = ""; readonly HashSet<string> warned = new HashSet<string>();
        public Contract Tracked => Contracts.Tracked(save);

        /// <summary>Cargo has come aboard in flight: hold and mass follow. Saving is left to the caller.</summary>
        public void Stowed() => ShowCargo();
        /// <summary>Throws own goods out of the lock. They are lost.</summary>
        public void Jettison(string id, int units) { if (Docked || units <= 0 || units > save.Units(id)) return; long cost = save.Take(id, units); save.earned -= cost; save.fromTrade -= cost; fx.Chips(ship.transform.position - ship.transform.up * 2, -ship.transform.up, 6, 0.4f); ShowCargo(); audioDirector.CargoMoved(); hud.Message($"{units} {assets.Commodity(id).displayName.ToUpperInvariant()} JETTISONED"); stepKey = ""; Save(); }
        /// <summary>The list of targets has changed.</summary>
        public void NewTargets() { hud.NewSystem(); menus.NewSystem(); }

        void StoreRocks() { if (!world || !field) return; foreach (var id in field.touched) save.SetTaken(Minerals.Key(id), field.Taken(id)); field.touched.Clear(); }

        void TickWork()
        {
            if (Time.time < nextWork || !worldReady || busy) return; nextWork = Time.time + 0.5f;
            var late = Contracts.Expire(save, assets); if (late != null) { foreach (var c in late) { Companion("contract_failed", $"DEADLINE MISSED: {Describe(c).ToUpperInvariant()}" + (c.kind == ContractKind.Freight ? ". THE SHIPPER HAS TAKEN THE CARGO BACK" : ""), 8); audioDirector.Play("warn.caution"); } ShowCargo(); Save(); }
            foreach (var c in Contracts.Open(save)) if (c.deadline > 0 && c.TimeLeft(save.clock) < 2 && warned.Add(c.id)) { Companion("contract_due", $"TWO HOURS LEFT: {Describe(c).ToUpperInvariant()}", 7); audioDirector.Play("warn.caution"); }
            foreach (var w in world.wrecks) if (!w.Shown) Salvage.Restock(save, w.def);
            var t = Tracked; if (t == null) { stepKey = ""; return; } var s = Step(t); string key = t.id + s.key; if (key == stepKey) return; bool first = stepKey == ""; stepKey = key; if (fold.InTunnel || fold.Busy) { stepKey = first ? "" : key; return; }
            Head(s); if (!hud.Busy) Companion("contract_step", s.text, 6);
        }

        /// <summary>Points the navigation computer where a step leads.</summary>
        void Head(in WorkStep s) { if (s.system != null) course = s.system; else if (course != null && s.target != null) course = null; if (s.target != null && target != s.target) SetTarget(s.target); }

        /// <summary>"12 Ore to Anvil Landing"</summary>
        public string Describe(Contract c) => c.Security ? Combat.Missions.Describe(c, assets) : $"{c.units} {assets.Commodity(c.commodity).displayName} {(c.kind == ContractKind.Freight ? "to" : "for")} {assets.Site(c.destination).displayName}";
        static string Sources(string mineral) => mineral switch { "ore" => "stony rocks", "nickel_iron" => "metallic and stony-iron rocks", "water" => "icy rocks", "rare_earths" => "carbonaceous rocks, at the seams", _ => "metallic rocks, at the seams" };

        /// <summary>The next step of a contract from where the ship is now.</summary>
        public WorkStep Step(Contract c)
        {
            if (c.Security) return missions.Step(c);
            var to = assets.Site(c.destination); var sys = assets.SystemOf(c.destination); var good = assets.Commodity(c.commodity); string name = good.displayName.ToUpperInvariant(); int have = c.kind == ContractKind.Mining ? save.Mined(c.commodity) : c.units;
            if (have < c.Left)
            {
                string mine = $"MINE {c.Left - have} MORE {name}"; if (!system.HasBelt) { var belt = assets.systems.Where(x => x.HasBelt).OrderBy(x => x.LightYearsTo(system)).First(); return new WorkStep { key = "belt", text = $"FOLD TO {belt.displayName.ToUpperInvariant()} TO MINE", detail = mine, system = belt }; }
                if (!tools.Has(Tool.Mining)) return new WorkStep { key = "laser", text = "FIT A MINING LASER", detail = "Mining offices and engineers sell them" }; double3 at = ship.WorldPosition; bool there = !Docked && field.InBelt(at) > 0.35f; NavTarget go = there ? null : targets.Where(t => t.body == null && !t.station && !t.wreck && !t.Passing).OrderBy(t => math.distance(t.position, at)).FirstOrDefault();
                return new WorkStep { key = there ? "mine" : "field", text = there ? mine : $"FLY TO THE BELT: {go?.name.ToUpperInvariant()}", detail = "Found in " + Sources(c.commodity) + ". [R] surveys and scans", target = go };
            }
            string office = c.kind == ContractKind.Freight ? "FREIGHT OFFICE" : "MINING OFFICE"; if (sys != system) return new WorkStep { key = "fold", text = $"FOLD TO {sys.displayName.ToUpperInvariant()}", detail = $"Then dock at {to.displayName}", system = sys };
            var st = world.Find(to.id); if (Docked && station == st) return new WorkStep { key = "hand", text = $"HAND OVER AT THE {office}", detail = $"{Mathf.Min(have, c.Left)} {good.displayName}", target = world.TargetOf(st) };
            return new WorkStep { key = "dock", text = $"DOCK AT {to.displayName.ToUpperInvariant()}", detail = $"Hand over at the {office.ToLowerInvariant()}", target = world.TargetOf(st) };
        }

        // ------------------------------------------------------------------ contracts
        public ContractResult Accept(Contract c)
        {
            var r = Contracts.Accept(save, c, ship.Capacity); if (r != ContractResult.Ok) return r; if (c.kind == ContractKind.Freight) audioDirector.CargoMoved(); ShowCargo(); stepKey = ""; nextWork = 0; Save(); Speak("contract_new"); return r;
        }
        public ContractResult Deliver(Contract c)
        {
            var r = Contracts.Deliver(save, c, Docked ? station.site.id : ""); if (r != ContractResult.Ok) return r; audioDirector.CargoMoved(); ShowCargo(); stepKey = ""; nextWork = 0; Save(); if (c.state == ContractState.Completed) Companion("contract_paid", $"CONTRACT COMPLETE. {c.reward:#,0} CREDITS", 6); return r;
        }
        public void Abandon(Contract c) { Contracts.Fail(save, c, "Given up", assets); ShowCargo(); stepKey = ""; nextWork = 0; Save(); }
        public void Track(Contract c, bool on = true) { c = Contracts.Find(save, c.id) ?? c; save.tracked = on && c.Open ? c.id : ""; stepKey = ""; nextWork = 0; if (on && c.Open) { var s = Step(c); Head(s); stepKey = c.id + s.key; hud.Message("TRACKING: " + Describe(c).ToUpperInvariant()); } }
        void NextContract() { var open = Contracts.Open(save).ToList(); if (open.Count == 0) { hud.Message("NO OPEN CONTRACTS. FREIGHT, MINING AND MERCENARY OFFICES HAVE WORK"); audioDirector.Play("ui.deny"); return; } audioDirector.Play("ui.move"); Track(open[(open.FindIndex(c => c.id == save.tracked) + 1) % open.Count]); }
        /// <summary>Open contracts that lead to a place, for the chart.</summary>
        public int WorkAt(string site) => Contracts.Open(save).Count(c => !c.Security && c.destination == site);
        /// <summary>Hours to the nearest deadline.</summary>
        public double NextDeadline { get { double h = double.PositiveInfinity; foreach (var c in Contracts.Open(save)) h = System.Math.Min(h, c.TimeLeft(save.clock)); return h; } }

        // ------------------------------------------------------------------ equipment
        public bool OnShelf(ModuleDefinition m) => Docked && System.Array.IndexOf(station.site.equipment, m) >= 0;
        FitResult Fitted(FitResult r, string sound, ModuleDefinition m = null)
        {
            if (r != FitResult.Ok) { audioDirector.Play("ui.deny"); return r; } ship.hardware.Match(save.Ship(ship.def.id).hardware, assets); tools.Refit(); ShowCargo(); audioDirector.Play(sound); stepKey = ""; Save(); if (m && m.tier == EquipmentTier.Anomaly) Speak("anomaly_fitted"); return r;
        }
        public FitResult BuyModule(ModuleDefinition m) => Fitted(Equipment.Buy(save, m, OnShelf(m)), "ui.trade");
        public FitResult SellModule(ModuleDefinition m) => Docked ? Fitted(Equipment.Sell(save, m), "ui.trade") : FitResult.NotStored;
        public FitResult InstallModule(string mount, ModuleDefinition m) => Fitted(Equipment.Install(save, ship.def, assets, mount, m), "hand.module.lock", m);
        public FitResult RemoveModule(string mount) => Fitted(Equipment.Remove(save, ship.def, assets, mount), "hand.module.release");
        public FitResult BuyAndInstall(string mount, ModuleDefinition m) => Fitted(Equipment.BuyAndInstall(save, ship.def, assets, mount, m, OnShelf(m)), "hand.module.lock");

        // ------------------------------------------------------------------ wrecks
        /// <summary>Price of a chart of one unknown wreck at a mining office.</summary>
        public const int DriftChart = 650;
        public Wreck Uncharted => world.wrecks.Find(w => !w.Known && w.def.discovery == DiscoveryKind.None);
        public bool BuyDriftChart() { var w = Uncharted; if (!w || save.credits < DriftChart) { audioDirector.Play("ui.deny"); return false; } save.credits -= DriftChart; Reveal(w); audioDirector.Play("ui.trade"); Save(); return true; }
        void Reveal(Wreck w) { Salvage.Discover(save, w.def); world.Chart(w); NewTargets(); }

        // ------------------------------------------------------------------ developer options (F6). Not part of normal play: using one marks the saved game.
        public bool Developer => save.developer;
        bool Cheat(string what) { save.developer = true; hud.Message("DEVELOPER: " + what); audioDirector.Play("ui.ok"); Save(); return true; }
        public void DevEnable() { if (!save.developer) Cheat("OPTIONS ENABLED, THIS GAME IS MARKED"); }
        public void DevCredits(long n) { save.credits += n; Cheat($"{n:#,0} CREDITS ADDED"); }
        public void DevShip(string id) { var r = Ownership.Acquire(save, id, 0); Cheat(r == OwnershipResult.Ok ? assets.Ship(id).displayName.ToUpperInvariant() + " GRANTED" : "ALREADY OWNED"); }
        public void DevModule(ModuleDefinition m) { Equipment.Store(save, m); Cheat(m.displayName.ToUpperInvariant() + " PUT IN YOUR STORE"); }
        public void DevReveal() { foreach (var w in world.wrecks) if (!w.Known) { Salvage.Discover(save, w.def); world.Chart(w); } NewTargets(); Cheat("ALL WRECKS OF THIS SYSTEM ON THE CHART"); }
        public void DevRestock() { foreach (var w in save.wrecks) { w.cycle++; w.taken.Clear(); w.scanned = false; } field.Restore(); field.touched.Clear(); save.rocks.Clear(); field.Prime(ship.WorldPosition); Cheat("ROCKS AND WRECKS RENEWED"); }
        /// <summary>Puts what the tracked contract still needs into the hold.</summary>
        public void DevGoods() { var c = Tracked; if (c == null || c.kind != ContractKind.Mining) { Cheat("TRACK A MINING CONTRACT FIRST"); return; } int n = Mathf.Min(c.Left - save.Mined(c.commodity), ship.Capacity - save.CargoUnits); if (n > 0) save.Add(c.commodity, n, 0, n); ShowCargo(); Cheat($"{Mathf.Max(0, n)} UNITS ADDED"); }
        /// <summary>Lets the tracked contract's deadline pass now.</summary>
        public void DevExpire() { var c = Tracked; if (c == null) { Cheat("TRACK A CONTRACT FIRST"); return; } c.deadline = save.clock - 0.01; nextWork = 0; Cheat("DEADLINE PASSED"); }
        public void DevBoards() { Pass(Contracts.BoardHours); Cheat("EIGHT HOURS LATER: NEW CONTRACT BOARDS"); }
    }
}
