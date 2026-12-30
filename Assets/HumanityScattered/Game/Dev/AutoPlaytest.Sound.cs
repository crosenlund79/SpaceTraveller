using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HumanityScattered.Audio;
using HumanityScattered.Data;
using HumanityScattered.Player;
using HumanityScattered.Ships;
using HumanityScattered.Space;
using Unity.Mathematics;
using UnityEngine;

namespace HumanityScattered.Dev
{
    /// <summary>
    /// -hsSound: takes the game through every acoustic situation, checks what the audio system does and records the final
    /// mix as WAV files, so that sound can be examined without speakers. HS_PART=flight,heavy,ports,fold,landing runs only those parts.
    /// </summary>
    public sealed partial class AutoPlaytest
    {
        /// <summary>Sits on the listener and keeps what goes to the speakers.</summary>
        public sealed class MixRecorder : MonoBehaviour
        {
            readonly List<short[]> blocks = new List<short[]>(); readonly object gate = new object(); double sum; long count; float peak; long clipped;
            void OnAudioFilterRead(float[] d, int channels)
            {
                var b = new short[d.Length]; float p = 0; double s = 0; int c = 0; for (int i = 0; i < d.Length; i++) { float v = d[i], a = Mathf.Abs(v); if (a > p) p = a; if (a >= 1) c++; s += v * v; b[i] = (short)(Mathf.Clamp(v, -1, 1) * 32767); }
                lock (gate) { blocks.Add(b); sum += s; count += d.Length; clipped += c; if (p > peak) peak = p; }
            }
            /// <summary>Loudness since the last call.</summary>
            public (float rms, float peak, long clipped) Mark() { lock (gate) { var r = (count > 0 ? 10 * Mathf.Log10((float)(sum / count) + 1e-12f) : -120, 20 * Mathf.Log10(peak + 1e-6f), clipped); sum = 0; count = 0; peak = 0; clipped = 0; return r; } }
            public float Seconds { get { lock (gate) return blocks.Sum(b => (long)b.Length) / 2f / AudioSettings.outputSampleRate; } }
            public void Save(string path)
            {
                List<short[]> all; lock (gate) { all = new List<short[]>(blocks); blocks.Clear(); } int bytes = all.Sum(b => b.Length) * 2, rate = AudioSettings.outputSampleRate;
                using (var w = new BinaryWriter(File.Create(path))) { w.Write(0x46464952); w.Write(36 + bytes); w.Write(0x45564157); w.Write(0x20746d66); w.Write(16); w.Write((short)1); w.Write((short)2); w.Write(rate); w.Write(rate * 4); w.Write((short)4); w.Write((short)16); w.Write(0x61746164); w.Write(bytes); foreach (var b in all) { var raw = new byte[b.Length * 2]; System.Buffer.BlockCopy(b, 0, raw, 0, raw.Length); w.Write(raw); } }
            }
        }

        MixRecorder tape; readonly List<string> events = new List<string>(); readonly List<string> cues = new List<string>(); readonly Dictionary<string, float> loud = new Dictionary<string, float>(); readonly Dictionary<string, int> heard = new Dictionary<string, int>(); string part = ""; long clippedTotal; int mostPlaying;
        float Level(string id) => g.audioDirector.Loops.Where(l => l.Id == id).Select(l => l.Level * Acoustics.Through(l.Closed)).DefaultIfEmpty(0).Max();
        float PitchOf(string id) => g.audioDirector.Loops.Where(l => l.Id == id).Select(l => l.Pitch).DefaultIfEmpty(0).First();
        int Heard(string id) => heard.TryGetValue(id, out int n) ? n : 0;

        /// <summary>Lets a situation sound for a while and logs its loudness.</summary>
        IEnumerator Listen(string name, float seconds) { tape.Mark(); float at = tape.Seconds; yield return Wait(seconds); Note(name, at); }
        void Note(string name, float at)
        {
            var m = tape.Mark(); clippedTotal += m.clipped; loud[part + "/" + name] = m.rms; string loops = string.Join(" ", g.audioDirector.Loops.Where(l => l.Playing).Select(l => $"{l.Id}:{l.Level * Acoustics.Through(l.Closed):0.00}")); cues.Add($"{part}\t{at:0.0}\t{tape.Seconds:0.0}\t{name}\t{m.rms:0.0}\t{m.peak:0.0}\t{loops}"); mostPlaying = Mathf.Max(mostPlaying, g.audioDirector.Playing); Debug.Log($"[HS]   {part}/{name}: {m.rms:0.0} dB, peak {m.peak:0.0} dB, {g.audioDirector.Playing} playing, {g.audioDirector.place}");
        }
        void Cut() { tape.Save(Path.Combine(dir, $"mix-{part}.wav")); File.WriteAllLines(Path.Combine(dir, "cues.tsv"), cues); File.WriteAllLines(Path.Combine(dir, "events.tsv"), events); }

        IEnumerator Sound()
        {
            tape = g.GetComponentInChildren<AudioListener>(true)?.gameObject.AddComponent<MixRecorder>() ?? FindAnyObjectByType<AudioListener>().gameObject.AddComponent<MixRecorder>(); g.audioDirector.Played += id => { heard[id] = Heard(id) + 1; events.Add($"{part}\t{tape.Seconds:0.0}\t{id}"); }; string only = System.Environment.GetEnvironmentVariable("HS_PART") ?? ""; bool Want(string p) => only == "" || only.Split(',').Contains(p);
            part = "title"; yield return Listen("title", 3); g.Begin(); yield return Wait(1.5f);
            if (Want("flight")) yield return FlightSound("wayfarer");
            if (Want("heavy")) { g.save.lastDock = "kessler7"; g.ReturnToDock(); yield return Wait(1); g.DevShip("drayhorse"); g.SwitchShip("drayhorse"); yield return WaitFor(() => g.ship.def.id == "drayhorse" && g.hud.FadeLevel < 0.05f, 40); yield return Wait(1); if (!g.Seated) { g.SitDown(); yield return Wait(1.3f); } yield return Depart(); Check("Freighter leaves for its sound check", !g.Docked, g.hud.LastMessage); g.StandUp(); yield return Wait(1.3f); yield return FlightSound("drayhorse"); }
            if (Want("ports")) foreach (var id in new[] { "kessler7", "anvil", "emberline", "farlight" }) yield return PortSound(id);
            if (Want("landing")) yield return LandingSound(); if (Want("fold")) yield return FoldSound();
            if (Want("mixer")) yield return MixerSound();
            if (Want("cost"))
            {
                g.settings.vsync = false; g.ApplySettings(); if (g.Docked) { if (!g.Seated) { g.SitDown(); yield return Wait(1.3f); } yield return Depart(); } if (!g.Seated) { g.SitDown(); yield return Wait(1.3f); } yield return Throttle(1); yield return SoundCost("cockpit at full power"); yield return Throttle(0);
                g.save.lastDock = "kessler7"; g.ReturnToDock(); yield return Wait(2); if (g.Seated) { g.StandUp(); yield return Wait(1.3f); } g.ship.hatchTarget = g.ship.hatchOpen = 1; g.walker.position = Concourse.ToShip(new Vector3(0, 0, 9), g.ship.def); yield return Wait(2); yield return SoundCost("inside Kessler 7");
            }
            Check("Nothing clips", clippedTotal == 0, clippedTotal + " samples at full scale"); Check("Voices stay within the budget", mostPlaying <= 40, $"at most {mostPlaying} sounds at once"); Check("Every sound asked for exists", g.audioDirector.Missing == 0, g.audioDirector.MissingNames); Debug.Log("[HS]   Heard: " + string.Join(", ", heard.OrderBy(h => h.Key).Select(h => $"{h.Key} {h.Value}")));
        }

        // ---- the same flight in both ships ----
        IEnumerator FlightSound(string id)
        {
            var s = g.ship; var d = s.def.sound; part = id; if (!g.Seated) { g.StandUp(); yield return Wait(1); g.walker.position = s.def.wakePosition; yield return Listen("cabin", 4); g.walker.position = new Vector3(0, 0, s.def.reactorZone.y - 0.3f); yield return Listen("engineering", 4); }
            if (!g.Seated) g.SitDown(); g.rig.mode = ViewMode.Cockpit; yield return Wait(1.3f); s.Teleport(g.assets.system.OutpostPosition + new double3(6000, 9000, 30000), Quaternion.identity); yield return Listen("idle", 4); float idle = PitchOf(d.thrust);
            float t0 = Time.time, reach = 0; float at = tape.Seconds; next.throttle = 1; while (Time.time < t0 + 7) { if (reach == 0 && g.audioDirector.ship.Tone.power > 0.5f) reach = Time.time - t0; yield return null; } next.throttle = 0; Note("throttle up", at); float full = PitchOf(d.thrust); Check($"{id}: thrust follows the throttle", Level(d.thrust) > 0.3f && full > idle + 0.05f, $"half power after {reach:0.0} s, thrust {Level(d.thrust):0.00}, pitch {idle:0.00} to {full:0.00}");
            yield return Listen("full speed", 4); int puffs = Heard(d.puff); next.boost = true; yield return Listen("boost", 3); float burn = Level(d.boost); yield return WaitFor(() => s.boostCharge < 0.02f, 12); yield return Wait(0.5f); next.boost = false; Check($"{id}: boost has its own voice", burn > 0.6f && Heard(d.ignite) > 0, $"{burn:0.00}"); Check($"{id}: an empty booster is announced once", Heard("warn.caution") >= 1, Heard("warn.caution") + " times");
            next.brake = true; yield return Wait(0.5f); float retro = Level("ship.retro.loop"); yield return Listen("braking", 5); next.brake = false; Check($"{id}: braking is heard", retro > 0.2f, $"{retro:0.00}"); yield return Listen("at rest", 3);
            at = tape.Seconds; for (int i = 0; i < 4; i++) { next.roll = i % 2 == 0 ? 1 : -1; yield return Wait(0.5f); next.roll = 0; yield return Wait(0.7f); } next.move = new Vector2(1, 0); yield return Wait(1.2f); float jets = Level(d.jet); next.move = Vector2.zero; yield return Wait(1.2f); Note("manoeuvring", at); Check($"{id}: thrusters answer to turning and strafing", Heard(d.puff) > puffs && jets > 0.1f, $"{Heard(d.puff) - puffs} puffs, jets {jets:0.00}");
            at = tape.Seconds; next.fire = true; yield return Wait(1.5f); next.fire = false; yield return Wait(1); Note("cannon", at); next.view = true; yield return Wait(1.3f); at = tape.Seconds; next.throttle = 1; yield return Wait(4); next.throttle = 0; Note("exterior, full power", at); next.view = true; yield return Wait(1.2f);
            at = tape.Seconds; next.cruise = true; yield return WaitFor(() => s.cruise == CruiseState.Active, 8); bool on = s.cruise == CruiseState.Active; yield return Wait(4); float drone = Level("ship.cruise.loop"); next.cruise = true; yield return Wait(3); Note("cruise", at); Check($"{id}: cruise has spool, drone and exit", on && drone > 0.4f && Heard("ship.cruise.spool") > 0 && Heard("ship.cruise.exit") > 0, $"{drone:0.00}; {s.cruiseBlock}"); yield return Throttle(0); Cut();
        }

        // ---- a settlement: closed hatch, open hatch, hall ----
        IEnumerator PortSound(string id)
        {
            part = id; var sys = g.assets.systems.First(x => x.Site(id)); if (g.system != sys) yield return Leap(sys); g.save.lastDock = id; g.ReturnToDock(); yield return Wait(1.5f); if (g.Seated) g.StandUp(); yield return Wait(1.3f); var d = g.ship.def; var scape = g.station.site.sound; g.ship.hatchTarget = 0; yield return Wait(3); g.walker.position = new Vector3(0, 0, d.hatchPosition.z); yield return Listen("aboard, hatch closed", 4); float shut = Level(scape.bed);
            g.ship.hatchTarget = 1; yield return WaitFor(() => g.ship.hatchOpen > 0.99f, 6); yield return Listen("aboard, hatch open", 4); float open = Level(scape.bed); yield return WalkTo(d.hatchPosition.x + 1.35f, d.hatchPosition.z); float at = tape.Seconds; yield return WalkHall(0, 3, 14); yield return Wait(1); float lockLevel = Level(scape.bed); yield return WalkHall(0, 9, 10); Note("through the lock", at); yield return Listen("hall", 12); float hall = Level(scape.bed);
            Check($"{id}: the hall grows through hatch and door", shut < open && open < hall && hall > 0.9f && shut < 0.2f, $"closed {shut:0.000}, hatch open {open:0.000}, in the lock {lockLevel:0.000}, hall {hall:0.000}"); int util = System.Array.FindIndex(g.station.site.left, b => b.kind == BayKind.Utility), side = -1; if (util < 0) { util = System.Array.FindIndex(g.station.site.right, b => b.kind == BayKind.Utility); side = 1; } if (util >= 0) { yield return WalkHall(1.6f * side, Models.ConcourseKit.BayCentre(util), 14); yield return Listen("at the machine", 5); } if (scape.events.All(e => Heard(e.sound) == 0)) yield return WaitFor(() => scape.events.Any(e => Heard(e.sound) > 0), 45); Check($"{id}: single events happen", scape.events.Any(e => Heard(e.sound) > 0), string.Join(", ", scape.events.Select(e => $"{e.sound} {Heard(e.sound)}"))); Cut();
        }

        /// <summary>Sliders, pause and the voice channel, measured in the finished mix.</summary>
        IEnumerator MixerSound()
        {
            part = "mixer"; if (!g.Seated) { g.SitDown(); yield return Wait(1.3f); } if (g.Docked) yield return Depart(); var s = g.settings; var keep = JsonUtility.ToJson(s); void Back() => JsonUtility.FromJsonOverwrite(keep, s); float L(string n) => loud["mixer/" + n]; yield return Throttle(1); yield return Wait(2); yield return Listen("everything", 2);
            s.master = 0; yield return Wait(0.4f); yield return Listen("master at zero", 1.5f); Back(); s.effects = 0; yield return Wait(0.4f); yield return Listen("effects at zero", 2); Back(); s.music = s.ambience = 0; yield return Wait(0.4f); yield return Listen("effects only", 2); s.effects = 0; yield return Wait(0.4f); yield return Listen("voice only, silent", 1.5f); Back(); s.effects = s.ambience = 0; yield return Wait(0.4f); yield return Listen("music only", 2); s.music = 0; s.ambience = 1; yield return Wait(0.4f); yield return Listen("ambience only", 2); Back(); yield return Wait(0.4f);
            Check("Each slider controls its own part of the mix", L("master at zero") < -75 && L("voice only, silent") < -60 && L("effects at zero") < L("everything") - 3 && L("effects only") > -50 && L("music only") > -55 && L("ambience only") > -55, $"all {L("everything"):0}, master off {L("master at zero"):0}, effects off {L("effects at zero"):0}, only effects {L("effects only"):0}, music {L("music only"):0}, ambience {L("ambience only"):0}, nothing {L("voice only, silent"):0} dB");
            var a = g.audioDirector; Check("A line without a recording stays silent", !a.voice.Say("fold_solved") && !a.voice.Speaking, ""); int rate = 48000; var clip = AudioClip.Create("test tone", rate * 3, 1, rate, false); var d = new float[rate * 3]; for (int i = 0; i < d.Length; i++) d[i] = 0.02f * Mathf.Sin(i * 0.05f); clip.SetData(d, 0); foreach (var id in new[] { "voice.test_a", "voice.test_b", "voice.test_c" }) a.Register(new SoundDefinition { id = id, bus = Bus.Voice, standIns = new[] { clip } });
            a.voice.Say("test_a"); yield return Wait(0.3f); bool spoke = a.voice.Speaking; a.voice.Say("test_b", 0, 1); yield return Wait(0.5f); float duck = a.voice.Duck; bool queued = a.voice.Waiting == 1; yield return Wait(1); bool dropped = a.voice.Waiting == 0; a.voice.Say("test_c", 5); yield return Wait(0.2f); bool cut = Heard("voice.test_c") == 1 && a.voice.Speaking; yield return Wait(5); Check("The voice channel speaks, ducks, queues, drops and interrupts", spoke && duck > 0.95f && queued && dropped && cut && Heard("voice.test_b") == 0 && a.voice.Duck == 0, $"spoke {spoke}, duck {duck:0.00}, queued {queued}, dropped {dropped}, interrupted {cut}"); yield return Throttle(0); Cut();
        }

        /// <summary>The same view with and without sound. Single measurements jump on a small laptop, so the middle of four each counts, not the average.</summary>
        IEnumerator SoundCost(string name)
        {
            var me = System.Diagnostics.Process.GetCurrentProcess(); var costs = new[] { new List<double>(), new List<double>() }; var frames = new[] { new List<double>(), new List<double>() }; double Middle(List<double> l) { l.Sort(); return (l[l.Count / 2 - 1] + l[l.Count / 2]) / 2; } for (int k = 0; k < 8; k++) { bool off = k % 4 == 1 || k % 4 == 2; /* on, off, off, on: a steady drift of the frame time cancels out */ g.audioDirector.Off = off; yield return Wait(1.5f); me.Refresh(); double c0 = me.TotalProcessorTime.TotalMilliseconds; float r0 = Time.realtimeSinceStartup; int f0 = Time.frameCount; double lap = 0; while (Time.realtimeSinceStartup < r0 + 4) { yield return null; lap += g.laps[7]; } me.Refresh(); double wall = Time.realtimeSinceStartup - r0; int fr = Time.frameCount - f0; costs[off ? 1 : 0].Add((me.TotalProcessorTime.TotalMilliseconds - c0) / fr); frames[off ? 1 : 0].Add(wall * 1000 / fr); Debug.Log($"[HS]   sound {(off ? "off" : "on")}: {wall * 1000 / fr:0.00} ms per frame, {(me.TotalProcessorTime.TotalMilliseconds - c0) / wall / 10:0} % of one core, sound code {lap / fr:0.000} ms, {g.audioDirector.Playing} playing"); }
            var cost = costs.Select(Middle).ToArray(); var frame = frames.Select(Middle).ToArray(); g.audioDirector.Off = false; Check($"Cost of sound, {name}", frame[0] - frame[1] < 1.5, $"frame {frame[0]:0.00} ms with sound, {frame[1]:0.00} ms without; processor time per frame {cost[0]:0.0} and {cost[1]:0.0} ms");
        }

        /// <summary>From wherever the ship is to the other star.</summary>
        IEnumerator Leap(StarSystemDefinition to) { if (!g.Seated) { g.SitDown(); yield return Wait(1.3f); } if (g.Docked) yield return Depart(); if (g.FoldBlock() != null) yield return ClearOf(2500); if (g.FoldBlock() == "GRAVITY WELL") yield return Climb(); yield return Fold(to); }

        IEnumerator LandingSound()
        {
            var barnard = g.assets.systems[0]; if (g.system != barnard) yield return Leap(barnard); g.save.lastDock = "anvil"; g.ReturnToDock(); yield return Wait(2); part = "landing"; if (!g.Seated) { g.SitDown(); yield return Wait(1.3f); } float at = tape.Seconds; next.dock = true; yield return Wait(6); Note("release and lift-off", at); at = tape.Seconds; float air = 0; float end = Time.time + 70; while (g.docking.State != DockState.None && Time.time < end) { air = Mathf.Max(air, Level("land.entry")); yield return null; } Note("climb", at); Check("Lift-off is heard, with air rushing past", Heard("dock.release") > 0 && Heard("land.launch") > 0 && air > 0.15f, $"air {air:0.00}"); yield return Listen("orbit", 3); Check("Space is quiet again", Level("land.entry") < 0.02f, $"{Level("land.entry"):0.000}");
            at = tape.Seconds; next.dock = true; yield return Wait(0.3f); yield return FlyIn(); Note("descent and landing", at); yield return Wait(2.5f); yield return WaitFor(() => Heard("dock.pressure") > 0, 6); yield return Listen("landed", 6); Check("Touchdown, clamps, gangway and pressure", new[] { "land.touchdown", g.ship.def.sound.clamp, "dock.gangway.extend", "dock.pressure" }.All(x => Heard(x) > 0), ""); Cut();
        }

        IEnumerator FoldSound()
        {
            part = "fold"; if (!g.Seated) { g.SitDown(); yield return Wait(1.3f); } if (g.Docked) yield return Depart(); if (!g.Seated) { g.SitDown(); yield return Wait(1.3f); } if (g.FoldBlock() != null) yield return ClearOf(2500); var to = g.system == g.assets.systems[0] ? g.assets.systems[1] : g.assets.systems[0]; yield return Wait(1); tape.Mark(); float at = tape.Seconds;
            var before = new Dictionary<string, int>(heard); int New(string x) => Heard(x) - (before.TryGetValue(x, out int n) ? n : 0); g.StartCoroutine(Fold(to)); var was = FoldState.Idle; float limit = Time.time + 90; bool begun = false; float hush = 0; while (Time.time < limit) { var now = g.fold.State; if (now != was) { if (was != FoldState.Idle) Note(was.ToString().ToLowerInvariant(), at); else tape.Mark(); at = tape.Seconds; was = now; begun = true; } hush = Mathf.Max(hush, g.audioDirector.ship.Hush); if (begun && now == FoldState.Idle) break; yield return null; }
            yield return Listen("arrived", 7); Check("The fold is a sequence: plot, charge, silence, enter, tunnel, exit, settle", new[] { "fold.plot", "fold.charge", "fold.enter", "fold.exit", "fold.settle" }.All(x => New(x) == 1) && New("fold.strange") > 0 && hush > 0.85f, $"hush {hush:0.00}, strange {Heard("fold.strange")}"); Cut();
        }
    }
}
