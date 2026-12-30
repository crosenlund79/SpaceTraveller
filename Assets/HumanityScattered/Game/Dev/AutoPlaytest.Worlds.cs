using System.Collections;
using System.Linq;
using HumanityScattered.Data;
using HumanityScattered.Economy;
using HumanityScattered.Models;
using HumanityScattered.Player;
using HumanityScattered.Ships;
using HumanityScattered.Space;
using Unity.Mathematics;
using UnityEngine;

namespace HumanityScattered.Dev
{
    /// <summary>
    /// The scattered worlds. One contract and one cargo are carried from Sol to another star through the same input as a person's, with
    /// a landing on Mars before and a return to a visited system after. Every other system is entered once by a fold, and every new port is docked at
    /// from its own hold point. That all 110 ways exist is a matter of rules, and is tested there.
    /// </summary>
    public sealed partial class AutoPlaytest
    {
        IEnumerator Worlds()
        {
            if (stage == 1) { yield return AfterWorlds(); yield break; }
            next.any = true; yield return Wait(1.5f); g.save.lastDock = "kessler7"; g.traffic.Raids = false; g.ReturnToDock(); yield return Wait(1.5f); g.DevCredits(20000); if (Part("map")) yield return StarMap(); if (Part("trade")) yield return Abroad();
            foreach (var y in g.assets.systems) if (y != g.assets.system && Part(y.id)) yield return EnterOnce(y);
            if (g.system == g.assets.system && !g.Docked) g.ReturnToDock(); g.Save(); conflict = JsonUtility.ToJson(g.save); stage = 1; reloading = true; Application.logMessageReceived -= OnLog; g.Reload();
        }

        IEnumerator AfterWorlds()
        {
            var was = JsonUtility.FromJson<SaveData>(conflict); var lost = Differs(was, g.save); Check("The game goes on in the system where it was saved", g.system.id == was.system && lost == null && was.visited.SequenceEqual(g.save.visited) && was.lanes == g.save.lanes, $"{g.system.displayName}, {(g.Docked ? "docked at " + g.station.site.displayName : "in space")}, {Books}, lost: {lost ?? "nothing"}");
            next.any = true; yield return Wait(1.5f); g.SitDown(); yield return Wait(1.3f); if (g.Docked) yield return Depart(); yield return Throttle(0.4f); yield return Fly(2); Check("And flies on", g.ship.Speed > 15, $"{g.ship.Speed:0} m/s");
        }

        // ------------------------------------------------------------------ the map
        IEnumerator StarMap()
        {
            next.map = true; yield return Wait(0.4f); if (!g.menus.StarsOpen) g.menus.ShowStars(true); yield return Wait(0.2f); Check("The star map opens", g.menus.MapOpen && g.menus.StarsOpen, ""); int plotted = 0; foreach (var y in g.assets.systems) { g.menus.PickStar(y.id); yield return Shot("worlds-map-" + y.id); if (y == g.system) continue; g.menus.Plot(y); if (g.course == y) plotted++; if (!g.menus.MapOpen) { g.menus.ShowMap(true, true); yield return null; } }
            Check("A course can be set to every other star", plotted == g.assets.systems.Length - 1, plotted + " courses"); if (g.menus.MapOpen) g.ToggleMap(); yield return Wait(0.3f); if (!g.Seated) { g.SitDown(); yield return Wait(1.3f); }
            next.fold = true; yield return Wait(0.5f); Check("Nobody folds from a pad", !g.fold.Busy && g.FoldBlock() == "UNDOCK FIRST", g.hud.LastMessage); yield return Depart(); next.fold = true; yield return Wait(0.5f); Check("Nor beside a station", !g.fold.Busy && (g.FoldBlock() ?? "").StartsWith("TOO CLOSE"), g.hud.LastMessage); g.ReturnToDock(); yield return Wait(1);
        }

        // ------------------------------------------------------------------ the long way: contract and cargo between two stars
        IEnumerator Abroad()
        {
            var sol = g.assets.FindSystem("sol"); yield return Leap(sol); Arrived(sol); if (g.system != sol) yield break; yield return Shot("worlds-sol-arrival"); yield return DockAt(g.assets.Site("breakers")); Check("Docks at the port above the belt of Sol", g.Docked && g.station.site.id == "breakers", Books); if (!g.Docked) yield break; yield return GoAshore(); yield return Shot("worlds-breakers-hall");
            // A freight contract to another star, and beside it a cargo of our own that pays there. The board is read as a pilot reads it.
            var here = g.station.site; var pick = Contracts.Offers(g.save, g.assets, here, ContractKind.Freight).Where(c => g.assets.SystemOf(c.destination) != sol && c.units <= g.ship.Capacity - 4).Select(c => { var to = g.assets.Site(c.destination); var m = g.markets.At(to.id); var best = here.market.Select((e, i) => (id: e.commodity.id, gain: m.Find(e.commodity.id) < 0 ? -1.0 : m.Bid(m.Find(e.commodity.id)) - Here.Ask(i))).OrderByDescending(x => x.gain).First(); return (c, best.id, best.gain); }).OrderByDescending(x => x.gain).FirstOrDefault(); Check("The board has work for another star", pick.c != null, pick.c == null ? "" : $"{pick.c.units} {pick.c.commodity} to {pick.c.destination} for {pick.c.reward}, and {pick.id} pays {pick.gain:0} more a unit there"); if (pick.c == null) yield break; string contract = pick.c.id;
            yield return Visit(ServiceKind.Freight); g.menus.Pick(contract); yield return Wait(0.2f); yield return Shot("worlds-freight-board"); var signed = g.menus.Sign(); yield return Leave(); yield return Visit(ServiceKind.Commodities); long paid = pick.gain > 0 ? -Deal(pick.id, true, 6) : 0; int own = g.save.cargo.Where(l => l.Own && l.id == pick.id).Sum(l => l.units); yield return Shot("worlds-breakers-market"); yield return Leave(); yield return Visit(ServiceKind.Administration); yield return Shot("worlds-administration"); yield return Leave(); var c1 = Contracts.Find(g.save, contract); Check("Contract and cargo are aboard", signed == ContractResult.Ok && c1 != null && c1.Open && own > 0 && paid > 0, $"{signed}; {own} {pick.id} for {paid}; {Books}"); yield return GoAboard(); yield return Depart();
            // Down to Mars on the way out: long travel within the system and a guided landing in thin air.
            yield return DockAt(g.assets.Site("hellas")); Check("Lands on Mars", g.Docked && g.station.site.id == "hellas" && g.world.surface.Height < 40 && g.world.surface.profile == g.station.site.environment, $"{g.world.surface.profile?.displayName}, star {Mathf.Asin(g.world.surface.SunUp) * Mathf.Rad2Deg:0} deg up; {Books}"); yield return Shot("worlds-mars-landed"); yield return GoAshore(); yield return Shot("worlds-mars-hall"); yield return GoAboard(); yield return Depart();
            // The fold, and the hand-over at the other end.
            var goal = g.assets.SystemOf(c1.destination); double left = g.save.clock, expected = sol.FoldHoursTo(goal); long before = g.save.credits; yield return Leap(goal); Arrived(goal); if (g.system != goal) yield break; Check("The journey takes the hours the map promised", math.abs(g.save.clock - left - expected) < 1.5, $"{expected:0.0} promised, {g.save.clock - left:0.0} passed"); yield return DockAt(g.assets.Site(c1.destination)); Check("Reaches the customer in time", g.Docked && g.station.site.id == c1.destination && c1.Open, $"{g.station.site.displayName}, {c1.deadline - g.save.clock:0.0} h left; {Books}"); if (!g.Docked) yield break; yield return GoAshore(); yield return Visit(ServiceKind.Freight); g.menus.Pick(contract); yield return Wait(0.2f); var done = g.menus.HandOver(); Check("The contract is paid at the other star", done == ContractResult.Ok && g.save.credits == before + c1.reward, $"{done}, {c1.reward}; {Books}"); yield return Leave(); yield return Visit(ServiceKind.Commodities); long sold = Deal(pick.id, false); Check("And the cargo sells with a profit", sold > paid, $"{own} {pick.id}: {paid} to {sold}"); yield return Leave(); yield return GoAboard(); yield return Depart();
            // Back to where we were: the port knows us, and the market is where time has taken it, not where it began.
            int i1 = g.markets.At("breakers").Find(pick.id); yield return Leap(sol); Check("Back in the first system", g.system == sol && StationAccess.Visited(g.save, "breakers") && StationAccess.Visited(g.save, "hellas"), Books); g.save.lastDock = "breakers"; g.ReturnToDock(); yield return Wait(1.5f); if (!g.Seated) { g.SitDown(); yield return Wait(1.3f); } next.wheel = true; yield return Wait(0.6f); yield return WaitFor(() => g.hud.FadeLevel < 0.05f, 6); Check("A known port is entered the short way", g.InStation, $"{g.walker.InHall}"); var fresh = new Market(g.station.site, new MarketState { site = "breakers" }, g.save.clock); Check("Its market has moved on without us", g.markets.At("breakers").Stock(i1) != fresh.Stock(i1) && math.abs(g.save.markets.Find(m => m.site == "breakers").clock - g.save.clock) < 1, $"{pick.id}: {g.markets.At("breakers").Stock(i1):0.0} in store, {fresh.Stock(i1):0.0} at the beginning");
        }

        void Arrived(StarSystemDefinition y) => Check($"{y.displayName}: arrives by a fold", g.system == y && g.world.stations.Count == y.sites.Length && g.target != null && g.target.station && g.target.Site == y.arrivalSite && g.FoldBlock() == null && !g.world.stations.Any(s => math.distance(s.position, g.ship.WorldPosition) < 5000), $"{Format(g.DistanceTo(g.target))} from {g.target?.name}, {g.world.stations.Count} ports, {g.targets.Count} places");

        // ------------------------------------------------------------------ every system once
        IEnumerator EnterOnce(StarSystemDefinition y)
        {
            if (g.system != y) { yield return Leap(y); Arrived(y); if (g.system != y) yield break; } yield return Wait(1); yield return Shot($"worlds-{y.id}-1-arrival"); next.map = true; yield return Wait(0.4f); if (g.menus.StarsOpen) g.menus.ShowStars(false); yield return Shot($"worlds-{y.id}-2-map"); g.ToggleMap(); yield return Wait(0.2f); if (!GameClock.Simulated) yield return Globes(y); if (y.id == "gliese687") yield break; // its port is flown to in other playtests
            foreach (var d in y.sites) yield return PortOnce(d);
        }

        /// <summary>From the hold point to the pad, into the hall, to every counter, and out again.</summary>
        IEnumerator PortOnce(SettlementDefinition d)
        {
            var st = g.world.Find(d.id); if (!g.Seated) { g.SitDown(); yield return Wait(1.3f); } if (g.Docked) yield return Depart(); st.Tick(0, 0); var hold = st.HoldPose; double3 high = st.OnSurface ? (double3)(float3)(st.Up * 26000) : 0; g.ship.Teleport(WorldSpace.ToWorld(hold.position) + high, hold.rotation); g.SetTarget(g.world.TargetOf(st)); yield return Wait(0.5f); float hull = g.fighter.Body.HullShare; next.dock = true; yield return Wait(0.5f); yield return Shot($"worlds-{d.id}-0-approach"); if (g.docking.State == DockState.Guided) yield return FlyIn2(); yield return WaitFor(() => g.docking.State == DockState.Docked && g.station.gangwayExtend >= 1, 100);
            bool docked = g.Docked && g.station == st && g.fighter.Body.HullShare >= hull - 0.001f; if (!docked) { Check($"{d.displayName}: the way in is free", false, $"{g.docking.State}, hull {g.fighter.Body.HullShare * 100:0}%, {g.hud.LastMessage}"); g.save.lastDock = d.id; g.ReturnToDock(); yield return Wait(1); } yield return GoAshore(); int open = 0; foreach (var desk in st.hall.desks) { g.menus.OpenService(desk); yield return null; yield return null; if (g.menus.OpenServiceKind == desk.bay.service && StationAccess.Open(d, desk.bay.service)) open++; yield return Shot($"worlds-{d.id}-9-{desk.bay.service}"); g.menus.CloseService(); yield return null; }
            if (st.OnSurface && d.environment.sky.density > 0.02f) { string w = d.environment.ambience; Check($"{d.displayName}: the weather can be heard inside", Level(w) > 0.1f, $"{w} at {Level(w):0.00}"); }
            Check($"{d.displayName}: docks, and every counter answers", docked && g.InStation && open == st.hall.desks.Count && StationAccess.Visited(g.save, d.id), $"{open} of {st.hall.desks.Count} counters, {(st.OnSurface ? $"{g.world.surface.profile.displayName}, star {Mathf.Asin(g.world.surface.SunUp) * Mathf.Rad2Deg:0} deg up" : "in orbit")}, hall position {g.walker.InHall}"); if (!GameClock.Simulated) yield return Pictures(st); yield return GoAboard(); yield return Depart(); Check($"{d.displayName}: the way out is free", g.docking.State == DockState.None && g.fighter.Body.HullShare >= hull - 0.001f, $"{g.docking.State}, hull {g.fighter.Body.HullShare * 100:0}%");
        }
        IEnumerator FlyIn2() { float end = Time.time + 60; while (Time.time < end && g.docking.State == DockState.Guided) { Vector3 to = g.station.HoldPose.position - g.ship.transform.position; float a = Aim(to.magnitude > 3 ? to : g.station.HoldPose.rotation * Vector3.forward), want = a > 20 ? 0 : Mathf.Clamp(to.magnitude / 260, 0.08f, 1); next.throttle = Mathf.Abs(g.ship.throttle - want) < 0.03f ? 0 : Mathf.Sign(want - g.ship.throttle); yield return null; } next.throttle = 0; }

        // ------------------------------------------------------------------ pictures, for looking at
        IEnumerator Free(string n, System.Func<Vector3> p, System.Func<Vector3> at, float fov, System.Func<Vector3> up = null) { g.hud.Visible = false; g.rig.placed = () => (p(), Quaternion.LookRotation(at() - p(), up == null ? Vector3.up : up()), fov); yield return Wait(0.6f); yield return Shot(n); g.rig.placed = null; g.hud.Visible = true; yield return null; }
        IEnumerator Pictures(Station st)
        {
            Vector3 pad = StationModels.PadCenter; Vector3 Up() => st.Up; string n = "worlds-" + st.site.id; Vector3 H(float x, float y, float z) => st.hall.transform.TransformPoint(new Vector3(x, y, z)); float end = st.hall.Length;
            yield return Free(n + "-1-outside", () => st.Point(new Vector3(-120, 50, 190)), () => st.Point(new Vector3(0, -6, 20)), 48, Up); yield return Free(n + "-2-far-side", () => st.Point(new Vector3(150, 45, -130)), () => st.Point(new Vector3(0, -4, 0)), 50, Up); yield return Free(n + "-3-pad", () => st.Point(pad + new Vector3(-7, 5, 17)), () => st.Point(pad + new Vector3(2, 1.5f, -1)), 60, Up); yield return Free(n + "-4-hall", () => H(0.3f, 1.65f, 7), () => H(0, 1.5f, end), 70, Up); yield return Free(n + "-5-hall-back", () => H(-0.4f, 1.65f, end - 1), () => H(0, 1.5f, 0), 70, Up);
            foreach (var (list, side) in new[] { (st.site.left, -1), (st.site.right, 1) }) for (int i = 0; i < list.Length; i++) if (list[i].kind == BayKind.Window) { float z = ConcourseKit.BayCentre(i); yield return Free($"{n}-6-window{side}", () => H(1.3f * side, 1.6f, z), () => H(8 * side, 1.4f, z), 68, Up); break; }
        }
        IEnumerator Globes(StarSystemDefinition y)
        {
            if (!g.Seated) { g.SitDown(); yield return Wait(1.3f); } var mode = g.rig.mode; foreach (var t in g.targets.Where(t => t.body != null).ToArray()) { bool star = t.body.kind == BodyKind.Star; double3 sun = math.normalize(-t.position + new double3(0.001, 0, 0)), off = star ? math.normalize(new double3(1, 0.25, 0.3)) * t.radius * 4.2 : math.normalize(sun + new double3(-sun.z, 0.35, sun.x) * 1.1) * t.radius * 2.9; g.ship.Teleport(t.position + off, Quaternion.LookRotation((Vector3)(float3)(-off))); g.SetTarget(t); g.rig.mode = star ? ViewMode.Cockpit : ViewMode.Chase; g.rig.SnapChase(); yield return Wait(1.5f); yield return Shot($"worlds-{y.id}-3-{t.body.id}"); } g.rig.mode = mode;
        }
    }
}
