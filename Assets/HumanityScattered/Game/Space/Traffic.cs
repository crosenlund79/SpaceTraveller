using System.Collections.Generic;
using System.Linq;
using HumanityScattered.Combat;
using HumanityScattered.Data;
using HumanityScattered.Economy;
using Unity.Mathematics;
using UnityEngine;
using Random = Unity.Mathematics.Random;

namespace HumanityScattered.Space
{
    /// <summary>
    /// Everybody else in a star system. Freighters carry goods between ports, miners work the belt, patrols watch the lanes and
    /// raiders look for prey, whether the player is there or not. A vessel far away is a few numbers, advanced twice a second;
    /// near the player it gets a <see cref="NpcShip"/> and flies, shoots and collides for real. Both follow the same plan.
    /// </summary>
    public sealed class Traffic
    {
        /// <summary>Metres at which a vessel becomes a real ship, and at which it is only numbers again.</summary>
        public const double ShowAt = 13000, HideAt = 16000; public const float CruiseSpeed = 24000, RaiderCruise = 30000, FarStep = 0.5f, HelpReach = 900000; const double Interdict = 3500; const float GiveUp = -60, LostAfter = 15; /* seconds */
        readonly Game g; public readonly List<Vessel> all = new List<Vessel>(); public readonly List<Vessel> near = new List<Vessel>(); SystemWorld world => g.world; Random random = new Random(1); int serial; float refill, playerSpared = 240; readonly HashSet<string> names = new HashSet<string>();
        public int Destroyed { get; private set; } public int Attacks { get; private set; } public int Rescues { get; private set; } public int Deliveries { get; private set; } public int Mined { get; private set; }
        public event System.Action<Vessel, IFighter> Attacked, Lost; public event System.Action<Vessel> Saved; public event System.Action<Vessel, HullSystem, IFighter> SystemLost;
        public bool Raids = true; // development and tests: nobody starts a fight on their own

        public Traffic(Game game) { g = game; }

        // ------------------------------------------------------------------ population
        public void NewSystem()
        {
            Clear(); random = new Random(math.hash(new int2((int)(g.save.clock * 7), g.system.id.Length * 31)) | 1); var p = g.system.traffic; if (g.world.stations.Count == 0) return;
            for (int i = 0; i < p.haulers; i++) Hauler(true); for (int i = 0; i < p.miners; i++) Miner(true); for (int i = 0; i < p.patrols; i++) Patrol(true); for (int i = 0; i < p.raiders; i++) Raiders(true);
        }

        public void Clear() { foreach (var v in all) Hide(v); all.Clear(); near.Clear(); names.Clear(); HitBoxes.Clear(); g.fighter?.Register(); refill = 0; playerSpared = 240; }

        static readonly string[] First = { "Patient", "Grey", "Second", "Lucky", "Long", "Honest", "Northern", "Quiet", "Old", "Bright", "Slow", "Copper", "Iron", "Winter", "Early", "Last" }, Second = { "Margin", "Heron", "Anna", "Ledger", "Lantern", "Promise", "Mile", "Harvest", "Kettle", "Swallow", "Tomorrow", "Anchor", "Bargain", "Sparrow", "Turn", "Morning" }, Bad = { "Rust Fang", "Cold Hand", "Splinter", "Half Moon", "Old Debt", "Jackdaw", "Hollow Nail", "Red Wake", "Bitter Pill", "Low Road", "Knuckle", "Gravel", "No Refund", "Crooked Mile", "Spite", "Weasel" };
        string Name(Side s) { for (int i = 0; i < 30; i++) { string n = s == Side.Law ? "Warden " + random.NextInt(11, 99) : s == Side.Pirate ? Bad[random.NextInt(Bad.Length)] : First[random.NextInt(First.Length)] + " " + Second[random.NextInt(Second.Length)]; if (names.Add(n)) return n; } return "Vessel " + serial; }

        /// <summary>Adds a ship. Everything else about it is up to the caller.</summary>
        public Vessel Add(string def, Side side, Job job, double3 at, string name = null)
        {
            var d = g.assets.Npc(def); if (!d) { Debug.LogError("[HS] No such vessel: " + def); return null; } var v = new Vessel { id = ++serial, def = d, side = side, job = job, position = at, goal = at, seed = random.NextUInt() | 1, name = name ?? Name(side), next = Time.time + random.NextFloat(FarStep) }; v.post = at; v.Equip(); v.Hurt = OnHurt; v.Lost = OnLost; v.SystemLost = (a, b, c) => SystemLost?.Invoke(a, b, c); all.Add(v); return v;
        }

        public void Remove(Vessel v) { Hide(v); v.gone = true; all.Remove(v); names.Remove(v.name); }

        Station Port(bool open = false) { var list = world.stations.Where(s => !open || !s.OnSurface).ToList(); return list.Count == 0 ? world.stations[0] : list[random.NextInt(list.Count)]; }
        Station Other(Station s) { var list = world.stations.Where(x => x != s).ToList(); return list.Count == 0 ? s : list[random.NextInt(list.Count)]; }

        void Hauler(bool prewarm)
        {
            var a = Port(); var v = Add("hauler", Side.Civil, Job.Haul, a.position); v.skill = 0.25f; v.from = v.to = a; v.berth = FreeBerth(a, v); v.phase = Phase.Docked; v.wait = random.NextFloat(8, 60); v.position = Berth(v, a); if (!prewarm) return; var b = Other(a); Load(v, a, b, false); if (b == a) return; // half way through its day
            float t = random.NextFloat(0, 1.2f); if (t < 1) { v.phase = Phase.Cruise; v.position = math.lerp(Lane(a), Lane(b), t); v.cruise = 1000; v.goal = Lane(b); } }

        void Miner(bool prewarm)
        {
            var home = world.stations.Find(s => s.site.placement == SitePlacement.StarOrbit) ?? Port(); if (!g.system.HasBelt) return; var v = Add("digger", Side.Civil, Job.Mine, home.position); v.skill = 0.2f; v.from = v.to = home; v.berth = FreeBerth(home, v); v.phase = Phase.Docked; v.wait = random.NextFloat(5, 50); v.position = Berth(v, home); if (prewarm && random.NextFloat() < 0.75f) { v.goal = v.position = Diggings(home); v.phase = Phase.Mining; v.wait = random.NextFloat(60, 200); }
        }

        void Patrol(bool prewarm) { var s = Port(); var v = Add("patrol", Side.Law, Job.Patrol, Lane(s)); v.skill = 0.62f; v.from = v.to = s; v.phase = Phase.Watching; v.goal = v.position; v.wait = random.NextFloat(20, 60); if (prewarm) v.position = v.goal = Beat(); }

        void Raiders(bool prewarm)
        {
            double3 at = Hideout(); int n = random.NextFloat() < 0.55f ? 2 : 1; Vessel lead = null; for (int i = 0; i < n; i++) { var v = Add(i == 0 && random.NextFloat() < 0.3f ? "brute" : "raider", Side.Pirate, Job.Raid, at + (double3)random.NextFloat3Direction() * 180 * i); v.skill = random.NextFloat(0.3f, 0.55f); v.phase = Phase.Lurking; v.goal = v.position; v.wait = random.NextFloat(prewarm ? 15 : 60, 120); v.leader = lead; lead = lead ?? v; }
        }

        // ------------------------------------------------------------------ places
        /// <summary>Where ships wait beside a port: clear of the pad and of the player's approach. At a landing site: the gate above it.</summary>
        double3 Berth(Vessel v, Station s) => s.OnSurface ? s.Gate : s.position + (double3)(float3)(s.rotation * new Vector3((v.berth % 2 == 0 ? 1 : -1) * (250 + v.berth / 2 * 90), 70 + v.berth % 3 * 26, 90));
        int FreeBerth(Station s, Vessel me) { for (int b = 0; b < 12; b++) if (!all.Exists(x => x != me && x.to == s && x.berth == b && (x.phase == Phase.Docked || x.phase == Phase.Arriving))) return b; return 12; }
        /// <summary>Where cruise begins and ends at a port.</summary>
        public double3 Lane(Station s) => s.Gate + (double3)(float3)(s.rotation * new Vector3(900, 300, 3600));
        double3 Diggings(Station home) { for (int i = 0; i < 20; i++) { var d = random.NextFloat3Direction(); d.y *= 0.12f; var p = home.position + (double3)(math.normalize(d) * random.NextFloat(5000, 15000)); if (g.field.InBelt(p) > 0.4f) return p; } return home.position + new double3(6000, 0, 0); }
        double3 Beat() { if (random.NextFloat() < 0.6f) return Lane(Port()); var a = Lane(Port()); var b = Lane(Port()); return Free(math.lerp(a, b, random.NextFloat(0.2f, 0.8f))); }
        /// <summary>Off the lanes and away from everybody, the player too.</summary>
        double3 Hideout()
        {
            double3 best = 0; double far = 0; for (int i = 0; i < 14; i++) { var s = Port(); var p = Free(s.Gate + (double3)random.NextFloat3Direction() * new double3(1, 0.2, 1) * random.NextFloat(1.5e5f, 5e5f)); double d = math.distance(p, g.ship.WorldPosition); if (d > far) { far = d; best = p; } if (d > 1.5e5 && i > 4) break; } return best;
        }
        /// <summary>Moves a point out of stars and planets.</summary>
        double3 Free(double3 p) { foreach (var b in world.view.bodies) { double3 r = p - b.position; double d = math.length(r); if (d < b.radius * 2) p = b.position + (d > 1 ? r / d : new double3(0, 1, 0)) * b.radius * 2.4; } return p; }

        // ------------------------------------------------------------------ frame
        public void Tick(float dt)
        {
            if (dt <= 0) return; double3 me = g.ship.WorldPosition; bool fast = g.ship.cruise == Ships.CruiseState.Active && g.ship.cruiseSpeed > 3500; playerSpared = math.max(0, playerSpared - dt);
            for (int i = all.Count - 1; i >= 0; i--)
            {
                if (i >= all.Count) continue; var v = all[i]; if (v.gone) { Hide(v); all.RemoveAt(i); names.Remove(v.name); continue; } double d = math.distance(v.position, me);
                if (!v.ship && d < ShowAt && !fast && !v.Inside && v.cruise < 3000 && near.Count < 14) Show(v); else if (v.ship && (d > HideAt || fast && d > 2500 || v.Inside)) Hide(v);
                if (v.ship) { Plan(v, dt); if (v.cruise > 0) Cruise(v, dt); if (v.ship) v.ship.Tick(dt); } else if (Time.time >= v.next) { float step = math.min(2, Time.time - v.next + FarStep); v.next = Time.time + FarStep; Plan(v, step); if (!v.gone) Far(v, step); }
            }
            refill -= dt; if (refill <= 0) { refill = 25; Refill(); }
        }

        public void Look(Camera cam, float dt) { foreach (var v in near) if (v.ship) v.ship.Look(cam, dt); }
        public void OnShift(Vector3 d) { foreach (var v in near) if (v.ship) v.ship.OnShift(d); }

        void Show(Vessel v) { v.ship = new GameObject(v.name).AddComponent<NpcShip>(); v.ship.transform.SetParent(world.transform, false); v.ship.Build(v, g); near.Add(v); }
        void Hide(Vessel v) { if (v.ship) { Object.Destroy(v.ship.gameObject); v.ship.gameObject.SetActive(false); v.ship = null; } near.Remove(v); }

        /// <summary>New ships come from the ports and new raiders from the dark, never from thin air beside the player.</summary>
        void Refill()
        {
            var p = g.system.traffic; int Count(Job j) => all.Count(v => v.job == j && v.leader == null); if (Count(Job.Haul) < p.haulers) Hauler(false); if (Count(Job.Mine) < p.miners) Miner(false); if (Count(Job.Patrol) < p.patrols) Patrol(false); if (Count(Job.Raid) < p.raiders) Raiders(false);
        }

        /// <summary>Cruise for everybody: climbs like the player's drive and slows down in front of the goal.</summary>
        void Cruise(Vessel v, float dt)
        {
            double3 to = v.goal, d = to - v.position; double gap = math.length(d); if (gap < 250) { v.cruise = 0; v.velocity = v.heading * Vector3.forward * v.def.flight.values.maxSpeed * 0.6f; return; }
            course.position = v.goal; var via = world.Route(v.position, course, out var around); d = via - v.position; double len = math.length(d); var dir = (float3)(d / math.max(1, len)); double limit = math.min(v.side == Side.Pirate ? RaiderCruise : CruiseSpeed, math.max(240, (around ? math.max(len, 20000) : gap) * 0.55)); v.cruise = (float)math.min(v.cruise + (v.cruise * 1.1f + 60) * dt, limit);
            v.heading = Quaternion.Slerp(v.heading, Quaternion.LookRotation(dir), 1 - Mathf.Exp(-2.5f * dt)); double step = math.min(v.cruise * dt, len); v.position += (double3)dir * step; v.velocity = dir * v.cruise;
        }
        readonly NavTarget course = new NavTarget { name = "course" };

        /// <summary>One coarse step of a ship nobody sees.</summary>
        void Far(Vessel v, float dt)
        {
            v.body.Tick(dt); if (v.phase == Phase.Fighting) { Exchange(v, dt); return; } if (v.cruise > 0) { Cruise(v, dt); return; } if (v.phase == Phase.Docked) { v.position = v.goal; return; }
            double3 d = v.goal - v.position; double len = math.length(d); if (len < 40) { v.velocity = 0; return; } float speed = v.def.flight.values.maxSpeed * 0.7f; v.position += d / len * math.min(len, speed * dt); v.velocity = (float3)(d / len) * speed; v.heading = Quaternion.LookRotation((float3)(d / len));
        }

        /// <summary>A fight as numbers: what the guns do on average, with luck.</summary>
        void Exchange(Vessel v, float dt)
        {
            if (v.foe == null || !v.foe.Alive || v.holdFire || math.distance(v.foe.At, v.position) > 4000) return; if (v.foe is Vessel t && t.ship) return; if (!(v.foe is Vessel)) return; float luck = random.NextFloat(0.05f, 0.35f) * (0.7f + v.skill); v.foe.Struck(new Blow { damage = v.dps * dt * luck, shieldFactor = 1, hullFactor = 1 }, default, default, v, null);
        }

        // ------------------------------------------------------------------ plans
        void Go(Vessel v, double3 to, Phase then) { v.goal = to; v.phase = then; if (math.distance(v.position, to) > 6000) v.cruise = math.max(v.cruise, 1); }
        static bool There(Vessel v, double within) => v.cruise <= 0 && math.distance(v.position, v.goal) < within;
        /// <summary>Picks the best cargo for the trip. Ships that are already under way when a system appears loaded theirs long ago: taking it from the store now would empty the markets a little with every loaded game.</summary>
        void Load(Vessel v, Station a, Station b, bool fromStore = true)
        {
            v.from = a; v.to = b; v.cargo = null; if (v.job != Job.Haul || a == b) return; var have = g.markets.At(a.site.id); var want = g.markets.At(b.site.id); if (have == null || want == null) return; string best = null; double score = 0; foreach (var e in a.site.market) { int j = want.Find(e.commodity.id), i = have.Find(e.commodity.id); if (j < 0 || have.Stock(i) < 60) continue; double s = (want.Bid(j) - have.Ask(i)) / (double)e.commodity.basePrice + random.NextFloat(0.6f); if (best == null || s > score) { score = s; best = e.commodity.id; } }
            if (best != null) { v.cargo = best; v.units = random.NextInt(8, 21); if (fromStore) have.Haul(best, -v.units); }
        }

        void Plan(Vessel v, float dt)
        {
            v.wait -= dt; v.grudge -= dt; if (v.job == Job.Scripted) { Fight(v, dt); return; } if (Fight(v, dt)) return;
            switch (v.job)
            {
                case Job.Haul: case Job.Mine: Work(v); break; case Job.Patrol: Watch(v); break; case Job.Raid: Prowl(v); break;
            }
        }

        void Work(Vessel v)
        {
            switch (v.phase)
            {
                case Phase.Docked: v.goal = Berth(v, v.to); if (!v.ship || v.cruise > 0) { v.cruise = 0; } if (v.wait > 0) return; v.body.Restore(); if (v.job == Job.Haul) { Load(v, v.to, Other(v.to)); } v.from = v.job == Job.Haul ? v.from : v.to; v.phase = Phase.Leaving; v.goal = v.from.OnSurface ? v.from.Gate + (double3)(float3)(v.from.rotation * new Vector3(0, 0, 900)) : v.from.position + (double3)(float3)(v.from.rotation * new Vector3((v.berth % 2 == 0 ? 1 : -1) * 700, 200, 1500)); break;
                case Phase.Leaving: if (!There(v, 220)) return; if (v.job == Job.Mine) { var to = Diggings(v.to); v.goal = to; v.phase = Phase.Cruise; v.cruise = 1; } else { v.berth = FreeBerth(v.to, v); v.goal = Lane(v.to); v.phase = Phase.Cruise; v.cruise = 1; } break;
                case Phase.Cruise: if (v.cruise <= 0 && math.distance(v.position, v.goal) > 6000) v.cruise = 1; if (v.cruise > 0 || !There(v, 1200)) return; if (v.job == Job.Mine && !(v.trips < 0)) { v.phase = Phase.Mining; v.wait = random.NextFloat(150, 260); } else { v.trips = 0; v.berth = FreeBerth(v.to, v); v.phase = Phase.Arriving; v.goal = Berth(v, v.to); } break;
                case Phase.Mining: if (v.wait > 0) return; v.trips = -1; v.cargo = "ore"; v.units = random.NextInt(8, 19); v.goal = Lane(v.to); v.phase = Phase.Cruise; v.cruise = math.distance(v.position, v.goal) > 2500 ? 1 : 0; break;
                case Phase.Arriving: v.goal = Berth(v, v.to); if (!There(v, v.ship ? 30 : 60) && !(v.to.OnSurface && There(v, 200))) return; v.phase = Phase.Docked; v.wait = random.NextFloat(35, 90); if (v.cargo != null) { g.markets.At(v.to.site.id)?.Haul(v.cargo, v.units); if (v.job == Job.Mine) Mined++; else Deliveries++; v.cargo = null; } break;
                default: v.phase = Phase.Cruise; v.goal = Lane(v.to); v.cruise = 1; break;
            }
        }

        void Watch(Vessel v)
        {
            // Somebody calls for help: the nearest free patrol goes, wherever the player is.
            var call = all.Where(x => x.UnderAttack && x.Alive && x.side == Side.Civil && x.contract == null && x.lastHitBy is Vessel p && p.Alive && p.side == Side.Pirate).OrderBy(x => math.distance(x.position, v.position)).FirstOrDefault(); if (call != null && math.distance(call.position, v.position) < HelpReach && !all.Exists(o => o != v && o.job == Job.Patrol && o.foe == call.lastHitBy)) { Engage(v, call.lastHitBy); return; }
            var seen = all.Find(x => x.side == Side.Pirate && x.Alive && x.contract == null && x.cruise <= 0 && math.distance(x.position, v.position) < 9000); if (seen != null) { Engage(v, seen); return; } if (g.fighter.Wanted && !g.Docked && !g.hiding.Unremarkable && math.distance(g.fighter.At, v.position) < 9000 && g.ship.cruise != Ships.CruiseState.Active) { Engage(v, g.fighter); return; }
            if (v.phase == Phase.Cruise) { if (v.cruise <= 0) { if (There(v, 1500)) { v.phase = Phase.Watching; v.wait = random.NextFloat(30, 80); } else v.cruise = 1; } return; } if (v.phase != Phase.Watching) { v.phase = Phase.Watching; v.wait = 10; } if (v.wait > 0) { if (There(v, 90)) v.goal = v.position + (double3)random.NextFloat3Direction() * 1100; return; } v.body.Restore(); Go(v, Beat(), Phase.Cruise);
        }

        void Prowl(Vessel v)
        {
            if (v.leader != null) { if (v.leader.gone) v.leader = null; else { if (v.leader.foe != null && v.leader.phase != Phase.Fleeing) Engage(v, v.leader.foe); else if (v.cruise <= 0) { v.goal = v.leader.position + new double3(160, 40, -120); v.phase = Phase.Lurking; if (math.distance(v.position, v.goal) > 6000) v.cruise = 1; } else v.goal = v.leader.position + new double3(160, 40, -120); return; } }
            if (v.phase != Phase.Lurking) { if (v.cruise <= 0) { v.phase = Phase.Lurking; v.wait = random.NextFloat(40, 110); } return; } if (v.cruise > 0) return; if (v.wait > 0 || !Raids) return; v.wait = 20; v.body.Restore();
            // Prey: somebody at work away from the patrols. The player too, but not all the time and not beside a port.
            if (playerSpared <= 0 && PlayerIsPrey() && random.NextFloat() < 0.35f) { playerSpared = 420; Engage(v, g.fighter); return; }
            var prey = all.Where(x => x.side == Side.Civil && x.contract == null && x.Alive && !x.Inside && x.phase != Phase.Docked && (x.phase == Phase.Mining || x.phase == Phase.Cruise) && !Guarded(x.position)).ToList(); if (prey.Count > 0) Engage(v, prey[random.NextInt(prey.Count)]);
        }
        bool Guarded(double3 p) => all.Exists(x => x.side == Side.Law && x.Alive && math.distance(x.position, p) < 12000);
        bool PlayerIsPrey() => !g.Docked && !g.boarding.Attached && !g.hiding.Unremarkable && g.docking.State == Ships.DockState.None && !g.fold.Busy && g.Seated && g.save.clock > 10 && !world.stations.Exists(s => math.distance(s.Gate, g.fighter.At) < 9000) && !Guarded(g.fighter.At);

        /// <summary>Goes for somebody: first there, then at them.</summary>
        public void Engage(Vessel v, IFighter foe) { if (foe == null || !foe.Alive) return; v.foe = foe; v.grudge = 90; bool close = math.distance(foe.At, v.position) < Interdict; v.phase = close ? Phase.Fighting : Phase.Hunting; if (!close) v.cruise = math.max(v.cruise, math.distance(foe.At, v.position) > 7000 ? 1 : 0); }
        public void StandDown(Vessel v) { v.foe = null; if (v.phase == Phase.Fighting || v.phase == Phase.Hunting) { v.phase = v.job == Job.Patrol ? Phase.Watching : v.job == Job.Raid ? Phase.Lurking : v.job == Job.Scripted ? Phase.Holding : v.trips < 0 || v.job == Job.Haul ? Phase.Cruise : Phase.Mining; v.wait = 15; v.goal = v.phase == Phase.Cruise ? Lane(v.to) : v.position; if (v.phase == Phase.Mining) v.wait = random.NextFloat(40, 90); } }

        /// <summary>A crew is sure about the player. Ships of a contract wait for its scene to decide; the others go for it if it is their trade.</summary>
        public void Found(Vessel v) { if (v.foe != null || v.boarded || v.derelict || v.contract != null) return; if (v.side == Side.Pirate && Raids && v.phase != Phase.Fleeing || v.side == Side.Law && g.fighter.Wanted) Engage(v, g.fighter); }

        /// <summary>Everything to do with an opponent. Returns true while there is one.</summary>
        bool Fight(Vessel v, float dt)
        {
            if (v.phase == Phase.Fleeing)
            {
                bool clear = v.foe == null || !v.foe.Alive || math.distance(v.foe.At, v.position) > 3000 || !v.UnderAttack && v.wait < -14; if (v.cruise > 0) { if (There(v, 1e9)) { v.phase = Phase.Lurking; v.wait = 100; } return true; } if (!v.ship) v.position += (double3)(float3)(v.heading * Vector3.forward) * v.def.flight.values.maxSpeed * dt;
                if (clear && v.job != Job.Scripted || clear && v.side == Side.Pirate) { v.foe = null; v.cruise = 1; v.goal = Hideout(); if (v.contract != null) { v.job = Job.Raid; v.contract = null; v.leader = null; } } return true;
            }
            if (v.foe == null) return false; if (!v.foe.Alive || v.foe is Vessel q && (q.gone || q.Inside) || v.foe == g.fighter && (!g.fighter.Reachable || g.boarding.On(v) || g.hiding.Quiet && v.watch.state < Alertness.Detected && !v.UnderAttack && v.phase == Phase.Fighting)) { StandDown(v); return false; }
            double d = math.distance(v.foe.At, v.position); if (v.phase == Phase.Hunting)
            {
                bool lost = v.foe == g.fighter && g.hiding.Quiet && !v.watch.Sees; if (lost && v.watch.state == Alertness.Undetected) { StandDown(v); return false; } v.goal = lost ? v.watch.lastSeen : v.foe.At; if (lost) d = math.distance(v.goal, v.position); /* a silent ship is looked for where it was last */ if (v.foe is Vessel t && d < Interdict && t.cruise > 0) { t.cruise = 0; t.velocity = 0; } if (d < Interdict || v.cruise <= 0 && d < 7000) { v.cruise = 0; v.phase = Phase.Fighting; v.wait = 0; if (v.ship) v.ship.state.velocity = math.mul(v.ship.state.rotation, new float3(0, 0, v.def.flight.values.maxSpeed)); return true; } if (v.cruise <= 0) v.cruise = 1; if (v.foe == g.fighter && g.ship.cruise == Ships.CruiseState.Active && v.wait < GiveUp) StandDown(v); return true;
            }
            if (v.phase != Phase.Fighting) { v.phase = Phase.Fighting; v.wait = 0; } if (d > 9000) { if (v.side == Side.Civil || v.grudge < 0 || v.job == Job.Scripted && v.foe != g.fighter) { StandDown(v); return false; } v.phase = Phase.Hunting; v.cruise = 1; if (v.foe == g.fighter) v.wait = GiveUp + LostAfter; /* a chase into cruise is soon given up */ return true; }
            if (v.foe is Vessel o && o.cruise > 0 && d < Interdict && v.side == Side.Pirate) { o.cruise = 0; } if (!v.ship) { if (v.side == Side.Pirate && !v.prize && v.body.HullShare < 0.28f) v.phase = Phase.Fleeing; else if (d > 900) v.position += (v.foe.At - v.position) / d * v.def.flight.values.maxSpeed * dt; } if (v.side == Side.Civil && !v.UnderAttack) { StandDown(v); return false; } return true;
        }

        // ------------------------------------------------------------------ what happens to them
        void OnHurt(Vessel v, IFighter by)
        {
            if (by == null) return; if (by == g.fighter && !v.derelict) v.watch.Alarm(g.ship.WorldPosition); if (v.derelict) return; if (by == g.fighter && v.side != Side.Pirate) { g.fighter.Offend(v); if (v.side == Side.Law) { if (!g.fighter.Wanted) return; /* a stray round: they warn, they do not shoot back */ Engage(v, by); } } bool first = v.foe == null || !v.foe.Alive; if (!v.reported) { v.reported = true; Attacks++; Attacked?.Invoke(v, by); }
            if (v.phase == Phase.Fleeing) return; if (v.cruise > 0) v.cruise = 0; if (first || v.side == Side.Pirate && by == g.fighter && !(v.foe is GameFighter) && random.NextFloat() < 0.25f) { v.foe = by; v.grudge = 60; if (v.phase != Phase.Fighting) { v.phase = Phase.Fighting; v.wait = 0; } }
            foreach (var w in all) if (w != v && w.side == v.side && w.side != Side.Civil && w.foe == null && w.Alive && math.distance(w.position, v.position) < 6000) Engage(w, by);
        }

        /// <summary>The crew takes to the boats: no explosion, and everything that still works is left behind.</summary>
        public void Strand(Vessel v, IFighter by) { if (!v.Alive) return; v.stranded = true; v.gone = true; OnLost(v, by); }

        void OnLost(Vessel v, IFighter by)
        {
            Destroyed++; if (v.ship && !v.stranded) g.fx.Explosion(v.ship.transform.position, v.velocity, v.Radius); if (v.ship && !v.stranded) g.audioDirector.combat.Exploded(v.ship.transform.position, v.Radius); Lost?.Invoke(v, by); foreach (var w in all) if (w.foe == v) { w.foe = null; if (w.phase == Phase.Fighting || w.phase == Phase.Hunting) StandDown(w); }
            foreach (var s in all) if (s.side == Side.Civil && s.reported && s.Alive && s.lastHitBy == v && !all.Exists(p => p != v && p.Alive && p.foe == s)) { s.reported = false; if (by == g.fighter) { s.playerHelped = true; } Rescues++; Saved?.Invoke(s); s.playerHelped = false; }
        }
    }
}
