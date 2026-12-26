using System.Collections;
using System.Collections.Generic;
using System.Linq;
using HumanityScattered.Data;
using HumanityScattered.Economy;
using HumanityScattered.Fx;
using HumanityScattered.Models;
using Unity.Mathematics;
using UnityEngine;

namespace HumanityScattered.Space
{
    /// <summary>Something that can be targeted and travelled to.</summary>
    public sealed class NavTarget
    {
        public string name, kind, description; public double3 position; public double radius, arrival; public CelestialBodyDefinition body; public Station station; public Wreck wreck;
        /// <summary>A place that belongs to a contract or a call for help, not to the map.</summary>
        public bool Passing => kind == "CONTRACT" || kind == "DISTRESS CALL"; public SettlementDefinition Site => station ? station.site : null;
    }

    /// <summary>
    /// Everything of one star system: star and planets, belt, settlements, ground and sky. A jump destroys one of these
    /// and builds the next; ship, crew, camera and interface stay.
    /// </summary>
    public sealed class SystemWorld : MonoBehaviour
    {
        public StarSystemDefinition system; public SolarSystemView view; public AsteroidField field; public SurfaceView surface; public readonly List<Station> stations = new List<Station>(); public readonly List<NavTarget> targets = new List<NavTarget>(); public readonly List<Wreck> wrecks = new List<Wreck>(); public Material decal;

        /// <summary>Models that must exist before <see cref="Build"/>, largest first.</summary>
        public static IEnumerable<(string id, int lod)> Models(StarSystemDefinition sys)
        {
            var ids = sys.sites.SelectMany(Station.ModelIds); if (sys.HasBelt || sys.sites.Any(s => s.placement == SitePlacement.Surface)) ids = ids.Concat(Enumerable.Range(0, AsteroidField.Variants).Select(AsteroidField.ModelId));
            ids = ids.Concat(sys.salvage.SelectMany(s => s.pieces).Select(p => p.model)); ids = ids.Concat(new[] { "wreck_hull", "wreck_bow", "wreck_panel", "wreck_truss" }); foreach (var id in ids.Distinct()) for (int l = 0; l < ModelLibrary.Get(id).lods; l++) yield return (id, l);
        }

        /// <summary>Builds the system in steps, one per frame, so a fold in progress keeps moving.</summary>
        public IEnumerator Build(StarSystemDefinition sys, SaveData save, GameAssets a, int planetTexture)
        {
            system = sys; view = Child<SolarSystemView>("Star and planets"); view.Build(sys, a, planetTexture); view.clock = save.clock;
            var main = sys.sites[0]; field = Child<AsteroidField>("Asteroids"); var home = sys.Place(main, save.SkyHours(main.id)).position; field.Init(sys.belt, a, home, 620, sys.HasBelt ? sys.fields.Select(f => home + (double3)(float3)f.offsetKm * 1000).ToArray() : null, sys.salvage.Select(d => new double4((d.body ? sys.PositionOf(d.body) : home) + (double3)(float3)d.offsetKm * 1000, d.radius + 60)).ToArray());
            foreach (var r in save.rocks) if (ulong.TryParse(r.rock, System.Globalization.NumberStyles.HexNumber, null, out ulong id)) field.taken[id] = r.taken;
            decal = new Material(a.decal); decal.SetTexture("_Tex", a.decals); decal.SetColor("_Color", Color.white);
            foreach (var b in view.bodies)
            {
                bool star = b.def.kind == BodyKind.Star; targets.Add(new NavTarget { name = b.def.displayName, kind = star ? "RED DWARF" : b.def.surface == SurfaceClass.Giant ? "GIANT PLANET" : "ROCKY PLANET", body = b.def, position = b.position, radius = b.radius, arrival = b.radius * (star ? 2.2 : 1.1), description = b.def.description });
            }
            foreach (var s in sys.sites)
            {
                yield return null; var st = Child<Station>(s.displayName); st.Build(sys, s, save.SkyHours(s.id), a); stations.Add(st); Decals.ForStation(st, decal);
                targets.Add(new NavTarget { name = s.displayName, kind = s.kind, station = st, position = st.Gate, radius = 45, arrival = 2600, description = s.description + (s.placement == SitePlacement.StarOrbit && sys.HasBelt ? "\n\n" + sys.belt.displayName + ": " + sys.belt.description : "") });
                if (st.OnSurface) { yield return null; surface = Child<SurfaceView>("Surface of " + s.body.displayName); surface.Init(st, view, a); }
            }
            if (sys.HasBelt) foreach (var f in sys.fields) targets.Add(new NavTarget { name = f.displayName, kind = "PROSPECTING FIELD", description = f.description, position = home + (double3)(float3)f.offsetKm * 1000, radius = 1500, arrival = 1500 });
            foreach (var d in sys.salvage)
            {
                double3 at = (d.body ? sys.PositionOf(d.body) : home) + (double3)(float3)d.offsetKm * 1000; var w = Child<Wreck>(d.displayName); w.Init(d, at, save, a); wrecks.Add(w); if (save.Wreck(d.id) != null) Chart(w);
            }
            Hulks.Expire(save); foreach (var h in save.hulks.Where(h => h.system == sys.id).ToArray()) { var w = AddHulk(h, save, a); if (save.Wreck(h.id) != null) Chart(w); }
        }

        /// <summary>What is left of a destroyed ship becomes a wreck like any other.</summary>
        public Wreck AddHulk(HulkRecord h, SaveData save, GameAssets a)
        {
            var d = Hulks.Site(h, a); var w = Child<Wreck>(d.displayName); w.Init(d, new double3(h.x, h.y, h.z), save, a); wrecks.Add(w); foreach (var old in wrecks.Where(x => x.def.id.StartsWith("hulk_") && !save.hulks.Exists(k => k.id == x.def.id)).ToArray()) { wrecks.Remove(old); targets.RemoveAll(t => t.wreck == old); Destroy(old.gameObject); } return w;
        }

        /// <summary>Puts a wreck on the chart: from now on it can be targeted. Returns false when it already was there.</summary>
        public bool Chart(Wreck w)
        {
            if (targets.Exists(t => t.wreck == w)) return false; w.target = new NavTarget { name = w.def.displayName, kind = w.def.kind, description = w.def.description, position = w.position, radius = w.def.radius, arrival = 700, wreck = w }; targets.Add(w.target); return true;
        }

        T Child<T>(string n) where T : Component { var g = new GameObject(n); g.transform.SetParent(transform, false); return g.AddComponent<T>(); }

        public Station Find(string site) => stations.Find(s => s.site.id == site);
        public NavTarget Target(string name) => targets.Find(t => t.name == name);
        public NavTarget TargetOf(Station s) => targets.Find(t => t.station == s);
        public Station Nearest(double3 p) { Station best = null; double d = double.MaxValue; foreach (var s in stations) { double q = math.min(math.distance(p, s.position), math.distance(p, s.Gate)); if (q < d) { d = q; best = s; } } return best; }

        /// <summary>
        /// Lets orbits run. The settlement the player is docked at carries the floating origin along; others stand still
        /// while a ship is close, so nobody has to dock with something moving two kilometres a second.
        /// </summary>
        public double3 Advance(double hours, Station docked, double3 ship)
        {
            double3 carried = 0; view.clock += hours;
            foreach (var s in stations) { if (s == docked) { carried = s.Advance(hours); WorldSpace.Carry(carried); } else if (math.distance(s.position, ship) > 60000) s.Advance(hours); }
            foreach (var t in targets) if (t.station) t.position = t.station.Gate; return carried;
        }

        /// <summary>
        /// Where to steer now: the target itself, or a point beside the star or planet that is in the way.
        /// </summary>
        public const double StarClearance = 1.7, BodyClearance = 1.5; /* wider than Game.SlowInside, or the course would lead through the crawl */
        public double3 Route(double3 from, NavTarget t, out CelestialBodyDefinition around)
        {
            around = null; double3 to = t.position, d = to - from; double len = math.length(d), nearest = double.MaxValue; double3 via = to; if (len < 1) return to; d /= len;
            foreach (var b in view.bodies)
            {
                if (b.def == t.body) continue; double along = math.dot(b.position - from, d); if (along < 0 || along > len || along > nearest) continue; double3 foot = from + d * along, off = foot - b.position; double pass = math.length(off), clear = b.radius * (b.def.kind == BodyKind.Star ? StarClearance : BodyClearance);
                bool own = t.station && t.station.site.body == b.def; if (own) clear = math.min(clear, math.length(to - b.position) * 0.96); if (pass >= clear) continue;
                nearest = along; around = b.def; double3 side = pass > 1 ? off / pass : new double3(0, 1, 0); via = b.position + side * b.radius * 1.9;
            }
            return via;
        }

        void OnDestroy() { if (decal) Destroy(decal); }
    }
}
