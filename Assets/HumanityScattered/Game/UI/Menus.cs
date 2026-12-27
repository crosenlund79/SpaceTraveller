using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HumanityScattered.Data;
using HumanityScattered.Player;
using HumanityScattered.Economy;
using HumanityScattered.Ships;
using HumanityScattered.Space;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace HumanityScattered.UI
{
    /// <summary>Title, pause and settings, help, system map, and the developer panels (hardware bench, flight tuning).</summary>
    public sealed partial class Menus : MonoBehaviour
    {
        /// <summary>Shown on the title screen; a test compares it with the changelog and the version.</summary>
        public const string Milestone = "M007  SILENT RUNNING";
        Game g; Canvas canvas; GameObject title, pause, help, map, bench, tune; Text titleName, titlePrompt, titleInfo, mapName, mapReal, mapGame, benchInfo, benchStatus; LineGraphic chart; RectTransform chartArea, benchList, moduleList; readonly List<(RectTransform r, NavTarget t, Image icon, Text label)> chartItems = new List<(RectTransform, NavTarget, Image, Text)>(); NavTarget selected; HardwareMount mount;
        public bool TitleOpen => title.activeSelf; public bool PauseOpen => pause.activeSelf; public bool MapOpen => map.activeSelf; public bool BenchOpen => bench.activeSelf; public bool TuneOpen => tune.activeSelf; public bool HelpOpen => help.activeSelf;
        public bool NeedsCursor => PauseOpen || MapOpen || BenchOpen || TuneOpen || ServiceOpen || LabOpen || JournalOpen || DevOpen; public bool SweepTest, FireTest; ViewMode before;

        public void Init(Game game)
        {
            g = game; canvas = Ui.Overlay("Menus", 50, true); canvas.transform.SetParent(transform, false); var es = new GameObject("Events", typeof(EventSystem), typeof(StandaloneInputModule)); es.transform.SetParent(transform, false);
            BuildTitle(); BuildPause(); BuildHelp(); BuildBench(); BuildTune(); BuildLab(); foreach (var o in new[] { pause, help, bench, tune, lab }) o.SetActive(false);
        }

        GameObject Root(string n) => Ui.Fill(Ui.Node(n, canvas.transform)).gameObject;

        void BuildTitle()
        {
            title = Root("Title"); var t = title.transform; titleName = Ui.Place(Ui.Label(t, "HUMANITY SCATTERED", 118, Tone.Text, TextAnchor.MiddleCenter, Ui.Face.Bold), new Vector2(.5f, .66f), Vector2.zero, new Vector2(1600, 130)); Ui.Shadow(titleName);
            var l = Ui.Place(Ui.Box(t, Tone.Accent), new Vector2(.5f, .59f), Vector2.zero, new Vector2(420, 2)); Ui.Shadow(Ui.Place(Ui.Label(t, "AI GAVE US THE STARS.  THEN IT TOOK OUR WORLD.", 26, Tone.Text.A(0.85f), TextAnchor.MiddleCenter, Ui.Face.Heading), new Vector2(.5f, .555f), Vector2.zero, new Vector2(1200, 40)));
            titleInfo = Ui.Place(Ui.Label(t, "", 20, Tone.Info, TextAnchor.MiddleCenter, Ui.Face.Heading), new Vector2(.5f, .145f), Vector2.zero, new Vector2(1200, 30)); Ui.Shadow(titleInfo);
            titlePrompt = Ui.Place(Ui.Label(t, "PRESS ANY KEY TO WAKE UP", 24, Tone.Text, TextAnchor.MiddleCenter, Ui.Face.Heading), new Vector2(.5f, .10f), Vector2.zero, new Vector2(900, 40)); Ui.Shadow(titlePrompt); Ui.Shadow(Ui.Place(Ui.Label(t, Milestone + "   " + Application.version + "   PROTOTYPE", 17, Tone.Dim, TextAnchor.LowerCenter, Ui.Face.Mono), new Vector2(.5f, 0), new Vector2(0, 30), new Vector2(900, 24)));
        }

        string titleText = "PRESS ANY KEY TO WAKE UP"; bool saved; public bool AskingNewGame { get; private set; }
        public void ShowTitle(bool hadSave, SaveData s) { saved = hadSave; if (hadSave) { titleText = "PRESS ANY KEY TO CONTINUE        [N]  NEW GAME"; var site = g.assets.Sites.FirstOrDefault(x => x.id == s.dockedAt); titleInfo.text = $"{Concourse.Clock(s.clock)}     {(site ? "DOCKED AT " + site.shortName : g.assets.FindSystem(s.system).displayName.ToUpperInvariant())}     {s.credits:#,0} CREDITS{(s.developer ? "     DEVELOPER GAME" : "")}"; } titlePrompt.text = titleText; }
        public void AskNewGame(bool on) { AskingNewGame = on; titlePrompt.text = on ? "START OVER? YOUR SAVED GAME WILL BE REPLACED.        [Y]  START OVER        [ESC]  KEEP IT" : titleText; titleInfo.enabled = !on; }
        public void CloseTitle() => title.SetActive(false);
        public void HideTitleForCapture(bool hide) { title.transform.localScale = hide ? Vector3.zero : Vector3.one; }

        // ---- pause and settings ----
        void BuildPause()
        {
            pause = Root("Pause"); Ui.Fill(Ui.Box(pause.transform, new Color(0.01f, 0.015f, 0.02f, 0.62f))).raycastTarget = true; var p = Ui.Place(Ui.Panel(pause.transform, "Menu", "PAUSED"), new Vector2(.5f, .5f), Vector2.zero, new Vector2(1040, 836)); var t = p.transform; float y = -76;
            void B(string s, System.Action a) { Ui.Place(Ui.Button(t, s, a), new Vector2(0, 1), new Vector2(24, y), new Vector2(260, 46)); y -= 56; }
            B("RESUME", () => g.SetPaused(false)); B("CONTROLS", () => ToggleHelp()); B("SAVE NOW", () => { if (g.Save()) { g.SetPaused(false); g.hud.Message("GAME SAVED"); } }); B("RETURN TO LAST PAD", () => { g.SetPaused(false); g.ReturnToDock(); }); B("TITLE SCREEN", () => { g.Save(); g.Reload(); }); B("QUIT", () => g.Quit());
            Wrap(Ui.Place(Ui.Label(t, "The game saves itself when you dock, trade and jump, and once a minute.", 16, Tone.Dim, TextAnchor.LowerLeft), Vector2.zero, new Vector2(24, 48), new Vector2(260, 90)));
            Ui.Place(Ui.Label(t, "Humanity Scattered M005 prototype", 16, Tone.Dim), Vector2.zero, new Vector2(24, 18), new Vector2(300, 20));
            y = -76; var s = g.settings; void Row(string label, System.Func<string> value, params (string, System.Action)[] acts)
            {
                Ui.Place(Ui.Label(t, label, 20, Tone.Dim, TextAnchor.MiddleLeft, Ui.Face.Heading), new Vector2(0, 1), new Vector2(330, y), new Vector2(230, 34)); float w = (440 - 6 * (acts.Length - 1)) / (float)acts.Length, x = 560;
                foreach (var (n, a) in acts) { Ui.Place(Ui.Button(t, n, () => { a(); g.ApplySettings(); RefreshSettings(); }, 18), new Vector2(0, 1), new Vector2(x, y), new Vector2(w, 34)); choice.Add((t.GetChild(t.childCount - 1).GetComponent<Image>(), () => value() == n)); x += w + 6; } y -= 43;
            }
            void Slide(string label, float min, float max, System.Func<float> get, System.Action<float> set, string fmt) { Ui.Place(Ui.Label(t, label, 20, Tone.Dim, TextAnchor.MiddleLeft, Ui.Face.Heading), new Vector2(0, 1), new Vector2(330, y), new Vector2(230, 34)); var v = Ui.Place(Ui.Label(t, get().ToString(fmt), 18, Tone.Text, TextAnchor.MiddleRight, Ui.Face.Mono), new Vector2(0, 1), new Vector2(920, y), new Vector2(80, 34)); Ui.Place(Ui.Slider(t, min, max, get(), x => { set(x); v.text = x.ToString(fmt); g.ApplySettings(); }), new Vector2(0, 1), new Vector2(560, y), new Vector2(350, 34)); y -= 43; }
            Row("GRAPHICS", () => s.quality.ToString().ToUpperInvariant(), ("LOW", () => s.SetPreset(Quality.Low)), ("MEDIUM", () => s.SetPreset(Quality.Medium)), ("HIGH", () => s.SetPreset(Quality.High))); Row("ANTI-ALIASING", () => s.msaa <= 1 ? "OFF" : "MSAA " + s.msaa, ("OFF", () => s.msaa = 1), ("MSAA 2", () => s.msaa = 2), ("MSAA 4", () => s.msaa = 4)); Row("SHADOWS", () => s.shadows == 0 ? "OFF" : s.shadows == 1 ? "NORMAL" : "FINE", ("OFF", () => s.shadows = 0), ("NORMAL", () => s.shadows = 1), ("FINE", () => s.shadows = 2)); Row("BLOOM", () => s.bloom ? "ON" : "OFF", ("ON", () => s.bloom = true), ("OFF", () => s.bloom = false)); Row("V-SYNC", () => s.vsync ? "ON" : "OFF", ("ON", () => s.vsync = true), ("OFF", () => s.vsync = false)); Row("DISPLAY", () => Screen.fullScreen ? "FULL SCREEN" : "WINDOW", ("FULL SCREEN", () => Screen.fullScreenMode = FullScreenMode.FullScreenWindow), ("WINDOW", () => Screen.SetResolution(1600, 900, false)));
            Slide("RENDER SCALE", 0.5f, 1, () => s.renderScale, x => s.renderScale = Mathf.Round(x * 20) / 20, "0.00"); Slide("FIELD OF VIEW", 55, 85, () => s.fov, x => s.fov = x, "0"); Slide("MOUSE SENSITIVITY", 0.2f, 3, () => s.sensitivity, x => s.sensitivity = x, "0.00"); Slide("STICK CENTRING", 0, 2, () => s.centring, x => s.centring = x, "0.00"); Row("INVERT PITCH", () => s.invert ? "ON" : "OFF", ("OFF", () => s.invert = false), ("ON", () => s.invert = true)); Slide("CAMERA SHAKE", 0, 1.5f, () => s.shake, x => s.shake = x, "0.00"); Slide("MASTER VOLUME", 0, 1, () => s.master, x => s.master = x, "0.00"); Slide("EFFECTS", 0, 1, () => s.effects, x => s.effects = x, "0.00"); Slide("AMBIENCE", 0, 1, () => s.ambience, x => s.ambience = x, "0.00"); Slide("VOICES", 0, 1, () => s.voice, x => s.voice = x, "0.00"); Slide("MUSIC", 0, 1, () => s.music, x => s.music = x, "0.00"); RefreshSettings();
        }
        readonly List<(Image, System.Func<bool>)> choice = new List<(Image, System.Func<bool>)>();
        void RefreshSettings() { foreach (var (i, on) in choice) i.color = on() ? new Color(0.42f, 0.27f, 0.09f, 1) : Tone.Button; }
        public void ShowPause(bool on) { pause.SetActive(on); if (on) RefreshSettings(); else help.SetActive(false); }

        // ---- help ----
        public const string Controls = "FLIGHT\nMouse|Steer (pitch and yaw)\nW / S|Throttle up / down (S below zero reverses)\nA / D|Slide left / right\nSpace / C|Slide up / down\nQ / E|Roll\nLeft Shift|Boost\nX|Brake to a stop\nJ|Cruise drive on / off\nLeft mouse|Fire, or use the chosen tool\n1 / 2 / 3|Guns / mining laser / recovery beam\nR|Scan ahead, or survey the surroundings\nB|Track the next contract\nRight mouse|Look around\nT|Next target\nH|Pick the next hostile ship, or any ship\nU|Pick a system of the large ship\nG|Dock, land, go alongside / depart\nK|Fold to another star (plot it on the map)\nZ|Silent running on / off\nL|Headlights\nV|Cockpit / exterior view\nMouse wheel|Exterior camera distance\nABOARD\nW A S D, mouse|Walk and look\nF|Use, talk, take the seat, stand up\nSYSTEM\nTab|Journal: contracts, hold, ledger\nM|System map and star map\nF1|This page\nF2|Look over the ship's hardware\nF3|Performance overlay\nF4|Flight tuning\nF5|Environment lab\nF6|Developer options (testing only)\nF12|Screenshot\nEsc|Pause and settings";
        void BuildHelp()
        {
            help = Root("Help"); var lines = Controls.Split('\n'); var p = Ui.Place(Ui.Panel(help.transform, "Controls", "CONTROLS"), new Vector2(1, .5f), new Vector2(-40, 0), new Vector2(560, 70 + lines.Length * 24.5f)); float y = -58; foreach (var l in lines) { var f = l.Split('|'); if (f.Length == 1) Ui.Place(Ui.Label(p.transform, f[0], 17, Tone.Accent, TextAnchor.MiddleLeft, Ui.Face.Heading), new Vector2(0, 1), new Vector2(24, y), new Vector2(300, 26)); else { Ui.Place(Ui.Label(p.transform, f[0], 19, Tone.Info, TextAnchor.MiddleLeft, Ui.Face.Heading), new Vector2(0, 1), new Vector2(24, y), new Vector2(180, 26)); Ui.Place(Ui.Label(p.transform, f[1], 19, Tone.Text), new Vector2(0, 1), new Vector2(200, y), new Vector2(330, 26)); } y -= 24.5f; }
        }
        public void ToggleHelp() => help.SetActive(!help.activeSelf);

        // ---- system map ----
        void BuildMap()
        {
            map = Root("System map"); map.transform.SetSiblingIndex(1); Ui.Fill(Ui.Box(map.transform, new Color(0.010f, 0.017f, 0.022f, 0.985f))).raycastTarget = true; var sys = g.system;
            Ui.Place(Ui.Label(map.transform, sys.displayName.ToUpperInvariant(), 52, Tone.Text, TextAnchor.MiddleLeft, Ui.Face.Bold), new Vector2(0, 1), new Vector2(70, -46), new Vector2(800, 60)); Ui.Place(Ui.Label(map.transform, $"{sys.starClass.ToUpperInvariant()}  /  {sys.star.astronomy.distanceLightYears:0.00} LIGHT-YEARS FROM SOL", 20, Tone.Dim, TextAnchor.MiddleLeft, Ui.Face.Heading), new Vector2(0, 1), new Vector2(72, -104), new Vector2(800, 26));
            chartArea = Ui.Place(Ui.Node("Chart", map.transform), new Vector2(0, .5f), new Vector2(620, -40), new Vector2(880, 880), new Vector2(.5f, .5f)); chart = chartArea.gameObject.AddComponent<LineGraphic>(); chart.raycastTarget = false;
            foreach (var t in g.targets) { var item = t; var b = Ui.Place(Ui.Icon(chartArea, Ui.Dot, Color.white, t.name), new Vector2(.5f, .5f), Vector2.zero, new Vector2(24, 24)); b.raycastTarget = true; var bt = b.gameObject.AddComponent<Button>(); bt.navigation = new Navigation { mode = Navigation.Mode.None }; bt.onClick.AddListener(() => Select(item)); var l = Ui.Place(Ui.Label(b.transform, t.name, 19, Tone.Text, TextAnchor.MiddleLeft, Ui.Face.Heading), new Vector2(1, .5f), new Vector2(8, 0), new Vector2(240, 24), new Vector2(0, .5f)); l.raycastTarget = true; /* a click on the name reaches the button above it */ chartItems.Add(((RectTransform)b.transform, t, b, l)); }
            var p = Ui.Place(Ui.Panel(map.transform, "Details"), new Vector2(1, .5f), new Vector2(-70, 0), new Vector2(620, 760)); mapName = Ui.Place(Ui.Label(p.transform, "", 40, Tone.Text, TextAnchor.MiddleLeft, Ui.Face.Bold), new Vector2(0, 1), new Vector2(30, -24), new Vector2(560, 48));
            mapReal = Wrap(Ui.Place(Ui.Label(p.transform, "", 21, Tone.Text, TextAnchor.UpperLeft), new Vector2(0, 1), new Vector2(30, -92), new Vector2(560, 300))); mapGame = Wrap(Ui.Place(Ui.Label(p.transform, "", 21, Tone.Text, TextAnchor.UpperLeft), new Vector2(0, 1), new Vector2(30, -400), new Vector2(560, 240)));
            Ui.Place(Ui.Button(p.transform, "SET AS TARGET", () => { g.SetTarget(selected); g.ToggleMap(); }), new Vector2(0, 0), new Vector2(30, 30), new Vector2(270, 52)); Ui.Place(Ui.Button(p.transform, "CLOSE  [M]", () => g.ToggleMap()), new Vector2(1, 0), new Vector2(-30, 30), new Vector2(270, 52));
            Ui.Place(Ui.Label(map.transform, "Orbits keep their real order and proportions. Distances are compressed for play.", 17, Tone.Dim), Vector2.zero, new Vector2(72, 28), new Vector2(900, 24));
        }
        static Text Wrap(Text t) { t.horizontalOverflow = HorizontalWrapMode.Wrap; t.lineSpacing = 1.08f; t.supportRichText = true; return t; }

        readonly List<Vector3> named = new List<Vector3>();
        /// <summary>The map belongs to one system and is drawn anew after a jump.</summary>
        public void NewSystem() { bool open = map && MapOpen; if (map) Destroy(map); chartItems.Clear(); BuildMap(); BuildStars(); map.SetActive(open); }
        public void ShowMap(bool on, bool stars = false) { map.SetActive(on); if (!on) return; ShowStars(stars); if (!stars) { Select(g.target ?? g.targets[0]); TickMap(); } }

        void Select(NavTarget t)
        {
            selected = t; mapName.text = t.name.ToUpperInvariant(); var star = g.system.star.astronomy; string H(string s) => $"<color=#F2A03D>{s}</color>\n";
            if (t.wreck) mapReal.text = H("FICTIONAL SITE") + (t.wreck.Scanned ? $"Scanned. {t.wreck.LeftCount} things left to recover." : "Not scanned yet. Fly there and press R."); else if (t.body == null && !t.station) mapReal.text = H("FICTIONAL SITE") + "A stretch of the belt, invented for the game. Rocks here are richer than elsewhere.";
            else if (t.body == null) mapReal.text = H("FICTIONAL SITE") + "Not an astronomical object. This settlement was invented for the game" + (t.Site.body ? $", at the real planet {t.Site.body.displayName}." : ".");
            else if (t.body.kind == BodyKind.Star) mapReal.text = H("REAL ASTRONOMY") + $"Type  {star.spectralType} red dwarf\nMass  {star.massSun:0.00} Suns\nRadius  {star.radiusSun:0.000} Suns\nTemperature  {star.temperatureK:0} K\n<color=#869AA0>{t.body.astronomy.source}</color>";
            else { var a = t.body.astronomy; mapReal.text = H("REAL ASTRONOMY") + $"Year  {a.periodDays:0.00} Earth days\nOrbit  {a.semiMajorAxisAU:0.0000} AU\nMinimum mass  {a.minMassEarth:0.00} Earths\nRadius  about {a.radiusEarthEstimate:0.0} Earths, estimated from mass\nTemperature  about {t.body.EquilibriumK(star) - 273:0} \u00b0C if dark and airless\n<color=#869AA0>{a.source}</color>"; }
            int work = t.station ? g.WorkAt(t.Site.id) : 0; mapGame.text = H("IN THIS GAME") + t.description + (work > 0 ? $"\n\n<color=#F2A03D>{work} of your contracts {(work == 1 ? "is" : "are")} due here.</color>" : "") + $"\n\nDistance now  {Format.Distance(g.DistanceTo(t))}";
        }

        public void TickMap()
        {
            chart.segs.Clear(); if (StarsOpen) { chart.SetVerticesDirty(); return; } var sys = g.system; float k = (float)(420 / Data.MapScale.OuterKm(sys)); chart.Circle(Vector2.zero, 18, 34, new Color(1, 0.36f, 0.14f, 0.9f), 32); chart.Circle(Vector2.zero, 44, 14, new Color(1, 0.3f, 0.1f, 0.10f), 32); foreach (var p in sys.planets) chart.Circle(Vector2.zero, (float)sys.OrbitKm(p) * k, 1.4f, Tone.Line.A(0.8f), 128); if (sys.HasBelt) for (int i = -2; i <= 2; i++) chart.Circle(Vector2.zero, (float)(sys.belt.orbitKm + i * sys.belt.halfWidthKm * 0.4) * k, 1.5f, Tone.Dim.A(0.30f), 180, i * 1.3f, 360 + i * 1.3f, true);
            var me = g.ship.WorldPosition / 1000; var mp = new Vector2((float)me.x, (float)me.z) * k; Vector3 f = g.ship.transform.forward; chart.Circle(mp, 15, 2, Tone.Good, 24); var d = new Vector2(f.x, f.z).normalized; chart.Line(mp + d * 15, mp + d * 34, 2, Tone.Good); if (g.target != null) { var via = g.Route(out var around); var tp = new Vector2((float)g.target.position.x, (float)g.target.position.z) / 1000 * k; if (around) { var vp = new Vector2((float)via.x, (float)via.z) / 1000 * k; chart.Line(mp, vp, 1.2f, Tone.Info.A(0.5f)); chart.Line(vp, tp, 1.2f, Tone.Info.A(0.5f)); } else chart.Line(mp, tp, 1.2f, Tone.Info.A(0.5f)); }
            named.Clear(); foreach (var (r, t, icon, label) in chartItems) { bool star = t.body != null && t.body.kind == BodyKind.Star; r.anchoredPosition = new Vector2((float)t.position.x, (float)t.position.z) / 1000 * k; bool sel = t == selected; icon.color = star ? new Color(1, 0.45f, 0.2f) : t.wreck ? Tone.Info : t.body == null ? t.station ? Tone.Accent : Tone.Dim : t.body.look.highland.linear.gamma * 1.25f; r.sizeDelta = Vector2.one * (star ? 40 : 24); if (sel) chart.Circle(r.anchoredPosition, star ? 30 : 20, 2.5f, Tone.Accent, 32); label.color = sel ? Tone.Accent : Tone.Text; bool left = r.anchoredPosition.x > 200 || t.station && t.Site.placement == SitePlacement.StarOrbit; if (t.station && g.WorkAt(t.Site.id) > 0) chart.Circle(r.anchoredPosition, 27, 1.5f, Tone.Accent.A(0.55f + 0.4f * Mathf.Sin(Time.unscaledTime * 4)), 24, 0, 360, true); label.alignment = left ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft; // Places at almost the same spot, such as those around a port, get their names one below the other.
                var at = r.anchoredPosition; int drop = 0; while (named.Exists(q => q.z == (left ? 1 : 0) && Mathf.Abs(q.x - at.x) < 90 && Mathf.Abs(q.y - (at.y - drop)) < 24)) drop += 8; named.Add(new Vector3(at.x, at.y - drop, left ? 1 : 0)); float side = drop > 0 ? 26 : 12; if (drop > 0) chart.Line(at, at + new Vector2(left ? -side - 8 : side + 8, -drop), 1, Tone.Line);
                Ui.Place(label, new Vector2(left ? 0 : 1, .5f), new Vector2(left ? -side : side, -drop), new Vector2(Mathf.Min(260, label.preferredWidth + 6), 24), new Vector2(left ? 1 : 0, .5f)); }
            chart.SetVerticesDirty();
        }

        // ---- hardware bench ----
        void BuildBench()
        {
            bench = Root("Hardware bench"); var p = Ui.Place(Ui.Panel(bench.transform, "Mounts", "HARDWARE BENCH"), new Vector2(0, .5f), new Vector2(40, 0), new Vector2(430, 860)); benchList = Ui.Place(Ui.Node("List", p.transform), new Vector2(0, 1), new Vector2(24, -66), new Vector2(382, 400)); benchInfo = Wrap(Ui.Place(Ui.Label(p.transform, "", 18, Tone.Text, TextAnchor.UpperLeft), new Vector2(0, 0), new Vector2(24, 24), new Vector2(382, 330))); benchInfo.alignment = TextAnchor.UpperLeft;
            var q = Ui.Place(Ui.Panel(bench.transform, "Actions", "FIT AND TEST"), new Vector2(1, .5f), new Vector2(-40, 0), new Vector2(400, 640)); moduleList = Ui.Place(Ui.Node("List", q.transform), new Vector2(0, 1), new Vector2(24, -66), new Vector2(352, 480)); benchStatus = Wrap(Ui.Place(Ui.Label(q.transform, "", 17, Tone.Dim, TextAnchor.LowerLeft), Vector2.zero, new Vector2(24, 20), new Vector2(352, 60)));
        }

        public void ShowBench(bool on)
        {
            if (on == BenchOpen) return; if (on) benchStatus.text = g.Developer ? "DEVELOPER: everything can be fitted for free." : "Look only. Engineers at the ports sell and fit equipment."; bench.SetActive(on); SweepTest = FireTest = false;
            if (on) { before = g.rig.mode; SelectMount(g.ship.hardware.mounts.Find(m => m.point.type == MountType.Weapon)); } else { if (g.rig.mode == ViewMode.Inspect) g.rig.mode = before; Highlight(null); }
        }

        void Highlight(HardwareMount m)
        {
            foreach (var x in g.ship.hardware.mounts) foreach (var r in x.transform.GetComponentsInChildren<MeshRenderer>()) { if (!r.sharedMaterial.HasProperty("_Highlight")) continue; if (x == m) r.material.SetColor("_Highlight", new Color(0.10f, 0.055f, 0.012f)); else if (r.sharedMaterial.GetColor("_Highlight").maxColorComponent > 0) r.material.SetColor("_Highlight", Color.black); }
        }

        public void SelectMount(HardwareMount m)
        {
            mount = m; bool inside = m.point.type == MountType.InteriorReactor || m.point.type == MountType.InteriorCargo || m.point.type == MountType.Docking; g.rig.mode = inside ? before : ViewMode.Inspect; g.rig.inspectTarget = m.transform; bool big = m.point.type == MountType.MainEngine || m.point.type == MountType.Booster; g.rig.inspectDistance = big ? 9.5f : 4.6f; g.rig.inspectYaw = big ? (m.point.position.x < -1 ? 50 : -38) : 215; if (g.Docked && !big) g.rig.inspectYaw = 35; g.rig.inspectPitch = big ? 18 : 20; RefreshBench();
        }

        static void Clear(Transform t) { for (int i = t.childCount - 1; i >= 0; i--) { t.GetChild(i).gameObject.SetActive(false); Destroy(t.GetChild(i).gameObject); } }

        void RefreshBench()
        {
            Clear(benchList); Clear(moduleList); float y = 0; var hw = g.ship.hardware;
            foreach (var m in hw.mounts) { var x = m; var b = Ui.Place(Ui.Button(benchList, "", () => SelectMount(x)), new Vector2(0, 1), new Vector2(0, y), new Vector2(382, 50)); b.GetComponent<Image>().color = m == mount ? new Color(0.42f, 0.27f, 0.09f, 1) : Tone.Button; Ui.Place(Ui.Label(b.transform, m.point.displayName, 20, Tone.Text, TextAnchor.MiddleLeft, Ui.Face.Heading), new Vector2(0, .5f), new Vector2(14, 9), new Vector2(200, 22)); Ui.Place(Ui.Label(b.transform, m.module?.def.displayName ?? "Empty", 15, m.module != null ? Tone.Dim : Tone.Bad), new Vector2(0, .5f), new Vector2(14, -11), new Vector2(200, 18)); y -= 55; }
            y = 0; void Head(string s) { Ui.Place(Ui.Label(moduleList, s, 17, Tone.Accent, TextAnchor.MiddleLeft, Ui.Face.Heading), new Vector2(0, 1), new Vector2(0, y), new Vector2(350, 26)); y -= 30; } void Btn(string s, System.Action a, bool on = false) { var b = Ui.Place(Ui.Button(moduleList, s, a, 19), new Vector2(0, 1), new Vector2(0, y), new Vector2(352, 42)); if (on) b.GetComponent<Image>().color = new Color(0.42f, 0.27f, 0.09f, 1); y -= 48; }
            if (mount.module != null)
            {
                Head("MODULE"); if (g.Developer) Btn("DETACH " + mount.module.def.displayName.ToUpperInvariant(), Detach); else Btn(mount.module.def.displayName.ToUpperInvariant(), () => { }, true); if (g.Developer) foreach (var part in mount.module.parts.Where(x => !string.IsNullOrEmpty(x.def.slot))) { Head("COMPONENT: " + part.def.slot.ToUpperInvariant()); foreach (var c in g.assets.components.Where(c => c.slot == part.def.slot)) { var cc = c; Btn(c.displayName.ToUpperInvariant(), () => Swap(cc), part.component == c); } }
                if (mount.module.def.role == ModuleRole.Turret) { Head("TEST"); Btn(SweepTest ? "STOP ROTATION" : "ROTATE", () => { SweepTest = !SweepTest; RefreshBench(); }, SweepTest); Btn(FireTest ? "CEASE FIRE" : "FIRE", () => { FireTest = !FireTest; RefreshBench(); }, FireTest); }
            }
            else if (!g.Developer) Head("EMPTY MOUNT"); else { Head("ATTACH"); foreach (var d in g.assets.modules) { var x = d; if (ShipHardware.Compatible(mount.point, d, out _)) Btn(d.displayName.ToUpperInvariant(), () => Attach(x)); } }
            var pt = mount.point; string s2 = $"<color=#F2A03D>MOUNT</color>\n{pt.type}, {pt.size}\nPosition {pt.position.x:0.00}, {pt.position.y:0.00}, {pt.position.z:0.00} m\n"; if (mount.module != null) { var m = mount.module; s2 += $"\n<color=#F2A03D>MODULE</color>\n{m.def.description}\nMass {m.Mass:0} kg   Power {m.Power:+0;-0} kW   Heat {m.Heat:0} kW\nCondition {m.condition * 100:0}%   Parts {m.parts.Count}\n"; } var perf = g.ship.performance; s2 += $"\n<color=#F2A03D>SHIP</color>\nMass {hw.Mass(g.ship.def.hullMass) / 1000:0.0} t   Power {hw.PowerBalance:+0;-0} kW\nThrust {perf.thrust * 100:0}%   Boost {perf.boost * 100:0}%"; benchInfo.text = s2; Highlight(mount);
        }

        public void Detach() { var n = mount.module.def.displayName; g.fx.Vapour(mount.transform.position + mount.transform.up * 0.2f, mount.transform.up * 1.5f, 0.5f, 10); g.ship.hardware.Remove(mount); SweepTest = FireTest = false; g.audioDirector.Play("hand.module.release"); benchStatus.text = n + " detached. Handling updated."; RefreshBench(); }
        public void Attach(ModuleDefinition d) { if (g.ship.hardware.Install(mount, d)) { g.audioDirector.Play("hand.module.lock"); g.fx.Vapour(mount.transform.position, mount.transform.up, 0.35f, 6); benchStatus.text = d.displayName + " locked to " + mount.point.displayName + "."; } RefreshBench(); }
        public void Swap(ComponentDefinition c) { g.ship.hardware.SwapComponent(mount.module, c); g.audioDirector.Play("hand.module.lock"); g.fx.Vapour(mount.transform.position + mount.transform.up * 0.5f, mount.transform.up, 0.35f, 6); benchStatus.text = c.displayName + " fitted."; RefreshBench(); }

        // ---- flight tuning ----
        void BuildTune()
        {
            tune = Root("Flight tuning"); var fields = typeof(FlightValues).GetFields(BindingFlags.Public | BindingFlags.Instance); var p = Ui.Place(Ui.Panel(tune.transform, "Panel", "FLIGHT TUNING"), new Vector2(1, .5f), new Vector2(-30, 0), new Vector2(560, 900)); float y = -58;
            foreach (var f in fields)
            {
                var h = f.GetCustomAttribute<HeaderAttribute>(); if (h != null) { Ui.Place(Ui.Label(p.transform, h.header.ToUpperInvariant(), 15, Tone.Accent, TextAnchor.MiddleLeft, Ui.Face.Heading), new Vector2(0, 1), new Vector2(24, y), new Vector2(300, 22)); y -= 23; } var r = f.GetCustomAttribute<RangeAttribute>(); string label = System.Text.RegularExpressions.Regex.Replace(f.Name, "([A-Z])", " $1").ToLowerInvariant(); label = char.ToUpperInvariant(label[0]) + label.Substring(1);
                Ui.Place(Ui.Label(p.transform, label, 17, Tone.Text), new Vector2(0, 1), new Vector2(24, y), new Vector2(200, 26)); object box = g.ship.tuning; float v0 = (float)f.GetValue(box); string F(float x) => x >= 100 ? x.ToString("0") : x.ToString("0.0"); var vt = Ui.Place(Ui.Label(p.transform, F(v0), 16, Tone.Info, TextAnchor.MiddleRight, Ui.Face.Mono), new Vector2(1, 1), new Vector2(-24, y), new Vector2(70, 26)); var field = f; Ui.Place(Ui.Slider(p.transform, r.min, r.max, v0, x => { object o = g.ship.tuning; field.SetValue(o, x); g.ship.ApplyTuning((FlightValues)o); vt.text = F(x); }), new Vector2(0, 1), new Vector2(220, y), new Vector2(230, 26)); y -= 28.5f;
            }
            Ui.Place(Ui.Button(p.transform, "SAVE", () => { g.SaveTuning(); }, 19), Vector2.zero, new Vector2(24, 18), new Vector2(240, 40)); Ui.Place(Ui.Button(p.transform, "RESET TO SHIP DEFAULT", () => { g.ResetTuning(); Destroy(tune); BuildTune(); tune.SetActive(true); }, 19), new Vector2(1, 0), new Vector2(-24, 18), new Vector2(260, 40));
        }
        /// <summary>The tuning sliders belong to one ship.</summary>
        public void NewShip() { Destroy(tune); BuildTune(); tune.SetActive(false); }
        public void ToggleTune() => tune.SetActive(!tune.activeSelf);

        public void Tick()
        {
            if (TitleOpen) titlePrompt.color = Tone.Text.A(0.55f + 0.45f * Mathf.Sin(Time.unscaledTime * 3.9f)); if (MapOpen) TickMap(); TickService(); TickLab(); TickJournal();
            if (BenchOpen && g.rig.mode == ViewMode.Inspect && Input.GetMouseButton(1)) { g.rig.inspectYaw += Input.GetAxisRaw("Mouse X") * 3; g.rig.inspectPitch = Mathf.Clamp(g.rig.inspectPitch - Input.GetAxisRaw("Mouse Y") * 3, -20, 85); }
        }
    }
}
