using System.Collections;
using System.Collections.Generic;
using System.Linq;
using HumanityScattered.Combat;
using HumanityScattered.Data;
using HumanityScattered.Economy;
using HumanityScattered.Player;
using HumanityScattered.Ships;
using HumanityScattered.Space;
using Unity.Mathematics;
using UnityEngine;

namespace HumanityScattered
{
    /// <summary>The player's ship as others see it in a fight.</summary>
    public sealed class GameFighter : IFighter
    {
        readonly Game g; public GameFighter(Game game) { g = game; }
        public string Name => g.ship.def.displayName; public Side Side => Side.Player; public Combatant Body { get; } = new Combatant(); public bool Alive => !Body.Dead; public double3 At => g.ship.WorldPosition; public float3 Speed => g.ship.cruise == CruiseState.Active ? (float3)(g.ship.transform.forward * g.ship.cruiseSpeed) : g.ship.state.velocity; public float Radius => 9;
        /// <summary>Seconds the law will still be after the player for attacking somebody.</summary>
        public float wanted; public bool Wanted => wanted > 0; public float lastHit = -99; readonly Sides.Offences offended = new Sides.Offences();
        /// <summary>Out in the open, where somebody could start a fight.</summary>
        public bool Reachable => g.Started && Alive && !g.Docked && !g.fold.Busy && !g.Down && !g.boarding.Attached && !g.boarding.HeadStart && g.docking.State != DockState.Landing && g.docking.State != DockState.Departing;
        public void Register() { if (g.ship) foreach (var c in g.ship.Boxes) HitBoxes.Add(c, this); }
        public void Struck(in Blow b, Vector3 point, Vector3 normal, IFighter by, InstalledModule part) => g.PlayerStruck(b, point, normal, by);
        /// <summary>The player has shot at somebody who did nothing. A single stray round is forgiven.</summary>
        public void Offend(Vessel v) { if (v.side == Side.Pirate) return; var said = wanted > 0 && v.side == Side.Law ? Sides.Offences.Verdict.Assault : offended.Hit(v.id, Time.time); if (said == Sides.Offences.Verdict.Warning) g.hud.Message($"CHECK YOUR FIRE. {v.name.ToUpperInvariant()} IS NOT HOSTILE", 4); if (said != Sides.Offences.Verdict.Assault) return; if (wanted <= 0) { Standing.Add(g.save, g.system.id, Standing.Assault); g.Companion("wanted", "THE WARDENS ARE CALLING THAT AN ASSAULT", 6, 1); } wanted = 120; }
        public void Forgive() { offended.Clear(); wanted = 0; }
    }

    /// <summary>Fighting: the target the player has picked, damage, defeat, repairs and reputation.</summary>
    public sealed partial class Game
    {
        [System.NonSerialized] public Traffic traffic; [System.NonSerialized] public Missions missions; [System.NonSerialized] public GameFighter fighter; [System.NonSerialized] public Hiding hiding; [System.NonSerialized] public Boarding boarding;
        /// <summary>The ship the player has picked out.</summary>
        public Vessel Locked { get; private set; } /// <summary>The part of a large ship the guns are laid on; null: the middle of the ship.</summary>
        public HullSystem Picked { get; private set; } public Vector3 LeadPoint { get; private set; } public bool LeadValid { get; private set; } public bool Down { get; private set; } /* shot down, waiting for the tug */ public float ReputationHere => Standing.Of(save, system.id); float alarmNext; public const double LockReach = 20000; readonly Dictionary<int, NavTarget> calls = new Dictionary<int, NavTarget>();

        void InitCombat()
        {
            fighter = new GameFighter(this); traffic = new Traffic(this); missions = new Missions(this); hiding = new Hiding(this); boarding = new Boarding(this); traffic.Attacked += OnAttack; traffic.Lost += OnVesselLost; traffic.Saved += OnSaved; traffic.SystemLost += OnSystemLost;
        }

        /// <summary>Limits of the player's ship from what is fitted now. fresh: another ship, or a loaded game.</summary>
        void FitCombat(bool fresh) { if (ship.hardware == null) return; fighter.Body.Fit(ship.def, ship.hardware.mounts.Where(m => m.module != null).Select(m => m.module), ship.hardware.PowerShare, fresh); if (fresh) { fighter.Body.hull = fighter.Body.hullMax * (1 - (save.Ship(ship.def.id)?.damage ?? 0)); fighter.Register(); } }

        void TickCombat(float dt)
        {
            if (Docked) { fighter.Body.shield = Mathf.MoveTowards(fighter.Body.shield, fighter.Body.shieldMax, dt * 30); fighter.Body.energy = fighter.Body.energyMax; } fighter.Body.Tick(dt); if (ship.quiet) { if (Docked || fold.Busy) ship.quiet = false; fighter.Body.shield = Mathf.MoveTowards(fighter.Body.shield, 0, (fighter.Body.shieldMax * 0.3f + fighter.Body.shieldRegen) * dt); } fighter.wanted = Mathf.Max(0, fighter.wanted - dt);
            if (dt > 0 && worldReady && !fold.Busy) { traffic.Tick(dt); hiding.Tick(dt); if (Started) missions.Tick(dt); foreach (var id in calls.Keys.ToArray()) { var v = traffic.all.Find(x => x.id == id); if (v == null || !v.Alive || !v.UnderAttack && !v.reported) Drop(id); else calls[id].position = v.position; } }
            if (Locked != null && (!Locked.Alive || Locked.Inside || Locked.cruise > 4000 || math.distance(Locked.position, ship.WorldPosition) > LockReach * 1.3)) Lock(null); if (Picked != null && (Locked?.systems == null || !Picked.Working)) Picked = null; LeadValid = false; if (Locked == null || !Locked.ship || Docked) return;
            var w = ship.turrets.Select(t => t.Weapon).FirstOrDefault(x => x && x.damage > 0 && x.weapon == WeaponKind.Projectile); if (w == null) return; LeadPoint = (Vector3)Lead.Point(ship.transform.position, ship.state.velocity, AimAt(Locked), Locked.velocity, w.projectileSpeed); LeadValid = Vector3.Distance(LeadPoint, ship.transform.position) < w.range * 1.25f;
        }

        public bool Friend(Vessel v) => v.contract != null && v.side == Side.Civil; public Stance StanceOf(Vessel v) => Sides.Toward(v.side, fighter.Wanted, Friend(v));
        /// <summary>Where on a ship the player's guns should go.</summary>
        public Vector3 AimAt(Vessel v) => Picked != null && v == Locked && v.ship ? v.ship.transform.TransformPoint(Picked.Centre) : WorldSpace.ToLocal(v.position);
        /// <summary>The hull of the ship itself is between the player and the picked system.</summary>
        public bool PickedMasked => Picked != null && Locked != null && Locked.ship && !Tactical.Visible(Locked.def, Picked, FromHere(Locked)); public Vector3 FromHere(Vessel v) => v.ship.transform.InverseTransformPoint(ship.transform.position);
        public void Pick(HullSystem s) { Picked = s; audioDirector.Play("ui.move"); }
        /// <summary>One key: through everything the scanner has found that still works, then back to the hull as a whole.</summary>
        void NextSystem()
        {
            if (Locked?.systems == null) { hud.Message(Locked == null ? "NO SHIP PICKED. [H]" : "TOO SMALL TO PICK PARTS OF"); audioDirector.Play("ui.deny"); return; } var known = Locked.systems.all.Where(s => s.detail > 0 && s.Working).OrderBy(s => s.kind).ToList(); if (known.Count == 0) { hud.Message(Locked.systems.all.Exists(s => s.Working && s.detail == 0) ? "NOTHING IDENTIFIED YET. SCAN HER [R]" : "NOTHING LEFT TO PICK"); audioDirector.Play("ui.deny"); return; } int i = known.IndexOf(Picked); Pick(i + 1 < known.Count ? known[i + 1] : null);
        }
        void OnSystemLost(Vessel v, HullSystem s, IFighter by)
        {
            if (v.ship) audioDirector.combat.Groan(v.ship.transform.position); if (by != fighter) return; s.detail = 2; string what = Tactical.Name(v.def, s).ToUpperInvariant(); hud.Message(what + " DESTROYED", 4); Standing.Add(save, system.id, v.side == Side.Pirate ? 0.4f : 0); if (s.kind == SystemKind.Engine && v.systems.Count(SystemKind.Engine) == 0) Companion("war_drift", "SHE HAS LOST HER DRIVE. SHE CANNOT TURN AFTER US ANY MORE", 6, 1); else if (s.kind == SystemKind.Sensor && v.systems.Count(SystemKind.Sensor) == 0) Companion("war_blind", "SHE IS SHOOTING BLIND", 5, 1); else if (s.kind == SystemKind.Shield && v.systems.Count(SystemKind.Shield) == 0) Companion("war_bare", "HER SHIELD WILL NOT COME BACK", 5, 1); else if (s.kind == SystemKind.Turret && v.systems.Count(SystemKind.Turret) == 0) Companion("war_silent", "THAT WAS HER LAST GUN", 5, 1);
            if (v.systems.Crippled && v.contract == null) { traffic.Strand(v, by); Companion("war_left", $"THE CREW OF THE {v.name.ToUpperInvariant()} IS TAKING TO THE BOATS", 6, 1); }
        }

        public void Lock(Vessel v) { if (v != Locked) Picked = null; Locked = v; if (v != null) { audioDirector.Play("ui.move"); if (tools.Has(Tool.Guns) && StanceOf(v) == Stance.Hostile) tools.tool = Tool.Guns; } }
        /// <summary>One key: the nearest hostile, then the next one; without hostiles, whoever is around.</summary>
        void NextShip()
        {
            var at = ship.WorldPosition; var seen = traffic.all.Where(v => v.Alive && !v.Inside && v.cruise < 3000 && math.distance(v.position, at) < LockReach).OrderBy(v => math.distance(v.position, at)).ToList(); var hostile = seen.Where(v => StanceOf(v) == Stance.Hostile).ToList(); var list = hostile.Count > 0 ? hostile : seen; if (list.Count == 0) { hud.Message("NO SHIPS IN REACH"); audioDirector.Play("ui.deny"); return; } int i = list.IndexOf(Locked); Lock(list[(i + 1) % list.Count]);
        }

        // ------------------------------------------------------------------ the player is hit
        public void PlayerStruck(in Blow b, Vector3 point, Vector3 normal, IFighter by)
        {
            if (!fighter.Reachable) return; var r = fighter.Body.Take(b); fighter.lastHit = Time.time; Vector3 from = by is Vessel v && v.ship ? v.ship.transform.position : point + normal * 100; float heavy = Mathf.Clamp(b.damage / 14, 0.4f, 2.5f); fx.Struck(r, point, normal, heavy, ship.transform, 9); audioDirector.combat.Struck(r, point, true); hud.Hurt(from, r); rig.Shake(Mathf.Clamp((r == HitResult.Shield ? 0.08f : 0.22f) * heavy, 0.05f, 0.7f));
            if (by is Vessel e && Locked == null && e.ship) Lock(e); if (ship.cruise == CruiseState.Spooling && r != HitResult.Shield) { ship.ToggleCruise(); hud.Message("CRUISE INTERRUPTED BY FIRE"); }
            if (r == HitResult.ShieldDown) Companion("shield_down", "SHIELD IS DOWN", 3, 1); else if (r == HitResult.Hull && fighter.Body.HullShare < 0.35f && Time.time > alarmNext) { alarmNext = Time.time + 14; audioDirector.Play("warn.collision"); Companion("hull_low", $"HULL AT {fighter.Body.HullShare * 100:0} PERCENT. WE SHOULD NOT BE HERE", 5, 1); } else if (r == HitResult.Destroyed && !EchoBack()) StartCoroutine(ShotDown());
        }

        string Attackers() => string.Join("; ", traffic.near.Where(v => v.foe == fighter).Select(v => $"{v.name} ({v.def.id}) at {math.distance(v.position, fighter.At):0} m"));
        /// <summary>Losing a fight costs money, time and the cargo, never the game: a tug brings ship and pilot back to the last port.</summary>
        IEnumerator ShotDown()
        {
            if (Down) yield break; Debug.Log($"[HS] Shot down, boarding {boarding.State}, by {Attackers()}"); Down = true; busy = true; fx.Explosion(ship.transform.position + ship.transform.forward * 4, ship.state.velocity, 9); audioDirector.combat.Exploded(ship.transform.position, 9); rig.Shake(1.5f); ship.throttle = 0; menus.CloseService(); hud.Message("REACTOR SHUT DOWN. EMERGENCY BEACON SENT", 6); float t = Time.time + 1.6f; while (Time.time < t) yield return null; hud.FadeTo(1); while (hud.FadeLevel < 0.99f) yield return null;
            ship.quiet = false; boarding.Reset(); long fee = Hull.Lost(save, assets); missions.Reset(); traffic.NewSystem(); missions.NewSystem(); Locked = null; fighter.Forgive(); foreach (var id in calls.Keys.ToArray()) Drop(id); save.clock += 6; markets.Advance(); if (ship.cruise != CruiseState.Off) ship.ToggleCruise(); ship.controlsLocked = false; FitCombat(true); fighter.Body.shield = 0; ShowCargo(); busy = false; Down = false; ReturnToDock(); hud.Message($"A TUG BROUGHT YOU IN. RESCUE FEE {fee:#,0} CREDITS. YOUR CARGO IS GONE; AN ENGINEER CAN MEND THE HULL", 10); Speak("ship_lost");
        }

        // ------------------------------------------------------------------ repairs
        public float HullMissing => fighter.Body.hullMax - fighter.Body.hull; public long RepairCost => Hull.RepairCost(HullMissing);
        public long RepairHull() { if (!Docked) return 0; var o = save.Ship(ship.def.id); o.damage = 1 - fighter.Body.HullShare; long paid = Hull.Repair(save, o, fighter.Body.hullMax); fighter.Body.hull = fighter.Body.hullMax * (1 - o.damage); if (paid > 0) { audioDirector.Play("hand.module.lock"); Save(); } return paid; }

        // ------------------------------------------------------------------ news from the traffic
        const double Hear = 260000;
        void OnAttack(Vessel v, IFighter by)
        {
            if (v.side != Side.Civil || v.contract != null || by == fighter || !Started || Docked || calls.Count > 0) return; double d = math.distance(v.position, ship.WorldPosition); if (d > Hear) return; var t = new NavTarget { name = v.name, kind = "DISTRESS CALL", description = "A ship of the ordinary traffic has called for help. Nobody has to answer.", position = v.position, radius = 60, arrival = 2200 }; calls[v.id] = t; world.targets.Add(t); NewTargets(); audioDirector.Play("ui.comm"); Companion("distress", $"DISTRESS CALL: {v.name.ToUpperInvariant()} UNDER ATTACK, {UI.Format.Distance(d).ToUpperInvariant()}. IT IS ON THE CHART", 8);
        }
        void Drop(int id) { if (!calls.TryGetValue(id, out var t)) return; calls.Remove(id); world.targets.Remove(t); if (target == t) target = world.TargetOf(station) ?? targets[0]; NewTargets(); }

        void OnVesselLost(Vessel v, IFighter by)
        {
            bool mine = by == fighter; Drop(v.id); if (mine)
            {
                if (v.side == Side.Pirate) { save.kills++; long bonus = v.def.Capital ? 1800 : v.def.id == "brute" ? 260 : 120; if (v.contract == null || !v.prize) { save.credits += bonus; save.earned += bonus; save.fromSecurity += bonus; hud.Message($"{v.name.ToUpperInvariant()} {(v.stranded ? "ABANDONED" : "DESTROYED")}. {bonus} CREDITS FROM THE WARDENS", 5); } Standing.Add(save, system.id, Standing.Kill); }
                else { Standing.Add(save, system.id, Standing.Murder); fighter.wanted = 300; Companion("murder", $"THAT WAS THE {v.name.ToUpperInvariant()}. NOBODY HERE WILL FORGET IT", 7, 1); }
            }
            if (v == Locked) Locked = traffic.near.Where(x => x != v && x.Alive && StanceOf(x) == Stance.Hostile).OrderBy(x => math.distance(x.position, ship.WorldPosition)).FirstOrDefault(); if (v.ship || mine || math.distance(v.position, ship.WorldPosition) < 120000) LeaveHulk(v);
        }

        void OnSaved(Vessel v)
        {
            Drop(v.id); if (!v.playerHelped || v.contract != null) return; long thanks = 300 + 20 * v.units; save.credits += thanks; save.earned += thanks; save.fromSecurity += thanks; Standing.Add(save, system.id, Standing.Rescue); Companion("thanks", $"{v.name.ToUpperInvariant()} SENDS THANKS AND {thanks:#,0} CREDITS", 7); audioDirector.Play("ui.trade");
        }

        void LeaveHulk(Vessel v)
        {
            var h = v.systems == null ? Hulks.Leave(save, system.id, v.name, v.def.id, v.cargo, v.units, v.position) : Hulks.Leave(save, system.id, v.name, v.def.id, null, 0, v.position, Hulks.Surviving(v.systems, v.stranded, v.seed), v.stranded, (float3)v.heading.eulerAngles); boarding.BecameWreck(v, h.id); var w = world.AddHulk(h, save, assets); if (w && math.distance(v.position, ship.WorldPosition) < 40000) { world.Chart(w); NewTargets(); }
        }

        /// <summary>The prepared couplings give way: her drive and her shield are gone.</summary>
        public void CutPower(Vessel v)
        {
            if (v.systems == null) return; foreach (var s in v.systems.all.Where(x => x.Working && (x.kind == SystemKind.Engine || x.kind == SystemKind.Shield || x.kind == SystemKind.Vent)).ToArray()) if (v.systems.Damage(s, s.hpMax)) { if (v.ship) v.ship.crew?.Ruin(s, true); v.systems.Fit(v.body); } v.body.shield = 0; if (v.ship) audioDirector.combat.Groan(v.ship.transform.position); hud.Message($"{v.name.ToUpperInvariant()} HAS LOST HER POWER", 5);
        }

        // ------------------------------------------------------------------ developer options
        public void DevHeal() { if (!Cheat("SHIP RESTORED")) return; fighter.Body.Restore(); save.Ship(ship.def.id).damage = 0; }
        /// <summary>Puts ships in front of the player.</summary>
        public Vessel DevSpawn(string def, Side side, int count = 1, bool attack = true)
        {
            if (Docked || !Cheat($"{count} {def.ToUpperInvariant()}")) return null; Vessel first = null; for (int i = 0; i < count; i++) { var v = traffic.Add(def, side, side == Side.Pirate ? Job.Raid : side == Side.Law ? Job.Patrol : Job.Haul, ship.WorldPosition + (double3)(float3)(ship.transform.forward * 1500 + ship.transform.right * (i * 180 - 90 * (count - 1)))); v.from = v.to = station; v.heading = Quaternion.LookRotation(-ship.transform.forward); if (v.def.Capital) { v.position += (double3)(float3)(ship.transform.forward * 1300); v.heading = Quaternion.LookRotation(ship.transform.right); } v.phase = side == Side.Pirate ? Phase.Lurking : side == Side.Law ? Phase.Watching : Phase.Leaving; v.wait = 60; v.goal = v.position; if (attack && side == Side.Pirate) traffic.Engage(v, fighter); first = first ?? v; } if (first != null) Lock(first); return first;
        }
        /// <summary>A security contract of a kind, signed at once.</summary>
        public Contract DevContract(ContractKind kind, Objective? goal = null)
        {
            if (goal != null) for (int i = 0; i < 40 && !Contracts.SecurityBoard(save, assets, system.sites.First(s => s.Offers(ServiceKind.Mercenary))).Exists(x => x.kind == kind && x.Goal == goal); i++) save.clock += Contracts.BoardHours; // wait for a board that has it
            var site = system.sites.FirstOrDefault(s => s.Offers(ServiceKind.Mercenary)); if (!site || !Cheat(kind.ToString().ToUpperInvariant() + " CONTRACT")) return null; var c = Contracts.SecurityBoard(save, assets, site).Find(x => x.kind == kind && (goal == null || x.Goal == goal)); if (c == null) { hud.Message("NONE LEFT ON THE BOARD"); return null; } if (ReputationHere < Standing.Needed(c.difficulty)) Standing.Add(save, system.id, Standing.Needed(c.difficulty) - ReputationHere); if (Accept(c) != ContractResult.Ok) return null; Track(c); return c;
        }
        /// <summary>For trying out what the loss of a system does to a large ship.</summary>
        public void DevSystems(SystemKind? kind, float share = 1) { var v = Locked; if (v?.systems == null) { hud.Message("PICK A LARGE SHIP FIRST [H]"); return; } if (!Cheat("SYSTEMS OF " + v.name.ToUpperInvariant())) return; foreach (var s in kind == null ? new[] { Picked } : v.systems.all.Where(x => x.kind == kind).ToArray()) if (s != null && s.Working) { if (v.systems.Damage(s, s.hpMax * share)) { if (v.ship) v.ship.crew?.Ruin(s, true); v.systems.Fit(v.body); OnSystemLost(v, s, fighter); } } }
        public void DevReadAll() { if (Locked?.systems != null && Cheat("EVERY SYSTEM IDENTIFIED")) foreach (var s in Locked.systems.all) s.detail = 2; }
        public void DevStanding(float by) { if (Cheat($"STANDING {by:+0;-0}")) Standing.Add(save, system.id, by); }
    }
}
