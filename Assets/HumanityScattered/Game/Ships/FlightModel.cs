using HumanityScattered.Data;
using Unity.Mathematics;

namespace HumanityScattered.Ships
{
    public struct FlightInput
    {
        public float pitch, yaw, roll;      // -1..1; pitch positive = nose down
        public float strafeX, strafeY;      // -1..1
        public float throttle;              // -1..1 commanded, negative reverses
        public bool boost, brake;
    }

    public struct FlightState { public float3 velocity, angularVelocity; /* world m/s; ship-local rad/s */ public quaternion rotation; }

    /// <summary>What the installed hardware makes of the hull's tuning. 1 = as designed.</summary>
    public struct FlightPerformance
    {
        public float thrust, boost, manoeuvre, massFactor; /* top speed and cruise, from the engines' quality */ public float speed, cruise; public bool mainEngine;
        public static FlightPerformance Nominal => new FlightPerformance { thrust = 1, boost = 1, manoeuvre = 1, massFactor = 1, speed = 1, cruise = 1, mainEngine = true };
    }

    /// <summary>
    /// Assisted flight: the pilot commands a velocity in the ship's frame, and limited thrusters try to deliver it. The
    /// limits give weight; the assist removes drift. Pure function, so any hull, AI pilot or test can use it.
    /// </summary>
    public static class FlightModel
    {
        public static float3 TargetVelocity(in FlightInput i, in FlightValues v, in FlightPerformance p)
        {
            if (i.brake) return 0;
            float max = p.mainEngine ? v.maxSpeed * p.speed : v.strafeSpeed;
            float z = i.throttle >= 0 ? i.throttle * max : i.throttle * v.reverseSpeed;
            if (i.boost && p.boost > 0) z = math.lerp(max, v.boostSpeed, p.boost);
            return new float3(i.strafeX * v.strafeSpeed, i.strafeY * v.strafeSpeed, z);
        }

        public static float3 Acceleration(in FlightState s, in FlightInput i, in FlightValues v, in FlightPerformance p)
        {
            float3 vel = math.mul(math.conjugate(s.rotation), s.velocity), want = TargetVelocity(i, v, p);
            float3 a = (want - vel) * v.responsiveness;
            bool boosting = i.boost && p.boost > 0 && !i.brake;
            float fwd = boosting ? math.lerp(v.acceleration * p.thrust, v.boostAcceleration, p.boost) : p.mainEngine ? v.acceleration * p.thrust : v.strafeAcceleration * 0.5f;
            float2 side = math.select(new float2(v.driftCompensation), new float2(math.max(v.strafeAcceleration, v.driftCompensation * 0.7f)), math.abs(new float2(i.strafeX, i.strafeY)) > 0.05f);
            if (i.brake) side = math.max(side, v.braking * 0.7f);
            float inv = 1 / p.massFactor;
            a.x = math.clamp(a.x, -side.x * inv, side.x * inv);
            a.y = math.clamp(a.y, -side.y * inv, side.y * inv);
            a.z = math.clamp(a.z, -v.braking * inv, fwd * inv);
            return a;
        }

        public static void Step(ref FlightState s, in FlightInput i, in FlightValues v, in FlightPerformance p, float dt)
        {
            float3 a = Acceleration(s, i, v, p);
            s.velocity += math.mul(s.rotation, a) * dt;
            float speed = math.length(s.velocity), slow = math.lerp(1, v.turnAtFullSpeed, math.saturate(speed / math.max(v.maxSpeed, 1)));
            float3 want = math.radians(new float3(i.pitch * v.pitchRate, i.yaw * v.yawRate, -i.roll * v.rollRate)) * slow * p.manoeuvre;
            float lim = math.radians(v.angularAcceleration) * p.manoeuvre / p.massFactor;
            // Exponential response keeps feel independent of frame rate, the clamp keeps it from being instant.
            float3 dw = (want - s.angularVelocity) * (1 - math.exp(-v.angularResponse * dt));
            s.angularVelocity += math.clamp(dw, -lim * dt, lim * dt);
            float3 w = s.angularVelocity * dt; float ang = math.length(w);
            if (ang > 1e-7f) s.rotation = math.normalize(math.mul(s.rotation, quaternion.AxisAngle(w / ang, ang)));
        }

        /// <summary>Combines hull and module data into handling.</summary>
        public static FlightPerformance Evaluate(in FlightValues v, float mass, int engines, float engineThrust, float boosters, int boosterMounts, float quality = 1, float power = 1)
            => new FlightPerformance
            {
                mainEngine = engines > 0, thrust = engines > 0 ? engineThrust * math.lerp(0.6f, 1, power) : 0, speed = 1 + (quality - 1) * 0.5f, cruise = quality * math.lerp(0.7f, 1, power),
                boost = boosterMounts > 0 ? boosters / boosterMounts : 0, manoeuvre = 1, massFactor = math.max(0.25f, mass / v.referenceMass)
            };
    }
}
