using System.Collections;
using System.Linq;
using HumanityScattered.Combat;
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
    /// Hostile territory, played through the same input as a person's: buys the fighter, watches the traffic, wins, runs
    /// from and loses fights, does one contract of every security kind, salvages, repairs, saves and loads. Developer
    /// options are used only for money and to put opponents within reach; results never depend on them.
    /// </summary>
    public sealed partial class AutoPlaytest
    {
        static int fightsWon; static string conflict; static int seenAttacks, seenDeliveries, seenMined, seenLost;
        /// <summary>HS_PART: run only some parts, for development.</summary>
        static bool Part(string p) { var s = System.Environment.GetEnvironmentVariable("HS_PART"); return string.IsNullOrEmpty(s) || s.Split(',').Contains(p); }

        // ---- a pilot for fights ----
        /// <summary>One frame of fighting: turn to the lead mark, keep a sensible distance, fire when it can hit.</summary>
        void FightTick(Vessel foe)
        {
            var s = g.ship; if (g.Locked != foe && foe.ship) g.Lock(foe); if (g.tools.tool != Tool.Guns) next.tool = 1; Vector3 at = WorldSpace.ToLocal(foe.position), aim = g.LeadValid && g.Locked == foe ? g.LeadPoint : at, to = aim - s.transform.position; float d = Vector3.Distance(at, s.transform.position), a = Aim(to), want = d > 900 ? 1 : d < 260 ? 0.25f : 0.6f; if (a > 60) want = Mathf.Min(want, 0.45f);
            next.throttle = Mathf.Abs(s.throttle - want) < 0.03f ? 0 : Mathf.Sign(want - s.throttle); next.boost = d > 1700 && a < 12 && s.boostCharge > 0.25f; float reach = s.turrets.Where(t => t.Weapon && t.Weapon.damage > 0).Select(t => t.Weapon.range).DefaultIfEmpty(1500).Max(); next.fire = d < reach * 0.85f && a < 6; next.move = d < 1200 ? new Vector2(Mathf.Sin(Time.time * 1.7f) * 0.7f, 0) : Vector2.zero; next.vertical = d < 1200 ? Mathf.Cos(Time.time * 1.1f) * 0.7f : 0;
        }
        void Rest() { next.fire = next.boost = next.brake = false; next.throttle = next.vertical = 0; next.move = Vector2.zero; }
        Vessel Threat(float reach = 15000) => g.traffic.all.Where(v => v.Alive && v.cruise < 3000 && g.StanceOf(v) == Stance.Hostile && math.distance(v.position, g.ship.WorldPosition) < reach).OrderBy(v => math.distance(v.position, g.ship.WorldPosition) * (v == g.Locked ? 0.6 : 1)).FirstOrDefault();

        IEnumerator Fight(System.Func<bool> done, float timeout) { float end = Time.time + timeout; while (Time.time < end && !done() && !g.Down && !g.Docked) { var foe = Threat(); if (foe != null) FightTick(foe); else { Rest(); next.brake = true; } yield return null; next.brake = false; } Rest(); yield return null; }

        /// <summary>Does what the journal says until the contract is closed: flies there, follows, fights.</summary>
        IEnumerator Mission(Contract c, float timeout, string shot)
        {
            float end = Time.time + timeout, report = 0; bool shown = false; string last = ""; while (Time.time < end && c.Open && !g.Down)
            {
                var step = g.Step(c); if (step.key != last) { last = step.key; Debug.Log($"[HS]   {step.text}: {step.detail}"); } var foe = Threat(9000); if (foe != null && (foe.contract == c.id || foe.foe == g.fighter)) { if (g.ship.cruise != CruiseState.Off) next.cruise = true; FightTick(foe); if (!shown && math.distance(foe.position, g.ship.WorldPosition) < 1100) { shown = true; yield return Shot(shot); } yield return null; continue; }
                next.fire = false; next.move = Vector2.zero; next.vertical = 0; var t = step.target; if (t == null) { yield return null; continue; } if (g.target != t) g.SetTarget(t); double d = g.DistanceTo(t); float a = Aim(g.DirectionTo(t)); if (Time.time > report) { report = Time.time + 15; Debug.Log($"[HS]   {step.text}, {d / 1000:0.0} km, {g.ship.Speed:0} m/s, {g.ship.cruise}, {g.ship.cruiseBlock}"); }
                bool off = g.ship.cruise == CruiseState.Off; float want = !off || d > 3000 ? 1 : d < 900 ? 0 : 0.5f; next.throttle = Mathf.Abs(g.ship.throttle - want) < 0.03f ? 0 : Mathf.Sign(want - g.ship.throttle); next.boost = off && d > 5000 && a < 8 && g.ship.boostCharge > 0.3f; if (off && d > 12000 && a < 3 && g.ship.cruiseBlock == null && Time.frameCount % 60 == 0) next.cruise = true; if (off && g.ship.cruiseBlock != null && d > 12000) next.vertical = 1; yield return null;
            }
            Rest(); if (g.ship.cruise != CruiseState.Off) { next.cruise = true; yield return null; }
        }

        string Shape => $"hull {g.fighter.Body.HullShare * 100:0}%, shield {g.fighter.Body.ShieldShare * 100:0}%, {Books}";
        /// <summary>Between the parts: whole again, nobody left over.</summary>
        IEnumerator Calm() { Rest(); if (g.Down) { yield return WaitFor(() => !g.Down && g.Docked, 25); yield return Wait(1.5f); } if (g.Docked) { if (!g.Seated) { g.SitDown(); yield return Wait(1.3f); } yield return Depart(); yield return ClearOf(1500); } foreach (var v in g.traffic.all.Where(v => v.side == Side.Pirate && v.contract == null && math.distance(v.position, g.ship.WorldPosition) < 60000).ToArray()) g.traffic.Remove(v); g.DevHeal(); yield return Wait(0.5f); }
        /// <summary>Adds up what the traffic did; the counters start again in each system and after loading.</summary>
        void Tally() { seenAttacks += g.traffic.Attacks; seenDeliveries += g.traffic.Deliveries; seenMined += g.traffic.Mined; seenLost += g.traffic.Destroyed; }

        IEnumerator Combat()
        {
            if (stage == 1) { yield return AfterConflict(); yield break; }
            next.any = true; yield return Wait(1.5f); g.save.lastDock = "kessler7"; g.traffic.Raids = false; var t = g.traffic; int Count(Job j) => t.all.Count(v => v.job == j); Check("Freighters, diggers, wardens and raiders are about", Count(Job.Haul) >= 3 && Count(Job.Mine) >= 2 && Count(Job.Patrol) >= 1 && Count(Job.Raid) >= 1, $"{Count(Job.Haul)} freighters, {Count(Job.Mine)} diggers, {Count(Job.Patrol)} wardens, {Count(Job.Raid)} raiders");

            // ---- the fighter ----
            g.ReturnToDock(); yield return Wait(1.5f); g.DevCredits(120000); yield return GoAshore(); yield return Visit(ServiceKind.ShipBroker); yield return Shot("combat-01-broker"); long before = g.save.credits; var got = g.Acquire("shrike"); var again = g.Acquire("shrike"); Check("Buys the fighter once", got == OwnershipResult.Ok && again == OwnershipResult.AlreadyOwned && before - g.save.credits == g.assets.Ship("shrike").price, $"{got}, then {again}; {Books}"); yield return Switch("shrike"); Check("Changes to the fighter", g.ship.def.id == "shrike" && g.Ashore, g.ship.def.displayName);
            yield return Visit(ServiceKind.Engineer); g.menus.ShowShelf("wing_p", "turret_p2"); yield return Wait(0.3f); yield return Shot("combat-02-guns"); float shieldWas = g.fighter.Body.shieldMax; var f1 = g.BuyAndInstall("wing_p", g.assets.Module("turret_p2")); g.DevModule(g.assets.Module("shield_s2")); var f2 = g.InstallModule("shield", g.assets.Module("shield_s2")); var f3 = g.BuyAndInstall("shield_2", g.assets.Module("armour_a1")); var f4 = g.BuyAndInstall("utility_2", g.assets.Module("recovery_r1")); Check("Weapons and defences are bought, fitted and count at once", f1 == FitResult.Ok && f2 == FitResult.Ok && f3 == FitResult.Ok && f4 == FitResult.Ok && g.fighter.Body.shieldMax > shieldWas && g.fighter.Body.hullMax > g.ship.def.hullPoints, $"{f1}, {f2}, {f3}, {f4}; shield {shieldWas:0} to {g.fighter.Body.shieldMax:0}, hull {g.fighter.Body.hullMax:0}"); yield return Leave();

            // ---- the office ----
            yield return Visit(ServiceKind.Mercenary); yield return Wait(0.3f); var board = Contracts.SecurityBoard(g.save, g.assets, g.station.site); Check("The mercenary office offers four kinds of work", g.menus.OpenServiceKind == ServiceKind.Mercenary && board.Select(c => c.kind).Distinct().Count() == 4, string.Join(", ", board.Select(c => $"{c.kind} {c.reward}"))); var hard = board.Find(c => Standing.Needed(c.difficulty) > 0); g.menus.Pick(hard.id); var refused = g.menus.Sign(); Check("Hard work is not given to strangers", refused == ContractResult.NoTrust && !hard.Open, $"{g.Describe(hard)}: {refused}"); var bounty = board.First(c => c.kind == ContractKind.Bounty && c.difficulty == 1); g.menus.Pick(bounty.id); yield return Shot("combat-03-office"); var signed = g.menus.Sign(); bounty = Contracts.Find(g.save, bounty.id); Check("Signs a bounty; it is tracked and on the chart", signed == ContractResult.Ok && bounty.Open && g.Tracked == bounty, $"{g.Describe(bounty)}, {signed}"); yield return Leave();
            yield return GoAboard(); yield return Shot("combat-04-shrike-cockpit"); yield return Depart(); yield return ClearOf(1500); g.rig.mode = ViewMode.Chase; g.rig.SnapChase(); yield return Wait(1); yield return Shot("combat-05-shrike"); g.rig.mode = ViewMode.Cockpit;

            if (Part("traffic")) yield return WatchTraffic(); if (Part("bounty")) { fightsWon = g.save.kills; long pay = g.save.credits; yield return Mission(bounty, 420, "combat-08-bounty"); int kills = g.save.kills - fightsWon; Check("Bounty: finds and destroys the target, paid once by wire", bounty.state == ContractState.Completed && kills >= 1 && g.save.credits >= pay + bounty.reward && !Contracts.Complete(g.save, g.assets, bounty, "again"), $"{bounty.state} after {kills} kills, {g.save.credits - pay} credits, standing {g.ReputationHere:0.0}; {Shape}"); yield return Salvaging(); }
            if (Part("duel")) yield return Duel(); if (Part("run")) yield return RunAway(); if (Part("npc")) yield return Others();
            foreach (var kind in new[] { ContractKind.Protection, ContractKind.Distress, ContractKind.Escort }) if (Part(kind.ToString().ToLowerInvariant())) { yield return Calm(); var c = g.DevContract(kind); if (c == null) { Check(kind + " can be signed", false, "none on the board"); continue; } long was = g.save.credits; yield return Mission(c, kind == ContractKind.Escort ? 600 : 420, "combat-1" + (int)kind + "-" + kind.ToString().ToLowerInvariant()); Check($"{kind}: carried out and paid", c.state == ContractState.Completed && g.save.credits >= was + c.reward, $"{g.Describe(c)}: {c.state}, {c.note}; {g.hud.LastMessage}; {Shape}"); }
            if (Part("defeat")) yield return Defeat();
            Tally(); g.Save(); conflict = JsonUtility.ToJson(g.save); stage = 1; reloading = true; Application.logMessageReceived -= OnLog; g.Reload();
        }

        /// <summary>A freighter on its way and a digger at a rock, seen from close by.</summary>
        IEnumerator WatchTraffic()
        {
            var t = g.traffic; var digger = t.all.Where(v => v.job == Job.Mine && v.phase == Phase.Mining).OrderBy(v => math.distance(v.position, g.ship.WorldPosition)).FirstOrDefault(); if (digger != null)
            {
                g.ship.Teleport(digger.position + new double3(260, 90, -420), Quaternion.identity); g.ship.state.velocity = 0; yield return Wait(1); bool cutting = false; float end = Time.time + 70; while (Time.time < end) { if (!digger.Alive || digger.phase != Phase.Mining) break; float d = (float)math.distance(digger.position, g.ship.WorldPosition); Aim(WorldSpace.ToLocal(digger.position) - g.ship.transform.position); if (digger.ship && math.length(digger.velocity) < 5) { cutting = true; if (d < 900) break; } float want = d > 500 ? 0.6f : 0; next.throttle = Mathf.Abs(g.ship.throttle - want) < 0.03f ? 0 : Mathf.Sign(want - g.ship.throttle); yield return null; } Rest(); yield return TurnTo(() => WorldSpace.ToLocal(digger.position) - g.ship.transform.position, 3, 6); yield return Wait(3); yield return Shot("combat-06-digger"); Check("A digger holds still at a rock and works", cutting && digger.ship, $"{digger.name}, {digger.Doing}, {math.distance(digger.position, g.ship.WorldPosition):0} m away");
            }
            else Check("A digger holds still at a rock and works", false, "nobody is mining");
            var hauler = t.all.Where(v => v.job == Job.Haul && v.phase == Phase.Cruise).OrderBy(v => math.distance(v.position, v.goal)).FirstOrDefault(); if (hauler != null)
            {
                // Wait where it is going to arrive
                var port = hauler.to; var from = hauler.from; g.ship.Teleport(t.Lane(port) + new double3(500, 150, -500), Quaternion.identity); g.ship.state.velocity = 0; yield return WaitFor(() => hauler.ship && hauler.phase != Phase.Cruise || !hauler.Alive, 200); yield return TurnTo(() => WorldSpace.ToLocal(hauler.position) - g.ship.transform.position, 3, 8); yield return Shot("combat-07-freighter"); Check("A freighter arrives at a port by itself", hauler.Alive && (hauler.phase == Phase.Arriving || hauler.phase == Phase.Docked), $"{hauler.name} from {from.site.displayName} to {port.site.displayName}, {hauler.Doing}"); yield return WaitFor(() => hauler.phase == Phase.Docked, 240); Check("It moors and trades", hauler.phase == Phase.Docked, $"{hauler.Doing}, {t.Deliveries} deliveries so far");
            }
            else Check("A freighter arrives at a port by itself", false, "none under way");
        }

        /// <summary>Recovers something from what is left of the last opponent.</summary>
        IEnumerator Salvaging()
        {
            yield return Calm(); var w = g.world.wrecks.Where(x => x.def.id.StartsWith("hulk_")).OrderBy(x => math.distance(x.position, g.ship.WorldPosition)).FirstOrDefault(); if (w == null) { Check("A destroyed ship leaves a wreck", false, "none"); yield break; } Check("A destroyed ship leaves a wreck", true, $"{w.def.displayName}, {w.def.items.Length} pieces"); g.SetTarget(w.target); if (g.DistanceTo(w.target) > 9000) yield return Travel(w.target); yield return Approach(() => WorldSpace.ToLocal(w.position), 210, 60); yield return TurnTo(() => WorldSpace.ToLocal(w.position) - g.ship.transform.position, 2, 8); yield return Scan(); next.tool = 3; yield return null; int cargo = g.save.CargoUnits, stores = g.save.stores.Count, taken = 0;
            for (int n = 0; n < 2 && w.loot.Count > 0; n++) { var l = w.loot.Where(x => x.find.module || Salvage.Survives(x.find, g.tools.Recovery) <= g.ship.Capacity - g.save.CargoUnits).OrderBy(x => Vector3.Distance(x.root.position, g.ship.transform.position)).FirstOrDefault(); if (l == null) break; int left = w.loot.Count; yield return Approach(() => l.root ? l.root.position : g.ship.transform.position, 62, 45); float end = Time.time + 45; while (Time.time < end && w.loot.Count == left) { if (l.root) Aim(l.root.position - g.ship.transform.position); next.fire = true; yield return null; } next.fire = false; if (w.loot.Count < left) taken++; yield return Wait(0.5f); }
            yield return Shot("combat-09-salvage"); Check("Salvages what is left of a raider", taken > 0 && (g.save.CargoUnits > cargo || g.save.stores.Count > stores), $"{taken} pieces, {g.save.CargoUnits - cargo} units, {g.save.stores.Count - stores} components; {g.hud.LastMessage}");
        }

        IEnumerator Duel()
        {
            yield return Calm(); int kills = g.save.kills; float standing = g.ReputationHere; float pace = Time.time; var before = g.traffic.all.ToArray(); g.DevSpawn("raider", Side.Pirate, 2); var pair = g.traffic.all.Except(before).ToArray(); var ran = new System.Collections.Generic.HashSet<Vessel>(); /* a raider that is beaten runs: driven off is a fight won as well */ yield return Wait(0.3f); Check("One key picks a hostile and marks where to shoot", g.Locked != null && g.StanceOf(g.Locked) == Stance.Hostile, $"{g.hud.LockText}"); int hits = g.fx.HitsOnShips; g.fx.HitsWith.Clear(); bool pictured = false; float hurt = 1; int frames = Time.frameCount; float worst = 0; float end = Time.time + 180; while (Time.time < end && g.save.kills < kills + 2 && !g.Down) { foreach (var v in pair) if (v.Alive && v.phase == Phase.Fleeing) ran.Add(v); var foe = Threat(); if (foe == null) break; FightTick(foe); hurt = Mathf.Min(hurt, g.fighter.Body.Strength); worst = Mathf.Max(worst, Time.unscaledDeltaTime); if (!pictured && math.distance(foe.position, g.ship.WorldPosition) < 500 && next.fire) { pictured = true; yield return Shot("combat-10-duel"); } yield return null; } Rest();
            pace = Time.time - pace; int fled = pair.Count(v => v.Alive && ran.Contains(v)); Check("Wins a dogfight against two raiders", g.save.kills > kills && g.save.kills - kills + fled == 2 && !g.Down, $"{g.save.kills - kills} destroyed and {fled} put to flight in {pace:0} s, {g.fx.HitsOnShips - hits} hits in all, own strength at the lowest {hurt * 100:0}%; {Shape}"); var guns = g.ship.turrets.Select(t => t.Weapon).Where(w => w && w.damage > 0).Distinct().ToArray(); int With(ComponentDefinition w) => g.fx.HitsWith.TryGetValue(w.id, out int n) ? n : 0; Check("Every gun finds its own lead and hits", guns.Length > 1 && guns.All(w => With(w) >= 8), string.Join(", ", guns.Select(w => $"{w.displayName} {With(w)} hits at {w.projectileSpeed:0} m/s"))); Check("Destroying raiders is rewarded and noticed", g.ReputationHere > standing, $"standing {standing:0.0} to {g.ReputationHere:0.0}"); Debug.Log($"[HS] Duel: {(Time.frameCount - frames) / Mathf.Max(1, pace):0} fps on average, worst frame {worst * 1000:0} ms, on {SystemInfo.graphicsDeviceName}");
        }

        IEnumerator RunAway()
        {
            yield return Calm(); g.DevSpawn("raider", Side.Pirate, 2); yield return Wait(4); var foes = g.traffic.all.Where(v => v.side == Side.Pirate && v.foe == g.fighter).ToArray(); g.Lock(null); Vector3 away = -g.ship.transform.forward; if (foes.Length > 0) away = (g.ship.transform.position - WorldSpace.ToLocal(foes[0].position)).normalized; float end = Time.time + 90; while (Time.time < end && !g.Down && foes.Any(v => v.Alive && v.foe == g.fighter)) { float a = Aim(away); next.throttle = g.ship.throttle < 0.97f ? 1 : 0; next.boost = a < 40; if (a < 10 && g.ship.cruise == CruiseState.Off && g.ship.cruiseBlock == null && Time.frameCount % 60 == 0) next.cruise = true; yield return null; } Rest(); Check("Can break away from a fight and get clear", !g.Down && foes.Length > 0 && !foes.Any(v => v.Alive && v.foe == g.fighter), $"{foes.Length} pursuers, nearest {(foes.Length > 0 ? foes.Min(v => math.distance(v.position, g.ship.WorldPosition)) / 1000 : 0):0.0} km behind; {Shape}"); if (g.ship.cruise != CruiseState.Off) next.cruise = true; yield return Wait(2); next.brake = true; yield return Wait(4); Rest();
        }

        /// <summary>A raid nobody asked the player about, once near enough to watch and once far away.</summary>
        IEnumerator Others()
        {
            yield return Calm(); var t = g.traffic; var here = g.ship.WorldPosition; var prey = t.Add("hauler", Side.Civil, Job.Haul, here + new double3(1500, 0, 6000)); prey.from = prey.to = g.world.stations[0]; prey.phase = Phase.Leaving; prey.goal = prey.position + new double3(0, 0, 30000); var raider = t.Add("raider", Side.Pirate, Job.Raid, prey.position + new double3(1400, 200, 300)); raider.phase = Phase.Lurking; raider.goal = raider.position; var law = t.Add("patrol", Side.Law, Job.Patrol, prey.position + new double3(-5000, 300, 0)); law.from = law.to = g.world.stations[0]; law.phase = Phase.Watching; law.goal = law.position; law.wait = 60; float mine = g.fighter.Body.Strength; int kills = g.save.kills; t.Engage(raider, prey);
            float low = 1; float end = Time.time + 200; bool helped = false, pictured = false; while (Time.time < end && raider.Alive && prey.Alive && raider.phase != Phase.Fleeing) { low = Mathf.Min(low, prey.body.Strength); helped |= law.foe == raider; Aim(WorldSpace.ToLocal(prey.position) - g.ship.transform.position); if (!pictured && low < 0.9f) { pictured = true; yield return Shot("combat-11-others"); } yield return null; } Check("A raid nearby is fought out without the player", low < 0.98f && helped && g.save.kills == kills && g.fighter.Body.Strength >= mine - 0.01f, $"freighter down to {low * 100:0}%, {(helped ? "a warden came" : "nobody came")}; raider {(raider.Alive ? raider.Doing : "destroyed")}, freighter {(prey.Alive ? "alive" : "lost")}");
            var far = t.Lane(g.world.stations[0]) + new double3(0, 60000, 200000); var v1 = t.Add("hauler", Side.Civil, Job.Haul, far); v1.from = v1.to = g.world.stations[0]; v1.phase = Phase.Holding; v1.goal = far; var v2 = t.Add("brute", Side.Pirate, Job.Raid, far + new double3(900, 0, 0)); v2.phase = Phase.Lurking; v2.goal = v2.position; t.Engage(v2, v1); yield return WaitFor(() => !v1.Alive || !v2.Alive || v2.foe == null, 150); Check("A raid far away is settled in numbers", v1.ship == null && v2.ship == null && (!v1.Alive || !v2.Alive || v2.foe == null || v1.body.Strength < 1), $"freighter {(v1.Alive ? $"at {v1.body.Strength * 100:0}%" : "lost")}, gunboat {(v2.Alive ? v2.Doing : "destroyed")}"); foreach (var v in new[] { prey, raider, law, v1, v2 }) if (!v.gone) t.Remove(v);
        }

        IEnumerator Defeat()
        {
            yield return Calm(); g.save.Add("ore", 3, 30); g.Stowed(); long credits = g.save.credits; int losses = g.save.losses, ships = g.save.ships.Count, done = g.save.contracts.Count(c => c.state == ContractState.Completed); string gear = string.Join(",", g.save.Ship("shrike").hardware.Select(m => m.module)); g.DevSpawn("brute", Side.Pirate, 4); Rest(); next.brake = true; float end = Time.time + 150; bool pictured = false; while (Time.time < end && !g.Down && g.save.losses == losses) { if (!pictured && g.fighter.Body.HullShare < 0.6f) { pictured = true; yield return Shot("combat-20-losing"); } yield return null; } next.brake = false; Check("A hopeless fight is lost", g.Down || g.save.losses > losses, Shape); yield return WaitFor(() => g.Docked && !g.Down, 20); yield return Wait(1.5f); yield return Shot("combat-21-rescued"); long fee = credits - g.save.credits; float hull = g.fighter.Body.HullShare;
            Check("Defeat costs cargo and a fee, never the ship or the game", g.Docked && g.ship.def.id == "shrike" && g.save.ships.Count == ships && string.Join(",", g.save.Ship("shrike").hardware.Select(m => m.module)) == gear && g.save.CargoUnits == 0 && fee > 0 && fee <= Hull.MostRescueFee && Mathf.Abs(hull - Hull.AfterRescue) < 0.02f && g.save.contracts.Count(c => c.state == ContractState.Completed) == done, $"fee {fee}, hull {hull * 100:0}%; {g.hud.LastMessage}");
            if (g.Seated) g.StandUp(); yield return Wait(1.2f); yield return GoAshore(); yield return Visit(ServiceKind.Engineer); yield return Shot("combat-22-repair"); long cost = g.RepairCost, had = g.save.credits; long paid = g.RepairHull(); Check("The engineer mends the hull for money", paid == cost && had - g.save.credits == cost && g.fighter.Body.HullShare > 0.999f && g.RepairHull() == 0, $"{paid} credits, hull {g.fighter.Body.HullShare * 100:0}%"); yield return Leave(); yield return GoAboard(); yield return Depart(); yield return ClearOf(1500);
        }

        /// <summary>After loading: everything the conflict wrote down is still there. Then a look at the other star's traffic.</summary>
        IEnumerator AfterConflict()
        {
            var was = JsonUtility.FromJson<SaveData>(conflict); var now = g.save; bool same = was.kills == now.kills && was.losses == now.losses && was.fromSecurity == now.fromSecurity && JsonUtility.ToJson(new Box { s = was.standing.ToArray() }) == JsonUtility.ToJson(new Box { s = now.standing.ToArray() }) && was.contracts.Count == now.contracts.Count && was.hulks.Count == now.hulks.Count; Check("Loading restores fighter, equipment, standing, wrecks and contracts", same && g.ship.def.id == "shrike" && Differs(was, now) == null, $"{now.kills} raiders, {now.hulks.Count} wrecks, standing {g.ReputationHere:0.0}, {Books}; {Differs(was, now) ?? "nothing lost"}");
            foreach (var c in now.contracts.Where(c => c.state == ContractState.Completed && c.Security)) if (Contracts.Complete(now, g.assets, c, "again")) Check("A finished contract cannot be paid again", false, c.id); g.traffic.Raids = true; next.any = true; yield return Wait(1); float end = Time.time + 150; while (Time.time < end && seenAttacks + g.traffic.Attacks == 0) yield return null; Tally(); Check("The traffic lived its own life meanwhile", seenDeliveries > 0 && seenMined > 0 && seenAttacks > 0, $"{seenDeliveries} deliveries, {seenMined} loads of ore, {seenAttacks} attacks, {seenLost} ships lost"); yield return Shot("combat-30-after-loading");
        }
        [System.Serializable] sealed class Box { public StandingRecord[] s; }
    }
}
