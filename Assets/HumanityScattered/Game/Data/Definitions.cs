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
        [Header("Catalogued uncertainty (1 sigma, 0 = none printed)")] public double periodError, axisError, massError, eccentricity;
        [Tooltip("Star only")] public string spectralType; public double rightAscensionDeg, declinationDeg;
        public string url;
    }

    /// <summary>What a body is made of, as far as the game needs to know. Giants never have a landable surface.</summary>
    public enum SurfaceClass { Rocky, Giant }

    /// <summary>Artistic interpretation. Nothing here is an observation.</summary>
    [Serializable]
    public struct BodyAppearance
    {
        public Color lowland, highland, accent, atmosphere; [Tooltip("Rocky bodies: 0. Giants: strength of the cloud bands")] [Range(0, 1)] public float bands;
        [Range(0, 1)] public float craters, ridges, lava, frost, atmosphereStrength;
        public float seed;
    }

    [Serializable]
    public struct BeltDefinition
    {
        public string displayName; public double orbitKm, halfWidthKm, halfHeightKm; public int seed;
        [TextArea] public string description;
    }

    /// <summary>A stretch of belt worth flying to. Offset in kilometres from the system's first settlement.</summary>
    [Serializable] public struct ProspectingField { public string displayName; public Vector3 offsetKm; [TextArea] public string description; }

    /// <summary>One piece of a wreck: a voxel model somewhere around the centre of the site, metres.</summary>
    [Serializable] public struct WreckPiece { public string model; public Vector3 position, euler; public float scale; }
    /// <summary>Something that can be recovered. Either a commodity with an amount, or a module with a chance to be there.</summary>
    [Serializable]
    public struct SalvageItem
    {
        public string label; public Vector3 position; public CommodityDefinition commodity; public int least, most; public ModuleDefinition[] modules;
        [Range(0, 1), Tooltip("How likely it is that the place still holds something")] public float chance; [Tooltip("Relative work: 1 takes a standard recovery beam eight seconds")] public float work;
    }

    // ------------------------------------------------------------------ settlements
    public enum SitePlacement { StarOrbit, PlanetOrbit, Surface }
    public enum ServiceKind { None, ShipBroker, Commodities, Mercenary, Mining, Engineer, Freight, Administration }
    public enum BayKind { Counter, Window, Utility, Door }

    /// <summary>One slot of the concourse wall: what the construction kit builds there, and who works in it.</summary>
    [Serializable]
    public struct BayDefinition
    {
        public BayKind kind; public ServiceKind service; public string clerk; public bool seated; public int look;
        [TextArea] public string greeting;
    }

    /// <summary>One commodity in one market. Amounts are cargo units, rates are per hour of the game clock.</summary>
    [Serializable]
    public struct MarketEntry
    {
        public CommodityDefinition commodity;
        [Tooltip("Stock at which the price is the base price")] public float target;
        public float capacity, production, consumption;
        [Tooltip("Share of the gap to the target that background traders close each hour")] public float traffic;
        /// <summary>Where the stock settles when the player does nothing.</summary>
        public float Balance => Mathf.Clamp(target + (production - consumption) / Mathf.Max(traffic, 0.01f), 0, capacity);
    }

    // ------------------------------------------------------------------ ships and hardware
    public enum MountType { Weapon, MainEngine, Booster, Utility, Defensive, InteriorReactor, InteriorCargo, Docking, /* heat outlets of a big reactor */ Drive }
    public enum MountSize { Small, Medium, Large }
    public enum HullClass { Starter, Fighter, Corvette, Frigate, Cruiser, Capital, Freighter, Miner, Infiltrator }
    /// <summary>How far a piece of equipment is from ordinary yard stock. Not a rarity ladder: see docs/GAME_DESIGN.md, section 7.</summary>
    public enum EquipmentTier { Standard, Enhanced, Advanced, Prototype, Legacy, Anomaly }

    /// <summary>A standardised attachment point. Its transform is where a module's interface lands.</summary>
    [Serializable]
    public struct MountPoint
    {
        public string id, displayName; public MountType type; public MountSize size;
        public Vector3 position, euler; public bool mirrored; [Tooltip("Turret mounts: half of the sector it may turn in, in degrees. 0: all round")] public float arc; [Tooltip("Size of the housing on large ships, 0: 1")] public float scale;
        [Tooltip("Module installed when the ship is new. Empty: mount starts empty.")] public ModuleDefinition defaultModule;
    }

    [Serializable] public struct PropPlacement { public string modelId; public Vector3 position; public float yaw; public float scale; }
    /// <summary>A manoeuvring jet. Mirrored automatically to the other side.</summary>
    [Serializable] public struct JetPoint { public Vector3 position, direction; }
    [Serializable] public struct LampPoint { public Vector3 position; public Color color; public float size; [Tooltip("0 steady, 1 strobe, 2 beacon, 3 lit with the headlights")] public int pattern; }
    [Serializable] public struct DoorPlacement { public float z; public string displayName; }

    public enum ModuleRole { Passive, MainEngine, Booster, Turret, Scanner, Reactor, Cargo, Salvage, Shield, Armour, Sensor, Vent, /* hides a ship */ Damper, /* a way in */ Port }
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
