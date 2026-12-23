using System;
using Unity.Mathematics;
using UnityEngine;

namespace HumanityScattered.Space
{
    /// <summary>
    /// Floating origin. True positions are doubles in metres with the star at zero; Unity space is a small float window
    /// around the player. When the ship drifts too far from the window's centre the window moves, never the ship.
    /// </summary>
    public static class WorldSpace
    {
        public const float ShiftDistance = 1000;
        public static double3 Origin { get; private set; }
        /// <summary>Raised with the offset to add to every Unity-space position.</summary>
        public static event Action<Vector3> Shifted;

        public static Vector3 ToLocal(double3 world) => (float3)(world - Origin);
        public static double3 ToWorld(Vector3 local) => Origin + (double3)(float3)local;

        public static void Reset(double3 origin) { Origin = origin; Shifted = null; }

        public static void Recenter(Vector3 around)
        {
            // Whole metres keep the shift exactly representable, so nothing jitters.
            var whole = new Vector3(Mathf.Round(around.x), Mathf.Round(around.y), Mathf.Round(around.z));
            Origin += (double3)(float3)whole;
            Shifted?.Invoke(-whole);
        }

        /// <summary>Moves the window along with a settlement that travels on its orbit. Nothing near the player changes place.</summary>
        public static void Carry(double3 metres) => Origin += metres;
        /// <summary>Jumps the window to another part of space. Everything must be placed anew.</summary>
        public static void MoveTo(double3 origin) => Origin = origin;
    }

    /// <summary>
    /// Draws astronomical distances inside the camera's range. Direction and angular size are exact; only depth is
    /// compressed, and monotonically, so nearer bodies still cover farther ones. Must match HsFar.hlsl.
    /// </summary>
    public static class FarScale
    {
        public const double Near = 40000, Span = 45000, Half = 2.0e6;
        public static double Depth(double distance) => Near + Span * distance / (distance + Half);

        public static void Place(Transform t, double3 fromCamera, double radius, Vector3 camera)
        {
            double d = math.length(fromCamera), r = Depth(d);
            t.position = camera + (Vector3)(float3)(fromCamera / d * r);
            t.localScale = Vector3.one * (float)(radius * r / d);
        }
    }
}
