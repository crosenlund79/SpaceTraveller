using System.Collections.Generic;
using HumanityScattered.Combat;
using HumanityScattered.Data;
using HumanityScattered.Models;
using HumanityScattered.Space;
using UnityEngine;
using Security = HumanityScattered.Combat.Security;

namespace HumanityScattered.Audio
{
    /// <summary>
    /// Settlements and weather. Every hall has a continuous bed, machines standing in its utility bays, and rare single
    /// events near and far; all of it is heard through the hatch and the airlock when those are open, and as a murmur when not.
    /// </summary>
    public sealed class PlaceAudio
    {
        sealed class Site { public Station station; public SoundscapeDefinition def; public AudioDirector.Loop bed, exterior; public readonly List<AudioDirector.Loop> machines = new List<AudioDirector.Loop>(); public float[] next; }
        readonly AudioDirector audio; readonly List<Site> sites = new List<Site>(); readonly Dictionary<string, AudioDirector.Loop> weather = new Dictionary<string, AudioDirector.Loop>(); SystemWorld world; int known; float quietUntil;
        /// <summary>0 in a vacuum, 1 at the ground of a world with air.</summary>
        public float Air { get; private set; } public string LastEvent { get; private set; } = "";

        public PlaceAudio(AudioDirector a) { audio = a; }

        // ---- inside a boarded ship: her air, her machines, and her guards, who can be heard before they are seen ----
        BoardedShip boarded; readonly List<AudioDirector.Loop> rooms = new List<AudioDirector.Loop>(), hums = new List<AudioDirector.Loop>(); float[] walls = new float[0]; float listen;
        void Aboard(Game g, float on)
        {
            var b = g.boarding != null ? g.boarding.Inside : null; if (b != boarded)
            {
                foreach (var l in rooms) audio.Remove(l); foreach (var l in hums) audio.Remove(l); rooms.Clear(); hums.Clear(); boarded = b; if (b)
                {
                    AudioDirector.Loop L(string id, Vector3 at) { var l = audio.AddLoop(id, b.transform, at); rooms.Add(l); return l; } foreach (var r in b.layout.rooms) if (r.kind == RoomKind.Engineering && !b.layout.dead) L("room.reactor.large", r.Centre + Vector3.up * 1.4f); else if (r.kind == RoomKind.Corridor || r.kind == RoomKind.Checkpoint || r.kind == RoomKind.Service) L(b.layout.dead ? "room.hold" : "room.vent", r.Centre + Vector3.up * 2);
                    walls = new float[b.rules.drones.Count]; for (int i = 0; i < walls.Length; i++) hums.Add(audio.AddLoop("room.electronics", b.Guard(i)));
                }
            }
            if (!b) return; float here = audio.place == Place.Hall && g.boarding.Attached ? on : audio.place == Place.Tunnel ? on * 0.4f : 0; foreach (var l in rooms) l.Set(here, boarded.layout.dead ? 0.7f : 0.85f); if (Time.time > listen) { listen = Time.time + 0.2f; for (int i = 0; i < walls.Length; i++) walls[i] = b.rules.Open(b.rules.drones[i].at, g.boarding.InPlace + Vector3.up * 1.5f) ? 0 : 0.7f; }
            for (int i = 0; i < hums.Count; i++) { var d = b.rules.drones[i]; hums[i].Set(d.On ? here * 1.3f : 0, b.rules.state == Security.Alarm ? 1.7f : b.rules.state == Security.Searching ? 1.5f : 1.3f, walls[i]); }
        }

        void Enter(SystemWorld w)
        {
            foreach (var s in sites) { audio.Remove(s.bed); audio.Remove(s.exterior); foreach (var m in s.machines) audio.Remove(m); } sites.Clear(); world = w; known = w.stations.Count;
            foreach (var st in w.stations)
            {
                var d = st.site.sound; if (!d) continue; var s = new Site { station = st, def = d, bed = audio.AddLoop(d.bed), exterior = audio.AddLoop(d.exterior, st.transform, new Vector3(0, 0, 0)), next = new float[d.events.Length] }; s.bed.rise = s.bed.fall = 0.8f; for (int i = 0; i < s.next.Length; i++) s.next[i] = Time.time + Random.Range(0.3f, 1f) * d.events[i].every.x + 3;
                for (int side = 0; side < 2; side++) { var bays = side == 0 ? st.site.left : st.site.right; for (int i = 0; i < bays.Length; i++) if (bays[i].kind == BayKind.Utility) s.machines.Add(audio.AddLoop(d.machine, st.hall.transform, new Vector3(side == 0 ? -4.3f : 4.3f, 1.2f, ConcourseKit.BayCentre(i)))); } sites.Add(s);
            }
        }

        public void Tick(Game g, float dt)
        {
            if (!g.world) return; Aboard(g, g.Paused ? 0 : 1); if (g.world != world || g.world.stations.Count != known) Enter(g.world); float on = g.Paused ? 0 : 1; bool outside = audio.place == Place.Outside;
            var surface = g.world.surface && g.world.surface.Near ? g.world.surface : null; bool air = surface && surface.profile.sky.density > 0.02f; Air = Mathf.MoveTowards(Air, air ? Mathf.Clamp01(1 - surface.Height / 14000) * Mathf.Clamp01(1 - surface.Height / 14000) * Mathf.Clamp01(surface.profile.sky.density * 3) : 0, dt * 0.8f);
            foreach (var s in sites)
            {
                bool here = g.Docked && s.station == g.station && s.station.gangwayExtend > 0.5f; float closed = here && !outside ? audio.ClosedTo(Place.Hall) : 9; float bed = here && !outside ? on : 0; s.bed.Set(bed, s.def.bedPitch, closed); foreach (var m in s.machines) m.Set(bed, s.def.machinePitch, closed);
                float through = outside ? 1 : audio.place == Place.Ship ? 0.7f : 0.2f; s.exterior.Set(s.station.gameObject.activeSelf && g.fold.Closed < 0.5f ? on * through * s.def.exteriorVolume * (here ? 0.45f : 1) : 0, s.def.exteriorPitch);
                if (here && !outside && !g.Paused) Events(s, closed);
            }
            string want = surface ? surface.profile.ambience ?? "" : ""; if (want != "" && !weather.ContainsKey(want)) { var l = weather[want] = audio.AddLoop(want); l.rise = l.fall = 0.6f; }
            foreach (var w in weather) w.Value.Set(w.Key == want ? on * Mathf.Clamp01(1 - surface.Height / 1800) * (outside ? 1 : audio.place == Place.Hall ? 0.35f : 0.6f) : 0);
        }

        void Events(Site s, float closed)
        {
            float now = Time.time; for (int i = 0; i < s.next.Length; i++)
            {
                if (now < s.next[i]) continue; var e = s.def.events[i]; if (now < quietUntil) { s.next[i] = quietUntil + Random.Range(0.5f, 3f); continue; } s.next[i] = now + Random.Range(e.every.x, e.every.y); if (closed > 2.6f) continue; // nobody would hear it
                quietUntil = now + 2.5f; Transform hall = s.station.hall.transform; float length = s.station.hall.Length; Vector3 at; float wall;
                if (e.distant) { float side = Random.value < 0.5f ? -1 : 1; at = new Vector3(side * Random.Range(10f, 22f), Random.Range(-6f, 5f), Random.Range(4f, length + 14)); wall = 0.45f; } else { at = new Vector3(Random.Range(-4.5f, 4.5f), Random.Range(0.4f, 3.6f), Random.Range(ConcourseKit.HallStart + 1, length - 1)); wall = 0; }
                audio.PlayAt(e.sound, hall, at, e.volume * Random.Range(0.6f, 1), 1, closed + wall); LastEvent = e.sound;
            }
        }

        public void HallDoor(Station s, bool open) => audio.PlayAt(open ? "door.port.open" : "door.port.close", s.hall.transform, new Vector3(0, 1.1f, ConcourseKit.DoorZ));
        /// <summary>A round or a beam hits rock far or near.</summary>
        public void RockHit(Vector3 world, float size) => audio.PlayAt("impact.rock", null, world, Mathf.Clamp01(size));
    }
}
