using System;
using Unity.Mathematics;
using UnityEngine;

namespace HumanityScattered.Data
{
    /// <summary>How many ships live in a system: freighters, miners, patrols and bands of raiders.</summary>
    [Serializable] public struct TrafficPlan { public int haulers, miners, patrols, raiders; }

    [CreateAssetMenu(menuName = "Humanity Scattered/Star system")]
    public sealed class StarSystemDefinition : ScriptableObject
    {
        public string id, displayName, starClass; [TextArea] public string description;
        [Header("What people come here for")] [Tooltip("In two or three words")] public string purpose; [TextArea] public string economy; [Tooltip("People in the whole system, in words")] public string people; [TextArea] public string danger;
        [Tooltip("Gameplay kilometres per real astronomical unit. A real AU is 149.6 million km.")] public double kmPerAU = 60000;
        [Tooltip("1: orbits keep their real proportions. 0.5: square roots of them, for systems whose outer planets would be hours away. The order never changes.")] public double orbitPower = 1;
        public CelestialBodyDefinition star;
        public CelestialBodyDefinition[] planets;
        [Header("Fictional additions")] public BeltDefinition belt;
        [Tooltip("Members of the system too far away to reach, seen as stars")] public FarSun[] farSuns = new FarSun[0];
        public SettlementDefinition[] sites; public ProspectingField[] fields = new ProspectingField[0]; public SalvageSiteDefinition[] salvage = new SalvageSiteDefinition[0]; [Tooltip("Places nobody sells a chart for")] public SalvageSiteDefinition[] discoveries = new SalvageSiteDefinition[0];
        [Header("Traffic")] public TrafficPlan traffic;
        [Header("Light at the reference distance")] public Color lightColor = new Color(1f, 0.80f, 0.63f); public float lightIntensity = 2.5f; public double lightReferenceKm = 3120;
        [Tooltip("Where ships leave folded space: site, and offset in kilometres along the site's axes")] public SettlementDefinition arrivalSite; public Vector3 arrivalOffsetKm;

        /// <summary>Gameplay orbit radius: real order, compressed, and real proportions wherever orbitPower is 1.</summary>
        public double OrbitKm(CelestialBodyDefinition b) => b.kind == BodyKind.Star ? 0 : OrbitKm((b.parent ? b.parent : b).astronomy.semiMajorAxisAU);
        public double OrbitKm(double au) => Math.Pow(au, orbitPower <= 0 ? 1 : orbitPower) * kmPerAU;

        /// <summary>Gameplay position in metres, star at the origin, orbits in the XZ plane.</summary>
        public double3 PositionOf(CelestialBodyDefinition b) => b.parent ? PositionOf(b.parent) + OnOrbit(b.moonOrbitKm, b.phaseDeg, 0) : OnOrbit(OrbitKm(b), b.phaseDeg, 0);
        public double3 OutpostPosition => Place(sites[0]).position;
        /// <summary>Every wreck and every discovery.</summary>
        public System.Collections.Generic.IEnumerable<SalvageSiteDefinition> Wrecks { get { foreach (var w in salvage) yield return w; foreach (var w in discoveries) yield return w; } }
        public bool HasBelt => belt.orbitKm > 0;
        public SettlementDefinition Site(string siteId) => Array.Find(sites, x => x.id == siteId);

        /// <summary>World pose of a settlement after this many hours of orbital motion. The Y axis is "up" for people inside.</summary>
        public (double3 position, Quaternion rotation) Place(SettlementDefinition s, double hours = 0, float turned = 0)
        {
            if (s.placement == SitePlacement.StarOrbit) return (OnOrbit(s.orbitKm, s.phaseDeg, s.heightKm), Quaternion.LookRotation(s.forward));
            double3 c = PositionOf(s.body); var toStar = (Vector3)(float3)math.normalize(-c);
            if (s.placement == SitePlacement.PlanetOrbit)
            {
                // Planet-facing attitude: the same window always shows the planet, while star and stars wheel past.
                var outward = Quaternion.AngleAxis(s.phaseDeg + (s.orbitHours > 0 ? (float)(hours / s.orbitHours * 360 % 360) : 0), Vector3.up) * toStar;
                return (c + (double3)(float3)outward * s.orbitKm * 1000, Quaternion.LookRotation(Quaternion.AngleAxis(s.heading, Vector3.up) * -outward));
            }
            // Surface: turned from the point under the star, around the planet's axis, towards the evening side.
            float angle = s.fromSubstellarDeg + turned + BodyTurn(s.body, hours);
            Vector3 up = Quaternion.AngleAxis(angle, Vector3.up) * toStar, level = Vector3.Cross(up, Vector3.up).normalized; // level: towards the star while it is in the sky's eastern half
            var right = Quaternion.AngleAxis(s.heading, up) * level;
            return (c + (double3)(float3)up * (s.body.radiusKm * 1000 + s.heightKm * 1000), Quaternion.LookRotation(Vector3.Cross(right, up), up));
        }

        /// <summary>Degrees a body has turned after this many hours. Zero for bodies that keep one face to the star.</summary>
        public static float BodyTurn(CelestialBodyDefinition b, double hours) => b.synchronous || b.dayHours <= 0 ? 0 : (float)(hours / b.dayHours * 360 % 360);

        /// <summary>Real distance between two catalogued stars, from their sky positions and distances.</summary>
        public static double LightYearsBetween(AstronomicalData a, AstronomicalData b) => math.distance(Galactic(a), Galactic(b));
        public double LightYearsTo(StarSystemDefinition b) => LightYearsBetween(star.astronomy, b.star.astronomy);
        /// <summary>Game hours a fold takes on the ship's clock. Fiction.</summary>
        public double FoldHoursTo(StarSystemDefinition b) => 2 + 0.4 * LightYearsTo(b);
        /// <summary>Equatorial position of a star in light-years, the Sun at zero, Y towards the celestial north pole.</summary>
        public static double3 Galactic(AstronomicalData s)
        {
            double ra = math.radians(s.rightAscensionDeg), dec = math.radians(s.declinationDeg);
            return new double3(math.cos(dec) * math.cos(ra), math.sin(dec), math.cos(dec) * math.sin(ra)) * s.distanceLightYears;
        }

        public static double3 OnOrbit(double km, double deg, double heightKm)
        {
            double a = deg * Math.PI / 180;
            return new double3(Math.Cos(a) * km, heightKm, Math.Sin(a) * km) * 1000.0;
        }
    }

    /// <summary>How far out a system's chart has to reach.</summary>
    public static class MapScale
    {
        public static double OuterKm(StarSystemDefinition s) { double max = s.HasBelt ? s.belt.orbitKm + s.belt.halfWidthKm : 0; foreach (var p in s.planets) max = Math.Max(max, s.OrbitKm(p)); return max; }
        /// <summary>A crowded system is drawn with its inner orbits spread out, or nine planets and three ports would share a few millimetres.</summary>
        public static bool Spread(StarSystemDefinition s) => s.planets.Length > 6;
        /// <summary>A distance from the star on the map, as a share of the outermost orbit.</summary>
        public static double Share(StarSystemDefinition s, double km) => Spread(s) ? Math.Pow(Math.Max(0, km) / OuterKm(s), 0.6) : km / OuterKm(s);
        /// <summary>A place in kilometres on a map with this radius.</summary>
        public static UnityEngine.Vector2 At(StarSystemDefinition s, double3 km, float radius) { double r = math.length(km.xz); return r < 1e-6 ? default : new UnityEngine.Vector2((float)(km.x / r), (float)(km.z / r)) * (float)(Share(s, r) * radius); }
    }
}
