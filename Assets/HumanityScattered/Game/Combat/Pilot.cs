using HumanityScattered.Ships;
using Unity.Mathematics;

namespace HumanityScattered.Combat
{
    public enum Manoeuvre { Idle, Go, Attack, BreakOff, Reposition, Evade, Retreat }

    /// <summary>What a pilot knows of another ship.</summary>
    public struct Contact { public float3 position, velocity; public float radius; }

    /// <summary>
    /// The person at the stick of another ship. Decides on a manoeuvre and steers with the same inputs as the player, so
    /// every hull handles as its flight tuning says: nobody turns on the spot. Knows nothing of scenes, which makes it testable.
    /// </summary>
    public sealed class Pilot
    {
        /// <summary>0..1: reaction, aim and nerve.</summary>
        public float skill = 0.5f; /// <summary>Hull share below which this pilot gives up; 0: never.</summary>
        public float nerve = 0.3f; public float range = 1400, closest = 160;
        /// <summary>Slow, heavy ships keep a distance and turn a side instead of making passes.</summary>
        public bool heavy; /* a large ship: turns its side to the enemy and lets the turrets work */ public bool capital;
        public Manoeuvre doing { get; private set; } public float Timer { get; private set; } public float3 Aim { get; private set; } /// <summary>The guns may fire: in reach and roughly in front.</summary>
        public bool Firing { get; private set; }
        Random random; float3 spot, error, errorWant, seen; float errorNext, jink, jinkNext; bool sees; float struck;

        public Pilot(uint seed) { random = new Random(seed | 1); }
        public void Do(Manoeuvre m, float seconds) { doing = m; Timer = seconds; }
        /// <summary>A hit has landed: the pilot flinches, sooner when it was heavy.</summary>
        public void Struck(float share) { if (capital) return; struck += share; if (doing == Manoeuvre.Attack && struck > 0.12f + 0.2f * skill) { struck = 0; Do(Manoeuvre.Evade, random.NextFloat(1.6f, 3.2f)); jinkNext = 0; } }

        /// <summary>Steers for a point and stops there, or passes at a speed.</summary>
        public FlightInput GoTo(in FlightState s, in Contact me, float3 to, float stop, float cruise, float topSpeed, float dt, float braking = 30)
        {
            if (doing != Manoeuvre.Go && doing != Manoeuvre.Idle) Do(Manoeuvre.Go, 0); doing = Manoeuvre.Go; Firing = false; float3 d = to - me.position; float dist = math.length(d); if (dist < stop) { doing = Manoeuvre.Idle; return new FlightInput(); }
            float want = math.min(cruise, math.sqrt(2 * braking * 0.4f * math.max(0, dist - stop * 0.5f))); var i = Steer(s, d / dist, 0, dt); float off = Angle(s, d / dist); i.throttle = math.saturate(want / math.max(1, topSpeed)) * (off > 50 ? 0.15f : off > 20 ? 0.5f : 1); return i;
        }

        /// <summary>One frame of a fight. hull: own hull share; roundSpeed: of the guns; clear: direction to avoid something, or 0.</summary>
        public FlightInput Fight(in FlightState s, in Contact me, in Contact foe, float hull, float boost, float roundSpeed, float dt)
        {
            Timer -= dt; struck = math.max(0, struck - dt * 0.05f); float3 to = foe.position - me.position; float dist = math.length(to); float3 dir = dist > 1 ? to / dist : new float3(0, 0, 1); Track(foe, dt);
            if (nerve > 0 && hull < nerve && doing != Manoeuvre.Retreat) Do(Manoeuvre.Retreat, 60);
            float3 lead = Combat.Lead.Point(me.position, me.velocity, seen, foe.velocity, roundSpeed), forward = math.mul(s.rotation, new float3(0, 0, 1)); Aim = lead + error * dist; float3 aimDir = math.normalizesafe(lead - me.position, dir); float off = Angle(s, aimDir); var i = default(FlightInput);
            if (capital && doing != Manoeuvre.Retreat)
            {
                if (doing != Manoeuvre.Attack) Do(Manoeuvre.Attack, 30); float keep = range * 0.5f; float3 side = math.normalizesafe(math.cross(new float3(0, 1, 0), dir), new float3(1, 0, 0)); if (math.dot(side, forward) < 0) side = -side; float3 way = dist > range * 1.2f ? dir : math.normalizesafe(side + dir * math.clamp((dist - keep) / keep, -0.5f, 0.8f), dir); way.y *= 0.5f; i = Steer(s, math.normalizesafe(way, dir), 0, dt); i.throttle = dist > range ? 1 : 0.6f; Boosting = false; Firing = dist < range * 1.6f; return i;
            }
            switch (doing)
            {
                case Manoeuvre.Retreat: i = Steer(s, -dir, 1, dt); i.throttle = 1; i.boost = boost > 0.3f || boost > 0.05f && Boosting; Weave(ref i, dt, 0.5f); break;
                case Manoeuvre.BreakOff:
                    i = Steer(s, math.normalizesafe(spot - me.position, -dir), 1, dt); i.throttle = 1; i.boost = boost > 0.5f && dist < 500; if (Timer <= 0 || math.lengthsq(spot - me.position) < 200 * 200) { if (random.NextFloat() < 0.4f) Reposition(foe, dir); else Do(Manoeuvre.Attack, 30); } break;
                case Manoeuvre.Reposition:
                    i = Steer(s, math.normalizesafe(spot - me.position, dir), 0.4f, dt); i.throttle = 0.9f; if (Timer <= 0 || math.lengthsq(spot - me.position) < 250 * 250) Do(Manoeuvre.Attack, 30); break;
                case Manoeuvre.Evade: i = Steer(s, forward, 0, dt); i.throttle = 0.9f; Weave(ref i, dt, 1); i.boost = boost > 0.6f; if (Timer <= 0) Do(Manoeuvre.Attack, 30); break;
                default:
                    if (doing != Manoeuvre.Attack) Do(Manoeuvre.Attack, 30); i = Steer(s, aimDir, 0, dt);
                    if (heavy) { float keep = range * 0.6f; i.throttle = dist > keep * 1.2f ? 0.9f : dist < keep * 0.6f ? 0.15f : 0.45f; break; }
                    i.throttle = off > 70 ? 0.35f : dist > range * 1.3f ? 1 : math.lerp(0.45f, 0.95f, math.saturate((dist - closest) / range)); i.boost = dist > range * 2.2f && off < 15 && boost > 0.4f; if (dist < range) Weave(ref i, dt, 0.35f * skill);
                    float closing = -math.dot(foe.velocity - me.velocity, dir); if (dist < closest + math.max(0, closing) * 0.9f) Pass(me, dir); else if (Timer <= 0) Reposition(foe, dir); break;
            }
            Boosting = i.boost; Firing = dist < range && (doing == Manoeuvre.Attack || doing == Manoeuvre.Reposition) || heavy && dist < range; return i;
        }
        public bool Boosting { get; private set; }

        /// <summary>Flies past the target and opens the distance before the next run.</summary>
        void Pass(in Contact me, float3 dir) { float3 side = math.normalizesafe(math.cross(dir, random.NextFloat3Direction()), new float3(0, 1, 0)); spot = me.position + dir * 500 + side * random.NextFloat(500, 1100); Do(Manoeuvre.BreakOff, random.NextFloat(4, 8)); }
        void Reposition(in Contact foe, float3 dir) { float3 side = math.normalizesafe(math.cross(dir, random.NextFloat3Direction()), new float3(0, 1, 0)); spot = foe.position + side * random.NextFloat(700, 1200) - dir * random.NextFloat(200, 700); Do(Manoeuvre.Reposition, random.NextFloat(4, 9)); }

        /// <summary>Follows the target with a delay, and aims beside it by an error that wanders.</summary>
        void Track(in Contact foe, float dt)
        {
            if (!sees) { sees = true; seen = foe.position; } float lag = math.lerp(0.45f, 0.12f, skill); seen = math.lerp(seen + foe.velocity * dt, foe.position, 1 - math.exp(-dt / lag)); errorNext -= dt; if (errorNext <= 0) { errorNext = random.NextFloat(0.5f, 1.5f); errorWant = random.NextFloat3Direction() * random.NextFloat(0, math.lerp(0.045f, 0.010f, skill)); } error = math.lerp(error, errorWant, 1 - math.exp(-2.5f * dt));
        }
        public void Forget() { sees = false; Firing = false; if (doing != Manoeuvre.Retreat) Do(Manoeuvre.Idle, 0); }

        void Weave(ref FlightInput i, float dt, float amount) { jinkNext -= dt; if (jinkNext <= 0) { jinkNext = random.NextFloat(0.5f, 1.4f); jink = random.NextFloat(0, 2 * math.PI); } math.sincos(jink, out float y, out float x); i.strafeX = x * amount; i.strafeY = y * amount; if (amount >= 1) { i.pitch = math.clamp(i.pitch + y * 0.8f, -1, 1); i.yaw = math.clamp(i.yaw + x * 0.8f, -1, 1); } }

        public static float Angle(in FlightState s, float3 dir) => math.degrees(math.acos(math.clamp(math.dot(math.mul(s.rotation, new float3(0, 0, 1)), dir), -1, 1)));

        /// <summary>Stick movements that bring the nose to a direction, with the turning already under way taken into account.</summary>
        public static FlightInput Steer(in FlightState s, float3 dir, float bank, float dt)
        {
            float3 l = math.mul(math.conjugate(s.rotation), dir); float yaw = math.atan2(l.x, l.z), pitch = -math.atan2(l.y, math.length(l.xz)); if (l.z < 0 && math.abs(l.x) < 0.05f) yaw = math.PI * 0.6f;
            float3 up = math.mul(math.conjugate(s.rotation), new float3(0, 1, 0)); float roll = math.clamp(up.x * 0.6f + yaw * bank * 0.4f, -1, 1);
            return new FlightInput { yaw = math.clamp(yaw * 2.6f - s.angularVelocity.y * 0.55f, -1, 1), pitch = math.clamp(pitch * 2.6f - s.angularVelocity.x * 0.55f, -1, 1), roll = math.clamp(roll + s.angularVelocity.z * 0.3f, -1, 1) };
        }
    }
}
