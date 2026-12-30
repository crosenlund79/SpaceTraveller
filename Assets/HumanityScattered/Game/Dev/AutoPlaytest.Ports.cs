using System.Collections;
using System.Linq;
using HumanityScattered.Data;
using HumanityScattered.Economy;
using HumanityScattered.Player;
using HumanityScattered.Ships;
using HumanityScattered.Space;
using Unity.Mathematics;
using UnityEngine;

namespace HumanityScattered.Dev
{
    /// <summary>
    /// The M002 route, played through the same inputs as a person: freighter, landing, cells, fold, sale, return cargo,
    /// way back, and a real reload of the saved game in the middle.
    /// </summary>
    public sealed partial class AutoPlaytest
    {
        static string snapshot; static long wealth;

        // ---- building blocks ----
        IEnumerator WalkHall(float x, float z, float timeout = 12) { var p = Concourse.ToShip(new Vector3(x, 0, z), g.ship.def); yield return WalkTo(p.x, p.z, timeout); }
        IEnumerator Press(System.Action a) { a(); yield return null; yield return null; }

        /// <summary>From the seat through hatch and tunnel into the hall.</summary>
        IEnumerator GoAshore()
        {
            var d = g.ship.def; if (g.Seated) { next.interact = true; yield return Wait(1.3f); } float hx = d.hatchPosition.x, hz = d.hatchPosition.z;
            yield return WalkTo(0, d.standUpPosition.z - 1.2f); yield return WalkTo(0, hz, 10); yield return WalkTo(hx + 1.35f, hz); yield return LookAt(new Vector3(hx + 0.23f, 1.15f, hz)); yield return null; yield return WaitFor(() => g.station.gangwayExtend >= 1, 8); if (g.ship.hatchTarget < 1) next.interact = true; yield return WaitFor(() => g.ship.hatchOpen > 0.95f, 6);
            yield return WalkHall(0, 3, 14); yield return WalkHall(0, 9, 10);
        }

        IEnumerator GoAboard()
        {
            var d = g.ship.def; float hz = d.hatchPosition.z; yield return WalkHall(0, 7.5f); yield return WalkHall(0, 1.5f); yield return WalkTo(d.hatchPosition.x + 1.35f, hz, 14); yield return WalkTo(0, hz); yield return WalkTo(0, d.standUpPosition.z, 10); yield return LookAt(d.seatPosition + Vector3.up * 0.85f); yield return null; next.interact = true; yield return Wait(1.3f);
        }

        /// <summary>Walks to a counter and opens it with the use key.</summary>
        IEnumerator Visit(ServiceKind k)
        {
            var desk = g.station.hall.desks.Find(x => x.bay.service == k); if (desk == null) yield break; yield return WalkHall(0, desk.front.z, 14); yield return WalkHall(desk.front.x * 0.72f, desk.front.z); yield return LookAt(Concourse.ToShip(desk.person, g.ship.def)); yield return null; yield return null; next.interact = true; yield return Wait(0.3f);
        }

        IEnumerator Leave() { next.interact = true; yield return Wait(0.3f); if (g.menus.ServiceOpen) g.menus.CloseService(); yield return null; }

        IEnumerator FlyIn()
        {
            next.dock = true; yield return Wait(0.3f); float end = Time.time + 100;
            Vector3 Front(float m) => g.station.HoldPose.position + g.station.HoldPose.rotation * Vector3.back * m; bool Lined() { Vector3 p = Quaternion.Inverse(g.station.HoldPose.rotation) * (g.ship.transform.position - g.station.HoldPose.position); return p.z < 0 && new Vector2(p.x, p.y).magnitude < Mathf.Max(60, -p.z * 0.5f); } // the straight way may lead through the port: first to where the way in begins
            while (Time.time < end && g.docking.State == DockState.Guided && !Lined()) { Vector3 to = Front(700) - g.ship.transform.position; if (to.magnitude < 90) break; float a = Aim(to), want = a > 25 ? 0.05f : Mathf.Clamp(to.magnitude / 400, 0.12f, 1); next.throttle = Mathf.Abs(g.ship.throttle - want) < 0.03f ? 0 : Mathf.Sign(want - g.ship.throttle); yield return null; }
            while (Time.time < end && g.docking.State == DockState.Guided) { Vector3 to = g.station.HoldPose.position - g.ship.transform.position; float a = Aim(to), want = a > 20 ? 0 : Mathf.Clamp(to.magnitude / 260, 0.12f, 1); next.throttle = Mathf.Abs(g.ship.throttle - want) < 0.03f ? 0 : Mathf.Sign(want - g.ship.throttle); yield return null; }
            next.throttle = 0; yield return WaitFor(() => g.docking.State == DockState.Docked, 90);
        }

        /// <summary>Closes the last kilometres until the port answers.</summary>
        IEnumerator Close(NavTarget t) { if (g.DistanceTo(t) > 9000) yield return Travel(t); float end = Time.time + 60; while (Time.time < end && !g.docking.InRange) { float a = Aim(g.DirectionTo(t)); next.throttle = g.ship.throttle < (a > 25 ? 0.1f : 0.97f) ? 1 : 0; next.boost = a < 10; yield return null; } next.boost = false; next.throttle = 0; yield return Throttle(0); }

        IEnumerator Depart() { next.dock = true; yield return Wait(0.5f); yield return WaitFor(() => g.docking.State == DockState.None, 70); }
        IEnumerator ClearOf(float metres) { float end = Time.time + 40; yield return Throttle(1); while (Time.time < end && g.FoldBlock() != null && g.FoldBlock().StartsWith("TOO")) { next.boost = true; yield return null; } next.boost = false; yield return Throttle(0); }

        /// <summary>Straight up in cruise until the planet no longer holds the fold drive.</summary>
        IEnumerator Climb() { var b = g.targets.Where(t => t.body != null).OrderBy(t => g.DistanceTo(t) / t.radius).First(); float end = Time.time + 90; while (Time.time < end && math.distance(b.position, g.ship.WorldPosition) < b.radius * 1.45) { float a = Aim(-g.DirectionTo(b)); next.throttle = g.ship.throttle < 0.97f ? 1 : 0; if (g.ship.cruise == CruiseState.Off && a < 3 && g.ship.cruiseBlock == null && Time.frameCount % 60 == 0) next.cruise = true; yield return null; } if (g.ship.cruise != CruiseState.Off) { next.cruise = true; yield return Wait(0.3f); } yield return WaitFor(() => g.ship.cruise == CruiseState.Off, 15); yield return Throttle(0); }

        IEnumerator Fold(StarSystemDefinition to)
        {
            g.menus.Plot(to); yield return Wait(0.3f); next.fold = true; yield return Wait(0.4f); if (!g.fold.Busy) yield break; yield return Wait(3); yield return Shot("ports-plotting-" + to.id); yield return WaitFor(() => g.fold.State == FoldState.Folded && g.fold.Closed >= 1, 45); yield return Wait(1.5f); yield return Shot("ports-fold-" + to.id); yield return WaitFor(() => !g.fold.Busy, 90);
        }

        string Books => $"{g.save.credits} credits, {g.save.CargoUnits}/{g.ship.Capacity} aboard, {Concourse.Clock(g.save.clock)}";
        Market Here => g.markets.At(g.station.site.id);
        long Deal(string good, bool buy, int most = 1000) { var m = Here; int i = m.Find(good); int n = Mathf.Min(most, buy ? m.MostToBuy(g.save, g.ship.Capacity, i) : m.MostToSell(g.save, i)); long before = g.save.credits; if (n < 1) return 0; g.menus.SelectGood(good, n); var r = buy ? g.menus.Buy() : g.menus.Sell(); return r == TradeResult.Ok ? g.save.credits - before : 0; }

        // ---- the route ----
        IEnumerator Ports()
        {
            if (stage == 1) { yield return AfterReload(); yield break; }
            next.any = true; yield return Wait(1.5f); var home = g.world.stations[0]; long credits0 = g.save.credits; Check("A new game starts with one ship and money", g.save.ships.Count == 1 && credits0 == SaveData.StartCredits, Books); g.SitDown(); yield return Wait(1.2f); g.SetTarget(g.world.TargetOf(home)); yield return TurnTo(() => g.DirectionTo(g.target), 3, 8);
            int from = int.TryParse(System.Environment.GetEnvironmentVariable("HS_FROM"), out int f0) ? f0 : 0; // development shortcut: start further along the route
            if (from > 0) { g.save.lastDock = from == 1 ? "kessler7" : "anvil"; g.ReturnToDock(); yield return Wait(2); g.DevShip("drayhorse"); yield return Switch("drayhorse"); g.SitDown(); yield return Wait(1.3f); yield return Trip(from); yield break; }
            yield return FlyIn(); Check("Starter ship docks at Kessler 7", g.Docked && g.station == home, Books); yield return GoAshore(); Check("Walks through the tunnel into the concourse", g.Ashore && g.walker.InHall.z > 7, $"hall position {g.walker.InHall}"); yield return Wait(0.5f); yield return Shot("ports-01-kessler-hall");

            // Refusals first: they must change nothing
            yield return Visit(ServiceKind.Commodities); Check("Trader answers at the counter", g.menus.OpenServiceKind == ServiceKind.Commodities, g.Prompt ?? ""); yield return Shot("ports-02-market"); string Money() => $"{g.save.credits}/{g.save.CargoUnits}"; string was = Money(); var m = Here; int metals = m.Find("electronics"); g.menus.SelectGood("electronics", 11); var r1 = g.menus.Buy(); g.menus.SelectGood("ore", 17); var r2 = g.menus.Buy(); g.menus.SelectGood("ore", 5000); var r3 = g.menus.Buy(); g.menus.SelectGood("ore", 1); var r4 = g.menus.Sell(); Check("Impossible trades are refused and change nothing", r1 == TradeResult.NoCredits && r2 == TradeResult.NoSpace && r3 == TradeResult.NoStock && r4 == TradeResult.NoCargo && was == Money(), $"{r1}, {r2}, {r3}, {r4}");
            long ore = Deal("ore", true); Check("Buys ore up to a full hold", g.save.CargoUnits == g.ship.Capacity && ore < 0, Books); yield return Leave();
            yield return Visit(ServiceKind.ShipBroker); Check("Ship broker answers", g.menus.OpenServiceKind == ServiceKind.ShipBroker, ""); yield return Shot("ports-03-broker"); var a1 = g.Acquire("drayhorse"); g.DevShip("drayhorse"); var a2 = g.Acquire("drayhorse"); Check("The freighter costs money, and the developer option grants it once", a1 == OwnershipResult.NoCredits && g.Developer && a2 == OwnershipResult.AlreadyOwned && g.save.ships.Count == 2 && g.save.credits == credits0 + ore, $"{a1}, then {a2}; {Books}");
            yield return Switch("drayhorse"); Check("Changes to the freighter with all cargo", g.ship.def.id == "drayhorse" && g.save.CargoUnits == 16 && g.Docked && g.Ashore, $"{g.ship.def.displayName}, {Books}"); yield return Switch("wayfarer"); yield return Switch("drayhorse"); Check("Changing back and forth duplicates nothing", g.save.ships.Count == 2 && g.save.CargoUnits == 16 && g.save.credits == credits0 + ore && FindObjectsByType<PlayerShip>(FindObjectsSortMode.None).Length == 1, Books);
            yield return Visit(ServiceKind.Mercenary); Check("The mercenary office is open", g.menus.OpenServiceKind == ServiceKind.Mercenary, ""); yield return Shot("ports-04-mercenary-office"); yield return Leave();
            yield return GoAboard(); Check("Boards the freighter and takes the seat", g.Seated && g.ship.def.id == "drayhorse", $"{g.walker.position} {g.Prompt}"); yield return Shot("ports-05-freighter-cockpit");

            yield return Trip(0);
        }

        IEnumerator Trip(int from)
        {
            // Down to the hot world
            var anvil = g.world.Find("anvil"); long ore = -(g.save.cargo.Find(c => c.id == "ore")?.paid ?? 0); if (from < 2) {
            yield return Depart(); g.rig.mode = ViewMode.Chase; g.rig.SnapChase(); yield return Wait(1); yield return Shot("ports-06-freighter"); g.rig.mode = ViewMode.Cockpit; yield return Travel(g.world.TargetOf(anvil)); yield return Close(g.world.TargetOf(anvil)); Check("Freighter reaches the approach gate of Anvil Landing", g.docking.AtGate && g.station == anvil, $"{g.docking.ToHold / 1000:0} km above, {g.hud.LastMessage}"); yield return Shot("ports-07-gate");
            next.dock = true; yield return Wait(20); yield return Shot("ports-08-descent"); yield return Wait(14); yield return Shot("ports-09-descent-low"); yield return WaitFor(() => g.docking.State == DockState.Docked, 60); Check("Guided landing on a hot planet", g.Docked && g.station == anvil && g.world.surface.Height < 40, $"eyes {g.world.surface.Height:0.0} m above ground, star {Mathf.Asin(g.world.surface.SunUp) * Mathf.Rad2Deg:0.0} deg up"); }
            yield return Wait(4); yield return Shot("ports-10-landed"); float evening = g.world.surface.SunUp;
            yield return GoAshore(); Check("Enters the shielded base", g.Ashore, $"{g.walker.InHall}"); yield return Shot("ports-11-anvil-hall"); yield return Visit(ServiceKind.Commodities); long sold = Deal("ore", false), cost = Deal("energy_cells", true); Check("Sells ore, buys energy cells at the base", (from > 0 || sold > -ore) && cost < 0 && g.save.Units("energy_cells") > 10, $"ore bought for {-ore}, sold for {sold}; {g.save.Units("energy_cells")} cells for {-cost}; {Books}"); yield return Shot("ports-12-anvil-market"); yield return Leave(); yield return GoAboard(); Check("Cargo stands in the hold", g.ship.StackedCargo > 0, $"{g.ship.StackedCargo} containers"); Check("The locked world keeps its evening", Mathf.Abs(g.world.surface.SunUp - evening) < 1e-3f, $"{evening:0.0000} and {g.world.surface.SunUp:0.0000}");
            yield return Depart(); Check("Guided take-off returns to the gate", g.docking.State == DockState.None && !g.ship.controlsLocked && g.docking.ToHold > 30000, $"{g.docking.ToHold / 1000:0} km up"); yield return Shot("ports-13-orbit");

            // Save in open space, reload the program state, compare
            g.Save(); snapshot = JsonUtility.ToJson(g.save); wealth = g.save.credits; stage = 1; reloading = true; Application.logMessageReceived -= OnLog; g.Reload();
        }

        IEnumerator Switch(string id) { if (!g.menus.ServiceOpen && g.Ashore) yield return Visit(ServiceKind.ShipBroker); var r = g.SwitchShip(id); yield return Wait(0.2f); yield return WaitFor(() => g.ship.def.id == id && g.hud.FadeLevel < 0.05f, 40); if (r != OwnershipResult.Ok) Debug.Log("[HS] Switch refused: " + r); }

        /// <summary>First thing that a reload lost, or null. The clock may have moved on by the first seconds of play.</summary>
        static string Differs(SaveData a, SaveData b)
        {
            if (a.credits != b.credits) return "credits"; if (a.activeShip != b.activeShip || !a.ships.Select(s => s.id).SequenceEqual(b.ships.Select(s => s.id))) return "ships"; if (a.system != b.system || a.dockedAt != b.dockedAt || a.lastDock != b.lastDock) return "place"; if (System.Math.Abs(a.clock - b.clock) > 0.1) return $"clock {a.clock} {b.clock}"; if (!a.cargo.Select(c => (c.id, c.units, c.paid)).SequenceEqual(b.cargo.Select(c => (c.id, c.units, c.paid)))) return "cargo";
            foreach (var m in a.markets) { var n = b.markets.Find(x => x.site == m.site); if (n == null) return "market " + m.site; if (m.clock != n.clock) continue; for (int i = 0; i < m.stock.Count; i++) if (m.ids[i] != n.ids[i] || System.Math.Abs(m.stock[i] - n.stock[i]) > 1e-6) return $"stock of {m.ids[i]} at {m.site}"; } return null;
        }

        IEnumerator AfterReload()
        {
            var was = JsonUtility.FromJson<SaveData>(snapshot); var now = g.save; Check("Loading restores ship, money, cargo, place and markets", Differs(was, now) == null && g.ship.def.id == was.activeShip && math.distance(g.ship.WorldPosition, new double3(was.x, was.y, was.z)) < 1, $"{g.ship.def.displayName}, {Books}, {math.distance(g.ship.WorldPosition, new double3(was.x, was.y, was.z)):0.00} m off; {Differs(was, now) ?? "nothing lost"}"); yield return Shot("ports-14-title-continue"); next.any = true; yield return Wait(1.5f); g.SitDown(); yield return Wait(1.2f);
            // To the other star
            var gliese = g.assets.FindSystem("gliese687"); var barnard = g.system; if (g.FoldBlock() != null) yield return ClearOf(2500); double clock = g.save.clock; yield return Fold(gliese); Check("Companion folds the ship to Gliese 687", g.system == gliese && g.save.clock > clock + 3 && g.target.Site.id == "farlight", $"{g.system.displayName}, {Format(g.DistanceTo(g.target))} from {g.target.name}, {Books}"); yield return Wait(1); yield return Shot("ports-15-gliese");
            yield return Close(g.target); yield return FlyIn(); Check("Freighter docks at Farlight", g.Docked && g.station.site.id == "farlight", Books); yield return Wait(4); yield return Shot("ports-16-farlight-docked"); yield return GoAshore(); yield return Shot("ports-17-farlight-hall"); yield return Visit(ServiceKind.Commodities); int cells = g.save.Units("energy_cells"); long paid = g.save.cargo.Find(c => c.id == "energy_cells")?.paid ?? 0, got = Deal("energy_cells", false); Check("Energy cells sell with a profit in the other system", got > paid && g.save.Units("energy_cells") == 0, $"{cells} cells bought for {paid}, sold for {got}; {Books}"); long back = Deal("electronics", true); Check("Buys a different return cargo", back < 0, $"{g.save.Units("electronics")} electronics for {-back}; {Books}"); yield return Shot("ports-18-farlight-market"); yield return Leave();
            // Orbit goes on while docked
            var st = g.station; double3 before = st.position; var ship0 = g.ship.transform.position; float light = g.view.StarVisible; g.StartCoroutine(g.Sleep(8)); yield return Wait(1); yield return WaitFor(() => g.hud.FadeLevel < 0.05f, 10); Check("The station moves on its orbit while the ship stays on the pad", math.distance(before, st.position) > 100000 && Vector3.Distance(g.ship.transform.position, st.DockPose(g.ship.def).position) < 0.01f && g.walker.Ashore, $"{math.distance(before, st.position) / 1000:0} km along, star visible {light:0.00} then {g.view.StarVisible:0.00}"); yield return Shot("ports-19-farlight-later");
            yield return GoAboard(); yield return Depart(); yield return ClearOf(2500); yield return Fold(barnard); Check("Folds back to Barnard's Star", g.system == barnard, $"{g.target.name}, {Books}");
            var depot = g.world.Find("emberline"); g.SetTarget(g.world.TargetOf(depot)); if (g.DistanceTo(g.target) > 9000) yield return Travel(g.target); yield return Close(g.target); yield return FlyIn(); Check("Docks at the energy depot", g.Docked && g.station == depot, g.station ? g.station.site.id : "none"); yield return Wait(4); yield return Shot("ports-20-emberline-docked"); yield return GoAshore(); yield return Shot("ports-21-emberline-hall"); yield return Visit(ServiceKind.Commodities); long cost2 = g.save.cargo.Find(c => c.id == "electronics")?.paid ?? 0, sold2 = Deal("electronics", false); long total = g.save.credits; Check("The return cargo pays as well", sold2 > cost2 && total > wealth + (got - 0) - 1 + 0 * paid, $"electronics {cost2} to {sold2}; {Books}"); long cost3 = Deal("energy_cells", true); Check("The next load of cells is bigger: the loop goes on", g.save.Units("energy_cells") > cells, $"{g.save.Units("energy_cells")} cells for {-cost3}; {Books}"); yield return Leave();
            yield return Visit(ServiceKind.Administration); yield return Shot("ports-22-administration"); yield return Leave(); g.Save(); var file = SaveData.Read(g.SavePath); Check("The final state is on disk", file != null && file.dockedAt == "emberline" && file.CargoUnits == g.save.CargoUnits && file.credits == g.save.credits && file.jumps == 2, Books); Check("Every sound clip exists", g.audioDirector.Missing == 0, g.audioDirector.Missing + " missing");
        }
        static string Format(double m) => UI.Format.Distance(m);

        // ---- pictures of the new places, without the long way there ----
        IEnumerator Views()
        {
            g.Begin(); yield return Wait(1); bool medium = false; _ = medium;
            IEnumerator Free(string n, System.Func<Vector3> p, System.Func<Vector3> at, float fov) { g.hud.Visible = false; g.rig.placed = () => (p(), Quaternion.LookRotation(at() - p(), g.station.Up), fov); yield return Wait(0.6f); yield return Shot(n); g.rig.placed = null; g.hud.Visible = true; yield return null; }
            IEnumerator Port(string id)
            {
                var st = g.world.Find(id); g.save.lastDock = id; g.ReturnToDock(); yield return Wait(1.2f); g.ship.hatchTarget = g.ship.hatchOpen = 1; Vector3 pad = Models.StationModels.PadCenter; string n = "view-" + id;
                yield return Free(n + "-1-outside", () => st.Point(new Vector3(-120, 50, 190)), () => st.Point(new Vector3(0, -6, 20)), 48); yield return Free(n + "-2-pad", () => st.Point(pad + new Vector3(-7, 5, 17)), () => st.Point(pad + new Vector3(2, 1.5f, -1)), 60);
                Vector3 H(float x, float y, float z) => st.hall.transform.TransformPoint(new Vector3(x, y, z)); float end = st.hall.Length; yield return Free(n + "-3-hall", () => H(0.3f, 1.65f, 7), () => H(0, 1.5f, end), 70); yield return Free(n + "-4-hall-back", () => H(-0.4f, 1.65f, end - 1), () => H(0, 1.5f, 0), 70);
                var all = new[] { (st.site.left, -1), (st.site.right, 1) }; foreach (var (list, side) in all) for (int i = 0; i < list.Length; i++) if (list[i].kind == BayKind.Window) { float z = Models.ConcourseKit.BayCentre(i); yield return Free($"{n}-5-window{side}", () => H(1.3f * side, 1.6f, z), () => H(8 * side, 1.4f, z), 68); yield return Free($"{n}-5-glass{side}", () => H(4.3f * side, 1.6f, z - 0.4f), () => H(12 * side, 0.6f, z + 1.5f), 72); }
                foreach (var d in st.hall.desks) { var k = d; yield return Free($"{n}-6-{k.bay.service}", () => H(k.front.x * 0.3f, 1.62f, k.front.z - 0.6f), () => H(k.person.x, 1.25f, k.person.z), 58); }
            }
            foreach (var id in new[] { "kessler7", "emberline", "anvil" }) yield return Port(id);
            // Environment lab on the landing ground: other profiles, and a star that moves
            var sv = g.world.surface; var site = g.world.Find("anvil"); foreach (var e in g.assets.environments.Where(e => e.kind != EnvironmentKind.Orbital)) { sv.Apply(e); foreach (var (name, turn) in new[] { ("day", -55f), ("sunset", 16f), ("night", 50f) }) { g.TurnSky(site, turn); yield return Free($"lab-{e.id}-{name}", () => site.Point(new Vector3(-95, 14, 175)), () => site.Point(new Vector3(30, 6, 0)), 60); } }
            g.menus.ResetLab(); Check("The lab restores the real place", sv.profile == site.site.environment && site.turned == 0, sv.profile.id);
            g.docking.Reset(); foreach (var (km, name) in new[] { (30f, "high"), (9f, "mid"), (1.5f, "low") }) { g.ship.Teleport(WorldSpace.ToWorld(site.Point(new Vector3(-600, km * 1000, 2500 + km * 300))), site.transform.rotation * Quaternion.Euler(30, 180, 0)); g.rig.mode = ViewMode.Chase; g.rig.SnapChase(); yield return Wait(1); yield return Shot("approach-anvil-" + name); }
            Check("Views finished", true, "");
        }
    }
}
