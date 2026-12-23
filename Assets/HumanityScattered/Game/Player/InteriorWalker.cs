using System.Collections.Generic;
using HumanityScattered.Ships;
using Unity.Mathematics;
using UnityEngine;

namespace HumanityScattered.Player
{
    /// <summary>
    /// First-person movement in the ship's own coordinates, colliding directly with the hull's voxels. The ship may
    /// roll, boost or cruise meanwhile: from inside, the deck never moves.
    /// </summary>
    public sealed class InteriorWalker
    {
        const float Half = 0.20f, Height = 1.74f, Step = 0.32f, Speed = 2.3f;
        public const float Eye = 1.62f;
        public Vector3 position; public float yaw, pitch; public Vector3 velocity; float fall, bob, stepDistance;
        public float BobAmount { get; private set; } public float BobPhase => bob;
        readonly PlayerShip ship; public readonly List<Bounds> blockers = new List<Bounds>();
        public event System.Action<Vector3> Footstep;
        /// <summary>True while the docking tunnel is attached and may be entered.</summary>
        public bool gangwayOpen;
        static readonly Bounds Tunnel = new Bounds { min = new Vector3(-7.45f, -0.02f, 0.10f), max = new Vector3(-2.2f, 2.05f, 1.0f) };

        public InteriorWalker(PlayerShip s) { ship = s; }
        public Vector3 EyePosition => position + Vector3.up * (Eye + Mathf.Sin(bob * 2) * 0.018f * BobAmount);
        public Quaternion Look => Quaternion.Euler(pitch, yaw, 0);

        public bool Blocked(Vector3 p, float up = 0)
        {
            float3 lo = new float3(p.x - Half, p.y + up + 0.01f, p.z - Half), hi = new float3(p.x + Half, p.y + Height, p.z + Half);
            if (lo.x < -2.1f)
            {
                // Beyond the hatch: only the attached gangway is walkable. Its walls are plain planes.
                if (!gangwayOpen || lo.z < Tunnel.min.z || hi.z > Tunnel.max.z || lo.x < Tunnel.min.x) return true;
                if (p.x < -2.5f) return lo.y < Tunnel.min.y;
            }
            if (!gangwayOpen && lo.x < -1.72f && lo.z < 1.0f && hi.z > 0.1f) return true;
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
            velocity = Vector3.Lerp(velocity, want * Speed, 1 - Mathf.Exp(-12 * dt));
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
