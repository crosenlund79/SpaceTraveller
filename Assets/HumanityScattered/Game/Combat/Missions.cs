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
        static string Title(Contract c) => c.kind switch { ContractKind.Bounty => c.foe, ContractKind.Warship => c.foe, ContractKind.Protection => "Guard post", ContractKind.Retrieval => c.foe, ContractKind.Intelligence => c.foe, ContractKind.Sabotage => c.foe, _ => c.ward };

        public static string Describe(Contract c, GameAssets a) => c.kind switch { ContractKind.Bounty => $"Bounty: {c.foe}", ContractKind.Escort => $"Escort {c.ward} to {a.Site(c.destination).displayName}", ContractKind.Protection => "Protect the diggers in the belt", ContractKind.Warship => Order(c.Goal) + " the " + Bare(c), ContractKind.Retrieval => $"Take the {Item(c, a)} from the {Bare(c)}", ContractKind.Intelligence => $"Copy the records of the {Bare(c)}", ContractKind.Sabotage => $"Cut the power of the {Bare(c)}", ContractKind.Recovery => $"Recover the {Item(c, a)} from the {c.ward}", _ => $"Help the {c.ward}" };
        static string Bare(Contract c) => (c.foe != "" ? c.foe : c.ward).Replace("The ", ""); static string Item(Contract c, GameAssets a) => a.Module(c.item)?.displayName ?? "equipment";
        static string Order(Objective o) => o switch { Objective.Propulsion => "Stop", Objective.Weapons => "Disarm", Objective.Sensors => "Blind", _ => "Destroy" };
        /// <summary>What a warship contract pays when the ship was blown up although the client wanted her in one piece.</summary>
        public const double Blunt = 0.6;
        public static string Brief(Contract c) => c.kind switch
        {
            ContractKind.Warship => c.Goal switch { Objective.Propulsion => "Knock out her main engines so that she can be boarded by people who are paid for that.", Objective.Weapons => "Silence every turret she has. The rest is somebody else's business.", Objective.Sensors => "Destroy her fire control arrays. A blind ship cannot threaten a port.", _ => "She has been warned. Destroy her, or shoot her up until the crew leaves." } + (c.Goal == Objective.Destroy ? "" : " If she blows up instead, the client pays 60 percent.") + " Scan her first [R], pick a system [U], and stay where her guns do not reach. What still works afterwards is yours to salvage.",
            ContractKind.Bounty => c.foes > 1 ? $"{c.foe} was last seen out there with {(c.foes == 2 ? "a wingman" : c.foes - 1 + " wingmen")}. Only {c.foe} is worth money." : $"{c.foe} was last seen out there, alone. The bounty is paid when the ship is gone.",
            ContractKind.Escort => $"The {c.ward} waits outside the port. Stay with her, and keep raiders off her until she arrives.", ContractKind.Retrieval => "It was stolen and it is aboard her. Get close without being seen, board her, take it out of its cradle, and bring it back here. If she goes down, it goes with her." + Quietly, ContractKind.Intelligence => "Her log says who pays her. Board her unseen, copy the records at the checkpoint, and come back. Shooting her up first makes the crew wipe them." + Quietly, ContractKind.Sabotage => "Prepare every power coupling in her engineering room to fail. When you have let go of her, her drive and shield die. If you would rather blow her up, the client pays 60 percent." + Quietly, ContractKind.Recovery => "She was given up and drifts without power. Her strongroom still holds something the owners want back. Somebody left the guard switched on" + (c.foes > 0 ? ", and at least one raider has heard of her too." : ".") + " Scan her for the boarding port.",
                ContractKind.Protection => "Two diggers are working a rich patch and have been threatened. Stay until nobody comes any more.", _ => $"The {c.ward} is under attack and cannot run. Drive the raiders off before she breaks up."
        };

        const string Quietly = " Silent running [Z] and a scan [R] from outside her sensors are the way to begin.";

        void End(Contract c, bool keepFoes = true)
        {
            if (scenes.TryGetValue(c.id, out var s)) { foreach (var v in s.foes) if (v.Alive) { v.contract = null; v.prize = false; v.job = Job.Raid; v.leader = null; if (!keepFoes || !v.ship) traffic.Remove(v); else if (v.systems != null && v.systems.Thrust <= 0) { v.foe = null; v.job = Job.Scripted; v.phase = Phase.Holding; v.goal = v.position; } else { v.foe = null; v.phase = Phase.Fleeing; } } foreach (var w in s.wards) if (w.derelict) { w.contract = null; if (!w.ship) traffic.Remove(w); } else if (w.Alive) { w.contract = null; w.job = Job.Haul; w.from = From(c); w.to = To(c) ?? From(c); w.phase = Phase.Cruise; w.goal = traffic.Lane(w.to); w.cruise = 1; w.foe = null; if (!w.ship) traffic.Remove(w); } scenes.Remove(c.id); }
        }
        void Unmark(Contract c) { if (!marks.TryGetValue(c.id, out var t)) return; marks.Remove(c.id); g.world.targets.Remove(t); if (g.target == t) g.target = g.world.TargetOf(g.station) ?? g.targets[0]; g.NewTargets(); }

        public void Tick(float dt)
        {
            next -= dt; foreach (var s in scenes.Values.ToArray()) if (!s.c.Open) { End(s.c); Unmark(s.c); } foreach (var id in marks.Keys.ToArray()) { var c = Contracts.Find(g.save, id); if (c == null || !c.Open) { if (c != null) Unmark(c); else marks.Remove(id); } }
            if (next <= 0) { next = 0.5f; foreach (var c in Contracts.Open(g.save).Where(c => c.Security).ToArray()) { if (!Here(c)) continue; var mark = Mark(c); double d = math.distance(g.ship.WorldPosition, scenes.TryGetValue(c.id, out var on) ? on.place : Place(c)); if (on == null && !(c.Boarding && c.step > 0 && c.kind != ContractKind.Sabotage) && d < (c.kind == ContractKind.Escort ? 14000 : Wake) && (c.kind != ContractKind.Escort || g.Tracked == c) && !g.fold.Busy) Start(c); else if (on != null && d > (c.kind == ContractKind.Escort ? 600000 : Sleep)) { End(c, false); mark.position = Place(c); } } }
            foreach (var s in scenes.Values.ToArray()) if (s.c.Open) { s.t += dt; Play(s); }
        }

        void Start(Contract c)
        {
            var s = new Scene { c = c, place = Place(c) }; scenes[c.id] = s; var r = new Unity.Mathematics.Random(math.hash(new int2(c.id.GetHashCode(), 5)) | 1); switch (c.kind)
            {
                case ContractKind.Warship: { var w = traffic.Add(c.vessel, Side.Pirate, Job.Scripted, c.Place, c.foe); w.contract = c.id; w.prize = true; w.phase = Phase.Holding; w.skill = c.difficulty >= 4 ? 0.6f : 0.42f; s.foes.Add(w); for (int i = 1; i < c.foes; i++) Foe(s, "raider", c.Place + new double3(260, 80 * i, -300), false); break; }
                case ContractKind.Retrieval: case ContractKind.Intelligence: case ContractKind.Sabotage:
                    { var w = traffic.Add(c.vessel, Side.Pirate, Job.Scripted, c.Place, c.foe); w.contract = c.id; w.prize = true; w.phase = Phase.Holding; w.skill = 0.45f; s.foes.Add(w); for (int i = 1; i < c.foes; i++) Round(Foe(s, "raider", c.Place + new double3(1500, 120, 0), false), c.Place, 1500, i); break; }
                case ContractKind.Recovery:
                    { var w = Ward(s, "hauler", c.Place, c.ward); w.derelict = true; w.body.shield = 0; w.body.shieldMax = 0; w.body.hull = w.body.hullMax * 0.5f; w.velocity = 0; w.heading = Quaternion.Euler(r.NextFloat(-25, 25), r.NextFloat(0, 360), r.NextFloat(-30, 30)); for (int i = 0; i < c.foes; i++) Round(Foe(s, "raider", c.Place + new double3(0, 200, 2600), false), c.Place, 2600, i); break; }
                case ContractKind.Bounty: for (int i = 0; i < c.foes; i++) Foe(s, i == 0 ? c.difficulty >= 3 ? "brute" : "raider" : "raider", c.Place + (double3)r.NextFloat3Direction() * (i == 0 ? 60 : 350), i == 0); break;
                case ContractKind.Escort: Ward(s, "hauler", Place(c), c.ward); break;
                case ContractKind.Protection: for (int i = 0; i < 2; i++) { var w = Ward(s, "digger", c.Place + new double3(300 * i - 150, 60 * i, 200), i == 0 ? "Digger " + c.ward.Split(' ')[0] : "Digger Two"); w.phase = Phase.Mining; } break;
                default: { var w = Ward(s, "hauler", c.Place, c.ward); w.body.shield = 0; w.body.hull *= 0.75f; for (int i = 0; i < c.foes; i++) Attack(Foe(s, i == 2 ? "brute" : "raider", c.Place + (double3)r.NextFloat3Direction() * 1300, false), w); break; }
            }
        }

        Vessel Foe(Scene s, string def, double3 at, bool prize) { var v = traffic.Add(def, Side.Pirate, Job.Scripted, at, prize ? s.c.foe : null); v.contract = s.c.id; v.prize = prize; v.phase = Phase.Holding; v.skill = math.saturate(0.22f + 0.13f * s.c.difficulty); s.foes.Add(v); return v; }
        /// <summary>Somebody to look after. Sturdier than an ordinary freighter, so there is time to do something about it.</summary>
        Vessel Ward(Scene s, string def, double3 at, string name) { var v = traffic.Add(def, Side.Civil, Job.Scripted, at, name); v.contract = s.c.id; v.phase = Phase.Holding; v.body.hullMax *= 1.6f; v.body.hull = v.body.hullMax; v.skill = 0.2f; s.wards.Add(v); return v; }
        /// <summary>Somebody who keeps going round a place at a distance.</summary>
        static void Round(Vessel v, double3 place, double far, int n) { v.beat = new double3[6]; for (int i = 0; i < 6; i++) { double a = (i + n * 2) * math.PI_DBL / 3; v.beat[i] = place + new double3(math.cos(a) * far, 220 * math.sin(a * 2), math.sin(a) * far); } v.beatAt = 0; v.position = v.beat[5]; v.goal = v.beat[0]; }
        /// <summary>Goes on to the next point while nothing is wrong.</summary>
        static void Walk(Scene s) { foreach (var v in s.foes) if (v.Alive && v.beat != null && v.foe == null && v.phase == Phase.Holding && v.watch.state < Alertness.Investigating) { if (math.distance(v.position, v.beat[v.beatAt]) < 260) v.beatAt = (v.beatAt + 1) % v.beat.Length; v.goal = v.beat[v.beatAt]; } }
        /// <summary>Somebody of this scene is sure of the player, or has been shot at.</summary>
        static bool Noticed(Scene s) => s.foes.Exists(v => v.Alive && !v.boarded && (v.watch.state == Alertness.Detected || v.UnderAttack));
        /// <summary>Whoever has found the player tells the others. Only those who know where to look attack.</summary>
        void Raise(Scene s) { if (!g.fighter.Reachable) return; foreach (var v in s.foes) if (v.Alive && v.contract == s.c.id && !v.boarded && v.foe == null && v.phase != Phase.Fleeing && math.distance(v.position, g.fighter.At) < 9000) { if (v.watch.state < Alertness.Detected) v.watch.Alarm(g.fighter.At); Attack(v, g.fighter); } }

        void Attack(Vessel v, IFighter foe) => traffic.Engage(v, foe);

        void Play(Scene s)
        {
            var c = s.c; double d = math.distance(g.ship.WorldPosition, s.place); bool clear = !s.foes.Exists(v => v.Alive && v.contract == c.id); var mark = marks[c.id]; var player = g.fighter; if (c.kind != ContractKind.Bounty && !(c.Boarding && c.step > 0) && s.wards.Count > 0 && !s.wards.Exists(w => w.Alive)) { Lost(c, c.kind == ContractKind.Protection ? "THE DIGGERS ARE GONE" : $"WE LOST THE {c.ward.ToUpperInvariant()}"); return; }
            switch (c.kind)
            {
                case ContractKind.Warship:
                    var big = s.foes[0]; mark.position = s.place = big.position; if (!big.Alive) { if (big.stranded || c.Goal == Objective.Destroy) Won(c, $"THE {c.foe.ToUpperInvariant().Replace("THE ", "")} IS OUT OF THE WAR"); else Won(c, $"THE {c.foe.ToUpperInvariant().Replace("THE ", "")} IS GONE. NOT WHAT THEY ASKED FOR", Blunt); return; }
                    if (big.systems.Reached(c.Goal) || big.systems.Crippled) { s.t = s.stage < 2 ? 0 : s.t; s.stage = 2; big.holdFire = true; big.foe = null; big.phase = Phase.Holding; if (s.t > 3) { traffic.Strand(big, player); Won(c, $"THE {c.foe.ToUpperInvariant().Replace("THE ", "")} STRIKES HER COLOURS. THE CREW IS LEAVING"); } return; }
                    Walk(s); if (Noticed(s)) Raise(s); if (s.stage == 0 && (d < 7000 && player.Reachable || s.foes.Exists(v => v.UnderAttack))) { s.stage = 1; g.Companion("warship_seen", $"THAT IS THE {c.foe.ToUpperInvariant().Replace("THE ", "")}. SCAN HER BEFORE WE GET CLOSE", 7, 1); } break;
                case ContractKind.Bounty:
                    var p = s.foes.Find(v => v.prize); if (p == null || !p.Alive) { Won(c, $"{c.foe.ToUpperInvariant()} IS DOWN"); return; } mark.position = s.place = p.position; if (Noticed(s)) Raise(s); if (s.stage == 0 && (d < 6500 && player.Reachable || s.foes.Exists(v => v.UnderAttack))) { s.stage = 1; g.Companion("bounty_seen", $"THAT IS {c.foe.ToUpperInvariant()}", 6, 1); } break;
                case ContractKind.Retrieval: case ContractKind.Intelligence: case ContractKind.Sabotage:
                {
                    var ship = s.foes[0]; if (c.step == 0 || c.kind == ContractKind.Sabotage) mark.position = s.place = ship.position; if (!ship.Alive) { if (c.kind == ContractKind.Sabotage) Won(c, c.step > 0 ? $"THE {Bare(c).ToUpperInvariant()} IS OUT OF THE WAR" : $"THE {Bare(c).ToUpperInvariant()} IS GONE. NOT WHAT THEY ASKED FOR", c.step > 0 ? 1 : Blunt); else if (c.step == 0) Lost(c, "WHAT THEY WANTED WENT DOWN WITH HER"); return; }
                    Walk(s); if (Noticed(s)) Raise(s); if (s.stage == 0 && d < 9500 && player.Reachable) { s.stage = 1; g.Companion("quiet_near", $"THAT IS THE {Bare(c).ToUpperInvariant()}. RUN SILENT [Z] AND SCAN HER FROM OUTSIDE", 8, 1); } if (c.kind == ContractKind.Sabotage && c.step > 0 && !g.boarding.On(ship) && !g.Down && d > Blast) Won(c, $"THE {Bare(c).ToUpperInvariant()} IS DARK"); break;
                }
                case ContractKind.Recovery:
                {
                    var ship = s.wards[0]; if (c.step == 0) mark.position = s.place = ship.position; Walk(s); if (Noticed(s)) Raise(s); if (s.stage == 0 && d < 9000) { s.stage = 1; g.Companion("derelict_near", $"THE {c.ward.ToUpperInvariant()}. NO POWER, NO ANSWER. SCAN HER FOR A WAY IN", 7, 1); } break;
                }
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

        void Won(Contract c, string what, double share = 1) { Remember(c); End(c); Unmark(c); if (!Contracts.Complete(g.save, g.assets, c, share < 1 ? "Done, roughly" : "Done", share)) return; g.Companion("security_paid", $"{what}. {c.reward:#,0} CREDITS PAID", 8, 1); g.audioDirector.Play("ui.trade"); g.Save(); }
        void Remember(Contract c) { if (scenes.TryGetValue(c.id, out var s)) foreach (var v in s.foes) g.boarding.Remember(v); }
        void Lost(Contract c, string what) { Remember(c); End(c); Unmark(c); Contracts.Fail(g.save, c, "Lost", g.assets); g.Companion("security_failed", $"{what}. THE CONTRACT HAS FAILED", 8, 1); g.audioDirector.Play("warn.caution"); g.Save(); }
        /// <summary>Metres the player has to be away before a sabotage contract counts as done.</summary>
        public const double Blast = 1200;
        /// <summary>The client gets what was asked for, over the counter of the port that gave the order.</summary>
        public void HandIn(Contract c, string site) { End(c); Unmark(c); if (!Boardings.HandIn(g.save, g.assets, c, site)) return; g.Companion("security_paid", $"{(c.kind == ContractKind.Intelligence ? "RECORDS" : g.assets.Module(c.item).displayName.ToUpperInvariant())} HANDED OVER. {c.reward:#,0} CREDITS PAID", 8, 1); g.audioDirector.Play("ui.trade"); g.Save(); }
        /// <summary>What the companion knows about a ship from a contract: that something is aboard, not where.</summary>
        public string Known(Vessel v) { var c = Contracts.Find(g.save, v.contract); return c == null || !c.Open || !c.Boarding || c.step > 0 ? "" : c.kind == ContractKind.Intelligence ? "THE RECORDS WE NEED ARE ABOARD HER." : c.kind == ContractKind.Sabotage ? "HER POWER COUPLINGS ARE OUR WORK." : $"THE {g.assets.Module(c.item).displayName.ToUpperInvariant()} IS ABOARD HER."; }

        (string, string, string) Quiet(Contract c, int stage)
        {
            var b = g.boarding; string name = Bare(c).ToUpperInvariant(), item = c.item != "" ? g.assets.Module(c.item).displayName.ToUpperInvariant() : ""; if (stage < 0 && c.step == 0 || stage == 0) return ("find", $"{(c.kind == ContractKind.Recovery ? "REACH" : "FIND")} THE {name}", c.kind == ContractKind.Recovery ? "She drifts where her crew left her" : "Leave cruise early: silent running [Z] hides a ship, cruise does not"); var v = scenes.TryGetValue(c.id, out var s) ? c.kind == ContractKind.Recovery ? s.wards[0] : s.foes[0] : null;
            if (c.step > 0) return b.Attached ? ("out", "GET BACK AND LET GO OF HER", "Pilot seat, then [G]") : ("away", $"GET CLEAR OF THE {name}", $"More than {Blast / 1000:0.0} km"); if (b.On(v)) return !b.Aboard ? ("cross", "GO ABOARD", "Leave the seat, open the hatch, cross the sleeve") : c.kind == ContractKind.Intelligence ? ("copy", "COPY HER RECORDS", "A console with a blue light") : c.kind == ContractKind.Sabotage ? ("cut" + b.Record?.cut, "PREPARE THE POWER COUPLINGS", $"In engineering: {b.Record?.cut ?? 0} of {b.Couplings}") : b.Carrying ? ("carry", $"CARRY THE {item} TO YOUR SHIP", "Slower than the guards. Put it down if you have to") : ("take", $"FIND THE {item}", "In a room with a cradle, behind a locked door");
            return v != null && v.portSeen ? ("dock", "BOARD HER", v.watch.state == Alertness.Detected ? "She has found us. Get out of sight until she gives up" : $"[G] within {Boarding.Reach:0} m of her port, slowly" + (c.kind == ContractKind.Recovery ? "" : ", unseen")) : ("way", "FIND A WAY IN", "[H] targets her, [R] scans her");
        }

        (string, string, string) Large(Contract c)
        {
            var v = scenes[c.id].foes[0]; string order = Order(c.Goal).ToUpperInvariant() + " THE " + c.foe.ToUpperInvariant().Replace("THE ", ""); if (v.systems.all.All(x => x.detail == 0)) return ("scan", order, "[H] targets her, [R] scans her"); if (c.Goal == Objective.Destroy) return ("kill", order, $"Hull {v.body.HullShare * 100:0} percent. [U] picks a system"); var (done, of) = v.systems.Progress(c.Goal); return ("part" + done, order, $"{(c.Goal == Objective.Propulsion ? "Main engines" : c.Goal == Objective.Weapons ? "Turrets" : "Sensor arrays")} out of action: {done} of {of}. [U] picks a system");
        }
        /// <summary>The player was shot down: everything goes back to the beginning.</summary>
        public void Reset() { foreach (var s in scenes.Values.ToArray()) { End(s.c, false); if (marks.TryGetValue(s.c.id, out var m)) m.position = Place(s.c); } }

        /// <summary>What to do next, and where.</summary>
        public WorkStep Step(Contract c)
        {
            var sys = g.assets.SystemOf(c.origin); if (sys != g.system) return new WorkStep { key = "fold", text = $"FOLD TO {sys.displayName.ToUpperInvariant()}", detail = Describe(c, g.assets), system = sys }; if (c.Boarding && c.step > 0 && c.kind != ContractKind.Sabotage && !g.boarding.Attached) { var home = From(c); return new WorkStep { key = "return", text = $"DOCK AT {home.site.displayName.ToUpperInvariant()}", detail = (c.kind == ContractKind.Intelligence ? "The records are" : "The " + Item(c, g.assets) + " is") + " handed over there", target = g.world.TargetOf(home) }; }
            var m = Mark(c); int st = Stage(c), left = FoesLeft(c); string many = left == 1 ? "1 RAIDER LEFT" : left + " RAIDERS LEFT"; if (c.kind == ContractKind.Escort || c.kind == ContractKind.Distress) { var hers = Ward(c); if (hers != null) many += $", HER HULL AT {hers.body.HullShare * 100:0}%"; } (string key, string text, string detail) = c.kind switch
            {
                ContractKind.Retrieval => Quiet(c, st), ContractKind.Intelligence => Quiet(c, st), ContractKind.Sabotage => Quiet(c, st), ContractKind.Recovery => Quiet(c, st),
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
