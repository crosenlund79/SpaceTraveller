using System.Collections.Generic;
using HumanityScattered.Ships;
using HumanityScattered.Space;
using Unity.Mathematics;
using UnityEngine;

namespace HumanityScattered.Player
{
    /// <summary>
    /// First-person movement in the ship's own coordinates, colliding directly with the voxels of the hull and, when docked,
    /// of the concourse behind the tunnel. The ship may
    /// roll, boost or cruise meanwhile: from inside, the deck never moves.
    /// </summary>
    public sealed class InteriorWalker
    {
        const float Half = 0.20f, Height = 1.74f, Step = 0.32f, Speed = 2.3f;
        public const float Eye = 1.62f;
        public Vector3 position; public float yaw, pitch; public Vector3 velocity; float fall, bob, stepDistance;
        public float BobAmount { get; private set; } public float BobPhase => bob;
        PlayerShip ship; public readonly List<Bounds> blockers = new List<Bounds>();
        public event System.Action<Vector3> Footstep;
        /// <summary>True while the docking tunnel is attached and may be entered.</summary>
        public bool gangwayOpen;
        /// <summary>What is behind the hatch: the concourse of a settlement, the inside of a boarded ship, or null.</summary>
        public IDeck hall; /// <summary>Share of the ordinary speed: less with something heavy in both arms.</summary>
        public float burden = 1;

        public InteriorWalker(PlayerShip s) { Board(s); }
        /// <summary>Continues in another ship. The caller sets the new position.</summary>
        public void Board(PlayerShip s) { ship = s; blockers.Clear(); blockers.Add(new Bounds(s.def.seatPosition + new Vector3(0, 0.6f, -0.05f), new Vector3(0.56f, 1.2f, 0.62f))); }
        /// <summary>Position in the concourse, whose hall begins at z = 0. Negative z: still in the tunnel or the ship.</summary>
        public Vector3 InHall => Place(position); Vector3 Place(Vector3 p) => hall != null ? hall.From(p, ship.def) : Concourse.FromShip(p, ship.def);
        public bool Ashore => hall != null && gangwayOpen && InHall.z > 0;
        public bool OutsideShip => position.x < ship.def.hatchPosition.x - 0.05f;
        public float EyeHeight => Eye;
        public Vector3 EyePosition => position + Vector3.up * (Eye + Mathf.Sin(bob * 2) * 0.018f * BobAmount);
        public Quaternion Look => Quaternion.Euler(pitch, yaw, 0);

        public bool Blocked(Vector3 p, float up = 0)
        {
            float3 lo = new float3(p.x - Half, p.y + up + 0.01f, p.z - Half), hi = new float3(p.x + Half, p.y + Height, p.z + Half);
            Vector3 h = ship.def.hatchPosition; bool level = lo.z > h.z - 0.45f && hi.z < h.z + 0.45f;
            if (lo.x < h.x - 0.12f)
            {
                // Beyond the hatch: the attached tunnel, whose walls are plain planes, then the hall's own voxels.
                if (!gangwayOpen || hall == null) return true; float inHall = Place(p).z;
                if (inHall < 0.2f) { if (!level || lo.y < -0.02f && inHall < 0) return true; if (p.x < h.x - 0.52f && inHall < -0.3f) return lo.y < -0.02f; }
                if (inHall > -0.3f) { Vector3 a = Place(new Vector3(p.x, lo.y, p.z)); return hall.Blocked(new float3(a.x - Half, a.y, a.z - Half), new float3(a.x + Half, a.y + Height - up, a.z + Half)); }
            }
            if (!gangwayOpen && lo.x < h.x + 0.26f && lo.z < h.z + 0.45f && hi.z > h.z - 0.45f) return true;
            if (ship.hull.grid.Overlaps(lo, hi)) return true;
            var b = new Bounds { min = lo, max = hi };
            foreach (var x in blockers) if (x.Intersects(b)) return true;
            foreach (var d in ship.doors) if (d.open < 0.6f && lo.z < d.def.z + 0.06f && hi.z > d.def.z - 0.06f && lo.x < 0.5f && hi.x > -0.5f) return true;
            return false;
        }

        public void Tick(Vector2 move, Vector2 look, float dt)
        {
            yaw += look.x; pitch = Mathf.Clamp(pitch + look.y, -85, 85);
            Vector3 want = Quaternion.Euler(0, yaw, 0) * new Vector3(move.x, 0, move.y);
            if (want.sqrMagnitude > 1) want.Normalize();
            velocity = Vector3.Lerp(velocity, want * Speed * burden, 1 - Mathf.Exp(-12 * dt));
            Vector3 old = position;
            int n = Mathf.Max(1, Mathf.CeilToInt(velocity.magnitude * dt / 0.04f));
            for (int i = 0; i < n; i++) { Slide(new Vector3(velocity.x * dt / n, 0, 0)); Slide(new Vector3(0, 0, velocity.z * dt / n)); }
            // Settle on the deck
            fall = Mathf.Min(fall + 9 * dt, 6); float down = fall * dt;
            while (down > 0) { float s = Mathf.Min(down, 0.02f); if (Blocked(position + Vector3.down * s)) { fall = 0; break; } position += Vector3.down * s; down -= s; }
            float moved = new Vector2(position.x - old.x, position.z - old.z).magnitude;
            BobAmount = Mathf.Lerp(BobAmount, Mathf.Clamp01(moved / Mathf.Max(dt, 1e-4f) / Speed), 1 - Mathf.Exp(-8 * dt));
            bob += moved * 4.1f; stepDistance += moved;
            if (stepDistance > 0.72f) { stepDistance = 0; Footstep?.Invoke(position); }
        }

        void Slide(Vector3 d)
        {
            if (d == Vector3.zero) return;
            if (!Blocked(position + d)) { position += d; return; }
            for (float up = 0.05f; up <= Step; up += 0.05f) // step over sills
                if (!Blocked(position + Vector3.up * up) && !Blocked(position + d + Vector3.up * up)) { position += d + Vector3.up * up; return; }
        }
    }
}
