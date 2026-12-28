using System.Collections;
using System.Collections.Generic;
using System.Linq;
using HumanityScattered.Combat;
using HumanityScattered.Data;
using HumanityScattered.Economy;
using HumanityScattered.Models;
using HumanityScattered.Player;
using HumanityScattered.Ships;
using Unity.Mathematics;
using UnityEngine;

using Security = HumanityScattered.Combat.Security;
using Task = HumanityScattered.Combat.Task;

namespace HumanityScattered.Space
{
    public enum BoardState { None, Approach, Attached, Leaving }

    /// <summary>One way into another ship: a boarding port on a vessel of the traffic, or on a wreck whose crew has left.</summary>
    public sealed class BoardingPoint
    {
        public Vessel vessel; public Wreck wreck; public ShipDefinition def; public MountPoint port; public string key, name; public Contract contract;
        public Transform Hull => vessel != null ? vessel.ship ? vessel.ship.transform : null : wreck && wreck.Shown ? wreck.transform : null; public bool Crewed => vessel != null && !vessel.derelict;
        /// <summary>Out of the hull, in the space of the ship; the outer end of the collar at deck height.</summary>
        public Vector3 Outward => Boarding.Outward(port); public Vector3 End => Boarding.Mouth(port);
        public Vector3 WorldOut => Hull.TransformDirection(Outward); public Vector3 WorldEnd => Hull.TransformPoint(End);
    }

    /// <summary>
    /// Boarding: the approach to a port, the clamps and the sleeve, the visit itself and the way back. Outside it moves the
    /// ship like the docking computer does; inside it connects the walker, the security of the other ship and the saved game.
    /// </summary>
    public sealed class Boarding
    {
        /// <summary>Metres at which the boarding computer takes over, and the speed it accepts.</summary>
        public const float Reach = 220, Slow = 30, PortOut = 2.6f, DeckDown = 1.2f, Shy = 14; public const double StandOff = 900;
        public static Vector3 Outward(in MountPoint p) => p.position.x >= 0 ? Vector3.right : Vector3.left;
        public static Vector3 Mouth(in MountPoint p) => p.position + Outward(p) * PortOut + Vector3.down * DeckDown;
        /// <summary>Where the player's ship lies, seen from the other one: hatch side to the port, decks level.</summary>
        public static Pose Berth(in MountPoint p, ShipDefinition mine, float back = 0)
        {
            Vector3 o = Outward(p); var turn = Quaternion.LookRotation(Vector3.Cross(Vector3.up, -o), Vector3.up); return new Pose(Mouth(p) + o * back - turn * new Vector3(-BoardedShip.Gap, mine.hatchPosition.y, mine.hatchPosition.z), turn);
        }

        readonly Game g; public Boarding(Game game) { g = game; } PlayerShip ship => g.ship; InteriorWalker walker => g.walker;
        public BoardState State { get; private set; } public BoardingPoint At { get; private set; } public BoardedShip Inside { get; private set; } public Infiltration Rules => Inside ? Inside.rules : null; public float sleeve { get; private set; } BoardRecord record; ModuleDefinition prize; bool prizeWanted; Transform tunnel; Pose from; float along, length, nextLook; bool loading; readonly List<Renderer> outside = new List<Renderer>(); bool hidden; readonly Dictionary<int, BoardRecord> loose = new Dictionary<int, BoardRecord>(); double3 leaveTo;
        public bool Busy => State != BoardState.None; public bool Attached => State == BoardState.Attached || State == BoardState.Leaving; public bool On(Vessel v) => v != null && Attached && At?.vessel == v; public bool Sealed => State == BoardState.Attached && sleeve >= 1 && Inside; /// <summary>The way through is open.</summary>
        public bool Open => Sealed && ship.hatchOpen > 0.92f; public bool Aboard => Sealed && walker.OutsideShip && InPlace.z > 0; public Vector3 InPlace => BoardedShip.FromShip(walker.position, ship.def);
        /// <summary>Equipment in the player's arms.</summary>
        public ModuleDefinition Carrying { get; private set; } public ModuleDefinition Prize => record != null && record.taken ? null : prize; Vector3? dropped; bool unclamped; public bool Unclamped => unclamped; public BoardRecord Record => record;
        public int Couplings => Inside ? Inside.layout.couplings.Length : 0; readonly HashSet<int> cut = new HashSet<int>(); public bool PowerCut => record != null && Inside && record.cut >= Couplings;

        // ------------------------------------------------------------------ finding a way in
        /// <summary>The nearest port the player knows about.</summary>
        public BoardingPoint Near { get; private set; } public float Distance { get; private set; }

        /// <summary>Every port the player knows about here, a few times a second.</summary>
        public readonly List<BoardingPoint> Known = new List<BoardingPoint>();
        public static bool Boardable(Vessel v) => v != null && v.Alive && v.def.interior != "" && (v.derelict || v.def.Capital);
        public IEnumerable<BoardingPoint> Points()
        {
            foreach (var v in g.traffic.all) if (v.portSeen && v.ship && Boardable(v)) foreach (var p in v.def.mounts) if (IsPort(p)) yield return new BoardingPoint { vessel = v, def = v.def, port = p, name = v.name, contract = Contracts.Find(g.save, v.contract), key = v.contract ?? "" };
            foreach (var w in g.world.wrecks) { if (!w.Shown || !w.Scanned) continue; if (w.def.vessel) { foreach (var p in w.def.vessel.mounts) if (IsPort(p)) yield return new BoardingPoint { wreck = w, def = w.def.vessel, port = p, name = w.def.displayName, key = Discoveries.Key(w.def) }; continue; } var h = g.save.hulks.Find(x => x.id == w.def.id); if (h == null || !h.intact) continue; var d = g.assets.Npc(h.vessel); if (!d || d.interior == "") continue; foreach (var p in d.mounts) if (IsPort(p)) yield return new BoardingPoint { wreck = w, def = d, port = p, name = h.name, key = h.id }; }
        }
        static bool IsPort(in MountPoint p) => p.defaultModule && p.defaultModule.role == ModuleRole.Port;

        /// <summary>Why the boarding computer will not take over, or null.</summary>
        public string Block(BoardingPoint p)
        {
            if (p == null) return "NO KNOWN BOARDING PORT NEAR"; if (ship.cruise != CruiseState.Off) return "LEAVE CRUISE FIRST"; if (p.vessel != null && p.Crewed && (p.vessel.watch.state == Alertness.Detected || p.vessel.foe != null)) return "SHE KNOWS WE ARE HERE. THE PORT IS BARRED";
            if (Vector3.Angle(ship.transform.position - p.WorldEnd, p.WorldOut) > 72) return "THE PORT IS ON HER OTHER SIDE"; if (Distance > Reach) return $"BOARDING COMPUTER NEEDS {Reach:0} M. PORT AT {Distance:0} M"; if (math.length(ship.state.velocity - (p.vessel?.velocity ?? 0)) > Slow) return $"TOO FAST. BELOW {Slow:0} M/S"; return null;
        }

        /// <summary>The docking key. False when there is nothing here for it to do.</summary>
        public bool Key()
        {
            if (State == BoardState.None) { if (Near == null || Distance > 600 || g.docking.State != DockState.None) return false; string why = Block(Near); if (why != null) { g.hud.Message(why); g.audioDirector.Play("ui.deny"); return true; } Begin(Near); return true; }
            if (State == BoardState.Approach) { Abort(); g.hud.Message("BOARDING CANCELLED"); return true; } if (State == BoardState.Attached && sleeve >= 1) { Leave(); return true; } return true;
        }

        void Begin(BoardingPoint p)
        {
            At = p; State = BoardState.Approach; ship.controlsLocked = true; ship.throttle = 0; ship.state.velocity = 0; from = Local(new Pose(ship.transform.position, ship.transform.rotation)); along = 0; var stop = Berth(p.port, ship.def, Shy); length = Mathf.Max(2.5f, Vector3.Distance(from.position, stop.position) / 14, Quaternion.Angle(from.rotation, stop.rotation) / 28); g.audioDirector.Play("ui.comm"); g.Companion("board_approach", $"TAKING US TO HER {(p.port.position.x > 0 ? "STARBOARD" : "PORT")} SIDE. NO NOISE", 5); g.StartCoroutine(Prepare(p));
        }
        Pose Local(Pose w) => new Pose(At.Hull.InverseTransformPoint(w.position), Quaternion.Inverse(At.Hull.rotation) * w.rotation); void Put(Pose l) { ship.transform.SetPositionAndRotation(At.Hull.TransformPoint(l.position), At.Hull.rotation * l.rotation); ship.state.rotation = ship.transform.rotation; ship.state.velocity = At.vessel?.velocity ?? 0; ship.state.angularVelocity = 0; }

        /// <summary>Loaded with everything else, so that nobody has to wait in front of a port while rooms are built.</summary>
        public static IEnumerable<(string, int)> Models(GameAssets a) => a.npcShips.Concat(a.systems.SelectMany(s => s.discoveries).Select(d => d.vessel).Where(d => d)).Where(d => d.interior != "").Select(d => (InteriorKit.Get(d.interior).Model, 0)).Distinct().Concat(new[] { ("door_leaf", 0), ("board_camera", 0), ("board_drone", 0), ("st_gangway", 0) });
        /// <summary>For the playtest: how far the manoeuvre is.</summary>
        public string Progress => $"{State}, {along:0.00} along, sleeve {sleeve:0.00}{(loading ? ", still loading" : "")}{(Inside ? "" : ", no rooms")}";

        /// <summary>Puts the rooms together while the ship is still on its way.</summary>
        IEnumerator Prepare(BoardingPoint p)
        {
            loading = true; var l = InteriorKit.Get(p.def.interior); yield return Game.LoadModels(new[] { (l.Model, 0), ("door_leaf", 0), ("board_camera", 0), ("board_drone", 0), ("st_gangway", 0) }); if (At != p || Inside) { loading = false; yield break; }
            record = p.vessel != null && p.contract == null ? loose.TryGetValue(p.vessel.id, out var r) ? r : loose[p.vessel.id] = new BoardRecord { key = "" } : Boardings.Record(g.save, p.key); prizeWanted = p.contract != null && p.contract.item != ""; prize = prizeWanted ? g.assets.Module(p.contract.item) : p.wreck && p.wreck.def.vessel ? p.wreck.def.prize : Boardings.Prize(g.assets, p.key != "" ? p.key : p.name, !p.Crewed); unclamped = false; dropped = null; cut.Clear();
            Inside = new GameObject("Boarded " + p.name).AddComponent<BoardedShip>(); Inside.transform.SetParent(ship.transform, false); Inside.transform.localPosition = BoardedShip.ToShip(Vector3.zero, ship.def); Inside.transform.localRotation = Quaternion.Euler(0, -90, 0); Inside.Build(l, g.assets, record.taken ? null : prize, p.Crewed); for (int i = 0; i < record.cut && i < l.couplings.Length; i++) cut.Add(i); Inside.DoorMoved = (d, open) => { if (Attached) g.audioDirector.PlayAt(open ? "door.port.open" : "door.port.close", Inside.transform, d.plan.At + Vector3.up, 1, 1); };
            tunnel = ModelLibrary.Spawn("st_gangway", ship.transform).transform; tunnel.localRotation = Quaternion.Euler(0, 180, 0); tunnel.localPosition = Hatch; Show(false); Sleeve(); loading = false;
        }
        Vector3 Hatch => ship.def.hatchPosition + new Vector3(-0.32f, 0, 0); void Sleeve() { if (!tunnel) return; bool any = sleeve > 0.01f; if (tunnel.gameObject.activeSelf != any) tunnel.gameObject.SetActive(any); tunnel.localScale = new Vector3(Mathf.Max(0.02f, sleeve * (BoardedShip.Gap + Hatch.x + 0.22f) / 6), 1, 1); }

        // ------------------------------------------------------------------ frame
        public void Tick(float dt)
        {
            if (!g.Started || dt <= 0) { if (Busy && At.Hull) Put(Held()); return; } if (State == BoardState.None) { Look(); return; } if (!At.Hull) { Break("SHE IS GONE"); return; } if (At.vessel != null && !At.vessel.Alive) { Break("SHE IS BREAKING UP"); return; }
            switch (State)
            {
                case BoardState.Approach:
                    if (At.Crewed && At.vessel.watch.state == Alertness.Detected) { Abort(); g.Companion("board_seen", "THEY HAVE SEEN US COMING. BREAKING OFF", 5, 1); return; } if (along < 1) along = Mathf.Min(1, along + dt / length); else if (!loading) along = Mathf.Min(2, along + dt / 5.5f); Put(Held()); if (along < 2) break;
                    State = BoardState.Attached; if (At.vessel != null) At.vessel.boarded = true; ship.quiet = At.Crewed; g.rig.Shake(0.3f); g.audioDirector.PlayAt("dock.clamp.light", ship.transform, Hatch + Vector3.down); g.audioDirector.PlayAt("dock.gangway.extend", ship.transform, Hatch + Vector3.left * 2); g.fx.Vapour(ship.transform.TransformPoint(Hatch + Vector3.left * 3), ship.transform.right * -1.5f, 0.8f, 10); g.NewUsables(); g.Companion("board_docked", At.Crewed ? "WE ARE ON HER. I CANNOT SEE INSIDE. BE QUICK" : "CLAMPED ON. NO ANSWER FROM INSIDE", 7); break;
                case BoardState.Attached: Put(Held()); if (sleeve < 1) { sleeve = Mathf.Min(1, sleeve + dt / 3); if (sleeve >= 1) g.audioDirector.PlayAt("dock.pressure", ship.transform, Hatch); } Sleeve(); Visit(dt); break;
                case BoardState.Leaving:
                    if (ship.hatchOpen > 0.02f) { Put(Held()); break; } if (sleeve > 0) { sleeve = Mathf.Max(0, sleeve - dt / 2); Sleeve(); Put(Held()); if (sleeve <= 0) { g.audioDirector.PlayAt("dock.release", ship.transform, Hatch + Vector3.down); if (At.vessel != null) At.vessel.boarded = false; along = 1; } break; }
                    along += dt / 5; Put(Held()); if (along >= 2) Free(); break;
            }
        }

        /// <summary>Where the ship is now, in the space of the other hull: first to a point off the port, then straight in; leaving goes straight out.</summary>
        Pose Held()
        {
            float back = State == BoardState.Leaving ? Mathf.SmoothStep(0, 46, along - 1) : State == BoardState.Attached ? 0 : along <= 1 ? Shy : Mathf.SmoothStep(Shy, 0, along - 1); if (State == BoardState.Leaving && sleeve > 0) back = 0; var to = Berth(At.port, ship.def, back); if (State != BoardState.Approach || along >= 1) return to; float k = Mathf.SmoothStep(0, 1, along); return new Pose(Vector3.Lerp(from.position, to.position, k), Quaternion.Slerp(from.rotation, to.rotation, k));
        }

        void Look()
        {
            if (Time.time < nextLook) return; nextLook = Time.time + 0.2f; Near = null; Distance = float.MaxValue; Known.Clear(); if (g.Docked || g.fold.Busy) return; foreach (var p in Points()) { if (!p.Hull) continue; Known.Add(p); float d = Vector3.Distance(ship.transform.position, p.WorldEnd) - BoardedShip.Gap; if (d < Distance) { Distance = Mathf.Max(0, d); Near = p; } }
        }

        void Leave() { State = BoardState.Leaving; along = 1; ship.hatchTarget = 0; Rules?.Stop(); g.audioDirector.Play("ui.ok"); g.audioDirector.PlayAt("dock.gangway.retract", ship.transform, Hatch + Vector3.left * 2); g.hud.Message("RELEASING CLAMPS", 3); g.NewUsables(); }
        /// <summary>Clear of her. A crew that never noticed goes on not noticing; one that did is looking for us.</summary>
        void Free()
        {
            var v = At.vessel; bool known = v != null && At.Crewed && Rules != null && Rules.alarms > 0 && !(Rules.cancelUsed && Rules.state != Security.Alarm); bool dark = PowerCut && At.Crewed; Vector3 push = At.WorldOut * 14; Clear(); ship.state.velocity = push; if (v == null || !v.Alive) return; if (dark) g.CutPower(v); if (known) { v.watch.Alarm(g.ship.WorldPosition); g.Companion("board_known", "THEY KNOW. GET AWAY FROM HER", 5, 1); } else v.watch.Reset();
        }
        void Abort() { if (State != BoardState.Approach) return; Clear(); }
        void Break(string why) { bool inside = walker.OutsideShip; Debug.Log($"[HS] Boarding broke off: {why}, {State}, {At.name}, {At.vessel?.phase}, alive {At.vessel?.Alive}, hull {(bool)At.Hull}"); Clear(); if (inside) { walker.position = ship.def.standUpPosition; walker.velocity = Vector3.zero; } g.hud.Message(why, 5); g.audioDirector.Play("warn.collision"); }

        void Clear()
        {
            Show(false); foreach (var r in outside) if (r) r.forceRenderingOff = false; outside.Clear(); hidden = false; if (Inside) Object.Destroy(Inside.gameObject); Inside = null; if (tunnel) Object.Destroy(tunnel.gameObject); tunnel = null; if (At?.vessel != null) At.vessel.boarded = false; if (Carrying) { Carrying = null; walker.burden = 1; } thrown = false; sleeve = 0; State = BoardState.None; At = null; Near = null; nextLook = Time.time + 1; ship.controlsLocked = false; ship.throttle = 0; ship.hatchTarget = 0; ship.hatchOpen = 0; g.NewUsables();
        }
        /// <summary>Ends everything at once: another system, a rescue, another ship.</summary>
        public void Reset() { if (Busy) Clear(); loose.Clear(); Near = null; }

        /// <summary>From the tunnel on, the rooms are there and the hull around them is not drawn; from the ship it is the other way round.</summary>
        void Show(bool inside)
        {
            if (Inside && Inside.gameObject.activeSelf != inside) Inside.gameObject.SetActive(inside); if (inside == hidden) return; hidden = inside; if (inside) { outside.Clear(); if (At.Hull) foreach (var r in At.Hull.GetComponentsInChildren<Renderer>(true)) if (!r.transform.IsChildOf(ship.transform)) outside.Add(r); } foreach (var r in outside) if (r) r.forceRenderingOff = inside;
        }

        // ------------------------------------------------------------------ the visit
        void Visit(float dt)
        {
            if (!Inside) return; bool walking = !g.Seated; Vector3 p = InPlace; bool through = walking && Open && walker.OutsideShip && p.z > -2.6f; Show(through); if (!Sealed) return; var was = Rules.state; bool aboard = walking && Aboard; if (Rules.Tick(p, aboard, dt)) Changed(was); if (aboard) Said(p);
            if (Rules.Doing != Task.None) { if (!aboard) Rules.Stop(); else { int which = Rules.Which; var done = Rules.Work(p, dt); if (done != Task.None) Done(done, which); } }
            Pose? held = null; if (Carrying) { Quaternion look = Quaternion.Euler(0, walker.yaw + Concourse.YawFromShip, 0); held = new Pose(p + look * new Vector3(0.12f, 0.92f, 0.72f), look * Quaternion.Euler(0, 90, 0)); if (walking && !walker.OutsideShip) Stowed(); } Inside.Tick(dt, held); if (through) Inside.Look(g.rig.cam); if (Rules.Caught && !thrown) { thrown = true; g.StartCoroutine(Caught()); }
        }

        string heard = ""; bool thrown;
        void Said(Vector3 p) { if (heard == At.key + At.name) return; if (p.z < 5) return; heard = At.key + At.name; g.hud.Message(Inside.layout.title, 5); if (At.wreck && At.wreck.def.discovery == DiscoveryKind.Facility) g.Speak("facility_inside"); }

        void Changed(Security was)
        {
            switch (Rules.state)
            {
                case Security.Curious: if (was < Security.Curious) g.audioDirector.Play("ui.move", 0.9f, 0.7f); break;
                case Security.Searching: g.audioDirector.Play("warn.caution", 0.8f); g.Companion("inside_search", "SOMETHING IS LOOKING FOR YOU", 4, 1); break;
                case Security.Alarm: g.audioDirector.Play("warn.collision"); g.Companion("inside_alarm", Rules.crew ? $"ALARM. HER CREW WILL BE THERE IN {Infiltration.Countdown:0} SECONDS. COME BACK" : "THE GUARD HAS SEEN YOU. COME BACK", 7, 1); break;
                case Security.Calm: if (was == Security.Searching || was == Security.Curious) g.audioDirector.Play("ui.ok", 0.5f, 0.8f); break;
            }
        }

        // ---- what can be done, as things to look at and use ----
        public void Usables(System.Action<Vector3, float, System.Func<string>, System.Action, System.Func<bool>> add)
        {
            var l = Inside ? Inside.layout : null; if (l == null) return; Vector3 S(Vector3 h) => BoardedShip.ToShip(h, ship.def); bool Idle() => Inside && Aboard && Rules.Doing == Task.None && !Carrying; void Do(Task t, int i, string sound) { Rules.Begin(t, i, InPlace); g.audioDirector.Play(sound); }
            for (int i = 0; i < Rules.doors.Count; i++) { int k = i; var d = Rules.doors[i]; if (d.plan.lockKind == DoorLock.Open) continue; bool secure = d.plan.lockKind == DoorLock.Secure; foreach (int side in new[] { -1, 1 }) { Vector3 at = d.plan.At + (d.plan.across ? new Vector3(0.3f * side, 1.2f, 0) : new Vector3(0, 1.2f, 0.3f * side)); int s = side; add(S(at), 1.5f, () => $"Bypass the {(secure ? "security " : "")}lock ({Infiltration.Seconds(Task.Bypass, d.plan.lockKind):0} s)", () => Do(Task.Bypass, k, "hand.switch"), () => Idle() && !d.unlocked && ((d.plan.across ? InPlace.x - d.plan.x : InPlace.z - d.plan.z) * s > 0)); } }
            add(S(l.terminal), 1.6f, () => Rules.state == Security.Alarm ? Rules.cancelUsed ? "The terminal no longer obeys you" : "Call off the alarm (3 s)" : Rules.camerasOff > 5 ? $"Cameras are blind for {Rules.camerasOff:0} s" : $"Blind the cameras for {Infiltration.CamerasOff:0} s", () => { if (Rules.TerminalUseful) Do(Task.Terminal, 0, "hand.switch"); else g.audioDirector.Play("ui.deny"); }, Idle);
            add(S(l.records), 1.6f, () => record.records ? "Records copied" : "Copy the ship's records (8 s)", () => { if (record.records) g.audioDirector.Play("ui.deny"); else Do(Task.Records, 0, "hand.switch"); }, Idle);
            for (int i = 0; i < l.couplings.Length; i++) { int k = i; add(S(l.couplings[i]), 1.6f, () => cut.Contains(k) ? "Coupling: dead" : "Prepare the power coupling to fail (5 s)", () => { if (cut.Contains(k)) g.audioDirector.Play("ui.deny"); else Do(Task.Coupling, k, "hand.module.release"); }, Idle); }
            for (int i = 0; i < Rules.cameras.Count; i++) { int k = i; var c = Rules.cameras[i]; add(S(c.plan.at), 1.2f, () => "Cover the camera", () => Do(Task.Cover, k, "hand.switch"), () => Idle() && Rules.Under(c, InPlace)); }
        }

        /// <summary>Things that move cannot be in a fixed list: guards from behind, and the equipment wherever it lies.</summary>
        public (string label, System.Action use)? Close(Vector3 eye, Vector3 look)
        {
            if (!Aboard || Rules.Doing != Task.None) return null; Vector3 p = InPlace; void Do(Task t, int i, string sound) { Rules.Begin(t, i, p); g.audioDirector.Play(sound); } float Facing(Vector3 h) => Vector3.Dot((BoardedShip.ToShip(h, ship.def) - eye).normalized, look);
            if (Carrying) return ("Put it down", () => { SetDown(); });
            for (int i = 0; i < Rules.drones.Count; i++) { int k = i; var d = Rules.drones[i]; if (Rules.Behind(d, p) && Facing(d.at) > 0.6f) return ($"Pull the guard's breaker ({Infiltration.DroneOff:0} s)", () => Do(Task.Breaker, k, "hand.switch")); }
            if (Inside.prize && !record.taken) { Vector3 at = Inside.prize.localPosition; float d = new Vector2(at.x - p.x, at.z - p.z).magnitude; if (d < 1.75f && Facing(at) > 0.55f) return unclamped ? ($"Lift the {prize.displayName}", () => { if (Boardings.CanStow(g.save, prize, ship.Capacity)) Do(Task.Lift, 0, "hand.cargo"); else { g.hud.Message($"NO SPACE IN OUR HOLD. IT NEEDS {Boardings.Units(prize)} UNITS"); g.audioDirector.Play("ui.deny"); } }) : ($"Release the clamps of the {prize.displayName} (6 s)", () => Do(Task.Clamps, 0, "hand.module.release")); } return null;
        }
        void SetDown() { if (!Carrying) return; Vector3 p = InPlace; Quaternion look = Quaternion.Euler(0, walker.yaw + Concourse.YawFromShip, 0); Vector3 at = p + look * Vector3.forward * 0.6f; if (!Rules.Open(p + Vector3.up * 0.4f, at + Vector3.up * 0.4f)) at = p; dropped = at; Carrying = null; walker.burden = 1; Inside.Rest(at); g.audioDirector.Play("hand.cargo", 0.7f, 1.1f); }

        void Done(Task t, int which)
        {
            switch (t)
            {
                case Task.Bypass: g.audioDirector.PlayAt("door.hatch.open", Inside.transform, Rules.doors[which].plan.At + Vector3.up); break;
                case Task.Terminal: g.audioDirector.Play("ui.ok"); g.hud.Message($"CAMERAS BLIND FOR {Infiltration.CamerasOff:0} SECONDS", 4); break;
                case Task.Cover: g.audioDirector.Play("hand.module.lock", 0.7f, 1.3f); break;
                case Task.Breaker: g.audioDirector.Play("shield.down", 0.5f, 1.4f); g.hud.Message($"GUARD OFF FOR {Infiltration.DroneOff:0} SECONDS", 4); break;
                case Task.Records: record.records = true; g.audioDirector.Play("ui.trade"); if (At.wreck && !string.IsNullOrEmpty(At.wreck.def.log)) { g.CopyLog(At.wreck.def, "log_read"); break; } if (At.contract != null && At.contract.kind == ContractKind.Intelligence) { At.contract.step = 1; g.Companion("records_copied", "THAT IS WHAT THEY WANTED. COME HOME", 6); } else if (At.contract == null && At.def.Capital) { g.save.credits += Boardings.Papers; g.save.earned += Boardings.Papers; g.save.fromSecurity += Boardings.Papers; g.Companion("records_sold", $"THE WARDENS PAY {Boardings.Papers} CREDITS FOR HER PAPERS", 6); } else g.Companion("records_old", "OLD MANIFESTS. NOTHING ANYBODY WOULD PAY FOR", 5); g.Save(); break;
                case Task.Coupling: cut.Add(which); record.cut = cut.Count; g.audioDirector.Play("shield.down", 0.8f, 0.8f); if (PowerCut) { if (At.contract != null && At.contract.kind == ContractKind.Sabotage) At.contract.step = 1; g.Companion("power_cut", At.Crewed ? "HER POWER WILL FAIL WHEN WE LET GO" : "THAT WAS THE LAST OF HER POWER", 6); } else g.hud.Message($"{record.cut} OF {Couplings} COUPLINGS PREPARED", 4); g.Save(); break;
                case Task.Clamps: unclamped = true; g.audioDirector.Play("hand.module.release"); break;
                case Task.Lift: Carrying = prize; dropped = null; walker.burden = 0.76f; g.audioDirector.Play("hand.cargo"); if (heard != "lift" + At.key) { heard = "lift" + At.key; g.hud.Message("CARRY IT THROUGH THE SLEEVE INTO YOUR SHIP", 5); } break;
            }
        }

        /// <summary>Back in the own ship with it: from here on it is in the hold and in the saved game.</summary>
        void Stowed()
        {
            var m = Carrying; Carrying = null; walker.burden = 1; if (!Boardings.Stow(g.save, record, m, prizeWanted ? At.contract.id : "", ship.Capacity)) { dropped = new Vector3(0, 0, 3); Inside.Rest(dropped); g.audioDirector.Play("ui.deny"); return; }
            if (Inside.prize) Inside.prize.gameObject.SetActive(false); if (prizeWanted) At.contract.step = 1; g.ShowCargo(); g.audioDirector.CargoMoved(); g.Companion("prize_aboard", $"{m.displayName.ToUpperInvariant()} IS IN OUR HOLD. {(prizeWanted ? "THEY ARE WAITING FOR IT" : "IT GOES TO YOUR STORE WHEN WE DOCK")}", 7); g.AnomalyAboard(m); g.Save();
        }

        /// <summary>The visit has failed, the mission has not: back in the own seat, thrown off, and the other ship awake.</summary>
        IEnumerator Caught()
        {
            var p = At; bool crewed = p.Crewed; g.Hold(true); g.audioDirector.Play("shield.down"); g.hud.FadeTo(1); while (g.hud.FadeLevel < 0.99f) yield return null; Caughts++; headStart = Time.time + 12; if (Busy) { var v = p.vessel; bool dark = PowerCut && crewed; Vector3 push = p.WorldOut; Clear(); if (dark && v != null && v.Alive) g.CutPower(v); ship.quiet = false; ship.transform.position += push * 260; ship.state.velocity = push * 30; if (v != null && v.Alive && crewed) v.watch.Alarm(ship.WorldPosition); }
            walker.position = ship.def.standUpPosition; walker.velocity = Vector3.zero; if (!g.Seated) g.SitDown(); g.rig.SnapChase(); yield return new WaitForSeconds(0.6f); g.hud.FadeTo(0); g.Hold(false); g.Companion("caught", crewed ? "THEY THREW YOU OUT OF THEIR LOCK. I HAVE CUT THE CLAMPS. FLY" : "THE GUARD KNOCKED YOU OUT. I PULLED YOU BACK ABOARD", 8, 1); g.Save();
        }
        public int Caughts { get; private set; } float headStart; /// <summary>Somebody who was thrown out has a few seconds before the guns are manned.</summary>
        public bool HeadStart => Time.time < headStart;

        // ------------------------------------------------------------------ saving, ports, wrecks
        /// <summary>A game saved while the ships hang together goes on a little way off, with everything that was already done.</summary>
        public double3 SavedPosition => At?.Hull ? WorldSpace.ToWorld(At.WorldEnd + At.WorldOut * (float)StandOff) : ship.WorldPosition;
        /// <summary>A ship becomes a wreck: what was taken from her stays taken.</summary>
        /// <summary>The contract is over, but the ship may still be there: what was taken from her stays taken.</summary>
        public void Remember(Vessel v) { var r = v.contract == null ? null : g.save.boarded.Find(x => x.key == v.contract); if (r != null) loose[v.id] = new BoardRecord { key = "", taken = r.taken, records = r.records, cut = r.cut }; }
        public void BecameWreck(Vessel v, string hulk) { BoardRecord r = v.contract != null ? g.save.boarded.Find(x => x.key == v.contract) : loose.TryGetValue(v.id, out var q) ? q : null; if (r == null) return; var n = Boardings.Record(g.save, hulk); n.taken = r.taken; n.records = r.records; n.cut = r.cut; }
        /// <summary>In port: finds go to the store, clients get what they paid for.</summary>
        public void Landed(string site)
        {
            var own = Boardings.Unload(g.save); if (own.Count > 0) { g.Companion("finds_stored", $"{string.Join(", ", own.Select(i => g.assets.Module(i.module).displayName.ToUpperInvariant()))} {(own.Count == 1 ? "IS" : "ARE")} IN YOUR STORE. AN ENGINEER CAN FIT {(own.Count == 1 ? "IT" : "THEM")}", 8); g.audioDirector.CargoMoved(); } foreach (var c in Contracts.Open(g.save).Where(c => c.Boarding).ToArray()) if (Boardings.Ready(g.save, c, site)) g.missions.HandIn(c, site); g.ShowCargo();
        }
    }
}
