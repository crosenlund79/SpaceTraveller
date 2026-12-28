using System.Collections.Generic;
using Unity.Mathematics;

namespace HumanityScattered.Combat
{
    /// <summary>
    /// The echo keel. It remembers the last seconds of a ship, and when she is destroyed it insists on the older version.
    /// It cannot be asked to do that, it needs hours before it does it again, and it sits where the shield would be.
    /// </summary>
    public sealed class Echo
    {
        /// <summary>Seconds it goes back, and game hours until it has gathered itself.</summary>
        public const float Back = 5, Every = 0.25f; public const double Rest = 6;
        /// <summary>A ship that comes back is never quite a wreck again at once.</summary>
        public const float LeastHull = 0.12f;
        public struct Moment { public float t, hull; public double3 at; public quaternion turn; }
        readonly Queue<Moment> past = new Queue<Moment>(); float next;

        public void Forget() { past.Clear(); next = 0; }
        public void Remember(float now, double3 at, quaternion turn, float hull)
        {
            if (now < next) return; next = now + Every; past.Enqueue(new Moment { t = now, at = at, turn = turn, hull = hull }); while (past.Count > 1 && past.Peek().t < now - Back) past.Dequeue();
        }
        public static bool Ready(double clock, double used) => used <= 0 || clock >= used + Rest;
        /// <summary>The oldest moment it still has. False when it knows nothing yet.</summary>
        public bool Recall(out Moment m) { m = default; if (past.Count == 0) return false; m = past.Peek(); m.hull = math.max(m.hull, LeastHull); return true; }
    }
}
