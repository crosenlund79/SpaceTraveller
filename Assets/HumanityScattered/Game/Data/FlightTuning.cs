using System;
using Unity.Mathematics;
using UnityEngine;

namespace HumanityScattered.Data
{
    /// <summary>
    /// Handling of a hull. Accelerations are for the reference mass; the ship's actual mass and installed engines scale
    /// them, so the same model serves a nimble shuttle or, with other numbers, a sluggish capital ship.
    /// </summary>
    [CreateAssetMenu(menuName = "Humanity Scattered/Flight tuning")]
    public sealed class FlightTuning : ScriptableObject
    {
        public FlightValues values = FlightValues.Default;
    }
}
