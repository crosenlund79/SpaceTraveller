using HumanityScattered.Space;
using UnityEngine;

namespace HumanityScattered.Ships
{
    public enum DockState { None, Guided, Landing, Docked, Departing }

    /// <summary>
    /// Guided docking, landing and take-off. At stations the pilot flies to the marked hold point and the docking computer does
    /// the rest. Surface pads have an approach gate high above them: from there the computer flies the whole descent, and
    /// after take-off it hands the ship back at the gate. All paths are kept in the settlement's own space.
    /// </summary>
    public sealed class Docking
    {
        public const float RequestRange = 2500, CaptureRadius = 24, CaptureSpeed = 45, AutoRange = 420, GateRange = 6000, DescentSeconds = 46, ClimbSeconds = 34;
        public DockState State { get; private set; }
        public float Distance { get; private set; } public float Closing { get; private set; } public float Alignment { get; private set; }
        public float Progress { get; private set; }
        public event System.Action<DockState> Changed; public event System.Action Clamped;
        readonly PlayerShip ship; Station station; public Station Station => station;
        enum Leg { Descent, Hold, Hover, Pad, Away, Climb }
        Leg[] plan; int leg; float duration, lastDistance; Vector3 p0, p1, p2, p3; Quaternion q0, q3;

        public Docking(PlayerShip s) { ship = s; }

        /// <summary>The settlement that answers. Ignored while a manoeuvre is running.</summary>
        public void Listen(Station s) { if (State == DockState.None && station != s) { station = s; lastDistance = 0; } }

        void Set(DockState s) { State = s; Changed?.Invoke(s); }
        public float ToHold => station ? Vector3.Distance(ship.transform.position, station.HoldPose.position) : float.MaxValue;
        float ToGate => station ? (float)Unity.Mathematics.math.distance(station.Gate, ship.WorldPosition) : float.MaxValue;
        /// <summary>True where a surface pad can take the ship down from space.</summary>
        public bool AtGate => station && station.OnSurface && ToHold > RequestRange && (ToGate < GateRange || ToHold < Space.Station.GateHeight + GateRange && Vector3.Dot((ship.transform.position - station.Point(Vector3.zero)).normalized, station.Up) > 0.35f);
        public bool InRange => station && station.gameObject.activeSelf && (ToHold < RequestRange || AtGate);
        /// <summary>Descent or climb between gate and pad.</summary>
        public bool InTransit => (State == DockState.Landing || State == DockState.Departing) && (plan[leg] == Leg.Descent || plan[leg] == Leg.Climb);

        string Name => station.site.shortName;

        /// <summary>The single docking key: request, then engage the computer when close, or cancel, or undock.</summary>
        public string Command()
        {
            switch (State)
            {
                case DockState.None:
                    if (!InRange) return "NO DOCKING CONTROL IN RANGE";
                    if (ship.cruise != CruiseState.Off) return "LEAVE CRUISE TO DOCK";
                    if (AtGate) { Begin(DockState.Landing, Leg.Descent, Leg.Hover, Leg.Pad); return $"{Name}: DESCENT APPROVED. LANDING COMPUTER HAS THE SHIP"; }
                    Set(DockState.Guided); return $"{Name}: APPROACH APPROVED. FOLLOW THE MARKERS TO {station.site.padName}";
                case DockState.Guided:
                    if (ToHold < AutoRange && ClearPath()) { Begin(DockState.Landing, Leg.Hold, Leg.Hover, Leg.Pad); return "DOCKING COMPUTER ENGAGED"; }
                    Set(DockState.None); return "DOCKING REQUEST CANCELLED";
                case DockState.Docked: Depart(); return "CLAMPS RELEASED";
                default: return null;
            }
        }

        void Depart() { ship.hatchTarget = 0; if (station.OnSurface) Begin(DockState.Departing, Leg.Hover, Leg.Climb); else Begin(DockState.Departing, Leg.Hover, Leg.Away); }

        /// <summary>Starts docked: a loaded game, or a ship just taken over from the broker.</summary>
        public void PlaceDocked(Station s) { station = s; ship.controlsLocked = true; ship.throttle = 0; State = DockState.Docked; station.gangwayExtend = 1; Hold(); }
        /// <summary>Forgets the settlement: its system is being left.</summary>
        public void Leave() { station = null; }
        public void Reset() { State = DockState.None; ship.controlsLocked = false; if (station) station.gangwayExtend = 0; }

        bool ClearPath()
        {
            Vector3 a = ship.transform.position, b = station.HoldPose.position; Vector3 d = b - a;
            return d.magnitude < 5 || !Physics.SphereCast(a, 5, d.normalized, out _, d.magnitude, 1);
        }

        void Begin(DockState s, params Leg[] legs) { plan = legs; leg = 0; Progress = 0; ship.controlsLocked = true; ship.throttle = 0; StartLeg(); Set(s); }

        // Leg geometry, in station space so that neither origin shifts nor a moving settlement disturb it.
        Vector3 In(Vector3 world) => station.transform.InverseTransformPoint(world); Quaternion In(Quaternion world) => Quaternion.Inverse(station.transform.rotation) * world;
        void StartLeg()
        {
            p0 = In(ship.transform.position); q0 = In(ship.transform.rotation); var kind = plan[leg]; var hold = station.HoldPose;
            Pose to = kind == Leg.Hover ? station.HoverPose(ship.def) : kind == Leg.Pad ? station.DockPose(ship.def) : hold; p3 = In(to.position); q3 = In(to.rotation);
            if (kind == Leg.Away) q3 = q3 * Quaternion.Euler(0, 180, 0);
            p1 = Vector3.Lerp(p0, p3, 1 / 3f); p2 = Vector3.Lerp(p0, p3, 2 / 3f);
            float speed = kind == Leg.Hold ? 28 : kind == Leg.Hover ? State == DockState.Landing || plan.Length == 3 ? 13 : 3.4f : kind == Leg.Pad ? 2.4f : 16;
            duration = Mathf.Max(Vector3.Distance(p0, p3) / speed * 1.4f, Quaternion.Angle(q0, q3) / 30, 1.2f);
            if (kind == Leg.Descent) { float high = Mathf.Max(p0.y - p3.y, 1); p1 = p0 + new Vector3(0, -high * 0.32f, high * 0.24f); p2 = p3 + new Vector3(0, Mathf.Min(3000, high * 0.12f), Mathf.Min(8500, high * 0.35f)); duration = Mathf.Lerp(16, DescentSeconds, high / 37000); }
            if (kind == Leg.Climb) { Vector3 top = new Vector3(0, (float)Space.Station.GateHeight, 0); p1 = p0 + new Vector3(0, 900, 5000); p2 = top + new Vector3(0, -12000, 9000); p3 = top; q3 = Quaternion.LookRotation(top - p2, Vector3.forward); duration = ClimbSeconds; }
        }

        public void Tick(float dt)
        {
            if (!station) return;
            Distance = ToHold; Closing = dt > 0 ? Mathf.Lerp(Closing, (lastDistance - Distance) / dt, 0.2f) : Closing; lastDistance = Distance;
            Alignment = Vector3.Angle(ship.transform.forward, station.HoldPose.rotation * Vector3.forward);
            float extend = State == DockState.Docked ? 1 : 0;
            if (!station.gameObject.activeSelf) { station.gangwayExtend = 0; if (State == DockState.Guided) Set(DockState.None); return; }
            if (State == DockState.Departing && leg == 0 && Progress < 0.02f && station.gangwayExtend > 0.02f) { station.gangwayExtend = Mathf.MoveTowards(station.gangwayExtend, 0, dt * 0.5f); Hold(); return; }
            station.gangwayExtend = Mathf.MoveTowards(station.gangwayExtend, extend, dt * 0.32f);
            switch (State)
            {
                case DockState.Guided:
                    if (Distance > RequestRange * 1.4f) { Set(DockState.None); break; }
                    if (Distance < CaptureRadius && ship.Speed < CaptureSpeed) Begin(DockState.Landing, Leg.Hold, Leg.Hover, Leg.Pad);
                    break;
                case DockState.Landing:
                case DockState.Departing: Travel(dt); break;
                case DockState.Docked: Hold(); break;
            }
        }

        void Hold()
        {
            // Re-derived from the station every frame, so a docked ship cannot drift by rounding.
            var p = station.DockPose(ship.def); ship.transform.SetPositionAndRotation(p.position, p.rotation); ship.state.velocity = 0; ship.state.angularVelocity = 0; ship.state.rotation = p.rotation;
        }

        static Vector3 Curve(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float t) { float u = 1 - t; return u * u * u * a + 3 * u * u * t * b + 3 * u * t * t * c + t * t * t * d; }

        void Travel(float dt)
        {
            Progress += dt / duration; float k = Mathf.Clamp01(Progress); k = k * k * k * (k * (k * 6 - 15) + 10);
            Vector3 old = ship.transform.position; Vector3 local = Curve(p0, p1, p2, p3, k), pos = station.Point(local); Quaternion rot;
            if (InTransit)
            {
                // Nose along the path, wings level; blended with the start and end attitudes.
                Vector3 ahead = Curve(p0, p1, p2, p3, Mathf.Min(1, k + 0.02f)) - Curve(p0, p1, p2, p3, Mathf.Max(0, k - 0.02f)); var path = ahead.sqrMagnitude > 1e-4f ? Quaternion.LookRotation(ahead, Vector3.up + Vector3.back * 0.001f) : q3;
                rot = Quaternion.Slerp(Quaternion.Slerp(q0, path, Mathf.SmoothStep(0, 1, Progress * 5)), q3, Mathf.SmoothStep(0, 1, (k - 0.86f) / 0.14f));
            }
            else rot = Quaternion.Slerp(q0, q3, Mathf.Clamp01(k * 1.15f));
            ship.transform.SetPositionAndRotation(pos, station.transform.rotation * rot);
            ship.state.rotation = ship.transform.rotation; ship.state.angularVelocity = 0; if (dt > 0) ship.state.velocity = (pos - old) / dt;
            if (Progress < 1) return;
            if (++leg < plan.Length) { Progress = 0; StartLeg(); return; }
            leg = 0; ship.state.velocity = 0;
            if (State == DockState.Landing) { Set(DockState.Docked); Clamped?.Invoke(); }
            else { ship.controlsLocked = false; Set(DockState.None); }
        }
    }
}
