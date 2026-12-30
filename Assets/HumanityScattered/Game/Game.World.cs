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
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace HumanityScattered
{
    /// <summary>Loading, saved games, the active ship and jumps between systems.</summary>
    public sealed partial class Game
    {
        static bool forceNew; bool worldReady, hadSave; float nextSave; Canvas loading; Image bar; Text barText; Vector3 startOffset;
        int PlanetTexture => settings.quality == Quality.Low ? 512 : 1024;

        // ------------------------------------------------------------------ loading
        IEnumerator Load()
        {
            float t0 = Time.realtimeSinceStartup; WorldSpace.Reset(0);
            loading = Ui.Overlay("Loading", 100); Ui.Fill(Ui.Box(loading.transform, new Color(0.008f, 0.01f, 0.014f))); Ui.Place(Ui.Label(loading.transform, "HUMANITY SCATTERED", 54, Tone.Text, TextAnchor.MiddleCenter, Ui.Face.Bold), new Vector2(.5f, .5f), new Vector2(0, 40), new Vector2(1000, 60)); Ui.Place(Ui.Box(loading.transform, Tone.Line), new Vector2(.5f, .5f), new Vector2(0, -12), new Vector2(520, 3)); bar = Ui.Place(Ui.Box(loading.transform, Tone.Accent), new Vector2(.5f, .5f), new Vector2(-260, -12), new Vector2(0, 3), new Vector2(0, .5f)); barText = Ui.Place(Ui.Label(loading.transform, "", 18, Tone.Dim, TextAnchor.MiddleCenter, Ui.Face.Mono), new Vector2(.5f, .5f), new Vector2(0, -40), new Vector2(700, 24));
            var tempCam = new GameObject("Loading camera").AddComponent<Camera>(); tempCam.clearFlags = CameraClearFlags.SolidColor; tempCam.backgroundColor = Color.black; tempCam.cullingMask = 0;
            ApplySettings(); yield return null;

            save = forceNew ? null : SaveData.Read(SavePath); forceNew = false; hadSave = save != null && assets.FindSystem(save.system) && save.ships.All(s => assets.Ship(s.id)); if (!hadSave) save = SaveData.New(assets.starterShip.id, assets.system.id);
            save.cargo.RemoveAll(c => !assets.Commodity(c.id)); save.aboard.RemoveAll(i => !assets.Module(i.module)); markets = new Markets(save, assets.Sites, assets.systems); var sys = assets.FindSystem(save.system); var hull = assets.Ship(save.activeShip);
            ModelCache.Salt = (uint)Animator.StringToHash(typeof(ModelCache).Module.ModuleVersionId.ToString()); ModelCache.Folder = System.IO.Path.Combine(Application.persistentDataPath, "models"); ModelLibrary.Init(assets); StationModels.Register(); AsteroidField.RegisterModels(); foreach (var s in assets.Sites) ConcourseKit.Register(s);
            var hardware = assets.modules.SelectMany(m => m.parts).Select(p => p.model).Concat(assets.components.Select(c => c.model)).Where(m => !string.IsNullOrEmpty(m)).Distinct().SelectMany(m => Enumerable.Range(0, ModelLibrary.Get(m).lods).Select(l => (m, l)));
            var jobs = SystemWorld.Models(sys).Concat(HullModels(hull)).Concat(hardware).Concat(assets.commodities.Select(c => (c.model, 0))).Concat(assets.npcShips.SelectMany(HullModels)).Concat(Boarding.Models(assets)).ToList(); yield return LoadModels(jobs, (f, n) => Progress(0.9f * f, f < 0.1f ? "LAYING THE KEEL" : f < 0.7f ? "OPENING THE PORTS" : "SCATTERING THE BELT"));
            Progress(0.93f, "LIGHTING " + sys.star.displayName.ToUpperInvariant()); yield return null;
            if (automation != null) Debug.Log("[HS] Triangles: " + string.Join(", ", jobs.Select(j => $"{ModelLibrary.Key(j.Item1, j.Item2)} {ModelLibrary.Model(j.Item1, j.Item2).triangles / 1000f:0.0}k")));

            Debug.Log($"[HS] Models after {Time.realtimeSinceStartup - t0:0.0} s"); world = Child<SystemWorld>(sys.displayName); yield return world.Build(sys, save, assets, PlanetTexture); Debug.Log($"[HS] Model cache: {ModelCache.Hits} read, {ModelCache.Misses} built"); BuildCore(hull); EnterWorld(); PlaceFromSave();
            rig.mode = ViewMode.Inspect; rig.inspectDistance = ship.def.chaseDistance * 0.84f; rig.inspectPitch = 7; rig.inspectLift = 3.2f;
            // As many tiles per frame as this GPU manages in about 60 ms.
            rig.cam.enabled = false; int tiles = 4; Debug.Log($"[HS] World built after {Time.realtimeSinceStartup - t0:0.0} s, baking {view.BakeStepsLeft} tiles"); while (!view.BakeSome(tiles)) { Progress(0.93f + 0.07f * view.BakeProgress, "LIGHTING " + sys.star.displayName.ToUpperInvariant()); yield return null; tiles = Mathf.Clamp(Time.unscaledDeltaTime < 0.045f ? tiles + 2 : tiles * 2 / 3, 1, 96); }
            rig.cam.enabled = true; Destroy(tempCam.gameObject); LoadSeconds = Time.realtimeSinceStartup - t0; Progress(1, "READY");
            for (int i = 0; i < 3; i++) yield return null; // let first-use shader and texture uploads happen behind the loading screen
            Destroy(loading.gameObject); menus.ShowTitle(hadSave, save); hud.FadeTo(0); Ready = true; Debug.Log($"[HS] Loaded in {LoadSeconds:0.0} s on {SystemInfo.graphicsDeviceName}, {jobs.Count} models");
        }

        void Progress(float f, string s) { ((RectTransform)bar.transform).sizeDelta = new Vector2(520 * f, 3); barText.text = s; }

        /// <summary>The models of a hull: one for small ships, several sections for large ones.</summary>
        static IEnumerable<(string, int)> HullModels(ShipDefinition d) { foreach (var id in d.sections.Select(q => q.modelId).Append(d.hullModel).Where(m => !string.IsNullOrEmpty(m)).Distinct()) for (int l = 0; l < ModelLibrary.Get(id).lods; l++) yield return (id, l); }

        /// <summary>Builds the models that are not in the library yet, a few at a time.</summary>
        internal static IEnumerator LoadModels(IEnumerable<(string id, int lod)> want, System.Action<float, int> progress = null, int atOnce = 5, System.Func<bool> stop = null)
        {
            // With a way to stop it is work beside the game: what has begun is finished, nothing new is started, and the game's clock does not wait for it.
            var jobs = want.Distinct().Where(j => ModelLibrary.Model(j.id, j.lod) == null).ToList(); var active = new List<(string id, int lod, VoxelBuild b)>(); int started = 0, done = 0; if (jobs.Count == 0) yield break; if (stop == null) GameClock.LoadBegins();
            while (done < jobs.Count)
            {
                if (stop != null && stop()) { if (active.Count == 0) yield break; started = jobs.Count; }
                while (active.Count < atOnce && started < jobs.Count) { var j = jobs[started++]; active.Add((j.id, j.lod, ModelLibrary.Begin(j.id, j.lod))); }
                for (int i = active.Count - 1; i >= 0; i--) if (active[i].b.Poll()) { ModelLibrary.Store(active[i].id, active[i].lod, active[i].b.Result); active.RemoveAt(i); done++; }
                progress?.Invoke(done / (float)jobs.Count, jobs.Count); yield return null;
            }
            if (stop == null) GameClock.LoadEnds();
        }

        T Child<T>(string n) where T : Component { var g = new GameObject(n); g.transform.SetParent(transform, false); return g.AddComponent<T>(); }

        void BuildCore(ShipDefinition hull)
        {
            walker = null; rig = Child<CameraRig>("Camera"); fold = Child<FoldDrive>("Fold drive"); fold.Init(assets); audioDirector = Child<AudioDirector>("Sound"); audioDirector.Init(assets, rig.gameObject); fx = Child<WorldEffects>("Effects"); fx.Init(assets); InitCombat(); tools = new ShipTools(this); BuildShip(hull); rig.Init(ship, walker);
            var vol = Child<Volume>("Post processing"); vol.isGlobal = true; var p = ScriptableObject.CreateInstance<VolumeProfile>(); vol.profile = p;
            bloom = p.Add<Bloom>(true); bloom.threshold.value = 1.05f; bloom.intensity.value = 0.55f; bloom.scatter.value = 0.62f; bloom.highQualityFiltering.value = false; var tone = p.Add<Tonemapping>(true); tone.mode.value = TonemappingMode.ACES; var vig = p.Add<Vignette>(true); vig.intensity.value = 0.22f; vig.smoothness.value = 0.5f; var col = p.Add<ColorAdjustments>(true); col.postExposure.value = 0.35f; col.contrast.value = 6; col.saturation.value = 4;
            hud = Child<Hud>("Interface"); hud.Init(this); menus = Child<Menus>("Menus"); menus.Init(this); InitCompanion(); displays = ship.gameObject.AddComponent<CockpitDisplays>(); displays.Init(this);
            WorldSpace.Shifted += OnShift; walker.Footstep += _ => audioDirector.ship.Step(this); Ui.Clicked += () => audioDirector.Play("ui.click"); fold.Changed += OnFold;
            fx.Hit += audioDirector.places.RockHit; ApplySettings();
        }

        void OnShift(Vector3 d) { ship.OnShift(d); traffic.OnShift(d); rig.OnShift(d); fx.OnShift(d); audioDirector.OnShift(d); foreach (var s in world.stations) s.transform.position += d; if (world.surface) world.surface.OnShift(); }

        /// <summary>Connects everything that stays to a newly built system.</summary>
        void EnterWorld() { worldReady = true; docking.Listen(world.Nearest(ship.WorldPosition)); fx.SetWorld(world); target = targets.LastOrDefault(t => t.station) ?? targets[0]; tools.NewSystem(); Locked = null; calls.Clear(); FitCombat(!fitted); fitted = true; traffic.NewSystem(); hiding.NewSystem(); hud.NewSystem(); menus.NewSystem(); if (view.Sun) view.Sun.shadows = settings.shadows == 0 ? LightShadows.None : LightShadows.Soft; }

        bool fitted;

        // ------------------------------------------------------------------ the active ship
        void BuildShip(ShipDefinition d)
        {
            if (ship) { ship.gameObject.SetActive(false); Destroy(ship.gameObject); } if (docking != null) docking.Reset();
            ship = Child<PlayerShip>(d.displayName); ship.Build(d, assets); if (world && world.decal) Decals.ForShip(ship, world.decal); LoadTuning(); RestoreHardware();
            if (walker == null) walker = new InteriorWalker(ship); else walker.Board(ship); shipFx = ship.gameObject.AddComponent<ShipEffects>(); shipFx.Init(ship, assets); docking = new Docking(ship); tools.Refit(); ship.hardware.Changed += tools.Refit; ship.hardware.Changed += () => FitCombat(false); FitCombat(true); fighter.Body.shield = fighter.Body.shieldMax; ShowCargo();
            ship.Impact += (v, p) => { rig.Shake(Mathf.Clamp(v * 0.03f, 0.15f, 1)); audioDirector.ship.Hit(v, p); if (v > 6) fx.ImpactAt(p, (ship.transform.position - p).normalized, Mathf.Clamp(v * 0.04f, 0.4f, 1.4f), true); if (v > 18) { hud.Message("COLLISION. REDUCE SPEED"); Speak("collision"); } };
            ship.CruiseChanged += (a, b) => { if (a == CruiseState.Active && !ship.Placing) LeaveCruise(); audioDirector.ship.Cruise(a, b); if (b == CruiseState.Active) { rig.Shake(0.8f); Speak("cruise_on"); } else if (a == CruiseState.Active) { rig.Shake(0.5f); if (!ship.Placing) Speak("cruise_off"); } };
            docking.Changed += s => { if (s == DockState.Guided || s == DockState.Landing && docking.InTransit) { audioDirector.Play("ui.comm"); if (s == DockState.Landing) Speak("docking"); } if (s == DockState.Departing) { Speak("undocked"); fx.Vapour(ship.transform.position - ship.transform.up * 1.2f, -ship.transform.up * 2, 1, 20); menus.ResetLab(); } if (s == DockState.Docked || s == DockState.Departing) BuildUsables(); };
            docking.Clamped += () => { var st = station; rig.Shake(0.45f); hud.Message($"{(st.OnSurface ? "LANDED" : "DOCKED")} AT {st.site.shortName}, {st.site.padName}"); for (int i = -1; i <= 1; i += 2) fx.Vapour(ship.transform.TransformPoint(new Vector3(1.3f * i, -1.2f, 0)), ship.transform.right * i * 2.5f, 1.2f, 14); save.lastDock = st.site.id; ship.quiet = false; boarding.Landed(st.site.id); Speak(StationAccess.Visited(save, st.site.id) ? st.OnSurface && st.site.body && st.site.environment && st.site.environment.name == "Hot" ? "hazard_heat" : "docked" : "docked_new"); Save(); };
            BuildUsables();
        }

        /// <summary>Puts the carried cargo in the hold: visible containers and real mass.</summary>
        public void ShowCargo() { if (ship.hardware == null) return; ship.ShowCargo(save.cargo.Select(c => (assets.Commodity(c.id).model, c.units))); ship.CargoMass = save.cargo.Sum(c => assets.Commodity(c.id).mass * c.units) + save.aboard.Sum(i => assets.Module(i.module)?.mass ?? 0); }

        void StoreHardware() => save.Ship(ship.def.id).hardware = ship.hardware.mounts.Select(m => new MountRecord { mount = m.point.id, module = m.module?.def.id ?? "", components = m.module == null ? new string[0] : m.module.parts.Where(p => p.component).Select(p => p.component.id).ToArray() }).ToList();
        void RestoreHardware() => ship.hardware.Match(Equipment.Fit(save, ship.def), assets);

        /// <summary>Changes to another ship the player owns. Only while docked: the cargo is moved across, or the switch is refused.</summary>
        public OwnershipResult SwitchShip(string id)
        {
            var d = assets.Ship(id); if (!d) return OwnershipResult.NotOwned; if (!Docked || busy) return OwnershipResult.AlreadyActive; var r = Ownership.CanSwitch(save, id, Equipment.Capacity(save, d, assets)); if (r == OwnershipResult.Ok) StartCoroutine(Switching(d)); return r;
        }

        IEnumerator Switching(ShipDefinition d)
        {
            busy = true; menus.CloseService(); hud.FadeTo(1); while (hud.FadeLevel < 0.99f) yield return null; hud.Message("GROUND CREW: MOVING YOUR CARGO AND BRINGING THE SHIP ROUND", 6); yield return LoadModels(HullModels(d));
            StoreHardware(); save.Ship(ship.def.id).damage = Mathf.Clamp(1 - fighter.Body.HullShare, 0, 0.95f); Ownership.Switch(save, d.id, Equipment.Capacity(save, d, assets)); var st = station; Vector3 at = walker.InHall; bool ashore = walker.Ashore; float open = ship.hatchOpen; if (seated) { seated = false; rig.mode = ViewMode.Walking; }
            BuildShip(d); rig.Board(ship, walker); displays = ship.gameObject.AddComponent<CockpitDisplays>(); displays.Init(this); docking.PlaceDocked(st); BuildUsables(); walker.position = ashore ? Concourse.ToShip(at, d) : d.wakePosition; ship.hatchOpen = ship.hatchTarget = ashore ? 1 : 0; menus.NewShip();
            Save(); yield return null; yield return null; hud.FadeTo(0); busy = false; hud.Message($"{d.displayName.ToUpperInvariant()} IS ON THE PAD. SHE IS YOURS TO FLY", 6); Speak("ship_new");
        }

        public OwnershipResult Acquire(string id) { var d = assets.Ship(id); var r = Ownership.Acquire(save, id, ShipPrice(d)); if (r == OwnershipResult.Ok) Save(); return r; }
        /// <summary>What a ship costs at the port where the pilot stands.</summary>
        public int ShipPrice(ShipDefinition d) => Docked ? station.site.ShipPrice(d) : d.price;
        /// <summary>Call after every trade: hold, mass and saved game follow.</summary>
        public void AfterTrade() { ShowCargo(); Save(); }

        public void NewUsables() => BuildUsables();
        /// <summary>Takes the controls away for a scene, and gives them back.</summary>
        public void Hold(bool on) => busy = on;

        void BuildUsables()
        {
            usables.Clear(); var d = ship.def; Vector3 h = d.hatchPosition; Usable Add(Vector3 p, float reach, System.Func<string> label, System.Action use, System.Func<bool> when = null) { var u = new Usable { point = p, reach = reach, label = label, use = use, when = when }; usables.Add(u); return u; } bool Aboard() => !walker.OutsideShip; void No() => audioDirector.Play("ui.deny");
            Add(d.seatPosition + new Vector3(0, 0.85f, 0), 1.75f, () => "Take the pilot seat", SitDown, Aboard);
            Add(new Vector3(h.x + 0.23f, 1.15f, h.z), 1.35f, () => !Docked && !boarding.Attached ? "Docking hatch: no seal outside, locked" : !SealedOutside ? "Docking hatch: gangway extending" : ship.hatchTarget > 0 ? "Close the hatch" : "Open the hatch", () => { if (SealedOutside && walker.position.x > h.x + 0.28f) { ship.hatchTarget = 1 - ship.hatchTarget; audioDirector.Play("hand.switch"); } else No(); }, Aboard);
            Add(d.lightSwitch, 1.5f, () => cabinTarget > 0.5f ? "Dim the cabin lights" : "Turn up the cabin lights", () => { cabinTarget = cabinTarget > 0.5f ? 0.16f : 1; audioDirector.Play("hand.switch"); }, Aboard);
            Add(d.bunk, 1.7f, () => !Docked ? "Bunk: sleep only when docked" : NextDeadline < 8 ? $"Sleep eight hours. A contract is due in {math.max(0, NextDeadline):0.0}" : "Sleep eight hours", () => { if (Docked) StartCoroutine(Sleep(8)); else No(); }, Aboard);
            if (boarding.Attached) boarding.Usables((p, r, label, use, when) => Add(p, r, label, use, when));
            if (!Docked) return;
            foreach (var k in station.hall.desks) { var desk = k; Add(Concourse.ToShip(k.person, d), 2.9f, () => $"{Concourse.Title(desk.bay.service)}: talk to {desk.bay.clerk}", () => { audioDirector.Play("ui.comm", 0.7f); menus.OpenService(desk); }, () => walker.Ashore); }
        }

        bool SealedOutside => Docked && station.gangwayExtend >= 1 || boarding.Sealed;

        // ---- environment lab (F5): the same landing ground under another sky. A development tool, not a place. ----
        public Station LabSite => Docked && station.OnSurface ? station : null;
        public void TurnSky(Station s, float degrees) { var by = s.Turn(degrees); if (s == station) { WorldSpace.Carry(by); fx.Carried(by); } view.turnedBody = s.site.body; view.turnedBy = degrees; }
        public void ResetLab() { var s = world.stations.Find(x => x.OnSurface); if (!s) return; if (s.turned != 0) TurnSky(s, 0); if (world.surface.profile != s.site.environment) world.surface.Apply(s.site.environment); }

        /// <summary>Sleeps while docked. The world goes on.</summary>
        public IEnumerator Sleep(double hours)
        {
            busy = true; hud.FadeTo(1); while (hud.FadeLevel < 0.99f) yield return null; for (int i = 0; i < 16; i++) { Pass(hours / 16); yield return null; } Save(); hud.FadeTo(0); busy = false; hud.Message("YOU SLEPT EIGHT HOURS. " + Concourse.Clock(save.clock), 5); Speak("slept");
        }

        // ------------------------------------------------------------------ places
        void FindStart()
        {
            // First clear spot, about 1.7 km out, with an open line to the outpost. The field is deterministic, so this always gives the same place.
            var home = world.stations[0]; field.Prime(home.position); double3 best = 0;
            for (int i = 0; i < 60; i++)
            {
                float a = 100 + (i % 12) * 2.5f * (i % 2 == 0 ? 1 : -1), h = 60 + 45 * (i / 12); var o = new Vector3(-Mathf.Cos(a * Mathf.Deg2Rad), 0, Mathf.Sin(a * Mathf.Deg2Rad)) * 1650 + Vector3.up * h; var w = home.position + (double3)(float3)o;
                if (i == 0) best = (double3)(float3)o; if (field.Clearance(w) < 90) continue; Vector3 from = WorldSpace.ToLocal(w); Vector3 to = WorldSpace.ToLocal(home.position) - from; if (field.Raycast(from, to.normalized, to.magnitude - 200).any) continue; best = (double3)(float3)o; break;
            }
            startOffset = (Vector3)(float3)best;
        }

        void PlaceAtStart()
        {
            var home = world.stations[0]; WorldSpace.MoveTo(home.position); FindStart(); docking.Reset(); var look = Quaternion.LookRotation(-startOffset + Vector3.up * 40) * Quaternion.Euler(0, 7, 4); ship.hatchTarget = 0; ship.Teleport(home.position + (double3)(float3)startOffset, look); docking.Listen(home); field.Prime(ship.WorldPosition); target = world.TargetOf(home); Wake();
        }

        void PlaceDocked(Station st)
        {
            docking.Reset(); docking.Listen(st); WorldSpace.MoveTo(st.position); st.Tick(0, 8.1f); docking.PlaceDocked(st); st.Tick(0, -ship.def.hatchPosition.x + 0.34f); ship.hatchOpen = ship.hatchTarget = 0; field.Prime(st.position); target = world.TargetOf(st); BuildUsables(); Wake();
        }

        void Wake() { walker.position = ship.def.wakePosition; walker.yaw = ship.def.wakeYaw; walker.pitch = 4; rig.chaseDistance = ship.def.chaseDistance; rig.SnapChase(); seated = false; stick = Vector2.zero; }

        void PlaceFromSave()
        {
            var st = world.Find(save.dockedAt); if (st) { PlaceDocked(st); return; } if (save.x == 0 && save.y == 0 && save.z == 0) { PlaceAtStart(); return; }
            var p = new double3(save.x, save.y, save.z); WorldSpace.MoveTo(p); ship.Teleport(p, new Quaternion(save.qx, save.qy, save.qz, save.qw).normalized); docking.Listen(world.Nearest(p)); field.Prime(p); target = targets.Find(t => t.name == save.target) ?? target; Wake();
        }

        /// <summary>Rescue for a ship in trouble: back to the last pad in this system, or to where the game began.</summary>
        public void ReturnToDock()
        {
            if (fold.Busy) { hud.Message("NOT DURING A FOLD"); return; } boarding.Reset(); menus.ShowBench(false); var st = world.Find(save.lastDock); if (st) PlaceDocked(st); else if (world.system == assets.system) PlaceAtStart(); else PlaceDocked(world.stations[0]);
            rig.mode = ViewMode.Walking; hud.FadeTo(1, true); hud.FadeTo(0); Save();
        }
        /// <summary>Automated tests: the opening situation again, with everything owned kept.</summary>
        public void Restart() { boarding.Reset(); menus.ShowBench(false); PlaceAtStart(); rig.mode = ViewMode.Walking; hud.FadeTo(1, true); hud.FadeTo(0); }

        public void Begin()
        {
            if (Started) return; Started = true; menus.CloseTitle(); rig.mode = ViewMode.Walking; rig.inspectPitch = 20; rig.inspectLift = 0.35f; hud.FadeTo(1, true); hud.FadeTo(0); audioDirector.Play("hand.switch"); nextSave = Time.time + 30;
            hud.Message(Docked ? $"SHIP COMPUTER: DOCKED AT {station.site.shortName}. {Concourse.Clock(save.clock)}" : hadSave ? "SHIP COMPUTER: WELCOME BACK. ALL SYSTEMS NOMINAL" : "SHIP COMPUTER: DRIFTING NEAR KESSLER 7. ALL SYSTEMS NOMINAL", 7); Speak(hadSave ? "wake" : "wake_new");
        }

        // ------------------------------------------------------------------ saved game
        /// <summary>Automated runs never touch the player's own saved game.</summary>
        public string SavePath => automation != null ? Path.Combine(automationFolder, "playtest-save.json") : SaveData.DefaultPath;
        void TickAutosave() { if (Started && !Paused && Time.time > nextSave) { nextSave = Time.time + 60; Save(); } }

        public bool Save()
        {
            if (!worldReady || fold.InTunnel || busy && !switching && fold.Busy) return false;
            StoreHardware(); if (!Down) save.Ship(ship.def.id).damage = Mathf.Clamp(1 - fighter.Body.HullShare, 0, 0.95f); StoreRocks(); save.system = system.id; foreach (var s in world.stations) save.SetSky(s.site.id, s.skyHours); bool held = docking.State != DockState.None && docking.State != DockState.Guided; save.dockedAt = held ? station.site.id : "";
            var p = boarding.Attached ? boarding.SavedPosition : ship.WorldPosition; var q = ship.transform.rotation; save.x = p.x; save.y = p.y; save.z = p.z; save.qx = q.x; save.qy = q.y; save.qz = q.z; save.qw = q.w; save.target = target?.name ?? "";
            try { save.Write(SavePath); return true; } catch (System.Exception e) { Debug.LogWarning("Game not saved: " + e.Message); hud.Message("THE GAME COULD NOT BE SAVED: " + e.Message.ToUpperInvariant(), 8); return false; }
        }

        /// <summary>Starts over. The old game stays beside the new one as save-previous.json.</summary>
        public IEnumerator NewGame()
        {
            busy = true; hud.FadeTo(1); while (hud.FadeLevel < 0.99f) yield return null; try { if (File.Exists(SavePath)) File.Copy(SavePath, Path.Combine(Path.GetDirectoryName(SavePath), "save-previous.json"), true); } catch (System.Exception e) { Debug.LogWarning("Old game not kept: " + e.Message); }
            forceNew = true; Reload();
        }
        /// <summary>Loads the saved game again, through the same path as starting the program.</summary>
        public void Reload() { Time.timeScale = 1; WorldSpace.Reset(0); SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex); }

        // ------------------------------------------------------------------ between the stars
        /// <summary>Game hours a fold takes on the ship's clock. Fiction.</summary>
        public static double FoldHours(StarSystemDefinition a, StarSystemDefinition b) => a.FoldHoursTo(b);

        bool prefetching, prefetchStop;
        /// <summary>The companion plots for a while before the ship leaves. In that time the destination's halls and stations are read, one at a time, so the fold itself is short.</summary>
        IEnumerator Prefetch(StarSystemDefinition to) { if (prefetching) yield break; prefetching = true; prefetchStop = false; yield return LoadModels(SystemWorld.Models(to), null, 1, () => prefetchStop || !fold.Busy); prefetching = false; }

        void OnFold(FoldState s)
        {
            var to = fold.Destination; ship.controlsLocked = s != FoldState.Idle && s != FoldState.Plotting; if (ship.controlsLocked) ship.throttle = 0;
            switch (s)
            {
                case FoldState.Plotting: StartCoroutine(Prefetch(to)); Companion("fold_plotting", $"PLOTTING THE FOLD TO {to.star.displayName.ToUpperInvariant()}. {StarSystemDefinition.LightYearsBetween(system.star.astronomy, to.star.astronomy):0.0} LIGHT-YEARS", 6); break;
                case FoldState.Aligning: audioDirector.Play("ui.ok"); Companion("fold_solved", "SOLUTION FOUND. I HAVE THE HELM", 5); break;
                case FoldState.Charging: Companion("fold_closing", "CLOSING THE FOLD", 4); break;
                case FoldState.Folded: rig.Shake(1); StartCoroutine(Jump(to)); break;
                case FoldState.Leaving: rig.Shake(0.8f); break;
                case FoldState.Idle: if (justArrived) { justArrived = false; Save(); Companion(Welcome(system.id, save.heard), $"WE ARE THROUGH. {target.name.ToUpperInvariant()} AHEAD, {Format.Distance(DistanceTo(target)).ToUpperInvariant()}", 7); } break;
            }
        }
        bool justArrived;

        IEnumerator Jump(StarSystemDefinition to)
        {
            while (fold.Closed < 1) yield return null; float t0 = Time.realtimeSinceStartup; StoreRocks();
            foreach (var s in world.stations) save.SetSky(s.site.id, s.skyHours); save.clock += FoldHours(system, to); save.jumps++; markets.Advance(); prefetchStop = true; while (prefetching) yield return null; int ready = SystemWorld.Models(to).Count(m => ModelLibrary.Model(m.id, m.lod) != null), all = SystemWorld.Models(to).Count(); yield return LoadModels(SystemWorld.Models(to), null, 3);
            // The exchange: no frame shows it, the fold is closed all around the ship.
            var (at, facing) = to.Place(to.arrivalSite, save.SkyHours(to.arrivalSite.id)); double3 arrive = at + (double3)(float3)(facing * to.arrivalOffsetKm) * 1000; var old = world; worldReady = false; boarding.Reset(); traffic.Clear(); missions.NewSystem(); Locked = null; docking.Reset(); ship.controlsLocked = true; docking.Leave(); if (old.surface) SurfaceView.Clear(old.view); old.gameObject.SetActive(false); Destroy(old.gameObject);
            WorldSpace.MoveTo(arrive - (double3)(float3)ship.transform.position); world = Child<SystemWorld>(to.displayName); var build = world.Build(to, save, assets, PlanetTexture); build.MoveNext(); target = targets[0]; fx.SetWorld(world); hud.NewSystem(); menus.NewSystem(); yield return null; while (build.MoveNext()) yield return null;
            int tiles = 3; while (!view.BakeSome(tiles)) { yield return null; tiles = Mathf.Clamp(Time.unscaledDeltaTime < 0.04f ? tiles + 1 : tiles * 2 / 3, 1, 48); }
            EnterWorld(); target = world.TargetOf(world.Find(to.arrivalSite.id)); var look = Quaternion.LookRotation((Vector3)(float3)(target.position - ship.WorldPosition)); ship.transform.rotation = look; ship.state.rotation = look; ship.state.velocity = 0; rig.SnapChase(); course = null; field.Prime(ship.WorldPosition); fx.Carried(0, true);
            // The halls and stations of the system left behind are read again from disk when somebody goes back.
            var needed = new HashSet<string>(SystemWorld.Models(to).Select(m => m.id)); int dropped = ModelLibrary.Evict(id => !id.StartsWith("hall_") && !id.StartsWith("st_") || needed.Contains(id));
            justArrived = true; fold.arrivalReady = true; Debug.Log($"[HS] {to.displayName} built in {Time.realtimeSinceStartup - t0:0.0} s, {ready} of {all} models were ready, {dropped} let go");
        }

        string TuningPath => Path.Combine(Application.persistentDataPath, ship.def == assets.starterShip ? "flight-tuning.json" : $"flight-tuning-{ship.def.id}.json");
        public void SaveTuning() { File.WriteAllText(TuningPath, JsonUtility.ToJson(ship.tuning, true)); hud.Message("FLIGHT TUNING SAVED"); }
        public void ResetTuning() { if (File.Exists(TuningPath)) File.Delete(TuningPath); ship.ApplyTuning(ship.def.flight.values); }
        void LoadTuning() { if (!File.Exists(TuningPath) || automation != null) return; try { object v = ship.tuning; JsonUtility.FromJsonOverwrite(File.ReadAllText(TuningPath), v); ship.ApplyTuning((FlightValues)v); } catch (System.Exception e) { Debug.LogWarning("Flight tuning ignored: " + e.Message); } }
    }
}
