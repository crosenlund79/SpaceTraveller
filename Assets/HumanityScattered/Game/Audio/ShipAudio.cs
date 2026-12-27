using HumanityScattered.Data;
using HumanityScattered.Player;
using HumanityScattered.Ships;
using Unity.Mathematics;
using UnityEngine;
using Random = UnityEngine.Random;

namespace HumanityScattered.Audio
{
    /// <summary>
    /// Everything a ship says about itself. It listens to the state the flight model produces (thrust, turning, braking,
    /// hull stress, docking, cruise, fold) and never to the keys, so what you hear is what the ship is doing.
    /// </summary>
    public sealed class ShipAudio
    {
        readonly AudioDirector audio; PlayerShip ship; ShipSoundDefinition def; EngineTone tone; AudioDirector.Loop idle, thrust, strain, boost, jet, retro, shake, cruise, fold, tunnel, entry, reactor, vent, ventHold, electronics, hold, servo, beam;
        Vector3 lastTurn, lastEffort, lastPlace, lastMove; float turning, side, braking, puffLevel, stress, nextCreak, pendingCreaks, lastGap, lastPower, foldBuild, nextStrange, settleAt, burned = -9; bool ready = true, wasBoosting, boostWasEmpty, lifted, extending, wasCruising; float hatchWas; FoldState foldWas; AudioDirector.Handle spool, gangway; DockState dockWas;
        Vector3 engineAt, turretAt, reactorAt, hatchAt;
        public Transform Hull => ship ? ship.transform : null; public Vector3? Hold => ship ? new Vector3(0, 0.4f, Mid(ship.def.cargoZone)) : (Vector3?)null;
        public EngineTone Tone => tone; public float Braking => braking; public float Jets => puffLevel; public float Hush { get; private set; }

        public ShipAudio(AudioDirector a) { audio = a; }

        // ------------------------------------------------------------------ another ship
        void Board(PlayerShip s)
        {
            foreach (var l in new[] { idle, thrust, strain, boost, jet, retro, shake, cruise, fold, tunnel, entry, reactor, vent, ventHold, electronics, hold, servo, beam }) audio.Remove(l);
            ship = s; def = s.def.sound; tone = default; var t = s.transform; Vector3 At(MountType m) { Vector3 sum = Vector3.zero; int n = 0; foreach (var x in s.def.mounts) if (x.type == m) { sum += x.position; n++; } return n > 0 ? sum / n : Vector3.zero; }
            engineAt = At(MountType.MainEngine); turretAt = At(MountType.Weapon); reactorAt = At(MountType.InteriorReactor); hatchAt = s.def.hatchPosition + Vector3.up; float cabin = Mid(s.def.cabinZone), cargo = Mid(s.def.cargoZone);
            AudioDirector.Loop L(string id, Vector3 at, float rise = 1.5f, float fall = 1.2f) { var l = audio.AddLoop(id, t, at); l.rise = rise; l.fall = fall; return l; }
            idle = L(def.idle, engineAt, 1, 1); thrust = L(def.thrust, engineAt, 4, 4); strain = L(def.strain, engineAt, 3, 2); boost = L(def.boost, engineAt, 5, 2.4f); jet = L(def.jet, new Vector3(0, 0, 2), 9, 7); retro = L("ship.retro.loop", new Vector3(0, 0, s.def.seatPosition.z + 3), 5, 3); shake = L("ship.vibration", new Vector3(0, 1, cabin), 1.5f, 1); cruise = L("ship.cruise.loop", default, 0.9f, 1.4f); fold = L("fold.build", default, 0.5f, 2.5f); tunnel = L("fold.tunnel", default, 0.5f, 0.7f); entry = L("land.entry", default, 0.5f, 0.5f);
            reactor = L(def.reactor, reactorAt); vent = L("room.vent", new Vector3(0.7f, 2.1f, cabin)); ventHold = L("room.vent", new Vector3(-0.7f, 2.1f, cargo)); electronics = L("room.electronics", s.def.seatPosition + new Vector3(0, 0.9f, 0.8f)); hold = L("room.hold", default); servo = L("turret.servo", turretAt, 6, 6); beam = L("turret.beam", turretAt, 8, 6);
            hatchWas = s.hatchTarget; lastTurn = s.state.angularVelocity; nextCreak = Time.time + 20; dockWas = DockState.None; lifted = extending = false; wasBoosting = boostWasEmpty = wasCruising = false;
        }
        static float Mid(Vector2 v) => (v.x + v.y) / 2;

        public AcousticSpace RoomAt(Game g, float z)
        {
            var d = g.ship.def; var s = d.sound; if (!s) return new AcousticSpace(0.4f, -30, 0.5f); return z > d.cockpitZone.x ? s.cockpit : z > d.cabinZone.x ? s.cabin : z > d.cargoZone.x ? s.hold : s.engineering;
        }

        // ------------------------------------------------------------------ every frame
        public bool beamOn, pullOn;
        public void Tick(Game g, float dt)
        {
            if (g.ship != ship) Board(g.ship); if (dt <= 0) return; if (g.Paused) { Levels(g, 0); return; }
            var v = ship.tuning; bool locked = ship.controlsLocked; float push, slow; Vector2 across; var d = g.docking;
            if (!locked)
            {
                Vector3 a = Quaternion.Inverse(ship.transform.rotation) * ship.acceleration; if (ship.cruise == CruiseState.Active) a = Vector3.zero; push = a.z / Mathf.Max(1, v.acceleration); slow = Mathf.Clamp01(-a.z / Mathf.Max(1, v.braking)); across = new Vector2(a.x, a.y) / Mathf.Max(1, v.strafeAcceleration); lastPlace = Vector3.zero;
            }
            else Guided(g, dt, out push, out slow, out across);

            // Main engine
            float demand = ship.performance.mainEngine ? locked ? push : EngineTone.Demand(ship.throttle, push) : 0; if (ship.cruise != CruiseState.Off) demand = Mathf.Max(demand, ship.cruise == CruiseState.Spooling ? 0.75f : 0.55f); if (g.fold.State >= FoldState.Aligning) demand = 0.1f; if (g.Docked) demand = 0;
            tone.Tick(demand, ship.boosting, def.spoolUp, def.spoolDown, dt); braking = Mathf.Lerp(braking, slow > 0.12f && ship.Speed > 2 ? slow : 0, 1 - Mathf.Exp(-9 * dt));

            // Manoeuvring jets fire when the ship starts or stops turning, not while it turns. Each new push, or a push the other way, begins with a burst
            Vector3 w = ship.state.angularVelocity, dw = (w - lastTurn) / dt; lastTurn = w; float turn = locked && !g.docking.InTransit && d.State != DockState.None ? 0 : Mathf.Clamp01(dw.magnitude / Mathf.Max(0.2f, math.radians(v.angularAcceleration)) * 1.6f); turning = Mathf.Lerp(turning, turn, 1 - Mathf.Exp(-14 * dt)); side = Mathf.Lerp(side, Mathf.Clamp01(across.magnitude), 1 - Mathf.Exp(-14 * dt));
            if (ship.cruise == CruiseState.Active) turning *= 0.4f; float jets = Mathf.Clamp01(Mathf.Max(turning, side)); Vector3 effort = (side > turning ? new Vector3(across.x, across.y, 0) : dw).normalized; if (jets < 0.16f) ready = true; if (jets > 0.3f && (ready || !locked && Vector3.Dot(effort, lastEffort) < 0)) { ready = false; lastEffort = effort; Vector3 dir = side > turning ? effort : new Vector3(Mathf.Sign(dw.y), -Mathf.Sign(dw.x) * 0.5f, 1.2f).normalized; audio.PlayAt(def.puff, ship.transform, -dir * 3 + Vector3.forward * 2, 0.5f + 0.5f * jets); }
            puffLevel = jets;

            Signals(g); Structure(g, dt, push); Harbour(g); Fold(g, dt); Levels(g, 1);
        }

        /// <summary>The docking computer flies: its movements are read from the path itself.</summary>
        void Guided(Game g, float dt, out float push, out float slow, out Vector2 across)
        {
            push = slow = 0; across = Vector2.zero; var d = g.docking; if (d.State != DockState.Landing && d.State != DockState.Departing) { lastPlace = lastMove = Vector3.zero; return; }
            Vector3 p = g.station.transform.InverseTransformPoint(ship.transform.position); if (lastPlace == Vector3.zero) { lastPlace = p; lastMove = Vector3.zero; } Vector3 m = (p - lastPlace) / dt, a = (m - lastMove) / dt; lastPlace = p; lastMove = Vector3.Lerp(lastMove, m, 1 - Mathf.Exp(-6 * dt)); a = Vector3.ClampMagnitude(a, 40);
            bool rising = d.State == DockState.Departing && lifted; float near = g.station.OnSurface && g.world.surface ? Mathf.InverseLerp(1400, 25, g.world.surface.Height) : 0;
            if (g.station.OnSurface) { push = rising ? Mathf.Lerp(0.95f, 0.6f, Mathf.InverseLerp(2000, 20000, g.world.surface ? g.world.surface.Height : 0)) : 0.18f + 0.55f * near; slow = rising ? 0 : Mathf.Clamp01(near * 0.9f + (m.magnitude > 400 ? 0.25f : 0)); }
            else { push = lifted || d.State == DockState.Landing ? 0.14f + Mathf.Clamp01(m.magnitude / 40) * 0.25f : 0; slow = Mathf.Clamp01(-Vector3.Dot(a, m.normalized) / 12) * 0.6f; }
            if (m.magnitude > 0.15f) across = new Vector2(Mathf.PerlinNoise(Time.time * 0.55f, 3) - 0.45f, Mathf.PerlinNoise(8, Time.time * 0.4f) - 0.45f) * 1.5f; // small corrections, irregular as real ones
        }

        void Signals(Game g)
        {
            if (ship.boosting && !wasBoosting && Time.time > burned + 1.2f) audio.PlayAt(def.ignite, ship.transform, engineAt); if (ship.boosting) burned = Time.time; if (!ship.boosting && wasBoosting) pendingCreaks += 0.8f; // an empty booster stutters; it does not ignite each time
            bool empty = ship.boostCharge < 0.03f; if (empty && !boostWasEmpty) audio.Play("warn.caution"); boostWasEmpty = empty ? true : ship.boostCharge > 0.2f ? false : boostWasEmpty; wasBoosting = ship.boosting;
            // Something ahead: warns by time to contact, not by distance, so slow work among rocks stays quiet
            float gap = g.field.NearestGap, closing = Time.deltaTime > 0 ? (lastGap - gap) / Time.deltaTime : 0; lastGap = gap; if (Danger(gap, closing) && g.Piloting && !ship.controlsLocked && ship.cruise == CruiseState.Off && !g.field.Suppressed) audio.Play("warn.collision", 0.8f);
            if (ship.hatchTarget != hatchWas) { hatchWas = ship.hatchTarget; audio.PlayAt(hatchWas > 0 ? "door.hatch.open" : "door.hatch.close", ship.transform, hatchAt, 1, def.body, audio.ClosedTo(Place.Ship, hatchAt.z)); }
        }
        public static bool Danger(float gap, float closing) => gap > 0 && gap < 400 && closing > 30 && closing < 2000 && gap / closing < 1.8f;

        // ------------------------------------------------------------------ hull
        void Structure(Game g, float dt, float push)
        {
            float jolt = Mathf.Abs(tone.power - lastPower) / dt; lastPower = tone.power; stress = Mathf.Lerp(stress, Mathf.Clamp01(jolt * 0.25f + turning * 0.5f + braking * 0.5f + tone.burn * 0.4f), 1 - Mathf.Exp(-2 * dt)); pendingCreaks = Mathf.Min(3, pendingCreaks + stress * dt * 0.10f * (1 + def.vibration)); if (Time.time < nextCreak && pendingCreaks < 1) return;
            bool due = Time.time >= nextCreak; if (pendingCreaks >= 1) pendingCreaks -= 1; else if (!due) return; nextCreak = Time.time + Random.Range(def.creakEvery.x, def.creakEvery.y); if (!audio.Inside) return;
            float z = audio.listenerZ + Random.Range(-6f, 4f); audio.PlayAt(def.creak, ship.transform, new Vector3(Random.value < 0.5f ? -2.2f : 2.2f, Random.Range(-0.5f, 2.6f), z), Random.Range(0.45f, 1), 1, audio.place == Place.Ship ? 0 : audio.ClosedTo(Place.Ship, hatchAt.z));
        }

        // ------------------------------------------------------------------ ports
        void Harbour(Game g)
        {
            var d = g.docking; var st = g.station; if (d.State != dockWas)
            {
                if (d.State == DockState.Departing) { lifted = false; if (st.gangwayExtend > 0.5f) gangway = audio.PlayAt("dock.gangway.retract", ship.transform, hatchAt + Vector3.left * 2); }
                if (d.State == DockState.Docked) extending = dockWas == DockState.Landing && st.gangwayExtend < 0.5f; if (d.State == DockState.Docked && extending) { audio.PlayAt(def.clamp, ship.transform, new Vector3(0, -1.2f, 0)); if (st.OnSurface) audio.PlayAt("land.touchdown", ship.transform, new Vector3(0, -1.2f, 0), 0.9f, def.body); gangway = audio.PlayAt("dock.gangway.extend", ship.transform, hatchAt + Vector3.left * 2.5f); pendingCreaks += 1; } dockWas = d.State;
            }
            if (d.State == DockState.Departing && !lifted && st.gangwayExtend < 0.03f) { lifted = true; audio.PlayAt("dock.release", ship.transform, new Vector3(0, -1.2f, 0), 1, def.body); if (st.OnSurface) audio.PlayAt("land.launch", ship.transform, engineAt, 1, Mathf.Lerp(1, def.body, 0.5f)); }
            if (extending && d.State == DockState.Docked && st.gangwayExtend >= 1) { extending = false; audio.PlayAt("dock.pressure", ship.transform, hatchAt, 1, 1, audio.ClosedTo(Place.Ship, hatchAt.z)); }
        }

        // ------------------------------------------------------------------ cruise
        public void Cruise(CruiseState was, CruiseState now)
        {
            if (now == CruiseState.Spooling) { float length = audio.Seconds("ship.cruise.spool"); spool = audio.Play("ship.cruise.spool", 1, 1, Mathf.Max(0, length - ship.tuning.cruiseSpool)); } // ends exactly when the drive engages
            else if (now == CruiseState.Active) audio.Play("ship.cruise.enter", 1, def ? Mathf.Lerp(1, def.body, 0.5f) : 1); else if (was == CruiseState.Active) { audio.Play("ship.cruise.exit", 1, def ? Mathf.Lerp(1, def.body, 0.5f) : 1); pendingCreaks += 1; } else spool.Stop(0.4f);
        }

        // ------------------------------------------------------------------ folded space: gather, a breath of silence, implosion, tunnel, release
        void Fold(Game g, float dt)
        {
            var f = g.fold; if (f.State != foldWas)
            {
                switch (f.State)
                {
                    case FoldState.Plotting: audio.Play("fold.plot"); break;
                    case FoldState.Charging: audio.Play("fold.charge", 1, audio.Seconds("fold.charge") / (FoldDrive.ChargeSeconds - 0.15f)); break;
                    case FoldState.Folded: audio.Play("fold.enter"); nextStrange = Time.time + 4; break;
                    case FoldState.Leaving: audio.Play("fold.exit", 1, 1, 1.7f); break; // the crack of the opening, not the approach to it
                    case FoldState.Idle: if (foldWas == FoldState.Leaving) { settleAt = Time.time + 1.1f; pendingCreaks += 2; } break;
                }
                foldWas = f.State;
            }
            float build = f.State == FoldState.Plotting ? 0.12f + 0.2f * f.Progress : f.State == FoldState.Aligning ? 0.45f : f.State == FoldState.Charging ? 0.5f + 0.5f * f.Progress : 0; foldBuild = Mathf.MoveTowards(foldBuild, build, dt * (build > foldBuild ? 0.6f : 3));
            bool breath = f.State == FoldState.Charging && f.Timer > FoldDrive.ChargeSeconds - 0.28f; Hush = Mathf.MoveTowards(Hush, breath ? 0.95f : f.State == FoldState.Folded ? 0.6f : 0, dt * (breath ? 8 : 0.8f));
            if (f.State == FoldState.Folded && Time.time > nextStrange) { nextStrange = Time.time + Random.Range(5f, 10f); var p = Random.onUnitSphere * 14; p.y *= 0.4f; audio.PlayAt("fold.strange", ship.transform, p + ship.def.seatPosition, Random.Range(0.6f, 1)); }
            if (settleAt > 0 && Time.time > settleAt) { settleAt = 0; audio.Play("fold.settle", audio.Inside ? 1 : 0.4f); }
        }

        // ------------------------------------------------------------------ levels
        void Levels(Game g, float on)
        {
            float z = audio.listenerZ, near = on; bool aboard = audio.place == Place.Ship, outside = audio.place == Place.Outside; float away = aboard || outside ? 0 : audio.ClosedTo(Place.Ship, hatchAt.z) + 0.6f; // ashore, the ship is behind the hatch
            // Engines are bolted to the hull: doors stop their treble but little of their weight.
            float body = aboard ? 0.15f * Acoustics.Doors(z, ship.def.reactorZone.y - 0.5f, Doorways()) : away; float calm = g.Docked ? 0.35f : 1, fold1 = 1 - 0.8f * g.fold.Closed; Vector2 p = def.pitch; float pitch = tone.Pitch(p); bool engine = ship.performance.mainEngine;
            idle.Set(engine ? near * tone.Idle * calm * fold1 : 0, Mathf.Lerp(0.94f, 1.08f, tone.power), body); thrust.Set(near * tone.Thrust * (0.35f + 0.65f * tone.power) * fold1, pitch, body); strain.Set(near * tone.Strain * fold1, pitch * 1.02f, body); boost.Set(near * tone.burn * fold1, 0.94f + 0.08f * tone.burn, body);
            jet.Set(near * (puffLevel > 0.08f ? 0.25f + 0.75f * puffLevel : 0) * (g.Docked ? 0 : 1), 0.96f + 0.1f * puffLevel, body * 0.5f); retro.Set(near * braking, Mathf.Lerp(0.86f, 1.06f, braking) * Mathf.Lerp(1, def.body, 0.8f), body * 0.3f);
            bool cruising = ship.cruise == CruiseState.Active; float fast = cruising ? Mathf.Clamp01(Mathf.Log10(Mathf.Max(ship.cruiseSpeed, 1)) / 4.8f) : 0; cruise.Set(near * (cruising ? 0.55f + 0.45f * fast : 0), Mathf.Lerp(1, def.body, 0.5f) * (0.8f + 0.42f * fast), aboard || outside ? 0 : away);
            float air = audio.places.Air, wind = air * Mathf.Clamp01((g.docking.State == DockState.Docked ? 0 : ship.Speed) / 500); entry.Set(near * Mathf.Sqrt(wind), 0.8f + 0.35f * wind, aboard || outside ? 0 : away);
            float rush = Mathf.Clamp01((ship.Speed - 0.55f * ship.tuning.maxSpeed) / Mathf.Max(1, ship.tuning.boostSpeed - 0.55f * ship.tuning.maxSpeed)); shake.Set(aboard ? near * def.vibration * Mathf.Clamp01((cruising ? 0.25f : 0.35f * rush) + 0.5f * tone.burn + 0.7f * wind + 0.35f * stress) : 0, 0.9f + 0.2f * rush);
            fold.Set(near * foldBuild, 0.86f + 0.34f * foldBuild); tunnel.Set(near * g.fold.Closed, 1);
            // Rooms. Each machine stands where the model shows it; doors in between muffle it.
            bool ashore = !aboard && !outside; float ReactorOn() => ship.hardware.mounts.Exists(m => m.point.type == MountType.InteriorReactor && m.module != null) ? 1 : 0; float C(float at) => ashore ? audio.ClosedTo(Place.Ship, at) : Acoustics.Doors(z, at, Doorways()); float room = outside ? 0 : near;
            reactor.Set(room * ReactorOn() * (0.8f + 0.2f * tone.power), 0.97f + 0.08f * tone.power, C(reactorAt.z)); vent.Set(room, 1, C(Mid(ship.def.cabinZone))); ventHold.Set(room * 0.8f, 0.86f, C(Mid(ship.def.cargoZone))); electronics.Set(room, 1, C(ship.def.seatPosition.z)); hold.Set(aboard ? near * Near(z, ship.def.cargoZone, 1.4f) : 0, 1);
            servo.Set(ship.turret != null ? near * Mathf.Clamp01(ship.turret.Motion) : 0, ship.turret != null ? 0.85f + 0.25f * Mathf.Clamp01(ship.turret.Motion) : 1, body); beam.Set(beamOn ? near : pullOn ? near * 0.6f : 0, beamOn ? 1 : 1.5f, body * 0.5f);
        }

        readonly System.Collections.Generic.List<(float, float)> ways = new System.Collections.Generic.List<(float, float)>();
        System.Collections.Generic.IReadOnlyList<(float z, float open)> Doorways() { ways.Clear(); foreach (var d in ship.doors) ways.Add((d.def.z, d.open)); return ways; }
        static float Near(float z, Vector2 zone, float soft) => Mathf.Clamp01(1 - Mathf.Max(zone.x - z, z - zone.y, 0) / soft);

        // ------------------------------------------------------------------ single events, called by the game
        public void Shot(string sound = "", Vector3? at = null) => audio.PlayAt(string.IsNullOrEmpty(sound) ? "turret.cannon" : sound, ship.transform, at ?? turretAt);
        public void Hit(float speed, Vector3 world) { audio.PlayAt("impact.hull", ship.transform, ship.transform.InverseTransformPoint(world), Mathf.Clamp(speed * 0.05f, 0.25f, 1), def.body); pendingCreaks += speed > 8 ? 2 : 0.5f; if (speed > 18) audio.Play("warn.collision"); }
        public void Door(PlayerShip.Door d, bool open) { if (ship) /* gone for a frame while ships are changed */ audio.PlayAt(open ? "door.ship.open" : "door.ship.close", ship.transform, new Vector3(0, 1.1f, d.def.z), 1, def.body); }
        public void Step(Game g)
        {
            var w = g.walker; Voxels.Mat m; if (w.OutsideShip && w.hall) { var p = w.InHall; m = p.z < 0 ? Voxels.Mat.Grating : w.hall.model.grid.MatAt(new float3(p.x, p.y - 0.04f, p.z)); } else m = ship.hull.grid.MatAt((float3)w.position - new float3(0, 0.04f, 0)); audio.Play(StepFor(m), Random.Range(0.8f, 1));
        }

        /// <summary>The floor decides the step, so a new room needs no sound work.</summary>
        public static string StepFor(Voxels.Mat m)
        {
            switch (m) { case Voxels.Mat.Grating: case Voxels.Mat.BareMetal: case Voxels.Mat.Hazard: return "step.grate"; case Voxels.Mat.Rubber: case Voxels.Mat.Fabric: case Voxels.Mat.Blanket: case Voxels.Mat.Leather: case Voxels.Mat.Paper: case Voxels.Mat.Laminate: return "step.rubber"; default: return "step.plate"; }
        }
    }
}
