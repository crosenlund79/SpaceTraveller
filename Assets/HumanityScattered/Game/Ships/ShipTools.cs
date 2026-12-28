using HumanityScattered.Combat;
using System.Collections.Generic;
using System.Linq;
using HumanityScattered.Data;
using HumanityScattered.Economy;
using HumanityScattered.Space;
using Unity.Mathematics;
using UnityEngine;

namespace HumanityScattered.Ships
{
    public enum Tool { Guns, Mining, Recovery }
    public enum ScanKind { None, Rock, Wreck, Survey, Ship }

    /// <summary>A rock the last survey pointed out.</summary>
    public struct RockMark { public ulong id; public double3 position; public float radius, value; public RockKind kind; public string grade; }

    /// <summary>
    /// The pilot's working tools: guns, mining lasers, recovery beam and scanner. What they can do comes only from the
    /// modules on the ship's mounts and from the power that is left for them; the hull adds its mining bonus.
    /// </summary>
    public sealed class ShipTools
    {
        readonly Game g; PlayerShip ship => g.ship; ShipHardware hw => g.ship.hardware; AsteroidField field => g.field;
        public ShipTools(Game game) { g = game; }

        // ------------------------------------------------------------------ equipment
        public Tool tool; public bool Working { get; private set; } /* cutting or pulling right now */ public string Blocked { get; private set; }
        public ModuleDefinition Scanner => hw.Best(ModuleRole.Scanner, m => m.scanRange); public ModuleDefinition Recovery => hw.Best(ModuleRole.Salvage, m => m.salvageRate); public float Power => hw.PowerShare;
        static bool Cuts(TurretController t) => t.Weapon && t.Weapon.weapon == WeaponKind.Beam && t.Weapon.mining > 0;
        public bool Has(Tool t) => t == Tool.Recovery ? Recovery : ship.turrets.Exists(x => x.Weapon && Cuts(x) == (t == Tool.Mining));
        public static string Name(Tool t) => t switch { Tool.Guns => "GUNS", Tool.Mining => "MINING LASER", _ => "RECOVERY BEAM" };
        /// <summary>Raw units per minute all lasers cut together, away from seams.</summary>
        public float MiningRate => ship.turrets.Where(Cuts).Sum(t => t.Weapon.mining) * ship.def.miningBonus * Power;

        public bool Select(Tool t)
        {
            if (!Has(t)) { g.hud.Message(t switch { Tool.Recovery => "NO RECOVERY BEAM FITTED. ENGINEERS SELL THEM", Tool.Mining => "NO MINING LASER FITTED. MINING OFFICES AND ENGINEERS SELL THEM", _ => "NO GUN FITTED" }); g.audioDirector.Play("ui.deny"); return false; }
            if (tool != t) { tool = t; g.hud.Message(Name(t) + " SELECTED"); } g.audioDirector.Play("hand.switch", 0.8f, 1.1f); return true;
        }
        /// <summary>After a change of ship or equipment: keep a tool that is really there.</summary>
        public void Refit() { if (!Has(tool)) foreach (Tool t in new[] { Tool.Mining, Tool.Guns, Tool.Recovery }) if (Has(t)) { tool = t; break; } }

        // ------------------------------------------------------------------ what is in front of the ship
        public bool LooksAtRock { get; private set; } public AsteroidField.Rock looked { get; private set; } public float LookDistance { get; private set; } public Wreck LookedWreck { get; private set; } public Loot Looked { get; private set; }
        /// <summary>Numbers of rocks scanned since the ship came here, with how many seams the scanner showed.</summary>
        readonly Dictionary<ulong, int> scanned = new Dictionary<ulong, int>(); public bool Scanned(ulong id) => scanned.ContainsKey(id); public int SeamsShown(ulong id) => scanned.TryGetValue(id, out int n) ? n : 0;
        public readonly List<RockMark> marks = new List<RockMark>(); public float marksUntil;

        public void NewSystem() { scanned.Clear(); marks.Clear(); Cutting = 0; Stop(); Looked = null; LookedWreck = null; LooksAtRock = false; }
        /// <summary>The wreck the ship is at, if any.</summary>
        public Wreck Near { get; private set; }

        void Look(Vector3 from, Vector3 dir)
        {
            var h = field.Raycast(from, dir, Mathf.Max(1400, Scanner ? Scanner.scanRange : 0)); LooksAtRock = h.any; looked = h.rock; LookDistance = h.distance; LookedWreck = null; Looked = null; Near = null; double3 at = ship.WorldPosition; double best = 6000;
            foreach (var w in g.world.wrecks) { double d = math.distance(w.position, at); if (d < best) { best = d; Near = w; } } if (!Near) return;
            Vector3 to = WorldSpace.ToLocal(Near.position) - from; float off = Mathf.Atan2(Near.def.radius, to.magnitude) * Mathf.Rad2Deg + 3; if (Vector3.Angle(dir, to) < off || best < Near.def.radius * 1.5) { LookedWreck = Near; if (!h.any || to.magnitude - Near.def.radius < h.distance) LooksAtRock = false; }
            float close = 7; foreach (var l in Near.loot) if (l.root && !l.loose) { Vector3 q = l.root.position - from; float a = Vector3.Angle(dir, q) - Mathf.Atan2(1.5f, q.magnitude) * Mathf.Rad2Deg; if (a < close) { close = a; Looked = l; } }
        }

        // ------------------------------------------------------------------ scanner
        public ScanKind scanning { get; private set; } public float ScanProgress { get; private set; } ulong scanId; Wreck scanWreck;

        /// <summary>One key: scans what is under the reticle, or surveys the surroundings.</summary>
        public void Scan()
        {
            var s = Scanner; if (scanning != ScanKind.None) { Stop(); return; } if (!s) { Deny("NO SCANNER FITTED"); return; } if (ship.cruise != CruiseState.Off) { Deny("SCANNER NEEDS NORMAL SPEED"); return; }
            if (Scans(g.Locked)) { if (!ShipInReach(s, out string why)) { Deny(why); return; } if (g.Locked.systems != null && Tactical.Next(g.Locked.def, g.Locked.systems, g.FromHere(g.Locked), Level(s)) == null) { Report(g.Locked, s); return; } scanning = ScanKind.Ship; }
            else if (LookedWreck && !LookedWreck.Scanned) { if (Distance(LookedWreck) > Range(s)) { Deny($"TOO FAR TO SCAN. {Name(s)} REACHES {Range(s):0} M"); return; } scanning = ScanKind.Wreck; scanWreck = LookedWreck; }
            else if (LooksAtRock && !Scanned(looked.id)) { if (LookDistance > Range(s)) { Deny($"TOO FAR TO SCAN. {Name(s)} REACHES {Range(s):0} M"); return; } scanning = ScanKind.Rock; scanId = looked.id; }
            else scanning = ScanKind.Survey; ScanProgress = 0; g.audioDirector.Play("fold.plot", 0.45f, 1.5f);
        }
        /// <summary>In silent running the scanner only listens: nobody hears it, but it reaches less far and takes its time.</summary>
        public const float ListenReach = 0.6f, ListenTime = 2.5f; public bool Listener => Scanner && Scanner.quirk == Quirk.Listener; public bool Emitting => scanning != ScanKind.None && (!ship.quiet || Listener) || g.Answering > 0; float Range(ModuleDefinition s) => s.scanRange * (ship.quiet ? ListenReach : 1);
        /// <summary>Ships that have more to show than a name: large ones, and dead ones somebody could go aboard.</summary>
        static bool Scans(Vessel v) => v != null && v.ship && (v.systems != null || Boarding.Boardable(v));
        static string Name(ModuleDefinition m) => m.displayName.ToUpperInvariant();
        double Distance(Wreck w) => math.max(0, math.distance(w.position, ship.WorldPosition) - w.def.radius);
        void Deny(string why) { g.hud.Message(why); g.audioDirector.Play("ui.deny"); }
        /// <summary>1 to 3. The same number that says how many seams a scanner shows in a rock.</summary>
        static int Level(ModuleDefinition s) => Mathf.Clamp(s.seams, 1, 3);
        /// <summary>A hundred metres of steel show up from further away than a rock.</summary>
        public const float ShipReach = 2; /// <summary>Seconds per system, as a share of an ordinary scan.</summary>
        public const float PerSystem = 0.45f;
        bool ShipInReach(ModuleDefinition s, out string why) { why = null; var v = g.Locked; if (!Scans(v)) return false; float d = Vector3.Distance(v.ship.transform.position, ship.transform.position), reach = Range(s) * ShipReach; if (d > reach) { why = $"TOO FAR TO SCAN HER. {Name(s)} REACHES {reach / 1000:0.0} KM"; return false; } if (Vector3.Angle(ship.transform.forward, v.ship.transform.position - ship.transform.position) > 75) { why = "KEEP HER AHEAD TO SCAN"; return false; } return true; }

        void FinishSystem(ModuleDefinition s)
        {
            var v = g.Locked; if (v.systems == null) { Report(v, s); return; } Vector3 from = g.FromHere(v); var found = Tactical.Next(v.def, v.systems, from, Level(s)); if (found != null) { found.detail = Tactical.Depth(Level(s), found, from); g.hud.Message((found.detail >= 2 ? "IDENTIFIED: " : "FOUND: ") + Tactical.Name(v.def, found).ToUpperInvariant(), 2.5f); } if (Tactical.Next(v.def, v.systems, from, Level(s)) != null) { scanning = ScanKind.Ship; return; } Report(v, s);
        }
        /// <summary>The companion sums up what has been found, and says when the hull still hides something.</summary>
        void Report(Vessel v, ModuleDefinition s)
        {
            string way = Ports(v) + " " + Eyes(v) + " " + g.missions.Known(v); if (v.systems == null) { g.Companion("tactical_hulk", $"NO POWER, NO CREW. {way.Trim()}", 9, 1); return; } var lines = Tactical.Readout(v.def, v.systems); int hidden = Tactical.Hidden(v.systems); string more = hidden == 0 ? "" : Level(s) >= 2 ? $" {hidden} MORE BEHIND THE HULL. TRY ANOTHER SIDE." : " THERE MAY BE MORE ON THE OTHER SIDE."; g.Companion("tactical", (lines.Count == 0 ? "NOTHING TO SEE FROM HERE." : string.Join(" ", lines).ToUpperInvariant()) + more, 9, 1); if (way.Trim() != "") g.hud.Message("COMPANION: " + way.Trim(), 11);
        }
        /// <summary>Ways in that can be seen from here. What lies behind them stays unknown until somebody goes in.</summary>
        string Ports(Vessel v)
        {
            if (!Boarding.Boardable(v)) return ""; Vector3 from = g.FromHere(v); string sides = ""; foreach (var p in v.def.mounts) if (p.defaultModule && p.defaultModule.role == ModuleRole.Port && !FireArc.Masked(v.def.collision, from, Boarding.Mouth(p) + Vector3.up)) { v.portSeen = true; sides += (sides == "" ? "" : " AND ") + (p.position.x > 0 ? "STARBOARD" : "PORT"); } return sides != "" ? $"BOARDING PORT ON HER {sides} SIDE." : v.portSeen ? "" : "NO WAY IN ON THIS SIDE. TRY THE OTHER.";
        }
        /// <summary>Where her own sensors see least, worked out from those she really carries and from how loud this ship is now.</summary>
        string Eyes(Vessel v)
        {
            if (v.derelict || g.StanceOf(v) != Stance.Hostile) return ""; var eyes = Coverage.Of(v.def, v.loadout, v.systems); if (!eyes.Exists(e => e.working)) return "SHE IS BLIND."; float total = g.hiding.now.Total; var best = Coverage.Sides.Select(k => (k.name, m: Coverage.RangeFrom(v.def, eyes, k.dir, total))).OrderBy(k => k.m).First(); var worst = Coverage.Sides.Max(k => Coverage.RangeFrom(v.def, eyes, k.dir, total)); v.eyesKnown = true; string At(float m) => m < 950 ? $"{math.ceil(m / 50) * 50:0} M" : $"{m / 1000:0.0} KM"; return $"SHE WOULD NOTICE US AT {At(worst)}, " + (best.m < Coverage.Clutter ? $"BUT HARDLY FROM {best.name}." : $"FROM {best.name} ONLY AT {At(best.m)}.");
        }
        void Stop() { scanning = ScanKind.None; ScanProgress = 0; }

        void TickScan(float dt)
        {
            if (scanning == ScanKind.None) return; var s = Scanner; if (!s || ship.cruise != CruiseState.Off || g.Docked || g.fold.Busy) { Stop(); return; }
            if (scanning == ScanKind.Rock) { int i = field.Find(scanId); if (i < 0) { Stop(); return; } var r = field[i]; Vector3 to = WorldSpace.ToLocal(r.position) - ship.transform.position; if (to.magnitude - r.radius > Range(s) * 1.1f || Vector3.Angle(ship.transform.forward, to) > 40) { Stop(); g.hud.Message("SCAN LOST. KEEP THE ROCK AHEAD"); return; } }
            if (scanning == ScanKind.Wreck && (!scanWreck || Distance(scanWreck) > Range(s) * 1.1f)) { Stop(); g.hud.Message("SCAN LOST. STAY CLOSER"); return; }
            if (scanning == ScanKind.Ship && !ShipInReach(s, out string lost)) { Stop(); g.hud.Message(lost ?? "SCAN LOST"); return; }
            ScanProgress += dt / Mathf.Max(0.1f, s.scanSeconds * (scanning == ScanKind.Ship ? PerSystem : 1) * (ship.quiet ? ListenTime : 1)) * Power; if (ScanProgress < 1) return; var kind = scanning; Stop(); g.audioDirector.Play("ui.ok", 1, 1.1f);
            if (kind == ScanKind.Ship) FinishSystem(s); else if (kind == ScanKind.Rock) FinishRock(s); else if (kind == ScanKind.Wreck) FinishWreck(scanWreck); else FinishSurvey(s);
        }

        void FinishRock(ModuleDefinition s)
        {
            int i = field.Find(scanId); if (i < 0) return; scanned[scanId] = s.seams; var c = field.Content(field[i]); float left = c.units - field.Taken(scanId); if (tool == Tool.Guns && Has(Tool.Mining)) Select(Tool.Mining);
            g.Companion("scan_rock", left < 1 ? "NOTHING LEFT IN THIS ONE" : $"{Minerals.Name(c.kind)}, {c.Grade}. ABOUT {left:0} UNITS. {(s.seams > 0 ? "CUT AT THE MARKED SEAMS" : "")}", 5);
        }

        void FinishWreck(Wreck w)
        {
            Salvage.Discover(g.save, w.def).scanned = true; if (g.world.Chart(w)) g.NewTargets(); if (w.def.discovery == DiscoveryKind.Transmission) { g.CopyLog(w.def, "transmission_read"); return; } if (w.def.vessel) { if (Has(Tool.Recovery)) Select(Tool.Recovery); g.Companion("scan_wreck", $"NO POWER SIGNATURE I KNOW. BOARDING PORT ON THE {(w.def.vessel.mounts.First(p => p.defaultModule && p.defaultModule.role == ModuleRole.Port).position.x > 0 ? "STARBOARD" : "PORT")} SIDE. [G] WITHIN {Boarding.Reach:0} M", 9); g.Save(); return; } int n = w.loot.Count, m = w.loot.Count(l => l.find.module); if (n > 0 && Has(Tool.Recovery)) Select(Tool.Recovery);
            g.Companion("scan_wreck", n == 0 ? $"{w.def.displayName.ToUpperInvariant()} HAS BEEN PICKED CLEAN" : $"{n} THINGS WORTH TAKING" + (m > 0 ? $", AND {(m == 1 ? "ONE OF THEM STILL WORKS" : m + " STILL WORK")}" : ""), 6); g.Save();
        }

        void FinishSurvey(ModuleDefinition s)
        {
            marks.Clear(); double3 at = ship.WorldPosition; var found = new List<RockMark>(); for (int i = 0; i < field.Count; i++)
            {
                var r = field[i]; double d = math.distance(r.position, at) - r.radius; if (d > Range(s) * 2 || r.radius <= 0) continue; var c = field.Content(r); if (c.units - field.Taken(r.id) < 3) continue; found.Add(new RockMark { id = r.id, position = r.position, radius = r.radius, kind = c.kind, grade = c.Grade, value = Minerals.Value(c, g.assets) });
            }
            // The most valuable by unit, but one of every kind first, so ice can be found when ice is wanted.
            var sorted = found.OrderByDescending(m => m.value).ToList(); marks.AddRange(sorted.GroupBy(m => m.kind).Select(k => k.First())); marks.AddRange(sorted.Where(m => !marks.Exists(q => q.id == m.id)).Take(Mathf.Max(0, 8 - marks.Count))); marksUntil = Time.time + 90;
            Wreck heard = null; foreach (var w in g.world.wrecks) if (!w.Known && math.distance(w.position, at) < Discoveries.Heard(w.def, s)) { Salvage.Discover(g.save, w.def); g.world.Chart(w); if (!heard || math.distance(w.position, at) < math.distance(heard.position, at)) heard = w; }
            if (heard) { g.NewTargets(); g.Save(); if (g.Tracked == null) g.SetTarget(heard.target); /* a tracked contract keeps its course */ g.Companion(heard.def.discovery == DiscoveryKind.Transmission ? "transmission_heard" : "signal_found", $"METAL WHERE THERE SHOULD BE NONE. {heard.target.name.ToUpperInvariant()}, {UI.Format.Distance(g.DistanceTo(heard.target)).ToUpperInvariant()}. IT IS ON THE CHART", 8); }
            else g.Companion("survey", marks.Count > 0 ? $"SURVEY DONE. {marks.Count} ROCKS MARKED, BEST ONE {Minerals.Name(sorted[0].kind)}" : "SURVEY DONE. NOTHING WORTH A MARK IN REACH", 5);
        }

        // ------------------------------------------------------------------ frame
        readonly float[] loose = new float[Minerals.Ids.Length]; float chipTick, quiet, lookNext; ulong working; Loot pulling; public string LastYield { get; private set; } = ""; public float yieldUntil; readonly Dictionary<string, int> haul = new Dictionary<string, int>();
        /// <summary>0..1 how far the thing under the recovery beam has been cut free.</summary>
        public float Freed => pulling != null ? pulling.freed : 0;

        /// <param name="live">the pilot has the guns: not docked, in cruise, in a menu</param>
        /// <param name="test">a workshop test: everything fires, nothing is cut</param>
        public void Tick(bool live, bool fire, bool test, Vector3 eye, Vector3 dir, Vector3 aim, float dt)
        {
            if (live) { if (Time.time >= lookNext) { lookNext = Time.time + 0.08f; /* it asks every rock around */ Look(eye, dir); } } else { lookNext = 0; LooksAtRock = false; Looked = null; LookedWreck = null; } if (live && scanning == ScanKind.None && Listener && LooksAtRock && !Scanned(looked.id) && LookDistance < Range(Scanner) && ship.cruise == CruiseState.Off && !g.Docked) { scanning = ScanKind.Rock; scanId = looked.id; ScanProgress = 0; } TickScan(dt); Working = false; Blocked = null; var cam = g.rig.cam; var utility = hw.mounts.Find(m => m.module?.def == Recovery && Recovery)?.transform; g.fx.collector = ship.transform.position - ship.transform.up * 1.2f; int slot = 0; bool cutting = false;
            foreach (var t in ship.turrets)
            {
                var w = t.Weapon; t.Aim(g.AimFor(w, t.Barrel.position, aim), dt); bool cut = Cuts(t), use = dt > 0 && w && (test || live && fire && tool == (cut ? Tool.Mining : Tool.Guns));
                if (use && cut && !test && Full) { Blocked = "HOLD FULL"; use = false; } if (use && !cut && !test && w.energy > g.fighter.Body.energy) { Blocked = "CAPACITOR EMPTY"; use = false; } if (!t.TryFire(use, dt, out var from, out var to)) continue;
                if (w.weapon == WeaponKind.Beam) { var h = g.fx.Beam(slot++, from, to, w.range, w.tracer, 0.24f * Mathf.Sqrt(Mathf.Max(6, w.mining) / 8), cam, dt); cutting = true; if (h.index >= 0 && !test) Cut(w, h, dt); else if (h.any) Blocked = "NOTHING TO MINE HERE"; }
                else { if (!test) g.fighter.Body.Spend(w.energy); g.FireRound(w, from, to); }
            }
            if (cutting && !Working && Blocked == null && LooksAtRock) Blocked = LookDistance > ship.turrets.Where(Cuts).Max(t => t.Weapon.range) ? "OUT OF RANGE" : null;
            BeamOn = cutting; TickMeter(dt); TickRecovery(live && fire && dt > 0 && tool == Tool.Recovery, utility, cam, ref slot, dt); TickLoose(dt); if (Time.time > yieldUntil && haul.Count > 0) haul.Clear();
        }
        // ------------------------------------------------------------------ the extraction meter
        /// <summary>The rock being cut now or a moment ago, and what came out of it since the laser was first turned on it.</summary>
        public ulong Cutting { get; private set; } public float CutUntil { get; private set; } public readonly int[] FromRock = new int[Minerals.Ids.Length];
        readonly float[] rates = new float[Minerals.Ids.Length]; public float Loose(int mineral) => loose[mineral]; public float SecondsTo(int mineral) => Extraction.Seconds(loose[mineral], rates[mineral]); public int NextUnit => Extraction.Next(loose, rates, out _);
        /// <summary>The newest unit that came aboard, for the display: which mineral, and when.</summary>
        public int LastUnit { get; private set; } = -1; public float LastUnitAt { get; private set; } = -99; Vector3 cutAt, cutNormal;
        public bool BeamOn { get; private set; } bool Full => g.save.CargoUnits >= ship.Capacity;

        void Cut(ComponentDefinition laser, in Fx.WorldEffects.BeamHit h, float dt)
        {
            var r = field[h.index]; var c = field.Content(r); if (field.Taken(r.id) >= c.units - 0.001f) { Blocked = "THIS ROCK IS SPENT"; return; }
            Vector3 local = Quaternion.Inverse(field.RotationOf(r)) * (h.point - WorldSpace.ToLocal(r.position)); bool seam = Minerals.OnSeam(r.id, local); OnSeam = seam; Working = true; quiet = 0.4f; working = r.id;
            float got = field.Cut(h.index, laser.mining / 60 * dt * Power * ship.def.miningBonus * (seam ? Minerals.SeamSpeed : 1)); if (got <= 0) return;
            if (Cutting != r.id) { Cutting = r.id; System.Array.Clear(FromRock, 0, FromRock.Length); System.Array.Clear(rates, 0, rates.Length); } CutUntil = Time.time + 2.5f; cutAt = h.point; cutNormal = h.normal;
            for (int i = 0; i < loose.Length; i++) { float part = got * laser.efficiency * Minerals.Share(c, i, seam); loose[i] += part; flow[i] += part; } for (int i = 0; i < loose.Length; i++) while (loose[i] >= 1 && !Full) { loose[i]--; Stow(Minerals.Ids[i]); }
            chipTick -= dt * (seam ? 2 : 1); if (chipTick <= 0) { chipTick = 0.16f; g.fx.Chips(h.point, h.normal, 2, seam ? 0.75f : 0.55f); }
            var now = field[h.index]; if (field.Taken(r.id) < c.units - 0.001f) return;
            g.fx.ImpactAt(h.point, h.normal, 2.2f, true); g.fx.Chips(h.point, h.normal, 24, 0.9f); g.Companion("rock_spent", now.radius <= 0 ? "THAT ONE IS GONE. NEXT" : "THIS ROCK IS SPENT", 4); g.Save();
        }
        public bool OnSeam { get; private set; }

        readonly float[] flow = new float[Minerals.Ids.Length];
        /// <summary>Smooths what several lasers cut in one frame into a rate the display can count down with.</summary>
        void TickMeter(float dt) { if (dt <= 0) return; for (int i = 0; i < rates.Length; i++) { float now = flow[i] / dt; rates[i] = Working ? rates[i] <= 0 ? now : Mathf.Lerp(rates[i], now, 1 - Mathf.Exp(-4 * dt)) : 0; flow[i] = 0; } if (Time.time > CutUntil) Cutting = 0; }

        void Stow(string id)
        {
            int kind = System.Array.IndexOf(Minerals.Ids, id); FromRock[kind]++; LastUnit = kind; LastUnitAt = Time.time; g.audioDirector.Play("hand.cargo", 0.55f, Extraction.Pitch(kind)); g.audioDirector.Play("ui.ok", 0.5f, Extraction.Pitch(kind)); g.fx.Chips(cutAt, cutNormal, 6, 0.45f);
            g.save.Add(id, 1, 0, 1); g.Stowed(); haul[id] = (haul.TryGetValue(id, out int n) ? n : 0) + 1; LastYield = string.Join("   ", haul.Select(p => $"+{p.Value} {g.assets.Commodity(p.Key).displayName.ToUpperInvariant()}")); yieldUntil = Time.time + 6;
            if (Full) { g.Companion("hold_full", "THE HOLD IS FULL", 5); g.audioDirector.Play("warn.caution"); g.Save(); }
        }

        // ------------------------------------------------------------------ recovery beam
        static readonly Color Pull = new Color(0.35f, 0.85f, 1f);
        void TickRecovery(bool fire, Transform from, Camera cam, ref int slot, float dt)
        {
            if (!fire || !from) { pulling = null; return; } var beam = Recovery; if (pulling != null && (!pulling.root || pulling.loose || Vector3.Distance(from.position, pulling.root.position) > beam.salvageRange * 1.1f)) pulling = null; if (pulling == null && Looked != null && Looked.root && !Looked.loose) pulling = Looked;
            if (pulling == null) { Blocked = Near && Near.loot.Count > 0 ? "NOTHING UNDER THE RETICLE" : "NOTHING TO RECOVER HERE"; return; }
            float d = Vector3.Distance(from.position, pulling.root.position); if (d > beam.salvageRange) { Blocked = $"OUT OF REACH: {d:0} M, BEAM REACHES {beam.salvageRange:0} M"; pulling = null; return; }
            var f = pulling.find; if (!f.module && g.save.CargoUnits + Salvage.Survives(f, beam) > ship.Capacity) { Blocked = "NO SPACE FOR " + f.Name.ToUpperInvariant(); pulling = null; return; }
            Working = true; g.fx.Tether(slot++, from.position, pulling.root.position, Pull, 0.16f, cam); pulling.freed += dt / (8 * f.work) * beam.salvageRate * Power; if (UnityEngine.Random.value < dt * 6) g.fx.ImpactAt(pulling.root.position, UnityEngine.Random.onUnitSphere, 0.25f, false); if (pulling.freed >= 1) { pulling.loose = true; pulling = null; g.audioDirector.Play("hand.module.release", 0.8f, 0.85f); }
        }

        /// <summary>Freed things fly to the ship and are taken aboard, or drift back when there is no room after all.</summary>
        void TickLoose(float dt)
        {
            if (!Near || dt <= 0) return; for (int i = Near.loot.Count - 1; i >= 0; i--)
            {
                var l = Near.loot[i]; if (!l.loose || !l.root) continue; Vector3 to = g.fx.collector - l.root.position; l.speed = Mathf.MoveTowards(l.speed, 45, dt * 30); float d = to.magnitude; if (d > 4) { l.root.position += to / d * Mathf.Min(d, (l.speed + ship.Speed) * dt); continue; }
                var beam = Recovery; if (!beam || !Salvage.Take(g.save, Near.def, l.find, beam, ship.Capacity)) { l.loose = false; l.freed = 0; l.speed = 0; continue; }
                g.audioDirector.Play(l.find.module ? "hand.module.lock" : "ui.ok"); g.Stowed(); if (l.find.module) g.AnomalyAboard(l.find.module); if (l.find.module) g.Companion("module_found", $"{l.find.module.displayName.ToUpperInvariant()} ABOARD. AN ENGINEER CAN FIT IT", 7); else { LastYield = $"+{Salvage.Survives(l.find, beam)} {l.find.commodity.displayName.ToUpperInvariant()}"; yieldUntil = Time.time + 6; } Near.Remove(l); if (Near.loot.Count == 0) g.Companion("wreck_empty", "THAT WAS ALL OF IT", 5); g.Save();
            }
        }
    }
}
