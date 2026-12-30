using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using HumanityScattered.Combat;
using HumanityScattered.Models;
using HumanityScattered.Player;
using HumanityScattered.Ships;
using HumanityScattered.Space;
using Unity.Mathematics;
using UnityEngine;

namespace HumanityScattered.Dev
{
    /// <summary>
    /// Runs the real player without a person: -hsPlay (end-to-end playtest through the same input path as the keyboard),
    /// -hsPorts (the M002 trade route), -hsWork (mining, salvage, freight, equipment and ships), -hsTour and -hsViews (screenshots), -hsSound (sound checks and recordings of the mix) and -hsBench (frame times). Each takes an output folder and exits with 0 only on success.
    /// </summary>
    public sealed partial class AutoPlaytest : MonoBehaviour
    {
        Game g; string mode, dir; bool failFast, over; float limit, checkedAt; GameInput next; static List<string> checks = new List<string>(); static int failed, stage; bool reloading; readonly StringBuilder errors = new StringBuilder(); int errorCount; float maxSpeedSeen;

        public void Init(Game game, string[] args)
        {
            g = game; for (int i = 0; i < args.Length; i++) if (args[i] == "-hsPlay" || args[i] == "-hsPorts" || args[i] == "-hsWork" || args[i] == "-hsTour" || args[i] == "-hsViews" || args[i] == "-hsBench" || args[i] == "-hsSound" || args[i] == "-hsCombat" || args[i] == "-hsWarship" || args[i] == "-hsStealth" || args[i] == "-hsEvil" || args[i] == "-hsWorlds" || args[i] == "-hsSaves") { mode = args[i]; dir = i + 1 < args.Length ? args[i + 1] : "."; }
            if (mode == null) return; Directory.CreateDirectory(dir); g.automationFolder = Path.GetFullPath(dir); Application.runInBackground = true; g.settings = mode == "-hsPlay" || mode == "-hsPorts" || mode == "-hsWork" || mode == "-hsCombat" || mode == "-hsWarship" || mode == "-hsStealth" || mode == "-hsEvil" || mode == "-hsWorlds" || mode == "-hsSaves" ? GameSettings.ForThisMachine() : new GameSettings(); g.settings.vsync = false; Accelerate(args); if (args.Contains("-hsMedium")) g.settings.SetPreset(Quality.Medium); g.automation = Next; Application.logMessageReceived += OnLog; if (stage == 0) foreach (var f in new[] { "playtest-save.json", "playtest-save.json.bak" }) { var old = Path.Combine(dir, f); if (File.Exists(old)) File.Delete(old); } if (mode == "-hsSaves") PlaceOldSave(); StartCoroutine(Run()); StartCoroutine(Watch());
        }

        /// <summary>-hsFast [times]: simulated time, see <see cref="GameClock"/>. Sound and frame times cannot be judged that way, so those runs refuse it.</summary>
        void Accelerate(string[] args)
        {
            float Arg(string n, float otherwise) { int i = System.Array.IndexOf(args, n); return i >= 0 && i + 1 < args.Length && float.TryParse(args[i + 1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float v) ? v : otherwise; } failFast = args.Contains("-hsFailFast"); limit = Arg("-hsLimit", 0); UnityEngine.Random.InitState(20260101);
            if (!args.Contains("-hsFast")) return; if (mode == "-hsSound" || mode == "-hsBench" || mode == "-hsTour" || mode == "-hsViews") { Debug.Log($"[HS] {mode} always runs in real time"); return; } g.settings.SetPreset(Quality.Low); g.settings.vsync = false; GameClock.Simulate(Arg("-hsStep", 33.333f) / 1000, Arg("-hsFast", 0), 10);
        }
        /// <summary>Ends a run that takes too long, and says where it was. The program that started it would only see that nothing came.</summary>
        IEnumerator Watch() { while (!ended && !reloading) { if (limit > 0 && Time.realtimeSinceStartup > limit) { Check("Finishes within its time", false, $"stopped after {Time.realtimeSinceStartup:0} s"); if (!ended) Finish(); } yield return null; } }

        /// <summary>Everything one wants to know about a failure without playing it again.</summary>
        void Diagnose(string name)
        {
            try
            {
                var s = g.ship; var b = new StringBuilder(); b.Append($"[HS] DIAG {GameClock.Now:0.0} s, {(GameClock.Simulated ? "simulated" : "real")}: "); if (s) b.Append($"{s.def.id} at {s.WorldPosition.x:0},{s.WorldPosition.y:0},{s.WorldPosition.z:0}, {s.Speed:0} m/s, throttle {s.throttle:0.00}, cruise {s.cruise} [{s.cruiseBlock}], silent {s.quiet}, controls locked {s.controlsLocked}, hull {g.fighter.Body.HullShare * 100:0}%, shield {g.fighter.Body.ShieldShare * 100:0}%; ");
                b.Append($"seated {g.Seated}, on foot at {g.walker.position}, docking {g.docking.State}, boarding {g.boarding.Progress}{(g.boarding.Rules != null ? $", security {g.boarding.Rules.state} {g.boarding.Rules.level * 100:0}%, in the rooms at {g.boarding.InPlace}" : "")}; prompt '{g.Prompt}', last message '{g.hud.LastMessage}', signature {g.hiding.now.Total:0.0}; clock {g.save.clock:0.00} h, {g.save.credits} credits, {g.save.CargoUnits} units");
                if (g.Tracked != null) b.Append($"; contract {g.Tracked.id} {g.Tracked.kind} {g.Tracked.state} step {g.Tracked.step}: {g.Step(g.Tracked).text}"); foreach (var v in g.traffic.all.Where(v => math.distance(v.position, s.WorldPosition) < 30000).OrderBy(v => math.distance(v.position, s.WorldPosition)).Take(6)) b.Append($"\n[HS] DIAG   {v.name} ({v.def.id}, {v.side}) at {math.distance(v.position, s.WorldPosition):0} m, {v.phase}, after {(v.foe == g.fighter ? "the player" : v.foe == null ? "nobody" : "another ship")}, watch {v.watch.state} {v.watch.level * 100:0}%, hull {v.body.HullShare * 100:0}%");
                Debug.Log(b.ToString()); string file = Path.Combine(dir, $"fail-{failed}"); File.WriteAllText(file + ".json", JsonUtility.ToJson(g.save, true)); if (failed <= 5) StartCoroutine(Picture(file + ".png")); Debug.Log($"[HS] DIAG   saved game and picture: {Path.GetFileName(file)}.json/.png, for: {name}");
            }
            catch (System.Exception e) { Debug.Log("[HS] DIAG not complete: " + e.Message); }
        }
        IEnumerator Picture(string file) { int was = UnityEngine.Rendering.OnDemandRendering.renderFrameInterval; UnityEngine.Rendering.OnDemandRendering.renderFrameInterval = 1; yield return null; yield return new WaitForEndOfFrame(); ScreenCapture.CaptureScreenshot(file, GameClock.Simulated ? 2 : 1); yield return null; UnityEngine.Rendering.OnDemandRendering.renderFrameInterval = was; }

        void OnLog(string m, string stack, LogType t) { if (t == LogType.Log || t == LogType.Warning) return; errorCount++; if (errorCount < 20) errors.AppendLine(m + "\n" + stack); if (t == LogType.Exception && !reloading && !ended && (stack ?? "").Contains("AutoPlaytest+")) { Check("The playtest script itself keeps running", false, m); Finish(); } } bool ended;
        GameInput Next() { var i = next; next.interact = next.view = next.map = next.target = next.cruise = next.dock = next.lights = next.help = next.bench = next.tune = next.pause = next.any = next.fold = next.lab = next.yes = next.newGame = next.scan = next.journal = next.track = next.dev = next.ship = next.system = next.quiet = next.wheel = false; next.tool = next.pick = next.page = 0; next.look = Vector2.zero; return i; }

        IEnumerator Run()
        {
            float t0 = Time.realtimeSinceStartup; while (!g.Ready) { if (Time.realtimeSinceStartup - t0 > 60 || errorCount > 0) { Check("Loads within 60 s", false, ""); Finish(); yield break; } yield return null; }
            Check("Loads", true, $"{g.LoadSeconds:0.0} s"); g.traffic.Raids = false; /* only the combat run wants uninvited guests */ yield return Wait(1.5f); yield return mode == "-hsCombat" ? Combat() : mode == "-hsWarship" ? Warships() : mode == "-hsSaves" ? Saves() : mode == "-hsStealth" ? Stealth() : mode == "-hsEvil" ? Evil() : mode == "-hsWorlds" ? Worlds() : mode == "-hsPlay" ? Play() : mode == "-hsPorts" ? Ports() : mode == "-hsWork" ? WorkRoute() : mode == "-hsTour" ? Tour() : mode == "-hsViews" ? Views() : mode == "-hsSound" ? Sound() : Bench(); if (!reloading) Finish();
        }

        void Check(string name, bool ok, string detail) { if (over) return; detail = $"{detail} [{GameClock.Now - checkedAt:0} s]"; checkedAt = GameClock.Now; checks.Add($"    {{ \"check\": \"{name}\", \"pass\": {(ok ? "true" : "false")}, \"detail\": \"{detail.Replace("\\", "/").Replace("\"", "'").Replace("\n", " ")}\" }}"); if (!ok) failed++; Debug.Log($"[HS] {(ok ? "PASS" : "FAIL")} {name}: {detail}"); if (!ok) { Diagnose(name); if (failFast && !ended) { Debug.Log("[HS] Stopped at the first failure"); Finish(); } } }

        void Finish()
        { if (over) return; ended = true; Check("No errors logged", errorCount == 0, errorCount + " errors " + errors); over = true; Debug.Log($"[HS] Played {GameClock.Now:0} s in {Time.realtimeSinceStartup:0} s{(GameClock.Simulated ? $", simulated in steps of {GameClock.Step * 1000:0.0} ms" : ", real time")}"); File.WriteAllText(Path.Combine(dir, mode.Substring(3).ToLowerInvariant() + "-results.json"), $"{{\n  \"mode\": \"{mode}\", \"gpu\": \"{SystemInfo.graphicsDeviceName}\", \"cpu\": \"{SystemInfo.processorType.Trim()}\", \"resolution\": \"{Screen.width}x{Screen.height}\", \"time\": \"{(GameClock.Simulated ? "simulated" : "real")}\", \"version\": \"{Application.version}\",\n  \"failed\": {failed},\n  \"checks\": [\n{string.Join(",\n", checks)}\n  ]\n}}\n"); Application.Quit(failed == 0 ? 0 : 1);
        }

        /// <summary>Waits until the ship has flown for so long. The game never simulates more than 50 ms in a frame, so after a hitch the clock is ahead of the ship.</summary>
        IEnumerator Fly(float s) { while (s > 0) { yield return null; s -= Mathf.Min(Time.deltaTime, 0.05f); } }
        IEnumerator Wait(float s) { float t = Time.time + s; while (Time.time < t) yield return null; }
        IEnumerator WaitFor(System.Func<bool> c, float timeout) { float t = GameClock.Now + timeout; while (!c() && GameClock.Now < t) yield return null; }
        IEnumerator Shot(string n) { if (GameClock.Simulated) { yield return null; yield return null; yield return null; yield break; } /* pictures belong to runs somebody looks at */ yield return new WaitForEndOfFrame(); ScreenCapture.CaptureScreenshot(Path.Combine(dir, n + ".png")); yield return null; yield return null; }

        // ------------------------------------------------------------------ steering helpers: everything goes through GameInput
        IEnumerator WalkTo(float x, float z, float timeout = 8)
        {
            float end = Time.time + timeout;
            while (Time.time < end)
            {
                Vector3 d = new Vector3(x - g.walker.position.x, 0, z - g.walker.position.z); if (d.magnitude < 0.12f) break;
                float turn = Mathf.DeltaAngle(g.walker.yaw, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg); next.look = new Vector2(Mathf.Clamp(turn, -6, 6) / 2.1f, 0); next.move = Mathf.Abs(turn) < 25 ? new Vector2(0, Mathf.Clamp(d.magnitude * 3, 0.25f, 1)) : Vector2.zero; yield return null;
            }
            next.move = Vector2.zero; yield return null;
        }

        IEnumerator LookAt(Vector3 p)
        {
            for (int i = 0; i < 90; i++) { Vector3 d = p - g.walker.EyePosition; float yaw = Mathf.DeltaAngle(g.walker.yaw, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg), pitch = -Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg - g.walker.pitch; if (Mathf.Abs(yaw) + Mathf.Abs(pitch) < 1) break; next.look = new Vector2(Mathf.Clamp(yaw, -6, 6), -Mathf.Clamp(pitch, -6, 6)) / 2.1f; yield return null; }
            yield return null;
        }

        /// <summary>Moves the mouse so the virtual stick turns the ship towards a direction. Returns the remaining angle.</summary>
        float Aim(Vector3 worldDir)
        {
            Vector3 l = Quaternion.Inverse(g.ship.transform.rotation) * worldDir.normalized, w = g.ship.state.angularVelocity; float yaw = Mathf.Atan2(l.x, l.z) * Mathf.Rad2Deg, pitch = Mathf.Atan2(l.y, new Vector2(l.x, l.z).magnitude) * Mathf.Rad2Deg;
            Vector2 want = Vector2.ClampMagnitude(new Vector2(yaw / 22 - w.y * 0.25f, pitch / 22 + w.x * 0.25f), 1); next.look = (want - g.stick) / 0.055f; return Vector3.Angle(Vector3.forward, l);
        }

        IEnumerator TurnTo(System.Func<Vector3> dir, float tolerance, float timeout) { float end = Time.time + timeout; while (Time.time < end && Aim(dir()) > tolerance) yield return null; }
        IEnumerator Throttle(float want) { float end = Time.time + 4; while (Mathf.Abs(g.ship.throttle - want) > 0.03f && Time.time < end) { next.throttle = Mathf.Sign(want - g.ship.throttle); next.move = Vector2.zero; yield return null; } next.throttle = 0; }

        // ------------------------------------------------------------------ the playtest
        IEnumerator Play()
        {
            var s = g.ship; yield return Shot("play-01-title"); next.any = true; yield return Wait(1.5f); Check("Starts on foot in the cabin", g.Started && !g.Seated && g.rig.mode == ViewMode.Walking && s.WorldPosition.x > 0, $"at {g.walker.position}"); Vector3 wake = g.walker.position; yield return Shot("play-02-wake");
            // Walk the whole ship: cabin, hold, engineering, and back to the seat.
            yield return WalkTo(0, 0.2f); yield return WalkTo(0, -2.2f); bool hold = g.walker.position.z < -2; yield return WalkTo(0, -3.7f); yield return WalkTo(0, -5.1f); Check("Interior is connected: cabin, hold, engineering", hold && g.walker.position.z < -4.9f, $"reached z {g.walker.position.z:0.00}"); yield return Shot("play-03-engineering"); yield return WalkTo(0, -3.5f); yield return WalkTo(0, 0.2f); yield return WalkTo(0, 3.0f); yield return WalkTo(0, 4.25f); yield return LookAt(s.def.seatPosition + Vector3.up * 0.85f); yield return null;
            Check("Seat offers interaction", g.Prompt != null && g.Prompt.Contains("pilot seat"), $"{g.Prompt} at {g.walker.position}"); next.interact = true; yield return Wait(1.3f); Check("Pilot sits down", g.Seated && g.rig.mode == ViewMode.Cockpit, g.rig.mode.ToString()); yield return Shot("play-04-seated");

            // Flight
            double3 p0 = s.WorldPosition; var outpost = g.world.TargetOf(g.world.stations[0]); Vector3 past = Quaternion.AngleAxis(24, Vector3.up) * g.DirectionTo(outpost); yield return TurnTo(() => past, 2, 8); /* past the port, not into it: what follows needs free space on all sides */ yield return Throttle(1); float early = s.Speed; yield return Fly(4); float cruiseSpeed = s.Speed; Check("Throttle accelerates with weight", cruiseSpeed > 110 && early < cruiseSpeed - 5, $"{early:0} then {cruiseSpeed:0} m/s");
            next.boost = true; yield return Fly(1.6f); float boost = s.Speed; yield return Shot("play-05-boost"); next.boost = false; Check("Boost", boost > cruiseSpeed + 40, $"{boost:0} m/s"); next.brake = true; yield return Fly(6.5f); next.brake = false; Check("Brake stops the ship", s.Speed < 1.5f && Mathf.Abs(s.throttle) < 0.01f, $"{s.Speed:0.00} m/s");
            // Strafe and roll are measured one after the other: while rolling, the ship's own axes turn under its velocity.
            next.move = new Vector2(1, 0); next.vertical = 1; yield return Fly(1.2f); var lv = Quaternion.Inverse(s.transform.rotation) * s.Velocity; next.move = Vector2.zero; next.vertical = 0; Check("Lateral and vertical control", lv.x > 5 && lv.y > 5, $"local velocity {lv}"); yield return Fly(2.5f); Check("Drift is cancelled", s.Speed < 1.5f, $"{s.Speed:0.00} m/s");
            next.roll = 1; yield return Fly(0.8f); float rollRate = s.state.angularVelocity.z; next.roll = 0; yield return Fly(1); Check("Roll control", rollRate < -0.5f && Mathf.Abs(s.state.angularVelocity.z) < 0.05f, $"{rollRate:0.00} rad/s, then {s.state.angularVelocity.z:0.00}");
            next.view = true; yield return Wait(1.4f); Check("Exterior view", g.rig.mode == ViewMode.Chase, ""); yield return Shot("play-06-chase"); next.interact = true; yield return Wait(1.3f); bool stood = !g.Seated; next.interact = false; yield return LookAt(s.def.seatPosition + Vector3.up * 0.85f); Check("Pilot can return to the interior", stood && !g.walker.Blocked(g.walker.position), $"{g.walker.position}"); yield return null; next.interact = true; yield return Wait(1.2f); Check("And sit down again", g.Seated, $"{g.Prompt}");

            // Turret: aim, fire, detach, attach, swap
            var rock = g.station.Point(new Vector3(-10, -86, 10)); yield return TurnTo(() => rock - s.transform.position, 1.2f, 8); int hits = g.fx.Impacts; next.fire = true; yield return Wait(3); yield return Shot("play-07-firing"); next.fire = false; yield return Wait(1.5f); Check("Turret fires and rounds land", g.fx.Impacts > hits, $"{g.fx.Impacts - hits} impacts");
            g.DevEnable(); next.bench = true; yield return Wait(0.6f); float full = s.hardware.Mass(s.def.hullMass); g.menus.SweepTest = true; float yaw0 = s.turret.YawAngle, turned = 0, until = Time.time + 3; while (Time.time < until) { yield return null; turned += Mathf.Abs(Mathf.DeltaAngle(yaw0, s.turret.YawAngle)); yaw0 = s.turret.YawAngle; } Check("Turret rotates on the bench", turned > 90, $"turned {turned:0} deg in 3 s"); yield return Shot("play-08-bench"); g.menus.SweepTest = false; g.menus.Detach(); yield return Wait(0.5f); Check("Turret detaches", s.turret == null && s.hardware.Mass(s.def.hullMass) < full - 100, $"mass {full:0} to {s.hardware.Mass(s.def.hullMass):0} kg"); yield return Shot("play-09-detached");
            g.menus.Attach(g.assets.modules.First(m => m.role == Data.ModuleRole.Turret)); yield return Wait(0.3f); Check("Turret attaches at its mount", s.turret != null && Vector3.Distance(s.turret.module.root.transform.position, s.transform.TransformPoint(s.def.mounts.First(m => m.type == Data.MountType.Weapon).position)) < 0.001f, ""); g.menus.Swap(g.assets.components.First(c => c.weapon == Data.WeaponKind.Beam)); yield return Wait(0.3f); Check("Weapon component swaps", s.turret.Weapon.weapon == Data.WeaponKind.Beam, s.turret.Weapon.displayName); next.bench = true; yield return Wait(0.5f);
            yield return TurnTo(() => rock - s.transform.position, 1.2f, 6); hits = g.fx.Impacts; next.fire = true; yield return Wait(1.2f); yield return Shot("play-10-beam"); next.fire = false; Check("Mining beam works", g.fx.Impacts > hits, $"{g.fx.Impacts - hits} contacts at {Vector3.Distance(rock, s.transform.position):0} m");

            // Docking
            g.SetTarget(outpost); next.dock = true; yield return Wait(0.3f); Check("Docking request accepted", g.docking.State == DockState.Guided, g.hud.LastMessage); float end = Time.time + 90; bool shot = false;
            while (Time.time < end && g.docking.State == DockState.Guided) { Vector3 to = g.station.HoldPose.position - s.transform.position; float a = Aim(to); float want = a > 20 ? 0 : Mathf.Clamp(to.magnitude / 260, 0.12f, 1); next.throttle = Mathf.Abs(s.throttle - want) < 0.03f ? 0 : Mathf.Sign(want - s.throttle); if (!shot && to.magnitude < 330) { shot = true; yield return Shot("play-11-approach"); } yield return null; }
            next.throttle = 0; Check("Flown approach is captured", g.docking.State == DockState.Landing, g.docking.State.ToString()); yield return Wait(6); yield return Shot("play-12-landing"); yield return WaitFor(() => g.docking.State == DockState.Docked, 50); Vector3 rest = g.station.transform.InverseTransformPoint(s.transform.position); Check("Docks on the pad", g.docking.State == DockState.Docked && Vector3.Distance(rest, StationModels.PadCenter + Vector3.up * s.def.landedHeight) < 0.02f, $"rests at {rest}"); yield return WaitFor(() => g.station.gangwayExtend >= 1, 8); yield return Shot("play-13-docked");
            next.interact = true; yield return Wait(1.3f); yield return WalkTo(0, 3.0f); yield return WalkTo(-0.6f, 0.55f); yield return LookAt(new Vector3(-1.75f, 1.15f, 0.55f)); yield return null; next.interact = true; float hatchStart = Time.time; int frame0 = Time.frameCount; yield return WaitFor(() => s.hatchOpen > 0.99f, 5); Check("Hatch opens when docked", s.hatchOpen > 0.99f, $"{s.hatchOpen:0.00} after {Time.time - hatchStart:0.0} s at {(Time.frameCount - frame0) / Mathf.Max(Time.time - hatchStart, 0.01f):0} fps, prompt {g.Prompt}"); yield return Wait(0.2f); yield return Shot("play-14-hatch"); yield return WalkTo(-5.5f, 0.55f); Check("Gangway can be walked", g.walker.position.x < -5.2f, $"{g.walker.position}"); yield return Shot("play-15-gangway"); yield return WalkTo(-0.6f, 0.55f); yield return WalkTo(0, 3.0f); yield return WalkTo(0, 4.25f); yield return LookAt(s.def.seatPosition + Vector3.up * 0.85f); yield return null; next.interact = true; yield return Wait(1.3f); Check("Back in the seat", g.Seated, $"{g.walker.position} {g.Prompt}");
            next.dock = true; yield return WaitFor(() => g.docking.State == DockState.None, 40); Check("Undocks and returns control", g.docking.State == DockState.None && !s.controlsLocked, $"{g.docking.ToHold:0} m from the hold point");

            // Cruise to a planet and back: long travel, then precision
            var planet = g.targets.First(t => t.name.EndsWith(" e")); yield return Travel(planet); double alt = g.DistanceTo(planet); Check("Cruise reaches a planet", alt < planet.radius * 1.7 && s.cruise == CruiseState.Off, $"{alt / 1000:0} km from {planet.name}, peak {maxSpeedSeen / 1000:0.0} km/s"); yield return Wait(1); yield return Shot("play-16-planet");
            yield return Throttle(0); yield return TurnTo(() => g.DirectionTo(outpost), 4, 12); yield return Travel(outpost); Check("Cruise returns to the outpost", g.DistanceTo(outpost) < 9000, $"{g.DistanceTo(outpost):0} m out"); yield return Shot("play-17-return");
            next.brake = true; yield return Throttle(0); yield return WaitFor(() => s.Speed < 0.02f && math.length(s.state.angularVelocity) < 0.002f, 16); float residual = s.Speed, turning = math.length(s.state.angularVelocity); next.brake = false;
            // Seen from 2.5 km, a leftover turn or drift looks like jitter: say which it was, and never call a moving ship at rest.
            float worst = 0; string how = ""; Vector3 last = s.transform.InverseTransformPoint(g.station.transform.position), lastAt = g.station.transform.position - s.transform.position; Quaternion lastTurn = s.transform.rotation; for (int i = 0; i < 90; i++) { yield return null; Vector3 q = s.transform.InverseTransformPoint(g.station.transform.position), at = g.station.transform.position - s.transform.position; float step = (q - last).magnitude; if (step > worst) { worst = step; how = $"{(at - lastAt).magnitude * 1000:0.000} mm of it travel, {Quaternion.Angle(lastTurn, s.transform.rotation):0.00000} deg turn, frame {i}, {Time.deltaTime * 1000:0} ms"; } last = q; lastAt = at; lastTurn = s.transform.rotation; }
            Check("Ship comes to rest", residual < 0.02f && turning < 0.002f, $"{residual:0.0000} m/s, turning {turning:0.00000}, throttle {s.throttle:0.000}, key {next.throttle:0}"); Check("No jitter at rest after long travel", worst < 0.02f, $"largest frame-to-frame step {worst * 1000:0.000} mm at {g.DistanceTo(outpost):0} m: {how}"); Check("Origin follows the ship", s.transform.position.magnitude < 1100, $"{s.transform.position.magnitude:0} m from origin");
            next.map = true; yield return Wait(0.5f); Check("System map opens", g.menus.MapOpen, ""); yield return Shot("play-18-map"); next.map = true; yield return Wait(0.3f); g.SetPaused(true); yield return new WaitForSecondsRealtime(0.4f); yield return Shot("play-19-pause"); Check("Pause", Time.timeScale == 0, ""); g.SetPaused(false); yield return Wait(0.3f); Check("Every sound clip exists", g.audioDirector.Missing == 0, g.audioDirector.Missing + " missing");
        }

        /// <summary>The way to the target as the display shows it: straight, or past a planet that is in between.</summary>
        Vector3 Course(NavTarget t) => g.target != t ? g.DirectionTo(t) : (Vector3)(float3)math.normalize(g.Route(out _) - g.ship.WorldPosition);

        IEnumerator Travel(NavTarget t)
        {
            var s = g.ship; maxSpeedSeen = 0; g.SetTarget(t); float end = Time.time + 170, began = Time.time, report = 0; double from = g.DistanceTo(t); float caught = 0; int tries = 0; // up, then down, right and left around whatever is in the way
            while (Time.time < end)
            {
                double d = g.DistanceTo(t); if (s.cruise == CruiseState.Off && (t.body != null ? d < t.radius * 1.7 : d < 9000)) { Debug.Log($"[HS] Travel: {from / 1000:0} km to {t.name} in {Time.time - began:0} s"); next.throttle = next.vertical = 0; next.move = Vector2.zero; yield break; }
                float a = Aim(Course(t)); if (Time.time > report) { report = Time.time + 10; Debug.Log($"[HS]   {d / 1000:0} km left, {s.Speed:0} m/s of {s.cruiseLimit:0}, {s.cruise}, {a:0.0} deg off, {s.cruiseBlock} {g.hud.LastMessage}"); } next.throttle = s.throttle < 0.97f ? 1 : 0; maxSpeedSeen = Mathf.Max(maxSpeedSeen, s.Speed); if (s.cruise == CruiseState.Off && a < 3 && s.cruiseBlock == null && Time.frameCount % 60 == 0) next.cruise = true; bool round = s.cruise == CruiseState.Off && a < 10; next.vertical = !round ? 0 : tries % 4 == 0 ? 1 : tries % 4 == 1 ? -1 : 0; next.move = !round || tries % 4 < 2 ? Vector2.zero : new Vector2(tries % 4 == 2 ? 1 : -1, 0);
                caught = round && s.Speed < 3 ? caught + Time.deltaTime : 0; if (caught > 4) { double pause = Time.time; yield return BackOff(); end += (float)(Time.time - pause); caught = 0; tries++; }
                yield return null;
            }
            next.throttle = next.vertical = 0; next.move = Vector2.zero; // a key left down would spoil everything that follows
        }

        /// <summary>Pressed against something: reverse until clear of it, as a person would. Failing to is a trap in the game.</summary>
        IEnumerator BackOff()
        {
            var s = g.ship; var from = s.WorldPosition; next.vertical = 0; next.move = Vector2.zero; float end = Time.time + 15; double gone = 0; while (Time.time < end && gone < 60) { next.throttle = -1; gone = math.distance(s.WorldPosition, from); yield return null; }
            next.throttle = 0; Check("Backs away from what it was caught on", gone >= 60, $"{gone:0} m, {s.cruiseBlock}"); yield return Throttle(0);
        }

        // ------------------------------------------------------------------ screenshots
        IEnumerator Tour()
        {
            var s = g.ship; var st = g.station; yield return Shot("00-title"); g.Begin(); yield return Wait(1.6f); Vector3 startP = s.transform.position; Quaternion startR = s.transform.rotation;
            IEnumerator Inside(string n, Vector3 p, float yaw, float pitch) { g.walker.position = p; g.walker.yaw = yaw; g.walker.pitch = pitch; for (int i = 0; i < 50; i++) yield return null; yield return Shot(n); }
            yield return Inside("01-wake", s.def.wakePosition, s.def.wakeYaw, 4); yield return Inside("02-cabin-aft", new Vector3(0, 0, 3.0f), 180, 8); yield return Inside("03-cabin-galley", new Vector3(0.4f, 0, 0.6f), -25, 10); yield return Inside("04-hold", new Vector3(0, 0, -0.75f), 180, 10); yield return Inside("05-engineering", new Vector3(-0.2f, 0, -4.45f), 165, 12); yield return Inside("06-cockpit-standing", new Vector3(0, 0, 4.2f), 0, 10); g.SitDown(); yield return Wait(1.4f); yield return Shot("07-cockpit"); g.rig.freeLook = new Vector2(38, 24); g.rig.placed = () => (s.transform.TransformPoint(s.def.pilotEye), s.transform.rotation * Quaternion.Euler(26, 12, 0), 50); yield return Wait(0.5f); yield return Shot("08-displays"); g.rig.placed = null;
            g.rig.mode = ViewMode.Chase; g.rig.SnapChase(); yield return Wait(0.6f); yield return Shot("09-chase");
            IEnumerator Free(string n, System.Func<Vector3> p, System.Func<Vector3> at, float fov) { g.hud.Visible = false; g.rig.placed = () => (p(), Quaternion.LookRotation(at() - p()), fov); yield return Wait(0.7f); yield return Shot(n); g.rig.placed = null; g.hud.Visible = true; yield return null; yield return null; }
            yield return Free("10-ship-front", () => s.transform.TransformPoint(new Vector3(-9, 4, 13)), () => s.transform.TransformPoint(new Vector3(0, 0.6f, 0)), 42); yield return Free("11-ship-rear", () => s.transform.TransformPoint(new Vector3(11, 5, -14)), () => s.transform.TransformPoint(new Vector3(0, 0.6f, 0)), 42); yield return Free("12-ship-side", () => s.transform.TransformPoint(new Vector3(-13, 1.5f, 1)), () => s.transform.TransformPoint(new Vector3(0, 0.6f, 0.5f)), 45);
            yield return Free("13-outpost", () => st.Point(new Vector3(-150, 45, 190)), () => st.Point(new Vector3(0, -20, 10)), 45); yield return Free("14-outpost-far-side", () => st.Point(new Vector3(140, 20, -120)), () => st.Point(new Vector3(0, -15, 0)), 50); yield return Free("15-outpost-close", () => st.Point(new Vector3(30, 4, 95)), () => st.Point(new Vector3(-4, -2, 20)), 55); yield return Free("16-rigs", () => st.Point(new Vector3(60, -25, 40)), () => st.Point(new Vector3(0, -48, 0)), 50);
            var hold = st.HoldPose; s.transform.SetPositionAndRotation(hold.position, hold.rotation); g.rig.mode = ViewMode.Cockpit; next.dock = true; yield return Wait(0.4f); yield return Shot("17-approach"); yield return WaitFor(() => g.docking.State == DockState.Docked, 60); yield return Wait(4); yield return Free("18-docked", () => st.Point(StationModels.PadCenter + new Vector3(-6.5f, 4.2f, 14.5f)), () => st.Point(StationModels.PadCenter + new Vector3(1, 1.5f, -1)), 58); yield return Shot("19-docked-cockpit");
            next.dock = true; yield return WaitFor(() => g.docking.State == DockState.None, 40);
            foreach (var t in g.targets.Where(t => t.body != null).ToArray())
            {
                bool star = t.body.kind == Data.BodyKind.Star; double3 sun = math.normalize(-t.position + new double3(0.001, 0, 0)); double3 off = star ? math.normalize(new double3(1, 0.25, 0.3)) * t.radius * 4.2 : math.normalize(sun + new double3(-sun.z, 0.35, sun.x) * 1.1) * t.radius * 2.9; s.Teleport(t.position + off, Quaternion.LookRotation((Vector3)(float3)(-off))); g.SetTarget(t); g.rig.mode = star ? ViewMode.Cockpit : ViewMode.Chase; g.rig.SnapChase(); yield return Wait(1.2f); yield return Shot("20-" + t.name.Replace("'", "").Replace(" ", "-").ToLowerInvariant());
            }
            // Belt: along its length, and among the rocks
            var o = g.assets.system.OutpostPosition; s.Teleport(o + new double3(1000, 12000, 26000), Quaternion.LookRotation(new Vector3(-0.35f, -0.12f, 1))); g.rig.mode = ViewMode.Chase; g.rig.SnapChase(); yield return Wait(2); yield return Shot("21-belt-above"); s.Teleport(o + new double3(2500, 300, 9000), Quaternion.LookRotation(new Vector3(-0.8f, 0.02f, -0.5f))); g.rig.SnapChase(); yield return Wait(2.5f); yield return Shot("22-belt-inside"); s.Teleport(o + new double3(-900, 200, -8000), Quaternion.LookRotation(new Vector3(0.6f, 0.02f, 0.7f))); g.rig.SnapChase(); yield return Wait(2.5f); yield return Shot("23-belt-inside-2");
            s.transform.SetPositionAndRotation(startP, startR); g.Restart(); yield return Wait(1); g.SitDown(); yield return Wait(1.2f); next.bench = true; yield return Wait(0.8f); yield return Shot("24-bench"); next.bench = true; yield return Wait(0.3f); next.tune = true; yield return Wait(0.4f); yield return Shot("25-tuning"); next.tune = true; yield return Wait(0.3f); next.map = true; yield return Wait(0.4f); yield return Shot("26-map"); next.map = true; yield return Wait(0.3f); next.help = true; yield return Wait(0.4f); yield return Shot("27-help"); next.help = true; yield return Wait(0.2f); g.SetPaused(true); yield return new WaitForSecondsRealtime(0.4f); yield return Shot("28-pause"); g.SetPaused(false); yield return Wait(0.2f);
            yield return Throttle(1); next.boost = true; yield return Wait(1.6f); yield return Shot("29-boost-cockpit"); g.rig.mode = ViewMode.Chase; g.rig.SnapChase(); yield return Wait(0.8f); yield return Shot("30-boost-chase"); next.boost = false; Check("Tour finished", true, "");
        }

        // ------------------------------------------------------------------ benchmark
        IEnumerator Bench()
        {
            var s = g.ship; var perf = GetComponent<PerfOverlay>(); g.Begin(); yield return Wait(1.5f); g.SitDown(); yield return Wait(1.5f); var o = g.assets.system.OutpostPosition; double3 start = s.WorldPosition; Quaternion startR = s.transform.rotation;
            var levels = new[] { Quality.Low, Quality.Medium, Quality.High }.Where(q => !System.Environment.GetCommandLineArgs().Contains("-hsMedium") || q == Quality.Medium).ToArray();
            void Apply(Quality q) { g.settings.SetPreset(q); g.settings.vsync = false; g.ApplySettings(); }
            IEnumerator Measure(Quality q, string n)
            {
                yield return Wait(1.6f); var ms = new List<float>(); var code = new double[g.laps.Length]; double cpu = 0, gpu = 0; float end = Time.realtimeSinceStartup + 3.5f; while (Time.realtimeSinceStartup < end) { yield return null; ms.Add(Time.unscaledDeltaTime * 1000); if (ms[^1] > 100) Debug.Log($"[HS]   long frame: {ms[^1]:0} ms, {ms.Count} into {n}, game code {g.laps.Sum():0.0} ms, main thread {perf.CpuMs:0.0} ms, GPU {perf.GpuMs:0.0} ms, collections {System.GC.CollectionCount(0)}, clock {System.DateTime.Now:HH:mm:ss.f}"); for (int k = 0; k < code.Length; k++) code[k] += g.laps[k]; cpu += perf.CpuMs; gpu += perf.GpuMs; }
                float avg = ms.Average(); ms.Sort(); float p99 = ms[(int)(ms.Count * 0.99f)]; Check($"{q}: {n}", true, $"{1000 / avg:0} fps average, {avg:0.0} ms, 99th percentile {p99:0.0} ms, CPU {cpu / ms.Count:0.0} ms, GPU {gpu / ms.Count:0.0} ms, {perf.DrawCalls} draws, {perf.Triangles / 1000} k triangles, game code {code.Sum() / ms.Count:0.00} ms"); Debug.Log("[HS]   " + string.Join(", ", code.Select((c, k) => $"{Game.LapNames[k]} {c / ms.Count:0.00}")));
            }

            foreach (var q in levels)
            {
                Apply(q); g.StandUp(); s.Teleport(start, startR); g.walker.position = new Vector3(0, 0, 0.3f); g.walker.yaw = 0; yield return Measure(q, "cabin");
                g.SitDown(); yield return Wait(1); s.Teleport(start, startR); g.rig.mode = ViewMode.Cockpit; yield return Measure(q, "cockpit, outpost ahead");
                var h = g.station.HoldPose; s.Teleport(WorldSpace.ToWorld(h.position), h.rotation); g.rig.mode = ViewMode.Chase; g.rig.SnapChase(); yield return Measure(q, "exterior view at the outpost");
                s.Teleport(o + new double3(2500, 300, 9000), Quaternion.LookRotation(new Vector3(-0.8f, 0.02f, -0.5f))); g.rig.SnapChase(); yield return Measure(q, "exterior view in the belt");
                g.DevSpawn("raider", Side.Pirate, 4); g.DevSpawn("patrol", Side.Law, 2); yield return Wait(2); yield return Measure(q, "exterior view in a fight, six other ships"); foreach (var v in g.traffic.all.Where(v => v.def.id == "raider" || v.def.id == "patrol").ToArray()) g.traffic.Remove(v); g.DevHeal();
                g.DevSpawn("harrow", Side.Pirate, 1); g.DevSpawn("raider", Side.Pirate, 2); yield return Wait(2); yield return Measure(q, "exterior view, warship and two raiders"); foreach (var v in g.traffic.all.Where(v => v.def.id == "raider" || v.def.Capital).ToArray()) g.traffic.Remove(v); g.DevHeal();
                var w = g.world.wrecks[0]; s.Teleport(w.position + new double3(-90, 30, -190), Quaternion.LookRotation(new Vector3(90, -30, 190))); g.rig.SnapChase(); yield return Measure(q, "exterior view at a wreck");
            }

            if (System.Environment.GetEnvironmentVariable("HS_QUICK") == "1") yield break; // development shortcut: flight views only

            // Docked: once, then every quality level on the pad
            var hold = g.station.HoldPose; s.Teleport(WorldSpace.ToWorld(hold.position), hold.rotation); g.rig.mode = ViewMode.Cockpit; yield return Wait(0.3f); next.dock = true; yield return WaitFor(() => g.docking.State == DockState.Docked && g.station.gangwayExtend >= 1, 60); Check("Docked for measurement", g.docking.State == DockState.Docked, g.docking.State.ToString());
            foreach (var q in levels) { Apply(q); yield return Measure(q, "docked, cockpit"); }
            g.rig.mode = ViewMode.Chase; g.rig.SnapChase(); foreach (var q in levels) { Apply(q); yield return Measure(q, "docked, exterior view"); }
            g.rig.mode = ViewMode.Cockpit; g.StandUp(); yield return Wait(1.3f); g.walker.position = new Vector3(-0.6f, 0, 0.55f); g.walker.yaw = -90; s.hatchTarget = 1; foreach (var q in levels) { Apply(q); yield return Measure(q, "docked, cabin with the hatch open"); }
            // New places of M002
            s.hatchTarget = s.hatchOpen = 1; g.walker.position = Space.Concourse.ToShip(new Vector3(0, 0, 8), s.def); g.walker.yaw = -90; foreach (var q in levels) { Apply(q); yield return Measure(q, "inside the Kessler 7 concourse"); }
            g.save.lastDock = "anvil"; g.ReturnToDock(); yield return Wait(1.5f); g.rig.mode = ViewMode.Chase; g.rig.SnapChase(); foreach (var q in levels) { Apply(q); yield return Measure(q, "landed at Anvil, exterior view"); }
            g.rig.mode = ViewMode.Cockpit; g.StandUp(); yield return Wait(1.3f); s.hatchTarget = s.hatchOpen = 1; g.walker.position = Space.Concourse.ToShip(new Vector3(0, 0, 8), s.def); g.walker.yaw = -90; foreach (var q in levels) { Apply(q); yield return Measure(q, "inside Anvil"); }
            Apply(Quality.Medium); yield return SoundCost("inside Anvil");
            // New places of M009: the busiest sky, the reddest ground and the largest halls, on the setting this machine starts with
            var preset = GameSettings.ForThisMachine().quality; Apply(preset); foreach (var id in new[] { "sol", "alphacen", "lalande" }) { var y = g.assets.FindSystem(id); yield return Leap(y); Check("Folds to " + y.displayName, g.system == y, ""); g.rig.mode = ViewMode.Chase; g.rig.SnapChase(); yield return Measure(preset, "arrival at " + y.displayName); foreach (var d in y.sites.Take(id == "sol" ? 3 : 1)) { g.save.lastDock = d.id; g.ReturnToDock(); yield return Wait(1.5f); g.rig.mode = ViewMode.Chase; g.rig.SnapChase(); yield return Measure(preset, "on the pad of " + d.displayName); } g.rig.mode = ViewMode.Walking; }
            Check("Memory", true, $"{UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong() >> 20} MB allocated, {UnityEngine.Profiling.Profiler.GetAllocatedMemoryForGraphicsDriver() >> 20} MB graphics");
        }
    }
}
