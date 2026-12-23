using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HumanityScattered.Audio;
using HumanityScattered.Data;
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
        public bool interact, view, map, target, cruise, dock, lights, help, bench, perf, tune, pause, any, screenshot;

        public static GameInput Read() => new GameInput
        {
            look = new Vector2(Input.GetAxisRaw("Mouse X"), Input.GetAxisRaw("Mouse Y")),
            move = new Vector2(Axis(KeyCode.D, KeyCode.A), Axis(KeyCode.W, KeyCode.S)), throttle = Axis(KeyCode.W, KeyCode.S),
            vertical = Axis(KeyCode.Space, KeyCode.C) - (Input.GetKey(KeyCode.LeftControl) ? 1 : 0), roll = Axis(KeyCode.E, KeyCode.Q), scroll = Input.mouseScrollDelta.y,
            boost = Input.GetKey(KeyCode.LeftShift), brake = Input.GetKey(KeyCode.X), fire = Input.GetMouseButton(0), freeLook = Input.GetMouseButton(1),
            interact = Input.GetKeyDown(KeyCode.F), view = Input.GetKeyDown(KeyCode.V), map = Input.GetKeyDown(KeyCode.M), target = Input.GetKeyDown(KeyCode.T), cruise = Input.GetKeyDown(KeyCode.J), dock = Input.GetKeyDown(KeyCode.G), lights = Input.GetKeyDown(KeyCode.L),
            help = Input.GetKeyDown(KeyCode.F1), bench = Input.GetKeyDown(KeyCode.F2), perf = Input.GetKeyDown(KeyCode.F3), tune = Input.GetKeyDown(KeyCode.F4), screenshot = Input.GetKeyDown(KeyCode.F12), pause = Input.GetKeyDown(KeyCode.Escape), any = Input.anyKeyDown
        };
        static float Axis(KeyCode a, KeyCode b) => (Input.GetKey(a) ? 1 : 0) - (Input.GetKey(b) ? 1 : 0);
    }

    /// <summary>
    /// Composition root. Builds the world from data assets and updates every system in one explicit order:
    /// input, docking, ship, origin shift, station, walker, camera, celestial bodies, asteroids, effects, sound, interface.
    /// </summary>
    public sealed class Game : MonoBehaviour
    {
        /// <summary>Something that can be targeted and travelled to.</summary>
        public sealed class NavTarget { public string name, kind, description; public double3 position; public double radius, arrival; public CelestialBodyDefinition body; }
        sealed class Usable { public Vector3 point; public float reach; public System.Func<string> label; public System.Action use; }

        public GameAssets assets;
        [System.NonSerialized] public GameSettings settings; [System.NonSerialized] public PlayerShip ship; [System.NonSerialized] public InteriorWalker walker; [System.NonSerialized] public CameraRig rig; [System.NonSerialized] public Hud hud; [System.NonSerialized] public Menus menus; [System.NonSerialized] public AudioDirector audioDirector;
        [System.NonSerialized] public WorldEffects fx; [System.NonSerialized] public ShipEffects shipFx; [System.NonSerialized] public SolarSystemView view; [System.NonSerialized] public AsteroidField field; [System.NonSerialized] public Station station; [System.NonSerialized] public Docking docking; CockpitDisplays displays;
        public readonly List<NavTarget> targets = new List<NavTarget>(); public NavTarget target; public Vector2 stick;
        public bool Ready { get; private set; } public bool Started { get; private set; } public bool Paused { get; private set; } public bool FreeLooking { get; private set; } public float LoadSeconds { get; private set; } public string Prompt { get; private set; }
        /// <summary>When set, replaces the keyboard and mouse (automated playtests).</summary>
        public System.Func<GameInput> automation;
        readonly List<Usable> usables = new List<Usable>(); Bounds seatBlock; UniversalRenderPipelineAsset pipeline; Bloom bloom; float seatedAt = -99, cabinTarget = 1, stickLag; bool wasBeam; Canvas loading; Image bar; Text barText; Vector3 startOffset; float fireSound; bool switching;
        public bool Seated => rig.mode == ViewMode.Cockpit || rig.mode == ViewMode.Chase || (rig.mode == ViewMode.Inspect && seated); bool seated; public bool Piloting => Started && seated;

        void Awake()
        {
            System.Threading.Thread.CurrentThread.CurrentCulture = System.Globalization.CultureInfo.InvariantCulture;
            Physics.simulationMode = SimulationMode.Script; Physics.autoSyncTransforms = false; Time.timeScale = 1; Ui.ResetStatics(); Ui.Assets = assets; settings = GameSettings.Load(); Application.targetFrameRate = -1;
            var args = System.Environment.GetCommandLineArgs(); if (args.Any(a => a.StartsWith("-hs"))) gameObject.AddComponent<Dev.AutoPlaytest>().Init(this, args);
            gameObject.AddComponent<Dev.PerfOverlay>().Init(this); StartCoroutine(Load());
        }

        // ------------------------------------------------------------------ loading
        IEnumerator Load()
        {
            float t0 = Time.realtimeSinceStartup;
            loading = Ui.Overlay("Loading", 100); Ui.Fill(Ui.Box(loading.transform, new Color(0.008f, 0.01f, 0.014f))); Ui.Place(Ui.Label(loading.transform, "HUMANITY SCATTERED", 54, Tone.Text, TextAnchor.MiddleCenter, Ui.Face.Bold), new Vector2(.5f, .5f), new Vector2(0, 40), new Vector2(1000, 60)); Ui.Place(Ui.Box(loading.transform, Tone.Line), new Vector2(.5f, .5f), new Vector2(0, -12), new Vector2(520, 3)); bar = Ui.Place(Ui.Box(loading.transform, Tone.Accent), new Vector2(.5f, .5f), new Vector2(-260, -12), new Vector2(0, 3), new Vector2(0, .5f)); barText = Ui.Place(Ui.Label(loading.transform, "", 18, Tone.Dim, TextAnchor.MiddleCenter, Ui.Face.Mono), new Vector2(.5f, .5f), new Vector2(0, -40), new Vector2(700, 24));
            var tempCam = new GameObject("Loading camera").AddComponent<Camera>(); tempCam.clearFlags = CameraClearFlags.SolidColor; tempCam.backgroundColor = Color.black; tempCam.cullingMask = 0;
            ApplySettings(); yield return null;

            ModelLibrary.Init(assets); StationModels.Register(); AsteroidField.RegisterModels();
            var jobs = new List<(string id, int lod)> { (assets.starterShip.hullModel, 0), (assets.starterShip.hullModel, 1) };
            foreach (var id in assets.modules.SelectMany(m => m.parts).Select(p => p.model).Concat(assets.components.Select(c => c.model)).Where(m => !string.IsNullOrEmpty(m)).Distinct()) jobs.Add((id, 0));
            foreach (var id in Station.ModelIds.Concat(Enumerable.Range(0, AsteroidField.Variants).Select(AsteroidField.ModelId))) for (int l = 0; l < ModelLibrary.Get(id).lods; l++) jobs.Add((id, l));
            var active = new List<(string id, int lod, VoxelBuild b)>(); int started = 0, done = 0;
            while (done < jobs.Count)
            {
                while (active.Count < 5 && started < jobs.Count) { var j = jobs[started++]; active.Add((j.id, j.lod, ModelLibrary.Begin(j.id, j.lod))); }
                for (int i = active.Count - 1; i >= 0; i--) if (active[i].b.Poll()) { ModelLibrary.Store(active[i].id, active[i].lod, active[i].b.Result); active.RemoveAt(i); done++; }
                Progress(0.9f * done / jobs.Count, done < 3 ? "LAYING THE KEEL" : done < jobs.Count * 0.6f ? "ASSEMBLING KESSLER 7" : "SCATTERING THE BELT"); yield return null;
            }
            Progress(0.93f, "LIGHTING BARNARD'S STAR"); yield return null;
            if (automation != null) Debug.Log("[HS] Triangles: " + string.Join(", ", jobs.Select(j => $"{ModelLibrary.Key(j.id, j.lod)} {ModelLibrary.Model(j.id, j.lod).triangles / 1000f:0.0}k")));
            BuildWorld();
            // As many tiles per frame as this GPU manages in about 60 ms.
            rig.cam.enabled = false; int tiles = 4; Debug.Log($"[HS] World built after {Time.realtimeSinceStartup - t0:0.0} s, baking {view.BakeStepsLeft} tiles"); float report = Time.realtimeSinceStartup + 3; while (!view.BakeSome(tiles)) { if (Time.realtimeSinceStartup > report) { report += 5; Debug.Log($"[HS] Baking: {view.BakeStepsLeft} tiles left, {tiles} per frame, frame {Time.unscaledDeltaTime * 1000:0} ms"); } Progress(0.93f + 0.07f * view.BakeProgress, "LIGHTING BARNARD'S STAR"); yield return null; tiles = Mathf.Clamp(Time.unscaledDeltaTime < 0.045f ? tiles + 2 : tiles * 2 / 3, 1, 96); }
            rig.cam.enabled = true; Destroy(tempCam.gameObject); LoadSeconds = Time.realtimeSinceStartup - t0; Progress(1, "READY");
            for (int i = 0; i < 3; i++) yield return null; // let first-use shader and texture uploads happen behind the loading screen
            Destroy(loading.gameObject); hud.FadeTo(0); Ready = true; Debug.Log($"[HS] Loaded in {LoadSeconds:0.0} s on {SystemInfo.graphicsDeviceName}, {jobs.Count} models");
        }

        void Progress(float f, string s) { ((RectTransform)bar.transform).sizeDelta = new Vector2(520 * f, 3); barText.text = s; }

        void BuildWorld()
        {
            var sys = assets.system; double3 at = sys.OutpostPosition; WorldSpace.Reset(at);
            view = Child<SolarSystemView>("Barnard system"); view.Build(sys, assets, settings.quality == Quality.Low ? 512 : 1024);
            field = Child<AsteroidField>("Asteroids"); field.Init(sys.belt, assets, at, 620);
            station = Child<Station>(sys.outpost.displayName); var rock = new Material(ModelLibrary.LitMaterial(0.036f)) { name = "Captured asteroid" }; rock.SetFloat("_VoxelLook", 0.25f); rock.SetFloat("_PatternScale", 0.2f);
            // The pad looks 60 degrees off the star: approaching ships see it lit from the side.
            station.Build(sys.outpost, at, Quaternion.LookRotation(new Vector3(-0.5f, 0, 0.866f)), assets, rock);
            var decal = new Material(assets.decal); decal.SetTexture("_Tex", assets.decals); decal.SetColor("_Color", Color.white); Decals.ForStation(station.transform, decal);

            ship = Child<PlayerShip>("Wayfarer"); ship.Build(assets.starterShip, assets); Decals.ForShip(ship.transform, decal); LoadTuning();
            walker = new InteriorWalker(ship); rig = Child<CameraRig>("Camera"); rig.Init(ship, walker); audioDirector = Child<AudioDirector>("Sound"); audioDirector.Init(assets, rig.gameObject);
            shipFx = ship.gameObject.AddComponent<ShipEffects>(); shipFx.Init(ship, assets); fx = Child<WorldEffects>("Effects"); fx.Init(assets, field, station); docking = new Docking(ship, station);

            foreach (var b in view.bodies) { bool star = b.def.kind == BodyKind.Star; targets.Add(new NavTarget { name = b.def.displayName, kind = star ? "RED DWARF" : "ROCKY PLANET", body = b.def, position = b.position, radius = b.radius, arrival = b.radius * (star ? 2.2 : 1.1), description = b.def.description }); }
            targets.Add(new NavTarget { name = sys.outpost.displayName, kind = "MINING OUTPOST", position = at, radius = 45, arrival = 2600, description = sys.outpost.description + "\n\n" + sys.belt.displayName + ": " + sys.belt.description }); target = targets[targets.Count - 1];

            var vol = Child<Volume>("Post processing"); vol.isGlobal = true; var p = ScriptableObject.CreateInstance<VolumeProfile>(); vol.profile = p;
            bloom = p.Add<Bloom>(true); bloom.threshold.value = 1.05f; bloom.intensity.value = 0.55f; bloom.scatter.value = 0.62f; bloom.highQualityFiltering.value = false; var tone = p.Add<Tonemapping>(true); tone.mode.value = TonemappingMode.ACES; var vig = p.Add<Vignette>(true); vig.intensity.value = 0.22f; vig.smoothness.value = 0.5f; var col = p.Add<ColorAdjustments>(true); col.postExposure.value = 0.35f; col.contrast.value = 6; col.saturation.value = 4;
            hud = Child<Hud>("Interface"); hud.Init(this); menus = Child<Menus>("Menus"); menus.Init(this); displays = ship.gameObject.AddComponent<CockpitDisplays>(); displays.Init(this);
            BuildUsables(); Wire(); ApplySettings(); FindStart(); PlaceAtStart(); rig.mode = ViewMode.Inspect; rig.inspectDistance = 21; rig.inspectPitch = 7; rig.inspectLift = 3.2f;
        }

        T Child<T>(string n) where T : Component { var g = new GameObject(n); g.transform.SetParent(transform, false); return g.AddComponent<T>(); }

        void Wire()
        {
            WorldSpace.Shifted += ship.OnShift; WorldSpace.Shifted += rig.OnShift; WorldSpace.Shifted += fx.OnShift; WorldSpace.Shifted += docking.OnShift;
            ship.Impact += (v, p) => { rig.Shake(Mathf.Clamp(v * 0.03f, 0.15f, 1)); audioDirector.Play("hull_thud", Mathf.Clamp(v * 0.05f, 0.3f, 1)); if (v > 6) fx.ImpactAt(p, (ship.transform.position - p).normalized, Mathf.Clamp(v * 0.04f, 0.4f, 1.4f), true); if (v > 18) { audioDirector.Play("alert", 0.4f); hud.Message("COLLISION. REDUCE SPEED"); } };
            ship.CruiseChanged += (a, b) => { if (b == CruiseState.Spooling) audioDirector.Play("cruise_spool", 0.6f); else if (b == CruiseState.Active) { audioDirector.Play("cruise_enter", 0.8f); rig.Shake(0.8f); } else if (a == CruiseState.Active) { audioDirector.Play("cruise_exit", 0.7f); rig.Shake(0.5f); } };
            docking.Changed += s => { if (s == DockState.Guided) audioDirector.Play("comm", 0.5f); if (s == DockState.Departing) { audioDirector.Play("dock_clamp", 0.7f, 0.9f); fx.Vapour(ship.transform.position - ship.transform.up * 1.2f, -ship.transform.up * 2, 1, 20); } };
            docking.Clamped += () => { rig.Shake(0.45f); audioDirector.Play("dock_clamp", 0.9f); hud.Message("DOCKED AT KESSLER 7, PAD 01"); for (int i = -1; i <= 1; i += 2) fx.Vapour(ship.transform.TransformPoint(new Vector3(1.3f * i, -1.2f, 0)), ship.transform.right * i * 2.5f, 1.2f, 14); };
            walker.Footstep += _ => audioDirector.Step(); fx.Hit += (p, size) => { float d = Vector3.Distance(p, rig.transform.position); audioDirector.Play("impact_rock", Mathf.Clamp01(60 / (60 + d)) * 0.35f * size); }; Ui.Clicked += () => audioDirector.Play("click", 0.4f);
        }

        void BuildUsables()
        {
            var d = ship.def; seatBlock = new Bounds(d.seatPosition + new Vector3(0, 0.6f, -0.05f), new Vector3(0.56f, 1.2f, 0.62f)); walker.blockers.Add(seatBlock);
            usables.Add(new Usable { point = d.seatPosition + new Vector3(0, 0.85f, 0), reach = 1.75f, label = () => "Take the pilot seat", use = SitDown });
            usables.Add(new Usable { point = new Vector3(-1.75f, 1.15f, 0.55f), reach = 1.35f, label = () => docking.State != DockState.Docked ? "Docking hatch: no seal outside, locked" : station.gangwayExtend < 1 ? "Docking hatch: gangway extending" : ship.hatchTarget > 0 ? "Close the hatch" : "Open the hatch", use = () => { if (docking.State == DockState.Docked && station.gangwayExtend >= 1 && walker.position.x > -1.7f) { ship.hatchTarget = 1 - ship.hatchTarget; audioDirector.Play("hatch", 0.8f); } else audioDirector.Play("ui_deny", 0.4f); } });
            usables.Add(new Usable { point = new Vector3(-7.4f, 1.1f, 0.55f), reach = 1.7f, label = () => "Station interior sealed: crew only", use = () => { audioDirector.Play("ui_deny", 0.4f); hud.Message("KESSLER 7: INNER LOCK CLOSED TO VISITING CREWS"); } });
            usables.Add(new Usable { point = new Vector3(1.35f, 0.75f, 2.5f), reach = 1.5f, label = () => cabinTarget > 0.5f ? "Dim the cabin lights" : "Turn up the cabin lights", use = () => { cabinTarget = cabinTarget > 0.5f ? 0.16f : 1; audioDirector.Play("lights", 0.5f); } });
        }

        void FindStart()
        {
            // First clear spot, about 1.7 km out, with an open line to the outpost. The field is deterministic, so this always gives the same place.
            field.Prime(station.position); double3 best = 0;
            for (int i = 0; i < 60; i++)
            {
                float a = 100 + (i % 12) * 2.5f * (i % 2 == 0 ? 1 : -1), h = 60 + 45 * (i / 12); var o = new Vector3(-Mathf.Cos(a * Mathf.Deg2Rad), 0, Mathf.Sin(a * Mathf.Deg2Rad)) * 1650 + Vector3.up * h; var w = station.position + (double3)(float3)o;
                if (i == 0) best = (double3)(float3)o; if (field.Clearance(w) < 90) continue; Vector3 from = WorldSpace.ToLocal(w); Vector3 to = station.transform.position - from; if (field.Raycast(from, to.normalized, to.magnitude - 200).any) continue; best = (double3)(float3)o; break;
            }
            startOffset = (Vector3)(float3)best;
        }

        void PlaceAtStart()
        {
            var look = Quaternion.LookRotation(-startOffset + Vector3.up * 40) * Quaternion.Euler(0, 7, 4); ship.controlsLocked = false; ship.hatchTarget = 0; ship.Teleport(station.position + (double3)(float3)startOffset, look); station.Tick(0); field.Prime(ship.WorldPosition);
            walker.position = ship.def.wakePosition; walker.yaw = ship.def.wakeYaw; walker.pitch = 4; rig.SnapChase(); seated = false; target = targets[targets.Count - 1]; stick = Vector2.zero;
        }

        public void Restart() { if (docking.State != DockState.None) docking = NewDocking(); menus.ShowBench(false); PlaceAtStart(); rig.mode = ViewMode.Walking; hud.FadeTo(1, true); hud.FadeTo(0); }
        Docking NewDocking() { WorldSpace.Shifted -= docking.OnShift; var d = new Docking(ship, station); WorldSpace.Shifted += d.OnShift; return d; }

        public void Begin()
        {
            if (Started) return; Started = true; menus.CloseTitle(); rig.mode = ViewMode.Walking; rig.inspectPitch = 20; rig.inspectLift = 0.35f; hud.FadeTo(1, true); hud.FadeTo(0); audioDirector.Play("lights", 0.4f); hud.Message("SHIP COMPUTER: DRIFTING NEAR KESSLER 7. ALL SYSTEMS NOMINAL", 7);
        }

        // ------------------------------------------------------------------ frame
        void Update()
        {
            if (!Ready) return; var i = automation != null ? automation() : GameInput.Read(); float dt = Paused ? 0 : Mathf.Min(Time.deltaTime, 0.05f);
            if (!Started) { rig.inspectYaw = -34 + 9 * Mathf.Sin(Time.time * 0.12f); if (i.pause && automation == null) Quit(); else if (i.any && hud.FadeLevel < 0.4f) Begin(); }
            else HandleKeys(i);
            Cursor.lockState = Started && !Paused && !menus.NeedsCursor && Application.isFocused ? CursorLockMode.Locked : CursorLockMode.None; Cursor.visible = !Started || Paused || menus.NeedsCursor;
            if (Started && !Paused) Steer(i, dt); else ship.input = default;

            TravelRules(); docking.Tick(dt); ship.Tick(dt); station.Tick(dt); if (docking.State != DockState.Docked) ship.hatchTarget = 0; shipFx.clamped = docking.State == DockState.Docked;
            bool walking = Started && !seated; walker.gangwayOpen = docking.State == DockState.Docked && station.gangwayExtend >= 1 && ship.hatchOpen > 0.92f;
            if (walking && !Paused && !rig.Transitioning && !menus.NeedsCursor) walker.Tick(i.move, new Vector2(i.look.x, -i.look.y) * 2.1f * settings.sensitivity, dt); else walker.velocity = Vector3.zero;
            ship.TickDoors(walker.position, walking, dt, (d, open) => audioDirector.Play("door", 0.45f, open ? 1 : 0.94f)); ship.CabinLight = Mathf.MoveTowards(ship.CabinLight, cabinTarget, dt * 2.2f);
            rig.baseFov = settings.fov; rig.Tick(dt); Weapons(i, dt); view.Tick(rig.cam); field.Tick(rig.cam, dt, ship.WorldPosition, ship.cruise == CruiseState.Active ? ship.cruiseSpeed : 0);
            shipFx.Tick(rig.cam, dt); fx.ShowApproach(docking.State == DockState.Guided, default); fx.Tick(rig.cam, dt, ship.Velocity, ship.cruise == CruiseState.Active, Paused);
            audioDirector.Tick(ship, rig, walker, (float)DistanceTo(targets[targets.Count - 1]), Paused, Time.unscaledDeltaTime); Interact(i, walking); displays.Tick(); menus.Tick(); hud.Tick();
            if (i.screenshot) { var f = Path.Combine(Application.persistentDataPath, $"screenshot-{System.DateTime.Now:yyyyMMdd-HHmmss}.png"); ScreenCapture.CaptureScreenshot(f); hud.Message("SAVED " + f); }
        }

        void HandleKeys(in GameInput i)
        {
            if (i.pause) { if (menus.MapOpen) ToggleMap(); else if (menus.BenchOpen) menus.ShowBench(false); else if (menus.TuneOpen) menus.ToggleTune(); else if (menus.HelpOpen && !Paused) menus.ToggleHelp(); else SetPaused(!Paused); }
            if (Paused) return; if (i.help) menus.ToggleHelp(); if (i.map) ToggleMap(); if (i.bench) menus.ShowBench(!menus.BenchOpen); if (i.tune) menus.ToggleTune(); if (i.lights) { shipFx.headlights = !shipFx.headlights; audioDirector.Play("lights", 0.5f); }
            if (!seated || menus.MapOpen) return;
            if (i.target) { int k = targets.IndexOf(target); SetTarget(targets[(k + 1) % targets.Count]); }
            if (i.view && rig.mode != ViewMode.Inspect && !switching) StartCoroutine(SwitchView()); if (i.dock) { bool ok = docking.State != DockState.None || docking.InRange; hud.Message(docking.Command()); if (!ok) audioDirector.Play("ui_deny", 0.4f); }
            if (i.cruise && !ship.controlsLocked) { if (ship.cruise == CruiseState.Off && ship.cruiseBlock == null && PathBlocked()) { hud.Message("CRUISE: PATH OBSTRUCTED. TURN CLEAR OF THE ROCKS"); audioDirector.Play("ui_deny", 0.4f); } else if (ship.cruise == CruiseState.Off && ship.cruiseBlock != null) { hud.Message("CRUISE LOCKED: " + ship.cruiseBlock); audioDirector.Play("ui_deny", 0.4f); } else ship.ToggleCruise(); }
            if (rig.mode == ViewMode.Chase && i.scroll != 0) rig.chaseDistance = Mathf.Clamp(rig.chaseDistance * Mathf.Pow(0.9f, i.scroll), 15, 70);
        }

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
            if (i.boost && !boostHeld && ship.performance.boost > 0 && ship.boostCharge > 0.05f && ship.cruise == CruiseState.Off && !ship.controlsLocked) { audioDirector.Play("boost_start", 0.6f); rig.Shake(0.4f); } boostHeld = i.boost;
        }
        bool boostHeld;

        void Weapons(in GameInput i, float dt)
        {
            var t = ship.turret; bool beam = false; Vector3 from = default, dir = default;
            if (t != null)
            {
                bool bench = menus.BenchOpen, live = Piloting && !menus.NeedsCursor && ship.cruise == CruiseState.Off && !ship.controlsLocked && !Paused; Vector3 aim;
                if (bench && menus.SweepTest) aim = ship.transform.TransformPoint(Quaternion.Euler(-18 - 16 * Mathf.Sin(Time.time * 1.1f), Time.time * 48, 0) * Vector3.forward * 500);
                else if (bench) aim = ship.transform.TransformPoint(new Vector3(0, 20, 500));
                else if (live) { Vector3 eye = rig.transform.position; dir = FreeLooking ? rig.transform.forward : ship.transform.rotation * Quaternion.Euler(-stick.y * 6 * (settings.invert ? -1 : 1), stick.x * 6, 0) * Vector3.forward; Vector3 s = rig.mode == ViewMode.Chase ? ship.transform.position + ship.transform.up * 3 : eye; float range = 900; if (Physics.Raycast(s + dir * 10, dir, out var h, 1400, 1)) range = h.distance + 10; else { var f = field.Raycast(s, dir, 1400); if (f.any) range = f.distance; } aim = s + dir * range; }
                else aim = ship.transform.TransformPoint(new Vector3(0, 2.9f, 400));
                t.Aim(aim, dt); bool trigger = dt > 0 && ((live && i.fire) || (bench && menus.FireTest)); var w = t.Weapon;
                if (t.TryFire(trigger, dt, out from, out dir))
                {
                    if (w.weapon == WeaponKind.Beam) beam = true;
                    else { dir = Quaternion.Euler(Random.insideUnitSphere * 0.12f) * dir; fx.Fire(from, dir * w.projectileSpeed + ship.Velocity, w.range); shipFx.MuzzleFlash(1); audioDirector.Play("cannon_" + Random.Range(1, 4), rig.mode == ViewMode.Chase ? 0.42f : 0.34f); rig.Shake(rig.mode == ViewMode.Cockpit ? 0.10f : 0.06f); }
                }
                fx.Beam(beam, from, dir, w ? w.range : 0, rig.cam, dt);
            }
            else fx.Beam(false, default, Vector3.forward, 0, rig.cam, dt);
            if (beam != wasBeam) { wasBeam = beam; audioDirector.Beam(beam); }
        }

        void TravelRules()
        {
            double3 p = ship.WorldPosition; Vector3 f = ship.transform.forward; double limit = ship.tuning.cruiseSpeed; bool drop = false; string block = null;
            foreach (var t in targets)
            {
                double3 rel = t.position - p; double d = math.length(rel), gap = d - t.radius - t.arrival; float toward = Vector3.Dot(f, (Vector3)(float3)(rel / d));
                if (t.body == null) { if (d < 1200) block = "TOO CLOSE TO " + t.name.ToUpperInvariant(); } else if (d - t.radius < t.radius * 0.35 && toward > -0.2f) block = "GRAVITY WELL";
                if (toward > 0.05f) { double pass = d * math.sqrt(math.max(0, 1 - toward * toward)); if (pass < (t.body == null ? 6000 : t.radius * 2.6)) limit = math.min(limit, math.max(240, gap * 0.55)); if (gap < 60 && ship.cruiseSpeed < 400 && pass < t.radius + t.arrival) { drop = true; } }
                if (t.body != null) { double floor = t.radius * 1.12; if (d < floor) { ship.transform.position += (Vector3)(float3)(-rel / d * (floor - d)); float3 n = (float3)(-rel / d); float into = math.dot(ship.state.velocity, n); if (into < 0) ship.state.velocity -= n * into; hud.Message(t.body.kind == BodyKind.Star ? "HEAT LIMIT: THE SHIP WILL NOT GO CLOSER" : "TERRAIN SAFETY: THIS SHIP IS NOT RATED FOR LANDING", 2); } }
            }
            if (ship.cruise == CruiseState.Active && field.viewScale > 0.3f && field.NearestGap < 30) { drop = true; hud.Message("CRUISE DROPPED: OBSTACLE"); }
            if (docking.State != DockState.None) block = "DOCKING"; else if (block == null && field.viewScale > 0.5f && field.NearestGap < 25) block = "ROCKS TOO CLOSE"; ship.cruiseBlock = block; ship.cruiseLimit = (float)limit; ship.cruiseMustDrop = drop || block != null;
        }

        bool PathBlocked()
        {
            Transform s = ship.transform; foreach (var o in new[] { Vector3.zero, s.right * 14, -s.right * 14, s.up * 14, -s.up * 14 }) if (field.Raycast(s.position + o, s.forward, 4500).any || Physics.Raycast(s.position + o + s.forward * 12, s.forward, 4500, 1)) return true; return false;
        }

        void Interact(in GameInput i, bool walking)
        {
            Prompt = null;
            if (walking && !Paused && !menus.NeedsCursor && !rig.Transitioning)
            {
                Usable best = null; float score = 0.62f; Vector3 eye = walker.EyePosition, f = walker.Look * Vector3.forward; foreach (var u in usables) { Vector3 d = u.point - eye; if (new Vector2(d.x, d.z).magnitude > u.reach) continue; float s = Vector3.Dot(d.normalized, f); if (s > score) { score = s; best = u; } }
                if (best != null) { Prompt = "[F]  " + best.label(); if (i.interact) { hud.Prompt(Prompt); best.use(); return; } }
            }
            else if (seated && !Paused && !menus.NeedsCursor)
            {
                if (i.interact && !rig.Transitioning) StandUp(); else if (Time.time - seatedAt < 9 && !ship.controlsLocked && docking.State == DockState.None && Mathf.Abs(ship.throttle) < 0.02f) Prompt = "[W]  Throttle up      Mouse steers      [F1]  All controls";
            }
            hud.Prompt(Prompt);
        }

        public void SitDown() { seated = true; seatedAt = Time.time; stick = Vector2.zero; rig.Sit(true); audioDirector.Play("seat", 0.7f); }
        public void StandUp()
        {
            if (menus.BenchOpen) return; if (ship.cruise != CruiseState.Off) { hud.Message("LEAVE CRUISE BEFORE STANDING UP"); return; }
            seated = false; walker.position = ship.def.standUpPosition; walker.yaw = 180; walker.pitch = 6; walker.velocity = Vector3.zero; rig.Sit(false); audioDirector.Play("seat", 0.6f, 0.92f); if (docking.State != DockState.Docked) hud.Message("FLIGHT ASSIST HOLDING POSITION");
        }

        // ------------------------------------------------------------------ services for the interface
        public void SetTarget(NavTarget t) { target = t; audioDirector.Play("ui_move", 0.4f); }
        public double DistanceTo(NavTarget t) => math.max(0, math.length(t.position - ship.WorldPosition) - (t.body != null ? t.radius : 0));
        public Vector3 DirectionTo(NavTarget t) => (Vector3)(float3)math.normalize(t.position - ship.WorldPosition);
        /// <summary>A Unity-space point in the target's direction, safe for projection at any distance.</summary>
        public Vector3 ViewPoint(NavTarget t) { double3 r = t.position - WorldSpace.ToWorld(rig.transform.position); double d = math.length(r); return rig.transform.position + (Vector3)(float3)(d > 20000 ? r / d * 20000 : r); }
        public float ScreenRadius(NavTarget t) { double d = math.max(1, math.length(t.position - WorldSpace.ToWorld(rig.transform.position))); return Mathf.Min(2000, (float)(t.radius / d) / Mathf.Tan(rig.cam.fieldOfView * Mathf.Deg2Rad / 2) * 540); }
        public void ToggleMap() { menus.ShowMap(!menus.MapOpen); audioDirector.Play(menus.MapOpen ? "ui_ok" : "ui_move", 0.35f); }
        public void SetPaused(bool p) { if (Paused == p) return; Paused = p; Time.timeScale = p ? 0 : 1; menus.ShowPause(p); if (!p) settings.Save(); }
        public void Quit() { settings?.Save(); Application.Quit(); }
        void OnApplicationFocus(bool f) { if (!f && Started && automation == null && !Paused) SetPaused(true); }

        public void ApplySettings()
        {
            QualitySettings.vSyncCount = settings.vsync ? 1 : 0; if (pipeline == null || pipelineQuality != settings.quality) { pipelineQuality = settings.quality; pipeline = Instantiate(assets.pipelines[(int)settings.quality]); QualitySettings.renderPipeline = pipeline; }
            QualitySettings.lodBias = settings.quality == Quality.High ? 2 : settings.quality == Quality.Medium ? 1.1f : 0.7f; pipeline.msaaSampleCount = settings.msaa; pipeline.renderScale = settings.renderScale; pipeline.shadowDistance = settings.shadows == 0 ? 0 : settings.shadows == 1 ? 130 : 260; if (bloom) bloom.active = settings.bloom;
            if (view && view.Sun) view.Sun.shadows = settings.shadows == 0 ? LightShadows.None : LightShadows.Soft; if (audioDirector) { audioDirector.effects = settings.effects; audioDirector.music = settings.music; } if (rig) rig.shakeScale = settings.shake;
        }
        Quality pipelineQuality;

        static string TuningPath => Path.Combine(Application.persistentDataPath, "flight-tuning.json");
        public void SaveTuning() { File.WriteAllText(TuningPath, JsonUtility.ToJson(ship.tuning, true)); hud.Message("FLIGHT TUNING SAVED"); }
        public void ResetTuning() { if (File.Exists(TuningPath)) File.Delete(TuningPath); ship.ApplyTuning(ship.def.flight.values); }
        void LoadTuning() { if (!File.Exists(TuningPath) || automation != null) return; try { object v = ship.tuning; JsonUtility.FromJsonOverwrite(File.ReadAllText(TuningPath), v); ship.ApplyTuning((FlightValues)v); } catch (System.Exception e) { Debug.LogWarning("Flight tuning ignored: " + e.Message); } }
    }
}
