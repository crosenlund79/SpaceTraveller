using System;
using Unity.Mathematics;
using UnityEngine;

namespace HumanityScattered.Data
{
    [CreateAssetMenu(menuName = "Humanity Scattered/Celestial body")]
    public sealed class CelestialBodyDefinition : ScriptableObject
    {
        public string id, displayName;
        public BodyKind kind;
        [Header("Real astronomy")] public AstronomicalData astronomy;
        [Header("Gameplay (compressed)")]
        public double radiusKm;
        [Tooltip("Position on the orbit at the start of the game, degrees")] public float phaseDeg;
        public SurfaceClass surface;
        [Tooltip("Assumed to keep one face to the star. True for close-in planets; an assumption, not a measurement.")] public bool synchronous = true;
        [Tooltip("Length of a day in game hours when not synchronous. Fictional: no rotation has been measured.")] public float dayHours;
        [TextArea] public string description;
        [TextArea, Tooltip("What astronomy does not know about this body")] public string unknown;
        [TextArea, Tooltip("What the game assumes instead")] public string assumption;
        [Tooltip("For a moon: the planet it goes around, and how far away in gameplay kilometres")] public CelestialBodyDefinition parent; public double moonOrbitKm;
        [Header("Artistic")] public BodyAppearance look;
        /// <summary>What is known about mass and size, in words.</summary>
        public string MassText => astronomy.measured ? $"{astronomy.minMassEarth:0.####} Earths" : $"at least {astronomy.minMassEarth:0.00} Earths";

        /// <summary>Equilibrium temperature for a dark body, from the real orbit and star.</summary>
        public double EquilibriumK(AstronomicalData star) => kind == BodyKind.Star ? star.temperatureK
            : star.temperatureK * Math.Sqrt(star.radiusSun * 0.00465047 / (2 * (parent ? parent : this).astronomy.semiMajorAxisAU));
    }
}
