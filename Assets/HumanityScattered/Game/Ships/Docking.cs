using HumanityScattered.Space;
using UnityEngine;

namespace HumanityScattered.Ships
{
    public enum DockState { None, Guided, Landing, Docked, Departing }

    /// <summary>
    /// Guided docking. The pilot flies to the marked hold point; inside the capture volume the docking computer lands the
    /// ship, clamps it and extends the gangway. Departure runs the same path outwards.
    /// </summary>
    public sealed class Docking
    {
        public const float RequestRange = 2500, CaptureRadius = 24, CaptureSpeed = 45, AutoRange = 420;
        public DockState State { get; private set; }
        public float Distance { get; private set; } public float Closing { get; private set; } public float Alignment { get; private set; }
        public float Progress { get; private set; }
        public event System.Action<DockState> Changed; public event System.Action Clamped;
        readonly PlayerShip ship; readonly Station station;
        Pose from; float duration; int leg; float lastDistance;

        public Docking(PlayerShip s, Station st) { ship = s; station = st; }

        void Set(DockState s) { State = s; Changed?.Invoke(s); }
        public float ToHold => Vector3.Distance(ship.transform.position, station.HoldPose.position);
        public bool InRange => station.gameObject.activeSelf && ToHold < RequestRange;

        /// <summary>The single docking key: request, then engage the computer when close, or cancel, or undock.</summary>
        public string Command()
        {
            switch (State)
            {
                case DockState.None:
                    if (!InRange) return "NO DOCKING CONTROL IN RANGE";
                    if (ship.cruise != CruiseState.Off) return "LEAVE CRUISE TO DOCK";
                    Set(DockState.Guided); return "KESSLER 7: APPROACH APPROVED. FOLLOW THE MARKERS TO PAD 01";
                case DockState.Guided:
                    if (ToHold < AutoRange && ClearPath()) { Begin(DockState.Landing); return "DOCKING COMPUTER ENGAGED"; }
                    Set(DockState.None); return "DOCKING REQUEST CANCELLED";
                case DockState.Docked:
                    ship.hatchTarget = 0; Begin(DockState.Departing); return "CLAMPS RELEASED";
                default: return null;
            }
        }

        bool ClearPath()
        {
            Vector3 a = ship.transform.position, b = station.HoldPose.position; Vector3 d = b - a;
            return d.magnitude < 5 || !Physics.SphereCast(a, 5, d.normalized, out _, d.magnitude, 1);
        }

        void Begin(DockState s) { Set(s); leg = 0; Progress = 0; from = new Pose(ship.transform.position, ship.transform.rotation); ship.controlsLocked = true; ship.throttle = 0; SetDuration(s); }

        Pose Leg(DockState s, int i) => s == DockState.Landing
            ? i == 0 ? station.HoldPose : i == 1 ? station.HoverPose : station.DockPose(ship.def.landedHeight)
            : i == 0 ? station.HoverPose : new Pose(station.HoldPose.position, station.HoldPose.rotation * Quaternion.Euler(0, 180, 0));

        void SetDuration(DockState s)
        {
            float d = Vector3.Distance(from.position, Leg(s, leg).position), a = Quaternion.Angle(from.rotation, Leg(s, leg).rotation);
            float speed = s == DockState.Landing ? leg == 0 ? 28 : leg == 1 ? 13 : 2.4f : leg == 0 ? 3.4f : 16;
            duration = Mathf.Max(d / speed * 1.4f, a / 30, 1.2f);
        }

        public void Tick(float dt)
        {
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
                    if (Distance < CaptureRadius && ship.Speed < CaptureSpeed) Begin(DockState.Landing);
                    break;
                case DockState.Landing:
                case DockState.Departing: Travel(dt); break;
                case DockState.Docked: Hold(); break;
            }
        }

        void Hold()
        {
            // Re-derived from the station every frame, so a docked ship cannot drift by rounding.
            var p = station.DockPose(ship.def.landedHeight); ship.transform.SetPositionAndRotation(p.position, p.rotation); ship.state.velocity = 0; ship.state.angularVelocity = 0; ship.state.rotation = p.rotation;
        }

        void Travel(float dt)
        {
            var to = Leg(State, leg); Progress += dt / duration; float k = Mathf.Clamp01(Progress); k = k * k * k * (k * (k * 6 - 15) + 10);
            Vector3 old = ship.transform.position;
            Vector3 pos = Vector3.Lerp(from.position, to.position, k);
            ship.transform.SetPositionAndRotation(pos, Quaternion.Slerp(from.rotation, to.rotation, Mathf.Clamp01(k * 1.15f)));
            ship.state.rotation = ship.transform.rotation; ship.state.angularVelocity = 0; if (dt > 0) ship.state.velocity = (pos - old) / dt;
            if (Progress < 1) return;
            int legs = State == DockState.Landing ? 3 : 2;
            if (++leg < legs) { Progress = 0; from = new Pose(ship.transform.position, ship.transform.rotation); SetDuration(State); return; }
            ship.state.velocity = 0;
            if (State == DockState.Landing) { Set(DockState.Docked); Clamped?.Invoke(); }
            else { ship.controlsLocked = false; Set(DockState.None); }
        }

        /// <summary>Floating-origin shifts move the start pose of a manoeuvre too.</summary>
        public void OnShift(Vector3 d) => from.position += d;
    }
}
