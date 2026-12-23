using System;
using Unity.Mathematics;
using UnityEngine;

namespace HumanityScattered.Data
{
    // ------------------------------------------------------------------ astronomy
    public enum BodyKind { Star, Planet }

    /// <summary>Catalogue values of the real object. Never used directly for gameplay distances.</summary>
    [Serializable]
    public struct AstronomicalData
    {
        public double semiMajorAxisAU, periodDays, minMassEarth;
        [Tooltip("Estimated from mass; these planets do not transit, so no radius has been measured.")]
        public double radiusEarthEstimate;
        [Tooltip("Star only")] public double massSun, radiusSun, temperatureK, distanceLightYears;
        [TextArea] public string source;
    }

    /// <summary>Artistic interpretation. Nothing here is an observation.</summary>
    [Serializable]
    public struct BodyAppearance
    {
        public Color lowland, highland, accent, atmosphere;
        [Range(0, 1)] public float craters, ridges, lava, frost, atmosphereStrength;
        public float seed;
    }

    [Serializable]
    public struct BeltDefinition
    {
        public string displayName; public double orbitKm, halfWidthKm, halfHeightKm; public int seed;
        [TextArea] public string description;
    }

    [Serializable]
    public struct SiteDefinition
    {
        public string id, displayName; public double orbitKm; public float phaseDeg; public double heightKm;
        [TextArea] public string description;
    }

    // ------------------------------------------------------------------ ships and hardware
    public enum MountType { Weapon, MainEngine, Booster, Utility, Defensive, InteriorReactor, InteriorCargo, Docking }
    public enum MountSize { Small, Medium, Large }
    public enum HullClass { Starter, Fighter, Corvette, Frigate, Cruiser, Capital }

    /// <summary>A standardised attachment point. Its transform is where a module's interface lands.</summary>
    [Serializable]
    public struct MountPoint
    {
        public string id, displayName; public MountType type; public MountSize size;
        public Vector3 position, euler; public bool mirrored;
        [Tooltip("Module installed when the ship is new. Empty: mount starts empty.")] public ModuleDefinition defaultModule;
    }

    [Serializable] public struct PropPlacement { public string modelId; public Vector3 position; public float yaw; public float scale; }
    [Serializable] public struct DoorPlacement { public float z; public string displayName; }

    public enum ModuleRole { Passive, MainEngine, Booster, Turret, Scanner, Reactor }
    public enum JointKind { Fixed, Yaw, Pitch, Spin }

    /// <summary>One physical piece of a module. Pieces form a chain through 'parent'.</summary>
    [Serializable]
    public struct ModulePart
    {
        public string id, parent, model; public Vector3 position; public JointKind joint;
        public float minAngle, maxAngle, speed;
        [Tooltip("Non-empty: this piece is an interchangeable component of the given type")] public string slot;
    }

    public enum WeaponKind { None, Projectile, Beam }

    // ------------------------------------------------------------------ flight
    [Serializable]
    public struct FlightValues
    {
        [Header("Speed (m/s)")]
        [Range(20, 400)] public float maxSpeed; [Range(50, 900)] public float boostSpeed; [Range(5, 120)] public float reverseSpeed; [Range(5, 100)] public float strafeSpeed;
        [Header("Acceleration (m/s2)")]
        [Range(5, 150)] public float acceleration; [Range(10, 300)] public float boostAcceleration; [Range(5, 200)] public float braking; [Range(2, 100)] public float strafeAcceleration;
        [Header("Assist")]
        [Range(0, 120)] public float driftCompensation; [Range(0.5f, 8)] public float responsiveness;
        [Header("Rotation (deg/s, deg/s2)")]
        [Range(5, 180)] public float pitchRate; [Range(5, 180)] public float yawRate; [Range(5, 240)] public float rollRate; [Range(10, 800)] public float angularAcceleration;
        [Range(1, 12)] public float angularResponse; [Range(0.2f, 1)] public float turnAtFullSpeed;
        [Header("Boost and cruise")]
        [Range(1, 20)] public float boostSeconds; [Range(1, 30)] public float boostRecharge; [Range(1000, 120000)] public float cruiseSpeed; [Range(0.5f, 8)] public float cruiseSpool;
        [Header("Mass (kg)")]
        [Range(5000, 500000)] public float referenceMass;

        public static FlightValues Default => new FlightValues
        {
            maxSpeed = 140, boostSpeed = 320, reverseSpeed = 35, strafeSpeed = 30,
            acceleration = 38, boostAcceleration = 90, braking = 55, strafeAcceleration = 26,
            driftCompensation = 34, responsiveness = 2.4f,
            pitchRate = 62, yawRate = 48, rollRate = 115, angularAcceleration = 230, angularResponse = 5.5f, turnAtFullSpeed = 0.72f,
            boostSeconds = 7, boostRecharge = 9, cruiseSpeed = 40000, cruiseSpool = 3, referenceMass = 32000
        };
    }
}
