using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HumanityScattered.Audio;
using HumanityScattered.Data;
using HumanityScattered.Economy;
using HumanityScattered.Fx;
using HumanityScattered.Models;
using HumanityScattered.Player;
using HumanityScattered.Ships;
using HumanityScattered.Space;
using HumanityScattered.UI;
using HumanityScattered.Voxels;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using Random = UnityEngine.Random;

namespace HumanityScattered
{
    /// <summary>One frame of player intent. Filled from keyboard and mouse, or by an automated playtest.</summary>
    public struct GameInput
    {
        public Vector2 look, move; public float vertical, roll, scroll, throttle; public bool boost, brake, fire, freeLook;
        public bool interact, view, map, target, cruise, dock, lights, help, bench, perf, tune, pause, any, screenshot, fold, lab, newGame, yes, scan, journal, dev, track, ship, system, quiet, wheel; /* 1..3: choose a tool */ public int tool; /* 1..8: a field of the wheel */ public int pick; /* -1, 1: turn a page */ public int page;

        public static GameInput Read() => new GameInput
        {
            look = new Vector2(Input.GetAxisRaw("Mouse X"), Input.GetAxisRaw("Mouse Y")),
            move = new Vector2(Axis(KeyCode.D, KeyCode.A), Axis(KeyCode.W, KeyCode.S)), throttle = Axis(KeyCode.W, KeyCode.S),
            vertical = Axis(KeyCode.Space, KeyCode.C) - (Input.GetKey(KeyCode.LeftControl) ? 1 : 0), roll = Axis(KeyCode.E, KeyCode.Q), scroll = Input.mouseScrollDelta.y,
            boost = Input.GetKey(KeyCode.LeftShift), brake = Input.GetKey(KeyCode.X), fire = Input.GetMouseButton(0), freeLook = Input.GetMouseButton(1),
            interact = Input.GetKeyDown(KeyCode.F), view = Input.GetKeyDown(KeyCode.V), map = Input.GetKeyDown(KeyCode.M), target = Input.GetKeyDown(KeyCode.T), cruise = Input.GetKeyDown(KeyCode.J), dock = Input.GetKeyDown(KeyCode.G), lights = Input.GetKeyDown(KeyCode.L),
            help = Input.GetKeyDown(KeyCode.F1), bench = Input.GetKeyDown(KeyCode.F2), perf = Input.GetKeyDown(KeyCode.F3), tune = Input.GetKeyDown(KeyCode.F4), screenshot = Input.GetKeyDown(KeyCode.F12), pause = Input.GetKeyDown(KeyCode.Escape), fold = Input.GetKeyDown(KeyCode.K), lab = Input.GetKeyDown(KeyCode.F5), newGame = Input.GetKeyDown(KeyCode.N), yes = Input.GetKeyDown(KeyCode.Y), scan = Input.GetKeyDown(KeyCode.R), journal = Input.GetKeyDown(KeyCode.Tab), track = Input.GetKeyDown(KeyCode.B), ship = Input.GetKeyDown(KeyCode.H), system = Input.GetKeyDown(KeyCode.U), quiet = Input.GetKeyDown(KeyCode.Z), wheel = Input.GetKeyDown(KeyCode.Q), pick = Digit(), page = (Input.GetKeyDown(KeyCode.RightArrow) ? 1 : 0) - (Input.GetKeyDown(KeyCode.LeftArrow) ? 1 : 0), dev = Input.GetKeyDown(KeyCode.F6), tool = Input.GetKeyDown(KeyCode.Alpha1) ? 1 : Input.GetKeyDown(KeyCode.Alpha2) ? 2 : Input.GetKeyDown(KeyCode.Alpha3) ? 3 : 0, any = Input.anyKeyDown
        };
        static int Digit() { for (int i = 0; i < 8; i++) if (Input.GetKeyDown(KeyCode.Alpha1 + i)) return i + 1; return 0; }
        static float Axis(KeyCode a, KeyCode b) => (Input.GetKey(a) ? 1 : 0) - (Input.GetKey(b) ? 1 : 0);
    }

    /// <summary>
    /// Composition root and frame loop. Every system is updated in one explicit order: clock and orbits, stations, docking,
    /// ship, walker, camera, air and ground, celestial bodies, asteroids, effects, sound, interface.
    /// Loading, saving, ships and jumps are in Game.World.cs.
    /// </summary>
    public sealed partial class Game : MonoBehaviour
    {
        sealed class Usable { public Vector3 point; public float reach; public System.Func<string> label; public System.Action use; public System.Func<bool> when; }

        /// <summary>One second of play is one minute of game time.</summary>
        public const double HoursPerSecond = 1 / 60.0;
        public GameAssets assets;
        [System.NonSerialized] public GameSettings settings; [System.NonSerialized] public PlayerShip ship; [System.NonSerialized] public InteriorWalker walker; [System.NonSerialized] public CameraRig rig; [System.NonSerialized] public Hud hud; [System.NonSerialized] public Menus menus; [System.NonSerialized] public AudioDirector audioDirector;
        [System.NonSerialized] public WorldEffects fx; [System.NonSerialized] public ShipEffects shipFx; [System.NonSerialized] public Docking docking; [System.NonSerialized] public FoldDrive fold; [System.NonSerialized] public SystemWorld world; [System.NonSerialized] public SaveData save; [System.NonSerialized] public Markets markets; CockpitDisplays displays;
        /// <summary>The settlement the ship is docked at, or the nearest one.</summary>
        public Station station => docking.Station;
        public SolarSystemView view => world.view; public AsteroidField field => world.field; public StarSystemDefinition system => world.system; public List<NavTarget> targets => world.targets; public NavTarget target; public Vector2 stick;
        public bool Ready { get; private set; } public bool Started { get; private set; } public bool Paused { get; private set; } public bool FreeLooking { get; private set; } public float LoadSeconds { get; private set; } public string Prompt { get; private set; }
        /// <summary>When set, replaces the keyboard and mouse (automated playtests).</summary>
        public System.Func<GameInput> automation; /* its saved game stays with its results, so several can run side by side */ [System.NonSerialized] public string automationFolder;
        readonly List<Usable> usables = new List<Usable>(); UniversalRenderPipelineAsset pipeline; Bloom bloom; float seatedAt = -99, cabinTarget = 1, stickLag; bool seated, switching, busy;
        public bool Seated => rig.mode == ViewMode.Cockpit || rig.mode == ViewMode.Chase || (rig.mode == ViewMode.Inspect && seated); public bool Piloting => Started && seated;
        public bool Docked => docking.State == DockState.Docked; public bool Ashore => Started && !seated && Docked && walker.Ashore;

        void Awake()
        {
            System.Threading.Thread.CurrentThread.CurrentCulture = System.Globalization.CultureInfo.InvariantCulture;
            Physics.simulationMode = SimulationMode.Script; Time.timeScale = 1; Ui.ResetStatics(); Ui.Assets = assets; settings = GameSettings.Load(); Application.targetFrameRate = -1;
            var args = System.Environment.GetCommandLineArgs(); if (args.Any(a => a.StartsWith("-hs"))) gameObject.AddComponent<Dev.AutoPlaytest>().Init(this, args);
            gameObject.AddComponent<Dev.PerfOverlay>().Init(this); StartCoroutine(Load());
        }

        // ------------------------------------------------------------------ frame
        /// <summary>Milliseconds of this frame spent in each part of the game code, for the benchmark.</summary>
        public static readonly string[] LapNames = { "input", "world", "ship", "surface", "sky", "rocks", "effects", "sound", "displays", "menus", "hud" };
        public readonly double[] laps = new double[11]; long lapFrom;
        void Lap(int n) { long now = System.Diagnostics.Stopwatch.GetTimestamp(); laps[n] = (now - lapFrom) * 1000.0 / System.Diagnostics.Stopwatch.Frequency; lapFrom = now; }

        void Update()
        {
            GameClock.Pace(Ready && !worldReady); if (!Ready) return; lapFrom = System.Diagnostics.Stopwatch.GetTimestamp(); var i = automation != null ? automation() : GameInput.Read(); float dt = Paused ? 0 : Mathf.Min(Time.deltaTime, 0.05f);
            if (!Started) { rig.inspectYaw = (Docked ? 24 : -34) + 9 * Mathf.Sin(Time.time * 0.12f); TitleKeys(i); } else HandleKeys(i);
            Cursor.lockState = Started && !Paused && !menus.NeedsCursor && Application.isFocused ? CursorLockMode.Locked : CursorLockMode.None; Cursor.visible = !Started || Paused || menus.NeedsCursor;
            if (Started && !Paused && !busy) Steer(i, dt); else ship.input = default; Lap(0);

            if (Started && !Paused) Pass(dt * HoursPerSecond);
            if (worldReady && !Docked) docking.Listen(world.Nearest(ship.WorldPosition));
            foreach (var s in world.stations) s.Tick(dt, s == station ? -ship.def.hatchPosition.x + 0.34f : 8.1f); Lap(1);
            if (worldReady) { TravelRules(); foreach (var w in world.wrecks) w.Tick(ship.WorldPosition, rig.cam, dt); } if (Started && !Paused) { TickWork(); TickCompanion(); if (worldReady) TickDiscoveries(dt); } docking.Tick(dt); TickCombat(dt); fold.Tick(ship, dt); if (worldReady && !Paused) boarding.Tick(dt); float held = ship.HeldFor; ship.Tick(dt); if (held <= 1.5f && ship.HeldFor > 1.5f) { hud.Message("HULL CAUGHT. BACK OUT THE WAY YOU CAME", 4); Speak("hull_caught"); } if (!Docked && !boarding.Sealed) ship.hatchTarget = 0; shipFx.clamped = Docked || boarding.Attached;
            bool walking = Started && !seated; walker.gangwayOpen = Docked && station.gangwayExtend >= 1 && ship.hatchOpen > 0.92f || boarding.Open; walker.hall = Docked ? station.hall : boarding.Sealed ? boarding.Inside : (IDeck)null;
            if (walking && !Paused && !busy && !rig.Transitioning && !menus.NeedsCursor) walker.Tick(i.move, new Vector2(i.look.x, -i.look.y) * 2.1f * settings.sensitivity, dt); else walker.velocity = Vector3.zero;
            if (walking) TickVisit(); ship.TickDoors(walker.position, walking && !walker.OutsideShip, dt, audioDirector.ship.Door); ship.CabinLight = Mathf.MoveTowards(ship.CabinLight, cabinTarget, dt * 2.2f); TickHalls(dt, walking);
            rig.baseFov = settings.fov; rig.Tick(dt); Weapons(i, dt); Lap(2);
            if (world.surface) world.surface.Tick(rig.cam, ship, dt); else SurfaceView.Clear(view); if (fold.Closed > 0) { float k = 1 - fold.Closed; view.sunFilter *= new Color(k, k, k); } Lap(3);
            view.Tick(rig.cam); Lap(4); field.Suppressed = Docked && station.Moves || fold.InTunnel; field.Tick(rig.cam, dt, ship.WorldPosition, ship.cruise == CruiseState.Active ? ship.cruiseSpeed : 0); Lap(5);
            traffic.Look(rig.cam, dt); shipFx.Tick(rig.cam, dt); fx.ShowApproach(docking.State == DockState.Guided ? station : null); fx.Tick(rig.cam, dt, ship.Velocity, ship.cruise == CruiseState.Active, Paused); Lap(6);
            audioDirector.Tick(this, GameClock.Delta); Interact(i, walking); Lap(7); displays.Tick(); Lap(8); menus.Tick(); Lap(9); hud.Tick(); TickAutosave(); Lap(10);
            if (i.screenshot) { var f = Path.Combine(Application.persistentDataPath, $"screenshot-{System.DateTime.Now:yyyyMMdd-HHmmss}.png"); ScreenCapture.CaptureScreenshot(f); hud.Message("SAVED " + f); }
        }

        /// <summary>Lets game time pass: clock, orbits and markets.</summary>
        public void Pass(double hours)
        {
            save.clock += hours; if (worldReady) fx.Carried(world.Advance(hours, Docked ? station : null, ship.WorldPosition)); markets.Advance();
        }

        void TickHalls(float dt, bool walking)
        {
            foreach (var s in world.stations)
            {
                bool here = Docked && s == station; Vector3? eyes = here && walking ? walker.InHall + Vector3.up * walker.EyeHeight : (Vector3?)null; bool close = s.gameObject.activeSelf && Vector3.Distance(rig.transform.position, s.hall.transform.position) < 260;
                if (close) s.hall.Light = LightLine(s); s.hall.Tick(dt, eyes, !walker.gangwayOpen, close, save.clock, open => audioDirector.places.HallDoor(s, open));
            }
        }

        /// <summary>One honest line about the light at a settlement, from the state that also lights the scene.</summary>
        public string LightLine(Station s)
        {
            if (s.OnSurface)
            {
                float up = world.surface ? Mathf.Asin(Mathf.Clamp(world.surface.SunUp, -1, 1)) * Mathf.Rad2Deg : 0; bool turns = !s.site.body.synchronous || s.turned != 0;
                return turns ? $"STAR {Mathf.Abs(up):0} DEG {(up >= 0 ? "ABOVE" : "BELOW")} THE HORIZON" : up > 0 ? $"PERMANENT EVENING: STAR {up:0} DEG UP" : "PERMANENT NIGHT";
            }
            if (s.site.placement == SitePlacement.StarOrbit) return "OPEN SPACE: CONSTANT STARLIGHT"; if (s != station || !Docked) return "IN ORBIT";
            return view.StarVisible < 0.03f ? "ORBITAL NIGHT: IN THE PLANET'S SHADOW" : view.StarVisible < 0.97f ? "CROSSING THE EDGE OF THE SHADOW" : "ORBITAL DAY";
        }

        void TitleKeys(in GameInput i)
        {
            if (hud.FadeLevel > 0.4f || busy) return;
            if (menus.AskingNewGame) { if (i.yes) StartCoroutine(NewGame()); else if (i.pause) menus.AskNewGame(false); return; }
            if (i.pause && automation == null) Quit(); else if (i.newGame && hadSave) menus.AskNewGame(true); else if (i.any) Begin();
        }

        void HandleKeys(in GameInput i)
        {
            if (busy) return;
            if (i.pause) { if (menus.WheelOpen) menus.ShowWheel(false); else if (menus.ServiceOpen) menus.CloseService(); else if (menus.LabOpen) menus.ToggleLab(); else if (menus.MapOpen) ToggleMap(); else if (menus.BenchOpen) menus.ShowBench(false); else if (menus.TuneOpen) menus.ToggleTune(); else if (menus.JournalOpen) menus.ShowJournal(false); else if (menus.DevOpen) menus.ShowDeveloper(false); else if (menus.HelpOpen && !Paused) menus.ToggleHelp(); else SetPaused(!Paused); }
            if (Paused) { if (i.page != 0) menus.TurnPage(i.page); return; } if (i.help) menus.ToggleHelp(); if (i.page != 0 && menus.HelpOpen) menus.TurnPage(i.page); if (menus.WheelOpen) { if (i.wheel || i.interact) { menus.ShowWheel(false); interactUsed = true; } else if (i.pick > 0) PickService(i.pick - 1); return; } if (i.journal && !fold.InTunnel) { if (menus.ServiceOpen) menus.CloseService(); if (menus.MapOpen) ToggleMap(); menus.ShowJournal(!menus.JournalOpen); } if (menus.ServiceOpen) { if (i.interact) { menus.CloseService(); interactUsed = true; } else if (i.wheel && !menus.JournalOpen) { menus.CloseService(); menus.ShowWheel(true); } return; }
            if (i.dev) menus.ShowDeveloper(!menus.DevOpen); if (menus.JournalOpen) return; if (i.lab) menus.ToggleLab(); if (i.map && !fold.InTunnel) ToggleMap(); if (i.bench && !Ashore) menus.ShowBench(!menus.BenchOpen); if (i.tune) menus.ToggleTune(); if (i.lights) { shipFx.headlights = !shipFx.headlights; audioDirector.Play("hand.switch"); }
            if (i.wheel && !menus.NeedsCursor) StationKey(); if (!seated || menus.MapOpen) return;
            if (i.track) NextContract(); if (i.scan && !Docked && !fold.Busy) tools.Scan(); if (i.tool > 0) tools.Select((Tool)(i.tool - 1));
            if (i.ship) NextShip(); if (i.system) NextSystem(); if (i.target && targets.Count > 0) { int k = targets.IndexOf(target); SetTarget(targets[(k + 1) % targets.Count]); }
            if (i.view && rig.mode != ViewMode.Inspect && !switching) StartCoroutine(SwitchView()); if (i.fold) FoldKey(); if (fold.Busy) return;
            if (i.dock && !boarding.Key()) { bool ok = docking.State != DockState.None || docking.InRange; hud.Message(docking.Command()); if (!ok) audioDirector.Play("ui.deny"); }
            if (i.quiet) Quiet(!ship.quiet);
            if (i.cruise && !ship.controlsLocked) { if (ship.cruise == CruiseState.Off && ship.cruiseBlock == null && PathBlocked()) { hud.Message("CRUISE: PATH OBSTRUCTED. TURN CLEAR FIRST"); audioDirector.Play("ui.deny"); } else if (ship.cruise == CruiseState.Off && ship.cruiseBlock != null) { hud.Message("CRUISE LOCKED: " + ship.cruiseBlock); audioDirector.Play("ui.deny"); } else ship.ToggleCruise(); }
            if (rig.mode == ViewMode.Chase && i.scroll != 0) rig.chaseDistance = Mathf.Clamp(rig.chaseDistance * Mathf.Pow(0.9f, i.scroll), ship.def.chaseDistance * 0.6f, 80);
        }
        bool interactUsed;

        IEnumerator SwitchView() { switching = true; hud.FadeTo(1); while (hud.FadeLevel < 0.98f) yield return null; if (seated && rig.mode != ViewMode.Inspect) { rig.freeLook = Vector2.zero; rig.mode = rig.mode == ViewMode.Cockpit ? ViewMode.Chase : ViewMode.Cockpit; rig.SnapChase(); } hud.FadeTo(0); switching = false; }

        void Steer(in GameInput i, float dt)
        {
            bool can = seated && !menus.NeedsCursor && !rig.Transitioning; FreeLooking = seated && i.freeLook && !menus.NeedsCursor; float sens = settings.sensitivity;
            if (FreeLooking) { float lim = rig.mode == ViewMode.Chase ? 180 : 125; rig.freeLook.x = Mathf.Clamp(rig.freeLook.x + i.look.x * 2.4f * sens, -lim, lim); rig.freeLook.y = Mathf.Clamp(rig.freeLook.y - i.look.y * 2.4f * sens, -70, 60); }
            else rig.freeLook = Vector2.Lerp(rig.freeLook, Vector2.zero, 1 - Mathf.Exp(-9 * dt));
            if (!can) { stick = Vector2.zero; ship.input = default; if (seated && menus.TuneOpen) ship.input.throttle = ship.throttle; if (!seated) ship.throttle = Mathf.MoveTowards(ship.throttle, 0, dt); ship.input.throttle = ship.throttle; return; }
            // Mouse moves a virtual stick; it eases back to centre so the ship settles when the hand stops.
            if (!FreeLooking) stick = Vector2.ClampMagnitude(stick + i.look * 0.055f * sens, 1); stick *= Mathf.Exp(-settings.centring * dt * (i.look.sqrMagnitude > 0.001f ? 0.3f : 1.6f)); if (FreeLooking) stick *= Mathf.Exp(-3 * dt);
            Vector2 curve = stick * Mathf.Lerp(0.45f, 1, stick.magnitude); if (stick.magnitude < 0.03f) curve = Vector2.zero;
            if (i.throttle != 0) { float old = ship.throttle; ship.throttle = Mathf.Clamp(ship.throttle + i.throttle * dt * 0.75f, -1, 1); if (old > 0 && ship.throttle <= 0 || old < 0 && ship.throttle >= 0) { ship.throttle = 0; stickLag = 0.25f; } if (stickLag > 0) { ship.throttle = 0; stickLag -= dt; } } else stickLag = 0;
            if (i.brake) ship.throttle = Mathf.MoveTowards(ship.throttle, 0, dt * 3);
            ship.input = new FlightInput { pitch = -curve.y * (settings.invert ? -1 : 1), yaw = curve.x, roll = i.roll, strafeX = i.move.x, strafeY = Mathf.Clamp(i.vertical, -1, 1), throttle = ship.throttle, boost = i.boost, brake = i.brake };
            if (i.boost && !boostHeld && ship.performance.boost > 0 && ship.boostCharge > 0.05f && ship.cruise == CruiseState.Off && !ship.controlsLocked) { rig.Shake(0.4f); } boostHeld = i.boost;
        }
        bool boostHeld;

        /// <summary>Silent running on or off.</summary>
        public void Quiet(bool on)
        {
            if (on && (ship.cruise != CruiseState.Off || Docked || docking.State != DockState.None || fold.Busy)) { hud.Message("NOT NOW: SILENT RUNNING NEEDS OPEN SPACE AND NORMAL SPEED"); audioDirector.Play("ui.deny"); return; } if (ship.quiet == on) return; ship.quiet = on; if (on) shipFx.headlights = false; audioDirector.Play("hand.switch"); audioDirector.Play(on ? "shield.down" : "ui.ok", 0.35f, on ? 0.7f : 0.8f); hud.Message(on ? "SILENT RUNNING. SHIELD DOWN, DRIVE AT A THIRD, SCANNER LISTENS ONLY" : "ALL SYSTEMS UP", 4); if (on) Speak("silent_on");
        }

        /// <summary>Points the turrets and lets the ship's tools work.</summary>
        void Weapons(in GameInput i, float dt)
        {
            GunsFollow = false; bool bench = menus.BenchOpen, live = Piloting && !menus.NeedsCursor && ship.cruise == CruiseState.Off && !ship.controlsLocked && !fold.Busy && !Paused; Vector3 aim, dir = ship.transform.forward, eye = ship.transform.position;
            if (bench && menus.SweepTest) aim = ship.transform.TransformPoint(Quaternion.Euler(-18 - 16 * Mathf.Sin(Time.time * 1.1f), Time.time * 48, 0) * Vector3.forward * 500);
            else if (bench) aim = ship.transform.TransformPoint(new Vector3(0, 20, 500));
            else if (live) { eye = rig.mode == ViewMode.Chase ? ship.transform.position + ship.transform.up * 3 : rig.transform.position; dir = FreeLooking ? rig.transform.forward : ship.transform.rotation * Quaternion.Euler(-stick.y * 6 * (settings.invert ? -1 : 1), stick.x * 6, 0) * Vector3.forward; var h = fx.Trace(eye + dir * 10, dir, 1400); aim = eye + dir * (h.any ? h.distance + 10 : 900); if (tools.tool == Tool.Guns && LeadValid && !FreeLooking && StanceOf(Locked) == Combat.Stance.Hostile && Vector3.Angle(dir, LeadPoint - eye) < AimAssist) { aim = LeadPoint; GunsFollow = true; } }
            else aim = ship.transform.TransformPoint(new Vector3(0, 2.9f, 400));
            tools.Tick(live, i.fire, bench && menus.FireTest, eye, dir, aim, dt); fx.EndBeams(); audioDirector.ship.beamOn = tools.BeamOn; audioDirector.ship.pullOn = tools.Working && tools.tool == Tool.Recovery;
        }

        /// <summary>Degrees around the lead mark in which the guns follow it by themselves.</summary>
        public const float AimAssist = 4;

        /// <summary>The guns are following the lead mark at the moment.</summary>
        public bool GunsFollow { get; private set; }
        /// <summary>Where one gun has to point. The mark is worked out for the first gun; faster and slower rounds each need a lead of their own.</summary>
        public Vector3 AimFor(ComponentDefinition w, Vector3 from, Vector3 aim) => GunsFollow && w && w.damage > 0 && w.weapon == WeaponKind.Projectile && Locked != null && Locked.ship ? (Vector3)Combat.Lead.Point(from, ship.state.velocity, AimAt(Locked), Locked.velocity, w.projectileSpeed) : aim;

        /// <summary>One round leaves a barrel.</summary>
        public void FireRound(ComponentDefinition w, Vector3 from, Vector3 dir)
        {
            hiding.Fired(); fx.Fire(fighter, w, from, dir, ship.Velocity, w.mining / 60 / Mathf.Max(0.1f, w.shotsPerSecond)); shipFx.MuzzleFlash(Mathf.Sqrt(w.calibre)); audioDirector.ship.Shot(w.sound, ship.transform.InverseTransformPoint(from)); rig.Shake((rig.mode == ViewMode.Cockpit ? 0.10f : 0.06f) * w.calibre);
        }

        // ------------------------------------------------------------------ rules of travel
        /// <summary>A passing ship slows down inside this many radii of a planet or star.</summary>
        public const double SlowInside = 1.4;
        /// <summary>Metres of open space along the path before a body matters to cruise; MaxValue when the ship passes clear of it.</summary>
        public static double ClearAhead(double d, double toward, double radius, double arrival, bool goal)
        {
            double pass = d * math.sqrt(math.max(0, 1 - toward * toward)), near = radius * (goal ? 2.6 : SlowInside); if (toward <= 0.05 || pass >= near) return double.MaxValue;
            return goal ? d - radius - arrival : d * toward - math.sqrt(math.max(0, near * near - pass * pass));
        }

        /// <summary>Metres from the chosen target inside which a ship that is not yet pointed at it flies no faster than it can turn in.</summary>
        public const double TurnInside = 200000;
        /// <summary>Cruise speed at which a ship turning this many degrees a second still comes round to a point this far away, instead of circling it.</summary>
        public static double TurnSpeed(double d, float degreesPerSecond) => math.max(240, d * 0.5 * math.radians(degreesPerSecond) * Ships.PlayerShip.CruiseTurn);

        void TravelRules()
        {
            double3 p = ship.WorldPosition; Vector3 f = ship.transform.forward; double haul = 1 + 2 * math.smoothstep(6e5, 1.8e6, target != null ? math.length(target.position - p) : 0); /* long open stretches go up to three times as fast */ double limit = ship.tuning.cruiseSpeed * haul; ship.cruiseHaul = (float)haul; bool drop = false; string block = null;
            foreach (var t in targets)
            {
                double3 rel = t.position - p; double d = math.length(rel), gap = d - t.radius - t.arrival; float toward = Vector3.Dot(f, (Vector3)(float3)(rel / d)); double pass = d * math.sqrt(math.max(0, 1 - toward * toward));
                if (t.body == null)
                {
                    if (t.station ? d < 1200 : t.wreck && d < t.radius + 300) block = "TOO CLOSE TO " + t.name.ToUpperInvariant(); if (!t.station && !t.wreck && t != target) continue; if (toward < 0.05f) continue; if (pass < 6000) limit = math.min(limit, math.max(240, gap * 0.55)); else if (t == target && d < TurnInside) limit = math.min(limit, TurnSpeed(d, math.min(ship.tuning.yawRate, ship.tuning.pitchRate))); if (gap < 60 && ship.cruiseSpeed < 400 && pass < t.radius + t.arrival) drop = true; continue;
                }
                // Heading for the body itself, cruise ends in front of it. Heading elsewhere, it only matters when it is in the way.
                bool goal = t == target; double open = ClearAhead(d, toward, t.radius, t.arrival, goal); bool port = target?.Site && target.Site.body == t.body; if (d - t.radius < t.radius * (port ? 0.13 : 0.35) && toward > -0.2f) block = "GRAVITY WELL";
                if (open < double.MaxValue && !(target?.Site && target.Site.body == t.body && math.length(target.position - p) < d + t.radius && pass > t.radius * 1.15))
                {
                    limit = math.min(limit, math.max(240, open * 0.55)); if (open < 60 && ship.cruiseSpeed < 400 && pass < (goal ? t.radius + t.arrival : t.radius * 1.35)) drop = true;
                }
                KeepAbove(t, rel, d);
            }
            // Loose rock never ends or prevents cruise: the field carries the ship through it. While the drive charges, rocks are as hard as ever, so it does not push into one.
            ship.spoolHold = ship.cruise == CruiseState.Spooling && field.viewScale > 0.3f && RockAhead(260);
            if (docking.State != DockState.None) block = "DOCKING"; else if (boarding.Busy) block = "WE ARE CLAMPED TO ANOTHER SHIP"; else if (fold.Busy) block = "FOLD IN PROGRESS"; ship.cruiseBlock = block; ship.cruiseLimit = (float)limit; ship.cruiseMustDrop = drop || block != null;
        }

        /// <summary>Nobody flies into a star or the ground. Above a landing site the floor follows the terrain.</summary>
        void KeepAbove(NavTarget t, double3 rel, double d)
        {
            if (docking.State == DockState.Landing || docking.State == DockState.Departing || Docked) return; float3 n = (float3)(-rel / d); float up = float.MaxValue; string why = t.body.kind == BodyKind.Star ? "HEAT LIMIT: THE SHIP WILL NOT GO CLOSER" : t.body.surface == SurfaceClass.Giant ? "NO SURFACE BELOW: THE SHIP WILL NOT GO DEEPER" : "TERRAIN SAFETY: NO LANDING SITE HERE";
            double floor = t.radius * 1.12; var s = station;
            if (s && s.OnSurface && s.site.body == t.body)
            {
                Vector3 l = s.transform.InverseTransformPoint(ship.transform.position); float away = new Vector2(l.x, l.z).magnitude; floor = t.radius * (1 + 0.12 * math.smoothstep(9000, 30000, away)); // open sky above the base
                if (away < 14000 && world.surface) { up = world.surface.patch.shape.Clearance(l) - 14; why = "TERRAIN SAFETY: PULL UP"; floor = 0; }
            }
            float push = Mathf.Max((float)(floor - d), -up); if (push <= 0) return; ship.transform.position += (Vector3)n * push; float into = math.dot(ship.state.velocity, n); if (into < 0) ship.state.velocity -= n * into; Hazard(t.body.kind == BodyKind.Star ? "hazard_star" : t.body.surface == SurfaceClass.Giant ? "hazard_deep" : "hazard_terrain", why); if (into < -8) audioDirector.Play("warn.terrain");
        }

        /// <summary>Is something built or grown solid in the way? Asteroids are not: cruise passes through them.</summary>
        bool PathBlocked()
        {
            Transform s = ship.transform; foreach (var o in new[] { Vector3.zero, s.right * 14, -s.right * 14, s.up * 14, -s.up * 14 }) { int n = Physics.RaycastNonAlloc(s.position + o + s.forward * 12, s.forward, inWay, 4500, 1); for (int i = 0; i < n; i++) if (field.RockOf(inWay[i].collider) < 0) return true; } return false;
        }
        readonly RaycastHit[] inWay = new RaycastHit[24];
        bool RockAhead(float metres) { Transform s = ship.transform; foreach (var o in new[] { Vector3.zero, s.right * 12, -s.right * 12, s.up * 8, -s.up * 8 }) if (field.Raycast(s.position + o, s.forward, metres).any) return true; return false; }

        /// <summary>The cruise field has collapsed. Nobody comes out inside a rock, or in front of one without room to brake.</summary>
        void LeaveCruise()
        {
            double3 at = ship.WorldPosition; if (field.InBelt(at) <= 0) return; field.Prime(at); solids.Clear();
            for (int i = 0; i < field.Count; i++) { var r = field[i]; if (r.radius > 0 && math.distance(r.position, at) < 3500 + r.radius) solids.Add(new double4(r.position, r.radius)); }
            int rocks = solids.Count;
            // Everything else that is solid counts as well, so that making room for a rock never ends in a station.
            foreach (var t in targets) if (t.body == null && (t.station || t.wreck)) solids.Add(new double4(t.position, t.radius / CruisePassage.Lumps)); foreach (var v in traffic.all) if (v.ship) solids.Add(new double4(v.position, v.def.Capital ? 60 : 15));
            double3 free = CruisePassage.Clear(at, solids), dir = (float3)ship.transform.forward; double speed = CruisePassage.ExitSpeed(free, dir, ship.tuning.maxSpeed, ship.tuning.maxSpeed * 0.5, solids.GetRange(0, rocks)); ship.ComeOut(free, (float)speed);
            if (speed < ship.tuning.maxSpeed) { hud.Message("ROCK AHEAD. BRAKING", 3); audioDirector.Play("warn.collision"); Speak("cruise_brake"); }
        }
        readonly List<double4> solids = new List<double4>();

        /// <summary>Why the fold drive cannot be used now, or null.</summary>
        public string FoldBlock()
        {
            if (docking.State != DockState.None || boarding.Busy) return "UNDOCK FIRST"; if (ship.cruise != CruiseState.Off) return "LEAVE CRUISE FIRST";
            foreach (var t in targets) { double d = math.length(t.position - ship.WorldPosition); if (t.station && math.min(d, math.distance(t.station.position, ship.WorldPosition)) < 2000) return $"TOO CLOSE TO {t.name.ToUpperInvariant()}. 2 KM CLEARANCE NEEDED"; if (t.body != null && d < t.radius * 1.35) return "GRAVITY WELL"; }
            return null;
        }

        public StarSystemDefinition course;
        void FoldKey()
        {
            if (fold.InTunnel) { Companion("fold_locked", "THE FOLD IS CLOSED. WE CANNOT STOP HERE"); return; }
            if (fold.Busy) { fold.Cancel(); Companion("fold_cancelled", "FOLD CANCELLED"); return; }
            if (course == null || course == system) { menus.ShowMap(true, true); Companion("fold_choose", "CHOOSE A STAR AND I WILL PLOT THE FOLD"); return; }
            var why = FoldBlock(); if (why != null) { Companion("fold_blocked", "NO FOLD FROM HERE. " + why); audioDirector.Play("ui.deny"); return; }
            fold.Begin(course, StarDirection(course));
        }
        /// <summary>Real direction of another star as seen from here.</summary>
        public Vector3 StarDirection(StarSystemDefinition to) => (Vector3)(float3)math.normalize(StarSystemDefinition.Galactic(to.star.astronomy) - StarSystemDefinition.Galactic(system.star.astronomy));

        // ------------------------------------------------------------------ hands
        void Interact(in GameInput i, bool walking)
        {
            Prompt = null; if (interactUsed) { interactUsed = false; hud.Prompt(null); return; }
            if (walking && !Paused && !busy && !menus.NeedsCursor && !rig.Transitioning)
            {
                Usable best = null; float score = 0.62f; Vector3 eye = walker.EyePosition, f = walker.Look * Vector3.forward; foreach (var u in usables) { if (u.when != null && !u.when()) continue; Vector3 d = u.point - eye; if (new Vector2(d.x, d.z).magnitude > u.reach) continue; float s = Vector3.Dot(d.normalized, f); if (s > score) { score = s; best = u; } } if (boarding.Close(eye, f) is (string, System.Action) near) { Prompt = "[F]  " + near.Item1; if (i.interact) { hud.Prompt(Prompt); near.Item2(); return; } best = null; } else if (boarding.Rules != null && boarding.Rules.Doing != Combat.Task.None) best = null;
                if (best != null) { Prompt = "[F]  " + best.label(); if (i.interact) { hud.Prompt(Prompt); best.use(); return; } }
            }
            else if (seated && !Paused && !menus.NeedsCursor)
            {
                if (i.interact && !rig.Transitioning) StandUp(); else if (Time.time - seatedAt < 9 && !ship.controlsLocked && docking.State == DockState.None && Mathf.Abs(ship.throttle) < 0.02f) Prompt = "[W]  Throttle up      Mouse steers      [F1]  All controls";
            }
            hud.Prompt(Prompt);
        }

        public void SitDown() { seated = true; seatedAt = Time.time; stick = Vector2.zero; rig.Sit(true); audioDirector.Play("hand.seat"); }
        public void StandUp()
        {
            if (menus.BenchOpen) return; if (ship.cruise != CruiseState.Off) { hud.Message("LEAVE CRUISE BEFORE STANDING UP"); return; }
            seated = false; walker.position = ship.def.standUpPosition; walker.yaw = 180; walker.pitch = 6; walker.velocity = Vector3.zero; rig.Sit(false); audioDirector.Play("hand.seat", 0.8f, 0.92f); if (docking.State == DockState.None && !fold.Busy && !boarding.Busy) hud.Message("FLIGHT ASSIST HOLDING POSITION");
        }

        // ------------------------------------------------------------------ services for the interface
        public void SetTarget(NavTarget t) { target = t; audioDirector.Play("ui.move"); }
        public double DistanceTo(NavTarget t) => Docked && t.station == station ? 0 : math.max(0, math.length(t.position - ship.WorldPosition) - (t.body != null ? t.radius : 0));
        public Vector3 DirectionTo(NavTarget t) => (Vector3)(float3)math.normalize(t.position - ship.WorldPosition);
        /// <summary>A Unity-space point in the target's direction, safe for projection at any distance.</summary>
        public Vector3 ViewPoint(NavTarget t) { double3 r = t.position - WorldSpace.ToWorld(rig.transform.position); double d = math.length(r); return rig.transform.position + (Vector3)(float3)(d > 20000 ? r / d * 20000 : r); }
        public float ScreenRadius(NavTarget t) { double d = math.max(1, math.length(t.position - WorldSpace.ToWorld(rig.transform.position))); return Mathf.Min(2000, (float)(t.radius / d) / Mathf.Tan(rig.cam.fieldOfView * Mathf.Deg2Rad / 2) * 540); }
        public void ToggleMap() { menus.ShowMap(!menus.MapOpen); audioDirector.Play(menus.MapOpen ? "ui.ok" : "ui.move"); }
        public Vector3 ViewPoint(double3 p) { double3 r = p - WorldSpace.ToWorld(rig.transform.position); double d = math.length(r); return rig.transform.position + (Vector3)(float3)(d > 20000 ? r / d * 20000 : r); }
        /// <summary>The next point to steer for on the way to the target, and what it leads around.</summary>
        public double3 Route(out CelestialBodyDefinition around) => world.Route(ship.WorldPosition, target, out around);
        public void SetPaused(bool p) { if (Paused == p) return; Paused = p; Time.timeScale = p ? 0 : 1; menus.ShowPause(p); if (p) Save(); else if (automation == null) settings.Save(); }
        public void Quit() { settings?.Save(); if (Started) Save(); Application.Quit(); }
        void OnApplicationFocus(bool f) { if (!f && Started && automation == null && !Paused) SetPaused(true); }

        public void ApplySettings()
        {
            QualitySettings.vSyncCount = settings.vsync ? 1 : 0; if (pipeline == null || pipelineQuality != settings.quality) { pipelineQuality = settings.quality; pipeline = Instantiate(assets.pipelines[(int)settings.quality]); QualitySettings.renderPipeline = pipeline; }
            QualitySettings.lodBias = settings.quality == Quality.High ? 2 : settings.quality == Quality.Medium ? 1.1f : 0.7f; pipeline.msaaSampleCount = settings.msaa; pipeline.renderScale = settings.renderScale; pipeline.shadowDistance = settings.shadows == 0 ? 0 : settings.shadows == 1 ? 130 : 260; if (bloom) bloom.active = settings.bloom;
            if (world && view && view.Sun) view.Sun.shadows = settings.shadows == 0 ? LightShadows.None : LightShadows.Soft; if (rig) rig.shakeScale = settings.shake;
        }
        Quality pipelineQuality;

    }
}
