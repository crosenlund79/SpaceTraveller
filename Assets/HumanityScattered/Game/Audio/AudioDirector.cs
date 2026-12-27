using System.Collections.Generic;
using HumanityScattered.Player;
using HumanityScattered.Space;
using UnityEngine;

namespace HumanityScattered.Audio
{
    /// <summary>
    /// The one place that plays sound. Other code names a sound of the <see cref="SoundBank"/> and says where it is; this
    /// class owns the audio sources, picks variations, limits repetition, follows moving objects, muffles through closed
    /// doors and drives the mixer. What ships and settlements sound like is in <see cref="ShipAudio"/> and <see cref="PlaceAudio"/>.
    /// </summary>
    public sealed class AudioDirector : MonoBehaviour
    {
        /// <summary>A continuous sound. Set its level every frame; it starts, fades and stops by itself.</summary>
        public sealed class Loop
        {
            internal AudioSource source; internal AudioLowPassFilter low; internal SoundDefinition def; internal Transform follow; internal Vector3 at; internal float level, want, pitch = 1, wantPitch = 1, closed, silent; internal bool dead;
            public float rise = 1.5f, fall = 1.2f; public string Id => def.id; public float Level => level; public float Pitch => pitch; public bool Playing => source && source.isPlaying; public float Closed => closed;
            /// <summary>closed: closed doors between the sound and the listener.</summary>
            public void Set(float volume, float pitch = 1, float closed = 0) { want = Mathf.Max(0, volume); wantPitch = pitch; this.closed = closed; }
        }

        sealed class Voice { public AudioSource source; public AudioLowPassFilter low; public SoundDefinition def; public Transform follow; public Vector3 at; public float volume, fade; public int serial; public float started; }
        /// <summary>A one-shot that is still running, for the few that may have to be cut short.</summary>
        public struct Handle { internal AudioDirector owner; internal int voice, serial; public void Stop(float seconds = 0.2f) { if (owner && serial > 0 && owner.voices[voice].serial == serial) owner.voices[voice].fade = 1 / Mathf.Max(0.01f, seconds); } }

        const int Voices = 20, SameSound = 4; // at most four of one sound at once
        readonly Dictionary<string, SoundDefinition> sounds = new Dictionary<string, SoundDefinition>(); readonly Dictionary<string, AudioClip[]> clips = new Dictionary<string, AudioClip[]>(); readonly Dictionary<string, float> last = new Dictionary<string, float>(); readonly Dictionary<string, int> lastClip = new Dictionary<string, int>(); readonly Dictionary<string, AnimationCurve> curves = new Dictionary<string, AnimationCurve>();
        readonly List<Loop> loops = new List<Loop>(); readonly List<Voice> voices = new List<Voice>(); int serial; SoundBank bank; Transform ear; readonly List<string> unknown = new List<string>();

        public ShipAudio ship { get; private set; } public PlaceAudio places { get; private set; } public CombatAudio combat { get; private set; } public VoiceChannel voice { get; private set; } public MusicDirector music { get; private set; }
        /// <summary>Sounds that were asked for and are not in the bank, or have no clip.</summary>
        public int Missing => unknown.Count; public string MissingNames => string.Join(", ", unknown);
        public int Playing { get; private set; } public int LoopsPlaying { get; private set; } public int Shots { get; private set; } public System.Action<string> Played; public IReadOnlyList<Loop> Loops => loops;
        public SoundBank Bank => bank;

        // ---- where the listener is ----
        public Place place { get; private set; } public float listenerZ { get; private set; } readonly List<(float z, float open)> doors = new List<(float, float)>(); float hatchZ, hatchOpen, hallDoor; AcousticSpace room = new AcousticSpace(0.4f, -30, 0.5f); float hullCut = 9000, outsideCut = 5000, worldCut = 5000, pauseGain = 1;
        public AcousticSpace Room => room; public float HullCut => hullCut; public float WorldCut => worldCut;

        public void Init(GameAssets a, GameObject listener)
        {
            bank = a.sounds; foreach (var s in bank.sounds) Register(s); ear = listener.transform; if (!listener.GetComponent<AudioListener>()) listener.AddComponent<AudioListener>(); AudioListener.volume = 1;
            for (int i = 0; i < Voices; i++) { var (s, low) = Source("Voice " + i); s.priority = 140; voices.Add(new Voice { source = s, low = low }); }
            voice = new VoiceChannel(this); music = new MusicDirector(this); ship = new ShipAudio(this); combat = new CombatAudio(this); places = new PlaceAudio(this);
        }

        (AudioSource, AudioLowPassFilter) Source(string n)
        {
            var g = new GameObject(n); g.transform.SetParent(transform, false); var s = g.AddComponent<AudioSource>(); s.playOnAwake = false; s.dopplerLevel = 0; s.reverbZoneMix = 0; s.rolloffMode = AudioRolloffMode.Custom; var low = g.AddComponent<AudioLowPassFilter>(); low.cutoffFrequency = Acoustics.Open; low.enabled = false; return (s, low);
        }

        void Configure(AudioSource s, SoundDefinition d)
        {
            s.outputAudioMixerGroup = (int)d.bus < bank.groups.Length ? bank.groups[(int)d.bus] : null; s.spatialBlend = d.spatial ? 1 : 0; s.spread = d.spatial ? 40 : 0; if (!d.spatial) return;
            if (!curves.TryGetValue(d.id, out var c)) curves[d.id] = c = Acoustics.FalloffCurve(d.near, d.far); s.maxDistance = d.far; s.SetCustomCurve(AudioSourceCurveType.CustomRolloff, c);
        }

        SoundDefinition Find(string id)
        {
            if (sounds.TryGetValue(id, out var d)) return d; if (!unknown.Contains(id)) { bool known = System.Array.Exists(bank.sounds, s => s.id == id); if (!known) { unknown.Add(id); Debug.LogWarning("[HS] Unknown sound " + id); } else sounds[id] = null; } return null;
        }
        /// <summary>Adds a sound, also while the game runs: the way in for speech that is made or loaded later.</summary>
        public void Register(SoundDefinition s) { var use = s.Usable; if (use.Length == 0) return; sounds[s.id] = s; clips[s.id] = use; if (!s.Generated) foreach (var c in use) c.LoadAudioData(); }

        public float Seconds(string id) { var d = Find(id); return d == null ? 0 : clips[id][0].length; }
        public bool Has(string id) => sounds.TryGetValue(id, out var d) && d != null;

        // ------------------------------------------------------------------ playing
        public Handle Play(string id, float volume = 1, float pitch = 1, float from = 0) => PlayAt(id, null, Vector3.zero, volume, pitch, 0, from);

        /// <summary>Plays a variation of a sound at a point that moves with an object (or in world space without one).</summary>
        public Handle PlayAt(string id, Transform follow, Vector3 at, float volume = 1, float pitch = 1, float closed = 0, float from = 0)
        {
            var d = Find(id); if (d == null || volume <= 0.003f) return default; float now = Time.unscaledTime; if (last.TryGetValue(id, out float t) && now - t < d.every) return default;
            if (d.spatial && ear && (Point(follow, at) - ear.position).sqrMagnitude > d.far * d.far) return default; last[id] = now;
            int clip = Pick(id, clips[id].Length), k = Free(d); var v = voices[k]; var s = v.source; s.Stop(); v.def = d; v.follow = follow; v.at = at; v.volume = volume; v.fade = 0; v.serial = ++serial; v.started = now;
            Configure(s, d); s.clip = clips[id][clip]; s.pitch = pitch * (1 + Random.Range(-d.vary, d.vary)); s.volume = Mathf.Min(1, volume * d.gain * Acoustics.Through(closed)); Muffle(v.low, closed); s.transform.position = Point(follow, at); s.time = from > 0 ? Mathf.Clamp(from, 0, Mathf.Max(0, s.clip.length - 0.05f)) : 0; s.Play(); Shots++; Played?.Invoke(id);
            return new Handle { owner = this, voice = k, serial = v.serial };
        }

        /// <summary>Ground crew at work: heard from the hold, through whatever doors are between.</summary>
        public void CargoMoved() { if (ship.Hold is Vector3 at) PlayAt("hand.cargo", ship.Hull, at, 1, 1, Mathf.Min(1.6f, ClosedTo(Place.Ship, at.z))); }

        /// <summary>Any variation but the one heard last.</summary>
        int Pick(string id, int n) { if (n < 2) return 0; int was = lastClip.TryGetValue(id, out int w) ? w : -1, i = Random.Range(0, was < 0 ? n : n - 1); if (was >= 0 && i >= was) i++; lastClip[id] = i; return i; }

        int Free(SoundDefinition d)
        {
            int oldest = 0, same = 0, sameOldest = -1, free = -1; for (int i = 0; i < voices.Count; i++) { var v = voices[i]; if (!v.source.isPlaying) { free = i; continue; } if (v.started < voices[oldest].started || !voices[oldest].source.isPlaying) oldest = i; if (v.def == d) { same++; if (sameOldest < 0 || v.started < voices[sameOldest].started) sameOldest = i; } }
            return same >= SameSound ? sameOldest : free >= 0 ? free : oldest;
        }

        static Vector3 Point(Transform follow, Vector3 at) => follow ? follow.TransformPoint(at) : at;
        static void Muffle(AudioLowPassFilter low, float closed) { bool on = closed > 0.01f; if (low.enabled != on) low.enabled = on; if (on) low.cutoffFrequency = Acoustics.Cutoff(closed); }

        /// <summary>Creates a loop that belongs to an object. It is silent until its level is set.</summary>
        public Loop AddLoop(string id, Transform follow = null, Vector3 at = default)
        {
            var d = Find(id) ?? new SoundDefinition { id = id }; var (s, low) = Source("Loop " + id); s.loop = true; s.priority = 90; s.volume = 0; Configure(s, d); if (clips.TryGetValue(id, out var c)) s.clip = c[0]; var l = new Loop { source = s, low = low, def = d, follow = follow, at = at }; loops.Add(l); return l;
        }
        public void Remove(Loop l) { if (l != null) { l.dead = true; l.want = 0; } }
        public void OnShift(Vector3 d) { foreach (var v in voices) if (!v.follow) v.at += d; }

        // ------------------------------------------------------------------ hearing
        /// <summary>Closed doors between the listener and a place.</summary>
        public float ClosedTo(Place p, float z = 0) => Acoustics.Closed(place, listenerZ, p, z, doors, hatchZ, hatchOpen, hallDoor);
        public bool Inside => place != Place.Outside;

        /// <summary>Bare metal rooms with little in them.</summary>
        static readonly AcousticSpace BoardedRoom = new AcousticSpace(0.45f, -15, 0.9f);

        void Locate(Game g)
        {
            var s = g.ship; var w = g.walker; bool walking = g.rig.mode == ViewMode.Walking; hatchZ = s.def.hatchPosition.z; hatchOpen = g.Docked && g.station.gangwayExtend >= 1 || g.boarding.Sealed ? s.hatchOpen : 0; hallDoor = w.hall?.EntryOpen ?? 0; doors.Clear(); foreach (var d in s.doors) doors.Add((d.def.z, d.open));
            place = walking ? !w.OutsideShip ? Place.Ship : w.InHall.z > (w.hall?.EntryZ ?? Models.ConcourseKit.DoorZ) ? Place.Hall : Place.Tunnel : g.rig.mode == ViewMode.Cockpit ? Place.Ship : Place.Outside; listenerZ = walking ? w.position.z : s.def.seatPosition.z;
        }

        /// <summary>For measurements: with sound off nothing plays and nothing is computed.</summary>
        public bool Off { get; set; }

        public void Tick(Game g, float dt)
        {
            if (Off) { foreach (var l in loops) l.source.Stop(); foreach (var v in voices) v.source.Stop(); return; }
            dt = Mathf.Min(dt, 0.1f); Locate(g); ship.Tick(g, dt); places.Tick(g, dt); voice.Tick(dt); music.Tick(g, dt); Mix(g, dt); Playing = LoopsPlaying = 0;
            for (int i = loops.Count - 1; i >= 0; i--)
            {
                var l = loops[i]; if (!l.source.clip) { if (l.dead) { Destroy(l.source.gameObject); loops.RemoveAt(i); } continue; } l.level = Mathf.MoveTowards(l.level, l.want, (l.want > l.level ? l.rise : l.fall) * dt); l.pitch = Mathf.Lerp(l.pitch, l.wantPitch, 1 - Mathf.Exp(-9 * dt));
                if (l.level <= 0.0005f) { l.silent += dt; if (l.source.isPlaying && l.silent > 0.5f) l.source.Stop(); if (l.dead) { Destroy(l.source.gameObject); loops.RemoveAt(i); continue; } }
                else
                {
                    l.silent = 0; if (!l.source.isPlaying) { l.source.time = Random.value * l.source.clip.length * 0.95f; l.source.Play(); } // never the same start, so two loops cannot beat together
                    if (l.def.spatial) l.source.transform.position = Point(l.follow, l.at); Muffle(l.low, l.closed); l.source.pitch = l.pitch; Playing++; LoopsPlaying++;
                }
                l.source.volume = Mathf.Min(1, l.level * l.def.gain * Acoustics.Through(l.closed));
            }
            foreach (var v in voices)
            {
                if (!v.source.isPlaying) continue; Playing++; if (v.def.spatial) v.source.transform.position = Point(v.follow, v.at); if (v.fade > 0) { v.source.volume -= v.fade * v.volume * v.def.gain * dt; if (v.source.volume <= 0.001f) v.source.Stop(); }
            }
        }

        // ------------------------------------------------------------------ mixer
        void Mix(Game g, float dt)
        {
            var s = g.settings; float k = 1 - Mathf.Exp(-6 * dt), air = places.Air; pauseGain = Mathf.MoveTowards(pauseGain, g.Paused ? 0.25f : 1, dt * 3);
            // In a vacuum the outside is only imagined: what reaches the ear comes through the hull. In an atmosphere the air carries it.
            hullCut = Mathf.Lerp(hullCut, place == Place.Outside ? Mathf.Lerp(5200, 16000, air) : 9500, k); outsideCut = Mathf.Lerp(outsideCut, place == Place.Outside ? Mathf.Lerp(5200, 16000, air) : 2200, k); worldCut = Mathf.Lerp(worldCut, place == Place.Outside ? Mathf.Lerp(4200, 16000, air) : place == Place.Ship ? 750 : place == Place.Tunnel ? 1100 : 480, k);
            var to = place == Place.Outside ? new AcousticSpace(0.3f, -60, 0.5f) : place == Place.Tunnel ? new AcousticSpace(0.75f, -13, 0.8f) : place == Place.Hall && g.boarding.Attached ? BoardedRoom : place == Place.Hall && g.station.site.sound ? g.station.site.sound.hall : ship.RoomAt(g, listenerZ); room = AcousticSpace.Lerp(room, to, 1 - Mathf.Exp(-3.5f * dt));
            if (!bank.mixer) return; float quiet = 1 - 0.55f * voice.Duck, hush = 1 - ship.Hush;
            void Set(string n, float v) => bank.mixer.SetFloat(n, v); void Volume(string n, float slider, float gain) => Set(n, Mathf.Max(-80, Acoustics.Decibels(slider) + (gain <= 0.0001f ? -80 : 20 * Mathf.Log10(gain))));
            Volume("MasterVol", s.master, 1); Volume("EffectsVol", s.effects, pauseGain * quiet); Volume("InterfaceVol", s.effects, 1); Volume("AmbienceVol", s.ambience, pauseGain * quiet * hush); Volume("VoiceVol", s.voice, 1); Volume("MusicVol", s.music, quiet * hush);
            Set("HullCut", hullCut); Set("OutsideCut", outsideCut); Set("WorldCut", worldCut);
            foreach (var n in new[] { "Inside", "Rooms" }) { Set(n + "Wet", (room.wet - (n == "Rooms" ? 5 : 0)) * 100); Set(n + "Decay", room.decay); Set(n + "Treble", Mathf.Lerp(0.25f, 1.1f, room.bright)); }
        }
    }
}
