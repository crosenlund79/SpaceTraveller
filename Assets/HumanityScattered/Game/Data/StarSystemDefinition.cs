using System;
using Unity.Mathematics;
using UnityEngine;

namespace HumanityScattered.Data
{
    [CreateAssetMenu(menuName = "Humanity Scattered/Star system")]
    public sealed class StarSystemDefinition : ScriptableObject
    {
        public string displayName;
        [Tooltip("Gameplay kilometres per real astronomical unit. A real AU is 149.6 million km.")] public double kmPerAU = 60000;
        public CelestialBodyDefinition star;
        public CelestialBodyDefinition[] planets;
        [Header("Fictional additions")] public BeltDefinition belt; public SiteDefinition outpost;

        /// <summary>Gameplay orbit radius: real order and proportions, compressed.</summary>
        public double OrbitKm(CelestialBodyDefinition b) => b.kind == BodyKind.Star ? 0 : b.astronomy.semiMajorAxisAU * kmPerAU;

        /// <summary>Gameplay position in metres, star at the origin, orbits in the XZ plane.</summary>
        public double3 PositionOf(CelestialBodyDefinition b) => OnOrbit(OrbitKm(b), b.phaseDeg, 0);
        public double3 OutpostPosition => OnOrbit(outpost.orbitKm, outpost.phaseDeg, outpost.heightKm);

        public static double3 OnOrbit(double km, double deg, double heightKm)
        {
            double a = deg * Math.PI / 180;
            return new double3(Math.Cos(a) * km, heightKm, Math.Sin(a) * km) * 1000.0;
        }
    }
}
