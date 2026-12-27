using System.Collections.Generic;
using System.Linq;
using HumanityScattered.Data;
using HumanityScattered.Economy;
using HumanityScattered.Space;
using Unity.Mathematics;
using UnityEngine;

namespace HumanityScattered.Combat
{
    /// <summary>
    /// Plays out security contracts with ships of the ordinary traffic. A scene exists only while the player is near its place;
    /// whoever flies away, jumps or loads a saved game finds it again from the start, so no contract can be stuck half done.
    /// </summary>
    public sealed class Missions
    {
        public const double Wake = 30000, Sleep = 90000; const float WaveGap = 14; const double Company = 80000; const float Dawdle = 400, Pressed = 15; /* seconds */ const double Alongside = 3000;
        sealed class Scene { public Contract c; public readonly List<Vessel> foes = new List<Vessel>(), wards = new List<Vessel>(); public int stage, wave; public float t; public double3 place; }
        readonly Game g; readonly Dictionary<string, Scene> scenes = new Dictionary<string, Scene>(); readonly Dictionary<string, NavTarget> marks = new Dictionary<string, NavTarget>(); Traffic traffic => g.traffic; float next;
        public Missions(Game game) { g = game; }
        public bool Active(Contract c) => scenes.ContainsKey(c.id); public int FoesLeft(Contract c) => scenes.TryGetValue(c.id, out var s) ? s.foes.Count(v => v.Alive) : c.foes; public int Stage(Contract c) => scenes.TryGetValue(c.id, out var s) ? s.stage : -1; public Vessel Ward(Contract c) => scenes.TryGetValue(c.id, out var s) ? s.wards.Find(v => v.Alive) : null; public Vessel Prize(Contract c) => scenes.TryGetValue(c.id, out var s) ? s.foes.Find(v => v.prize) : null;

        bool Here(Contract c) => g.system.Site(c.origin); Station From(Contract c) => g.world.Find(c.origin); Station To(Contract c) => g.world.Find(c.destination);
        double3 Place(Contract c) => c.kind == ContractKind.Escort ? traffic.Lane(From(c)) : c.Place;

        /// <summary>All scenes end: another system, a loaded game.</summary>
        public void NewSystem() { scenes.Clear(); marks.Clear(); foreach (var c in Contracts.Open(g.save).Where(c => c.Security && Here(c))) Mark(c); }

        /// <summary>Puts the place of a contract on the chart. The mark follows a ship that is escorted.</summary>
        public NavTarget Mark(Contract c)
        {
            if (!Here(c)) return null; if (marks.TryGetValue(c.id, out var t)) return t; t = new NavTarget { name = Title(c), kind = "CONTRACT", description = Brief(c), position = Place(c), radius = 60, arrival = c.kind == ContractKind.Protection ? 1500 : 2200 }; marks[c.id] = t; g.world.targets.Add(t); g.NewTargets(); return t;
        }
        static string Title(Contract c) => c.kind switch { ContractKind.Bounty => c.foe, ContractKind.Warship => c.foe, ContractKind.Protection => "Guard post", _ => c.ward };

        public static string Describe(Contract c, GameAssets a) => c.kind switch { ContractKind.Bounty => $"Bounty: {c.foe}", ContractKind.Escort => $"Escort {c.ward} to {a.Site(c.destination).displayName}", ContractKind.Protection => "Protect the diggers in the belt", ContractKind.Warship => Order(c.Goal) + " the " + c.foe.Replace("The ", ""), _ => $"Help the {c.ward}" };
        static string Order(Objective o) => o switch { Objective.Propulsion => "Stop", Objective.Weapons => "Disarm", Objective.Sensors => "Blind", _ => "Destroy" };
        /// <summary>What a warship contract pays when the ship was blown up although the client wanted her in one piece.</summary>
        public const double Blunt = 0.6;
        public static string Brief(Contract c) => c.kind switch
        {
            ContractKind.Warship => c.Goal switch { Objective.Propulsion => "Knock out her main engines so that she can be boarded by people who are paid for that.", Objective.Weapons => "Silence every turret she has. The rest is somebody else's business.", Objective.Sensors => "Destroy her fire control arrays. A blind ship cannot threaten a port.", _ => "She has been warned. Destroy her, or shoot her up until the crew leaves." } + (c.Goal == Objective.Destroy ? "" : " If she blows up instead, the client pays 60 percent.") + " Scan her first [R], pick a system [U], and stay where her guns do not reach. What still works afterwards is yours to salvage.",
            ContractKind.Bounty => c.foes > 1 ? $"{c.foe} was last seen out there with {(c.foes == 2 ? "a wingman" : c.foes - 1 + " wingmen")}. Only {c.foe} is worth money." : $"{c.foe} was last seen out there, alone. The bounty is paid when the ship is gone.",
            ContractKind.Escort => $"The {c.ward} waits outside the port. Stay with her, and keep raiders off her until she arrives.", ContractKind.Protection => "Two diggers are working a rich patch and have been threatened. Stay until nobody comes any more.", _ => $"The {c.ward} is under attack and cannot run. Drive the raiders off before she breaks up."
        };

        void End(Contract c, bool keepFoes = true)
        {
            if (scenes.TryGetValue(c.id, out var s)) { foreach (var v in s.foes) if (v.Alive) { v.contract = null; v.prize = false; v.job = Job.Raid; v.leader = null; if (!keepFoes || !v.ship) traffic.Remove(v); else { v.foe = null; v.phase = Phase.Fleeing; } } foreach (var w in s.wards) if (w.Alive) { w.contract = null; w.job = Job.Haul; w.from = From(c); w.to = To(c) ?? From(c); w.phase = Phase.Cruise; w.goal = traffic.Lane(w.to); w.cruise = 1; w.foe = null; if (!w.ship) traffic.Remove(w); } scenes.Remove(c.id); }
        }
        void Unmark(Contract c) { if (!marks.TryGetValue(c.id, out var t)) return; marks.Remove(c.id); g.world.targets.Remove(t); if (g.target == t) g.target = g.world.TargetOf(g.station) ?? g.targets[0]; g.NewTargets(); }

        public void Tick(float dt)
        {
            next -= dt; foreach (var s in scenes.Values.ToArray()) if (!s.c.Open) { End(s.c); Unmark(s.c); } foreach (var id in marks.Keys.ToArray()) { var c = Contracts.Find(g.save, id); if (c == null || !c.Open) { if (c != null) Unmark(c); else marks.Remove(id); } }
            if (next <= 0) { next = 0.5f; foreach (var c in Contracts.Open(g.save).Where(c => c.Security).ToArray()) { if (!Here(c)) continue; var mark = Mark(c); double d = math.distance(g.ship.WorldPosition, scenes.TryGetValue(c.id, out var on) ? on.place : Place(c)); if (on == null && d < (c.kind == ContractKind.Escort ? 14000 : Wake) && (c.kind != ContractKind.Escort || g.Tracked == c) && !g.fold.Busy) Start(c); else if (on != null && d > (c.kind == ContractKind.Escort ? 600000 : Sleep)) { End(c, false); mark.position = Place(c); } } }
            foreach (var s in scenes.Values.ToArray()) if (s.c.Open) { s.t += dt; Play(s); }
        }

        void Start(Contract c)
        {
            var s = new Scene { c = c, place = Place(c) }; scenes[c.id] = s; var r = new Unity.Mathematics.Random(math.hash(new int2(c.id.GetHashCode(), 5)) | 1); switch (c.kind)
            {
                case ContractKind.Warship: { var w = traffic.Add(c.vessel, Side.Pirate, Job.Scripted, c.Place, c.foe); w.contract = c.id; w.prize = true; w.phase = Phase.Holding; w.skill = c.difficulty >= 4 ? 0.6f : 0.42f; s.foes.Add(w); for (int i = 1; i < c.foes; i++) Foe(s, "raider", c.Place + new double3(260, 80 * i, -300), false); break; }
                case ContractKind.Bounty: for (int i = 0; i < c.foes; i++) Foe(s, i == 0 ? c.difficulty >= 3 ? "brute" : "raider" : "raider", c.Place + (double3)r.NextFloat3Direction() * (i == 0 ? 60 : 350), i == 0); break;
                case ContractKind.Escort: Ward(s, "hauler", Place(c), c.ward); break;
                case ContractKind.Protection: for (int i = 0; i < 2; i++) { var w = Ward(s, "digger", c.Place + new double3(300 * i - 150, 60 * i, 200), i == 0 ? "Digger " + c.ward.Split(' ')[0] : "Digger Two"); w.phase = Phase.Mining; } break;
                default: { var w = Ward(s, "hauler", c.Place, c.ward); w.body.shield = 0; w.body.hull *= 0.75f; for (int i = 0; i < c.foes; i++) Attack(Foe(s, i == 2 ? "brute" : "raider", c.Place + (double3)r.NextFloat3Direction() * 1300, false), w); break; }
            }
        }

        Vessel Foe(Scene s, string def, double3 at, bool prize) { var v = traffic.Add(def, Side.Pirate, Job.Scripted, at, prize ? s.c.foe : null); v.contract = s.c.id; v.prize = prize; v.phase = Phase.Holding; v.skill = math.saturate(0.22f + 0.13f * s.c.difficulty); s.foes.Add(v); return v; }
        /// <summary>Somebody to look after. Sturdier than an ordinary freighter, so there is time to do something about it.</summary>
        Vessel Ward(Scene s, string def, double3 at, string name) { var v = traffic.Add(def, Side.Civil, Job.Scripted, at, name); v.contract = s.c.id; v.phase = Phase.Holding; v.body.hullMax *= 1.6f; v.body.hull = v.body.hullMax; v.skill = 0.2f; s.wards.Add(v); return v; }
        void Attack(Vessel v, IFighter foe) => traffic.Engage(v, foe);

        void Play(Scene s)
        {
            var c = s.c; double d = math.distance(g.ship.WorldPosition, s.place); bool clear = !s.foes.Exists(v => v.Alive && v.contract == c.id); var mark = marks[c.id]; var player = g.fighter; if (c.kind != ContractKind.Bounty && s.wards.Count > 0 && !s.wards.Exists(w => w.Alive)) { Lost(c, c.kind == ContractKind.Protection ? "THE DIGGERS ARE GONE" : $"WE LOST THE {c.ward.ToUpperInvariant()}"); return; }
            switch (c.kind)
            {
                case ContractKind.Warship:
                    var big = s.foes[0]; mark.position = s.place = big.position; if (!big.Alive) { if (big.stranded || c.Goal == Objective.Destroy) Won(c, $"THE {c.foe.ToUpperInvariant().Replace("THE ", "")} IS OUT OF THE WAR"); else Won(c, $"THE {c.foe.ToUpperInvariant().Replace("THE ", "")} IS GONE. NOT WHAT THEY ASKED FOR", Blunt); return; }
                    if (big.systems.Reached(c.Goal) || big.systems.Crippled) { s.t = s.stage < 2 ? 0 : s.t; s.stage = 2; big.holdFire = true; big.foe = null; big.phase = Phase.Holding; if (s.t > 3) { traffic.Strand(big, player); Won(c, $"THE {c.foe.ToUpperInvariant().Replace("THE ", "")} STRIKES HER COLOURS. THE CREW IS LEAVING"); } return; }
                    if (s.stage == 0 && (d < 7000 && player.Reachable || s.foes.Exists(v => v.UnderAttack))) { s.stage = 1; foreach (var v in s.foes) if (v.Alive) Attack(v, player); g.Companion("warship_seen", $"THAT IS THE {c.foe.ToUpperInvariant().Replace("THE ", "")}. SCAN HER BEFORE WE GET CLOSE", 7, 1); }
                    else if (s.stage == 1 && player.Reachable) foreach (var v in s.foes) if (v.Alive && v.foe == null && v.contract == c.id && math.distance(v.position, player.At) < 9000) Attack(v, player); break;
                case ContractKind.Bounty:
                    var p = s.foes.Find(v => v.prize); if (p == null || !p.Alive) { Won(c, $"{c.foe.ToUpperInvariant()} IS DOWN"); return; } mark.position = s.place = p.position; if (s.stage == 0 && (d < 6500 && player.Reachable || s.foes.Exists(v => v.UnderAttack))) { s.stage = 1; foreach (var v in s.foes) if (v.Alive) Attack(v, player); g.Companion("bounty_seen", $"THAT IS {c.foe.ToUpperInvariant()}. THEY HAVE SEEN US", 6, 1); }
                    else if (s.stage == 1 && player.Reachable) foreach (var v in s.foes) if (v.Alive && v.foe == null && v.contract == c.id && math.distance(v.position, player.At) < 9000) Attack(v, player); break;
                case ContractKind.Escort:
                    var w = s.wards[0]; mark.position = s.place = w.position; if ((s.stage == 1 || s.stage == 4) && d > Company) w.cruise = math.min(w.cruise, Dawdle); /* she waits for her escort instead of leaving it behind */ if (s.stage == 0 && d < 3000) { s.stage = 1; s.t = 0; g.Companion("escort_start", $"THE {c.ward.ToUpperInvariant()} IS READY TO GO. STAY WITH HER", 6); w.goal = Middle(c); w.phase = Phase.Cruise; w.cruise = 1; }
                    else if (s.stage == 1 && w.cruise <= 0 && math.distance(w.position, w.goal) < 3000) { s.stage = 2; s.t = 0; w.phase = Phase.Holding; w.goal = w.position; g.Companion("escort_stop", $"SOMETHING PULLED THE {c.ward.ToUpperInvariant()} OUT OF CRUISE. CATCH UP", 7, 1); }
                    else if (s.stage == 2 && (d < 8000 || s.t > 75)) { s.stage = 3; s.t = 0; for (int i = 0; i < c.foes; i++) { var v = Foe(s, i == 2 ? "brute" : "raider", w.position + (double3)new float3(math.cos(i * 2.4f), 0.25f, math.sin(i * 2.4f)) * 3200, false); if (i == 0 || !player.Reachable || d > 9000) Attack(v, w); else Attack(v, player); } g.Companion("escort_raid", $"{c.foes} RAIDERS, COMING FOR THE {c.ward.ToUpperInvariant()}", 6, 1); }
                    else if (s.stage == 3) { Keep(s, w); if (!clear) break; s.stage = 4; w.foe = null; w.goal = traffic.Lane(To(c)); w.phase = Phase.Cruise; w.cruise = 1; g.Companion("escort_clear", $"ALL CLEAR. THE {c.ward.ToUpperInvariant()} IS UNDER WAY AGAIN", 6); }
                    else if (s.stage == 4) { if (w.cruise <= 0 && math.distance(w.position, w.goal) < 2500) Won(c, $"THE {c.ward.ToUpperInvariant()} HAS ARRIVED"); else if (w.cruise <= 0) w.cruise = 1; } break;
                case ContractKind.Protection:
                    if (s.stage == 0) { if (d < 5000) { s.stage = 1; s.t = 0; g.Companion("guard_start", "THE DIGGERS ARE GLAD TO SEE US. KEEP WATCH", 6); } } else if (s.stage == 1) { if (s.t < WaveGap) break; int n = math.max(1, s.wave == 0 ? c.foes / 2 : c.foes - c.foes / 2); s.wave++; s.stage = 2; for (int i = 0; i < n; i++) { var v = Foe(s, "raider", s.place + (double3)new float3(math.cos(s.wave * 2 + i), 0.15f, math.sin(s.wave * 2 + i)) * 5200, false); Attack(v, i == 0 ? s.wards.Find(x => x.Alive) : player.Reachable ? player : (IFighter)s.wards.Find(x => x.Alive)); } g.Companion("guard_wave", $"CONTACTS. {(n == 1 ? "ONE RAIDER" : n + " RAIDERS")}, COMING IN FAST", 6, 1); }
                    else { Keep(s, s.wards.Find(x => x.Alive)); if (!clear) break; if (s.wave >= 2) Won(c, "THE DIGGERS CAN WORK IN PEACE"); else { s.stage = 1; s.t = 0; } } break;
                default:
                    var h = s.wards[0]; mark.position = s.place = h.position; if (s.stage == 0 && d < 9000) { s.stage = 1; g.Companion("distress_near", $"THE {c.ward.ToUpperInvariant()} IS STILL THERE. {FoesLeft(c)} RAIDERS AROUND HER", 6, 1); bool stays = true; foreach (var v in s.foes) if (v.Alive) { if (!stays && player.Reachable) Attack(v, player); stays = false; } /* help draws the others off her */ }
                    if (s.stage == 1 && d < Alongside) { s.stage = 2; s.t = 0; } if (s.stage < 2) h.body.hull = math.max(h.body.hull, h.body.hullMax * 0.55f); /* two guns would finish her in half a minute: she holds out until help is alongside */
                    else if (player.Reachable && d < 9000) foreach (var v in s.foes) if (v.Alive && v.foe == h && v.phase != Phase.Fleeing && (s.t > Pressed || v.lastHitBy == player)) Attack(v, player); /* and nobody can go on robbing her with a fighter behind them */
                    Keep(s, h); if (clear) Won(c, $"THE {c.ward.ToUpperInvariant()} IS SAFE"); break;
            }
        }

        /// <summary>Raiders without a target look for the next one.</summary>
        void Keep(Scene s, Vessel ward) { foreach (var v in s.foes) if (v.Alive && v.contract == s.c.id && v.foe == null && v.phase != Phase.Fleeing) Attack(v, ward != null && ward.Alive ? ward : (IFighter)g.fighter); }

        /// <summary>Half way, but never inside something.</summary>
        double3 Middle(Contract c)
        {
            double3 a = traffic.Lane(From(c)), b = traffic.Lane(To(c)); float at = 0.4f; for (int i = 0; i < 8; i++) { double3 p = math.lerp(a, b, at); bool free = true; foreach (var x in g.view.bodies) free &= math.distance(p, x.position) > x.radius * 2.2; if (free) return p; at = at < 0.5f ? at - 0.06f : at + 0.06f; } return math.lerp(a, b, 0.06f);
        }

        void Won(Contract c, string what, double share = 1) { End(c); Unmark(c); if (!Contracts.Complete(g.save, g.assets, c, share < 1 ? "Done, roughly" : "Done", share)) return; g.Companion("security_paid", $"{what}. {c.reward:#,0} CREDITS PAID", 8, 1); g.audioDirector.Play("ui.trade"); g.Save(); }
        void Lost(Contract c, string what) { End(c); Unmark(c); Contracts.Fail(g.save, c, "Lost", g.assets); g.Companion("security_failed", $"{what}. THE CONTRACT HAS FAILED", 8, 1); g.audioDirector.Play("warn.caution"); g.Save(); }
        (string, string, string) Large(Contract c)
        {
            var v = scenes[c.id].foes[0]; string order = Order(c.Goal).ToUpperInvariant() + " THE " + c.foe.ToUpperInvariant().Replace("THE ", ""); if (v.systems.all.All(x => x.detail == 0)) return ("scan", order, "[H] targets her, [R] scans her"); if (c.Goal == Objective.Destroy) return ("kill", order, $"Hull {v.body.HullShare * 100:0} percent. [U] picks a system"); var (done, of) = v.systems.Progress(c.Goal); return ("part" + done, order, $"{(c.Goal == Objective.Propulsion ? "Main engines" : c.Goal == Objective.Weapons ? "Turrets" : "Sensor arrays")} out of action: {done} of {of}. [U] picks a system");
        }
        /// <summary>The player was shot down: everything goes back to the beginning.</summary>
        public void Reset() { foreach (var s in scenes.Values.ToArray()) { End(s.c, false); if (marks.TryGetValue(s.c.id, out var m)) m.position = Place(s.c); } }

        /// <summary>What to do next, and where.</summary>
        public WorkStep Step(Contract c)
        {
            var sys = g.assets.SystemOf(c.origin); if (sys != g.system) return new WorkStep { key = "fold", text = $"FOLD TO {sys.displayName.ToUpperInvariant()}", detail = Describe(c, g.assets), system = sys }; var m = Mark(c); int st = Stage(c), left = FoesLeft(c); string many = left == 1 ? "1 RAIDER LEFT" : left + " RAIDERS LEFT"; if (c.kind == ContractKind.Escort || c.kind == ContractKind.Distress) { var w = Ward(c); if (w != null) many += $", HER HULL AT {w.body.HullShare * 100:0}%"; } (string key, string text, string detail) = c.kind switch
            {
                ContractKind.Warship => st < 1 ? ("find", $"FIND THE {c.foe.ToUpperInvariant().Replace("THE ", "")}", "Fly to her last known position") : st == 2 ? ("yield", "SHE IS GIVING UP", "Keep clear") : Large(c),
                ContractKind.Bounty => st < 1 ? ("find", $"FIND {c.foe.ToUpperInvariant()}", "Fly to the last known position") : ("kill", $"DESTROY {c.foe.ToUpperInvariant()}", left > 1 ? $"{left - 1} in company. [H] targets the nearest" : "[H] targets the nearest hostile"),
                ContractKind.Escort => st < 1 ? ("meet", $"MEET THE {c.ward.ToUpperInvariant()}", "She waits outside the port") : st == 1 ? ("follow", $"FOLLOW THE {c.ward.ToUpperInvariant()}", "Cruise after her") : st == 2 ? ("catch", $"CATCH UP WITH THE {c.ward.ToUpperInvariant()}", "She has dropped out of cruise") : st == 3 ? ("fight", $"PROTECT THE {c.ward.ToUpperInvariant()}", many) : ("arrive", $"SEE THE {c.ward.ToUpperInvariant()} HOME", $"To {g.assets.Site(c.destination).displayName}"),
                ContractKind.Protection => st < 1 ? ("post", "JOIN THE DIGGERS", "In the belt, close to the port") : st == 1 ? ("watch", "KEEP WATCH OVER THE DIGGERS", scenes[c.id].wave == 0 ? "First visitors expected soon" : "One more wave expected") : ("fight" + scenes[c.id].wave, "PROTECT THE DIGGERS", many),
                _ => st < 1 ? ("hurry", $"REACH THE {c.ward.ToUpperInvariant()}", "She is under attack") : ("fight", $"DRIVE OFF THE RAIDERS", many)
            };
            return new WorkStep { key = key, text = text, detail = detail, target = m };
        }
    }
}
