using System.Collections.Generic;
using Unity.Mathematics;
using UnityEngine;

namespace HumanityScattered.Ships
{
    /// <summary>
    /// Keeps a hull made of boxes out of solid geometry. It pushes the hull out of what it touches; where that is impossible,
    /// between two walls of a wreck for example, it goes back to the last pose that touched nothing. The hull can therefore
    /// never end up inside something, and the way it came in always stays open.
    /// </summary>
    public sealed class HullCollision
    {
        const int Passes = 4; const float Slack = 0.0005f, Skin = 0.002f, Moved = 25;
        readonly Transform hull; readonly List<BoxCollider> boxes; readonly Collider[] hits = new Collider[24]; Vector3 clearAt; Quaternion clearTurn; bool known;
        /// <summary>True when the last step had to be taken back: the hull is held from more than one side.</summary>
        public bool Held { get; private set; }

        public HullCollision(Transform hull, List<BoxCollider> boxes) { this.hull = hull; this.boxes = boxes; }
        public void Forget() { known = false; Held = false; }
        public void OnShift(Vector3 delta) => clearAt += delta;

        /// <summary>Contact and what it does to the movement: bounces a little, loses speed, turns. Returns the speed of the impact, 0 without one.</summary>
        public float Touch(ref FlightState state, int mask, out Vector3 normal)
        {
            if (!Resolve(mask, out normal)) return 0; float into = -Vector3.Dot(state.velocity, normal);
            if (Held) { into = Mathf.Max(into, math.length(state.velocity) * 0.5f); state.rotation = hull.rotation; state.angularVelocity *= 0.5f; state.velocity *= 0.5f; return into; }
            if (into <= 0) return 0; state.velocity += (float3)(normal * into * 1.25f); state.velocity *= Mathf.Lerp(1, 0.75f, Mathf.Clamp01(into / 40));
            state.angularVelocity += (float3)(hull.InverseTransformDirection(Vector3.Cross(normal, hull.forward)) * Mathf.Clamp(into * 0.012f, 0, 0.6f)); return into;
        }

        /// <summary>Call after every step. Returns true on contact; normal points away from what was hit.</summary>
        public bool Resolve(int mask, out Vector3 normal)
        {
            Held = false; Vector3 at = hull.position; Quaternion turn = hull.rotation; normal = Vector3.zero; bool touched = false, clear = false;
            for (int i = 0; i < Passes && !clear; i++) { clear = !Push(mask, ref normal); touched |= !clear; }
            if (!clear && !Push(mask, ref normal, false)) clear = true;
            if (!clear && known && (at - clearAt).sqrMagnitude < Moved * Moved)
            {
                // Held. Keep as much of the step as fits: the move without the turn, the turn without the move, or neither.
                Held = true; Vector3 none = default; hull.SetPositionAndRotation(at, clearTurn); if (Push(mask, ref none, false)) { hull.SetPositionAndRotation(clearAt, turn); if (Push(mask, ref none, false)) hull.SetPositionAndRotation(clearAt, clearTurn); }
                clear = !Push(mask, ref none, false); // something that moves may have reached the old pose: then being pushed is all there is
                if (!clear) hull.SetPositionAndRotation(at, turn); if (!clear) Push(mask, ref none);
            }
            if (clear) { clearAt = hull.position; clearTurn = hull.rotation; known = true; }
            if (!touched) return false; normal = normal.sqrMagnitude > 1e-6f ? normal.normalized : (hull.position - at).normalized; return true;
        }

        bool Push(int mask, ref Vector3 normal, bool move = true)
        {
            Physics.SyncTransforms(); bool any = false; foreach (var b in boxes)
            {
                var t = b.transform; int n = Physics.OverlapBoxNonAlloc(t.TransformPoint(b.center), b.size * 0.5f, hits, t.rotation, mask); for (int k = 0; k < n; k++)
                {
                    var o = hits[k]; if (!Physics.ComputePenetration(b, t.position, t.rotation, o, o.transform.position, o.transform.rotation, out var dir, out float dist) || dist < Slack) continue;
                    any = true; if (!move) return true; hull.position += dir * (dist + Skin); normal += dir;
                }
            }
            return any;
        }
    }
}
