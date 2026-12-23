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
        [TextArea] public string description;
        [Header("Artistic")] public BodyAppearance look;

        /// <summary>Equilibrium temperature for a dark body, from the real orbit and star.</summary>
        public double EquilibriumK(AstronomicalData star) => kind == BodyKind.Star ? star.temperatureK
            : star.temperatureK * Math.Sqrt(star.radiusSun * 0.00465047 / (2 * astronomy.semiMajorAxisAU));
    }
}
