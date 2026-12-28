using System.Collections.Generic;
using HumanityScattered.Player;
using HumanityScattered.Ships;
using HumanityScattered.Space;
using UnityEngine;
using UnityEngine.UI;

namespace HumanityScattered.UI
{
    public static class Format
    {
        public static string Distance(double m) => m < 1000 ? $"{m:0} m" : m < 100000 ? $"{m / 1000:0.0} km" : $"{m / 1000:#,0} km";
        public static string Speed(double v) => v < 1000 ? $"{v:0}" : v < 10000 ? $"{v / 1000:0.00}k" : $"{v / 1000:0.0}k";
        public static string Time(double s) => s > 3600 || double.IsNaN(s) || s < 0 ? "--:--" : $"{(int)s / 60:00}:{(int)s % 60:00}";
    }

    /// <summary>Flight overlay. Deliberately sparse: the cockpit's own displays carry the detail.</summary>
    public sealed partial class Hud : MonoBehaviour
    {
        Game g; Canvas canvas; RectTransform root, flight; LineGraphic lines; Text speed, unit, throttle, boost, target, targetDist, mode, message, prompt, dock, hint, wallet; Image plate, stickDot, prograde, turret, reticle, bracket, arrow, dotCentre; Text bracketLabel;
        readonly List<(Text t, NavTarget n)> labels = new List<(Text, NavTarget)>(); float messageUntil, promptAlpha; string promptText = ""; public string LastMessage { get; private set; } = "";
        Image fade; float fadeLevel = 1, fadeTarget; float hintAlpha; public bool Busy => GameClock.Now < messageUntil - 1;

        public void Init(Game game)
        {
            g = game; canvas = Ui.Overlay("HUD", 10); canvas.transform.SetParent(transform, false); root = (RectTransform)canvas.transform; flight = Ui.Fill(Ui.Node("Flight", root));
            var c = new Vector2(.5f, .5f);
            lines = Ui.Fill(Ui.Node("Lines", flight).gameObject.AddComponent<LineGraphic>()); lines.raycastTarget = false;
            reticle = Ui.Place(Ui.Icon(flight, Ui.ThinRing, Tone.Text.A(0.20f)), c, Vector2.zero, new Vector2(300, 300)); dotCentre = Ui.Place(Ui.Icon(flight, Ui.Dot, Tone.Text.A(0.9f)), c, Vector2.zero, new Vector2(5, 5)); stickDot = Ui.Place(Ui.Icon(flight, Ui.Dot, Tone.Accent), c, Vector2.zero, new Vector2(11, 11)); prograde = Ui.Place(Ui.Icon(flight, Ui.Ring, Tone.Good.A(0.8f)), c, Vector2.zero, new Vector2(18, 18)); turret = Ui.Place(Ui.Icon(flight, Ui.Diamond, Tone.Accent.A(0.9f)), c, Vector2.zero, new Vector2(26, 26));
            speed = Ui.Place(Ui.Label(flight, "0", 46, Tone.Text, TextAnchor.MiddleRight, Ui.Face.Bold), c, new Vector2(-196, 6), new Vector2(200, 50), new Vector2(1, .5f)); unit = Ui.Place(Ui.Label(flight, "M/S", 16, Tone.Dim, TextAnchor.MiddleRight, Ui.Face.Heading), c, new Vector2(-196, -26), new Vector2(200, 20), new Vector2(1, .5f));
            throttle = Ui.Place(Ui.Label(flight, "", 16, Tone.Dim, TextAnchor.MiddleRight, Ui.Face.Heading), c, new Vector2(-196, -48), new Vector2(200, 20), new Vector2(1, .5f)); boost = Ui.Place(Ui.Label(flight, "", 16, Tone.Dim, TextAnchor.MiddleRight, Ui.Face.Heading), c, new Vector2(-196, -70), new Vector2(200, 20), new Vector2(1, .5f));
            target = Ui.Place(Ui.Label(flight, "", 24, Tone.Text, TextAnchor.MiddleLeft, Ui.Face.Heading), c, new Vector2(196, 12), new Vector2(300, 30), new Vector2(0, .5f)); targetDist = Ui.Place(Ui.Label(flight, "", 18, Tone.Info, TextAnchor.UpperLeft, Ui.Face.Heading), c, new Vector2(196, -6), new Vector2(300, 60), new Vector2(0, 1));
            mode = Ui.Place(Ui.Label(flight, "", 20, Tone.Accent, TextAnchor.MiddleCenter, Ui.Face.Heading), c, new Vector2(0, -182), new Vector2(600, 26)); dock = Ui.Place(Ui.Label(flight, "", 19, Tone.Info, TextAnchor.UpperCenter, Ui.Face.Heading), c, new Vector2(0, -206), new Vector2(700, 80), new Vector2(.5f, 1));
            bracket = Ui.Place(Ui.Icon(flight, Ui.Diamond, Tone.Info.A(0)), c, Vector2.zero, new Vector2(40, 40)); bracketLabel = Ui.Place(Ui.Label(flight, "", 17, Tone.Info, TextAnchor.UpperCenter, Ui.Face.Heading), c, Vector2.zero, new Vector2(300, 44), new Vector2(.5f, 1)); arrow = Ui.Place(Ui.Icon(flight, Ui.Dot, Tone.Info), c, Vector2.zero, new Vector2(12, 12));
            wallet = Ui.Place(Ui.Label(root, "", 21, Tone.Text, TextAnchor.UpperRight, Ui.Face.Heading), Vector2.one, new Vector2(-40, -34), new Vector2(700, 80)); Ui.Shadow(wallet);
            message = Ui.Place(Ui.Label(root, "", 22, Tone.Text, TextAnchor.UpperCenter, Ui.Face.Heading), new Vector2(.5f, 1), new Vector2(0, -92), new Vector2(980, 30)); message.horizontalOverflow = HorizontalWrapMode.Wrap; /* a scan report takes several lines */ plate = Ui.Place(Ui.Box(root, Color.black.A(0), "Prompt plate"), new Vector2(.5f, 0), new Vector2(0, 316), new Vector2(100, 34)); prompt = Ui.Place(Ui.Label(root, "", 24, Tone.Text, TextAnchor.MiddleCenter, Ui.Face.Heading), new Vector2(.5f, 0), new Vector2(0, 316), new Vector2(900, 34));
            hint = Ui.Place(Ui.Label(root, "", 17, Tone.Dim, TextAnchor.LowerLeft, Ui.Face.Heading), Vector2.zero, new Vector2(40, 34), new Vector2(700, 200));
            foreach (var t in new Graphic[] { speed, unit, throttle, boost, target, targetDist, mode, dock, bracketLabel, message, prompt, hint }) Ui.Shadow(t);
            InitWork(); InitMining(); InitCombat(); InitStealth(); InitSpeech(); InitDiscovery(); var fc = Ui.Overlay("Fade", 90); fc.transform.SetParent(transform, false); fade = Ui.Fill(Ui.Box(fc.transform, Color.black));
        }

        /// <summary>New names to show around the nose.</summary>
        public void NewSystem()
        {
            foreach (var (l, _) in labels) Destroy(l.gameObject); labels.Clear();
            foreach (var n in g.targets) labels.Add((Ui.Place(Ui.Label(flight, n.name, 15, Tone.Dim.A(0.7f), TextAnchor.UpperCenter, Ui.Face.Heading), new Vector2(.5f, .5f), Vector2.zero, new Vector2(260, 20), new Vector2(.5f, 1)), n));
        }

        public void Message(string s, float seconds = 4.5f) { if (string.IsNullOrEmpty(s)) return; LastMessage = s; message.text = s; messageUntil = GameClock.Now + Mathf.Max(seconds, s.Length * 0.06f); }
        public void Prompt(string s) { if (s != null) promptText = s; promptAlpha = Mathf.MoveTowards(promptAlpha, s != null ? 1 : 0, GameClock.Delta * 6); }
        public void Hint(string s, bool show) { hint.text = s; hintAlpha = Mathf.MoveTowards(hintAlpha, show ? 0.85f : 0, GameClock.Delta * 1.5f); hint.color = Tone.Text.A(hintAlpha); }
        public void FadeTo(float level, bool snap = false) { fadeTarget = level; if (snap) fadeLevel = level; }
        public float FadeLevel => fadeLevel; public bool Visible { set => canvas.enabled = value; }

        /// <summary>Screen position in canvas units relative to the centre; false when behind.</summary>
        bool Project(Vector3 world, out Vector2 p)
        {
            var cam = g.rig.cam; Vector3 v = cam.WorldToViewportPoint(world); var size = root.rect.size; p = new Vector2((v.x - .5f) * size.x, (v.y - .5f) * size.y); return v.z > 0;
        }

        static void Set(Component c, Vector2 p) => ((RectTransform)c.transform).anchoredPosition = new Vector2(Mathf.Round(p.x), Mathf.Round(p.y));

        public void Tick()
        {
            fadeLevel = Mathf.MoveTowards(fadeLevel, fadeTarget, GameClock.Delta * 2.6f); fade.color = new Color(0.01f, 0.012f, 0.016f, fadeLevel); fade.enabled = fadeLevel > 0.001f;
            message.color = Tone.Text.A(Mathf.Clamp01((messageUntil - GameClock.Now) * 2)); Set(message, new Vector2(0, g.menus.ServiceOpen || g.menus.JournalOpen ? -46 : -92)); prompt.text = promptText; Set(prompt, new Vector2(0, g.rig.mode == ViewMode.Chase ? 150 : 316)); // below the ship outside, above the displays inside
            prompt.color = Tone.Text.A(promptAlpha); plate.color = Color.black.A(promptAlpha * 0.5f); plate.rectTransform.anchoredPosition = prompt.rectTransform.anchoredPosition; plate.rectTransform.sizeDelta = new Vector2(prompt.preferredWidth + 28, 34); // white letters on a bright console
            bool purse = g.Started && (g.Ashore || g.Docked) && !g.menus.NeedsCursor && !g.Paused && g.rig.mode != ViewMode.Inspect; if (wallet.enabled != purse) wallet.enabled = purse; if (purse) wallet.text = $"{g.save.credits:#,0} CR\nHOLD {g.save.CargoUnits} / {g.ship.Capacity}    {Concourse.Clock(g.save.clock)}";
            TickObjective(); TickInside(); TickSpeech(); TickDiscovery(); bool on = g.Piloting && !g.menus.MapOpen && !g.menus.JournalOpen && g.rig.mode != ViewMode.Inspect; if (flight.gameObject.activeSelf != on) flight.gameObject.SetActive(on); if (!on) return;
            var s = g.ship; bool look = g.FreeLooking || s.controlsLocked; float v = s.Speed;
            speed.text = Format.Speed(v); unit.text = v >= 1000 ? "KM/S" : "M/S"; if (v >= 1000) speed.text = (v / 1000).ToString(v < 10000 ? "0.00" : "0.0"); throttle.text = $"THR {s.throttle * 100:0}%"; boost.text = s.performance.boost <= 0 ? "NO BOOSTERS" : $"BOOST {s.boostCharge * 100:0}%"; boost.color = s.boosting ? Tone.Accent : s.boostCharge < 0.2f ? Tone.Bad : Tone.Dim;
            Project(g.rig.transform.position + s.transform.forward * 5000, out var nose); Set(reticle, nose); Set(dotCentre, nose); stickDot.enabled = !look; Set(stickDot, nose + new Vector2(g.stick.x, g.stick.y) * 146);
            lines.Clear(); if (!look && g.stick.magnitude > 0.06f) lines.Line(nose + g.stick.normalized * 10, nose + g.stick * 140, 1.4f, Tone.Accent.A(0.35f));
            float t = Mathf.Abs(s.throttle); lines.Circle(nose, 152, 2.5f, (s.throttle < 0 ? Tone.Bad : Tone.Info).A(0.75f), 32, 220, 220 - 80 * t); lines.Circle(nose, 152, 1, Tone.Dim.A(0.35f), 32, 140, 220); lines.Circle(nose, 152, 2.5f, Tone.Accent.A(0.7f), 32, -40, -40 + 80 * s.boostCharge); lines.Circle(nose, 152, 1, Tone.Dim.A(0.35f), 32, -40, 40);
            bool seatView = g.rig.mode == ViewMode.Cockpit, away = seatView && Vector3.Angle(g.rig.transform.forward, s.transform.forward) > 10; Set(mode, new Vector2(0, seatView ? 262 : -182)); Set(dock, new Vector2(0, seatView ? 238 : -206));
            foreach (var t0 in new Graphic[] { speed, unit, throttle, boost, target, targetDist }) t0.enabled = !away;
            bool pg = v > 3 && s.cruise != CruiseState.Active && Project(g.rig.transform.position + s.Velocity.normalized * 5000, out var pp); prograde.enabled = pg; if (pg) { Project(g.rig.transform.position + s.Velocity.normalized * 5000, out pp); Set(prograde, pp); }
            bool tu = s.turret != null && s.cruise == CruiseState.Off && !s.controlsLocked && Project(s.turret.AimPoint, out var tp); turret.enabled = tu; if (tu) { Project(s.turret.AimPoint, out tp); Set(turret, tp); turret.color = (s.turret.OnTarget ? Tone.Good : Tone.Accent).A(0.8f); }
            var n = g.target; double dist = n != null ? g.DistanceTo(n) : 0;
            target.text = n?.name.ToUpperInvariant() ?? ""; if (n != null) { double close = Vector3.Dot(s.Velocity, g.DirectionTo(n)); targetDist.text = Format.Distance(dist) + "\nETA " + (close > 1 ? Format.Time(dist / close) : "--:--"); } else targetDist.text = "";
            foreach (var (l, nt) in labels) { bool vis = nt != n && Project(g.ViewPoint(nt), out var q) && (q - nose).magnitude < 420; if (l.enabled != vis) l.enabled = vis; if (vis) { Project(g.ViewPoint(nt), out q); Set(l, q + Vector2.down * (14 + g.ScreenRadius(nt))); l.color = Tone.Dim.A(0.75f * Mathf.Clamp01((420 - (q - nose).magnitude) / 160)); } }
            if (n == null || n.body == null && dist < 260 || g.fold.InTunnel || g.docking.InTransit || g.docking.State == DockState.Docked) { bracketLabel.enabled = arrow.enabled = false; }
            else
            {
                var via = g.Route(out var around); var aim = around ? g.ViewPoint(via) : g.ViewPoint(n); bool front = Project(aim, out var q); var half = root.rect.size * .5f - new Vector2(80, 80); bool inside = front && Mathf.Abs(q.x) < half.x && Mathf.Abs(q.y) < half.y; arrow.enabled = !inside; bracketLabel.enabled = inside;
                if (inside) { float r = around ? 18 : Mathf.Clamp(g.ScreenRadius(n) + 10, 18, 330), k = r * 0.35f; Color c = Tone.Info.A(0.85f); foreach (int sx in new[] { -1, 1 }) foreach (int sy in new[] { -1, 1 }) { var p = q + new Vector2(sx * r, sy * r); lines.Line(p, p - new Vector2(sx * k, 0), 1.6f, c); lines.Line(p, p - new Vector2(0, sy * k), 1.6f, c); } Set(bracketLabel, q + Vector2.down * (r + 8)); bracketLabel.text = around ? $"{n.name}  {Format.Distance(dist)}\nVIA THIS POINT, CLEAR OF {around.displayName.ToUpperInvariant()}" : n.name + "  " + Format.Distance(dist); }
                else { if (!front) q = -q; q = q.normalized * 360; Set(arrow, nose + q); lines.Line(nose + q * 0.93f, nose + q, 2, Tone.Info.A(0.8f)); }
            }
            TickTools(nose, away); TickCombat(nose, away); TickStealth(nose, away); lines.SetVerticesDirty();
            mode.text = s.cruise == CruiseState.Spooling ? $"CRUISE DRIVE CHARGING  {s.cruiseTimer / s.tuning.cruiseSpool * 100:0}%" : s.cruise == CruiseState.Active ? "CRUISE" : g.fold.Busy ? g.fold.State switch { FoldState.Plotting => $"COMPANION PLOTTING  {g.fold.Progress * 100:0}%", FoldState.Aligning => "COMPANION HAS THE HELM", FoldState.Charging => $"FOLD CLOSING  {g.fold.Progress * 100:0}%", FoldState.Folded => "FOLDED SPACE", _ => "LEAVING THE FOLD" } : g.docking.InTransit ? (g.docking.State == DockState.Landing ? "GUIDED DESCENT" : "GUIDED CLIMB") : g.docking.State == DockState.Landing ? "DOCKING COMPUTER" : g.docking.State == DockState.Docked ? "DOCKED  -  " + g.station.site.padName : g.docking.State == DockState.Departing ? "DEPARTING" : g.boarding.State == BoardState.Leaving ? "RELEASING" : g.boarding.Attached ? "ALONGSIDE" : s.quiet ? "SILENT RUNNING" : "";
            if (g.docking.State == DockState.Guided) { bool close = g.docking.Distance < Docking.AutoRange; dock.text = $"{g.station.site.padName} APPROACH   {Format.Distance(g.docking.Distance)}   ALIGN {g.docking.Alignment:0}\u00b0   CLOSING {g.docking.Closing:0} M/S\n" + (close ? "[G]  ENGAGE DOCKING COMPUTER, OR FLY TO THE AMBER MARKER" : "FLY ALONG THE MARKERS"); dock.color = g.docking.Closing > 90 && close ? Tone.Bad : Tone.Info; } else { dock.color = Tone.Info; dock.text = g.boarding.State == BoardState.Attached ? "[G]  LET GO      [F]  LEAVE SEAT" : g.boarding.Busy ? "" : g.docking.State == DockState.Docked ? "[G]  DEPART      [F]  LEAVE SEAT" : g.docking.State == DockState.None && s.cruise == CruiseState.Off && !g.fold.Busy && g.docking.InRange ? (g.docking.AtGate ? $"[G]  LAND AT {g.station.site.shortName}" : $"[G]  REQUEST DOCKING AT {g.station.site.shortName}") : g.course && g.fold.State == FoldState.Idle && g.docking.State == DockState.None ? $"[K]  FOLD TO {g.course.star.displayName.ToUpperInvariant()}" : ""; }
        }
    }

    /// <summary>The cockpit's physical screens: world-space canvases on the dash.</summary>
    public sealed class CockpitDisplays : MonoBehaviour
    {
        Game g; Text tgt, tgtInfo, spd, spdUnit, state, hw, ai, aiState, clock; LineGraphic nav, gauge, wave; Image thr, bst; float next;

        public void Init(Game game)
        {
            g = game; var ship = g.ship.transform; Vector3 off = g.ship.def.dashOffset;
            var l = Screen("Navigation display", ship, off + new Vector3(-0.72f, 0.73f, 6.14f), new Vector3(28, -22, 0), new Vector2(0.50f, 0.29f)); Header(l, "NAVIGATION");
            nav = Ui.Fill(Ui.Node("Chart", l).gameObject.AddComponent<LineGraphic>()); tgt = Ui.Place(Ui.Label(l, "", 34, Tone.Text, TextAnchor.UpperLeft, Ui.Face.Bold), new Vector2(0, 1), new Vector2(250, -48), new Vector2(240, 40)); tgt.horizontalOverflow = HorizontalWrapMode.Wrap; tgt.verticalOverflow = VerticalWrapMode.Truncate; tgt.resizeTextForBestFit = true; tgt.resizeTextMinSize = 14; tgt.resizeTextMaxSize = 34; /* long names get smaller */ tgtInfo = Ui.Place(Ui.Label(l, "", 21, Tone.Info, TextAnchor.UpperLeft, Ui.Face.Mono), new Vector2(0, 1), new Vector2(250, -92), new Vector2(240, 180));
            var c = Screen("Flight display", ship, off + new Vector3(0, 0.76f, 6.22f), new Vector3(28, 0, 0), new Vector2(0.62f, 0.31f)); Header(c, g.ship.def.displayName.ToUpperInvariant() + "  FLIGHT"); clock = Ui.Place(Ui.Label(c, "", 20, Tone.Dim, TextAnchor.MiddleRight, Ui.Face.Mono), Vector2.one, new Vector2(-16, -8), new Vector2(200, 24));
            gauge = Ui.Fill(Ui.Node("Horizon", c).gameObject.AddComponent<LineGraphic>()); spd = Ui.Place(Ui.Label(c, "0", 76, Tone.Text, TextAnchor.MiddleLeft, Ui.Face.Bold), new Vector2(0, .5f), new Vector2(34, 12), new Vector2(200, 80)); spdUnit = Ui.Place(Ui.Label(c, "M/S", 22, Tone.Dim, TextAnchor.MiddleLeft, Ui.Face.Heading), new Vector2(0, .5f), new Vector2(36, -36), new Vector2(200, 24)); state = Ui.Place(Ui.Label(c, "", 24, Tone.Accent, TextAnchor.MiddleLeft, Ui.Face.Heading), Vector2.zero, new Vector2(34, 22), new Vector2(400, 28)); state.horizontalOverflow = HorizontalWrapMode.Wrap; state.resizeTextForBestFit = true; state.resizeTextMinSize = 13; state.resizeTextMaxSize = 24;
            thr = Bar(c, "THR", 0); bst = Bar(c, "BST", 1);
            var r = Screen("Systems display", ship, off + new Vector3(0.72f, 0.73f, 6.14f), new Vector3(28, 22, 0), new Vector2(0.50f, 0.29f)); Header(r, "HARDWARE"); hw = Ui.Place(Ui.Label(r, "", 20, Tone.Text, TextAnchor.UpperLeft, Ui.Face.Mono), new Vector2(0, 1), new Vector2(18, -48), new Vector2(460, 230)); hw.supportRichText = true;
            // The ship's own certified AI. Name and character are still open; it speaks as COMPANION.
            var a = Screen("Companion interface", ship, off + new Vector3(0.98f, 0.83f, 5.62f), new Vector3(24, 62, 0), new Vector2(0.24f, 0.17f), true); ai = Ui.Place(Ui.Label(a, "COMPANION CORE", 19, Tone.Accent, TextAnchor.UpperCenter, Ui.Face.Heading), new Vector2(.5f, 1), new Vector2(0, -12), new Vector2(230, 22)); aiState = Ui.Place(Ui.Label(a, "", 14, Tone.Dim, TextAnchor.LowerCenter, Ui.Face.Mono), new Vector2(.5f, 0), new Vector2(0, 12), new Vector2(230, 40)); wave = Ui.Fill(Ui.Node("Wave", a).gameObject.AddComponent<LineGraphic>());
        }

        static RectTransform Screen(string n, Transform ship, Vector3 centre, Vector3 euler, Vector2 size, bool housing = false)
        {
            var q = Quaternion.Euler(euler); var c = Ui.World(n, ship, centre + q * Vector3.back * 0.062f, q, size, 1000); Ui.Fill(Ui.Box(c.transform, new Color(0.012f, 0.028f, 0.034f, 1))); Ui.Fill(Ui.Box(c.transform, Tone.Info.A(0.035f))); var frame = Ui.Fill(Ui.Node("Frame", c.transform).gameObject.AddComponent<LineGraphic>()); var h = size * 500 - Vector2.one * 4; frame.Line(-h, new Vector2(h.x, -h.y), 2, Tone.Line); frame.Line(new Vector2(h.x, -h.y), h, 2, Tone.Line); frame.Line(h, new Vector2(-h.x, h.y), 2, Tone.Line); frame.Line(new Vector2(-h.x, h.y), -h, 2, Tone.Line);
            if (housing) { var go = GameObject.CreatePrimitive(PrimitiveType.Cube); Destroy(go.GetComponent<Collider>()); go.name = "Housing"; go.transform.SetParent(ship, false); go.transform.localPosition = centre + q * Vector3.back * 0.035f; go.transform.localRotation = q; go.transform.localScale = new Vector3(size.x + 0.03f, size.y + 0.03f, 0.05f); var m = new Material(Ui.Assets.decal); m.SetTexture("_Tex", Texture2D.whiteTexture); m.SetColor("_Color", new Color(0.05f, 0.055f, 0.06f, 1)); m.renderQueue = 2450; go.GetComponent<MeshRenderer>().sharedMaterial = m; }
            return (RectTransform)c.transform;
        }

        static void Header(RectTransform p, string s) { Ui.Place(Ui.Label(p, s, 22, Tone.Info, TextAnchor.MiddleLeft, Ui.Face.Heading), new Vector2(0, 1), new Vector2(18, -8), new Vector2(300, 26)); var l = Ui.Box(p, Tone.Line); Ui.Place(l, new Vector2(0, 1), new Vector2(16, -38), new Vector2(p.sizeDelta.x - 32, 1.5f)); }
        static Image Bar(RectTransform p, string s, int i) { float x = -30 - i * 44; Ui.Place(Ui.Label(p, s, 16, Tone.Dim, TextAnchor.MiddleCenter, Ui.Face.Heading), new Vector2(1, 0), new Vector2(x + 12, 14), new Vector2(48, 18)); Ui.Place(Ui.Box(p, Tone.Line.A(0.4f)), new Vector2(1, 0), new Vector2(x, 38), new Vector2(22, 200)); return Ui.Place(Ui.Box(p, i == 0 ? Tone.Info : Tone.Accent), new Vector2(1, 0), new Vector2(x, 38), new Vector2(22, 0)); }

        public void Tick()
        {
            var s = g.ship; float v = s.Speed;
            ((RectTransform)thr.transform).sizeDelta = new Vector2(22, 200 * Mathf.Abs(s.throttle)); ((RectTransform)bst.transform).sizeDelta = new Vector2(22, 200 * s.boostCharge);
            if (GameClock.Now < next) return; next = GameClock.Now + 0.066f; // screens refresh at 15 Hz, which also reads as hardware
            spd.text = v < 1000 ? $"{v:0}" : (v / 1000).ToString("0.0"); spdUnit.text = v < 1000 ? "M/S" : "KM/S"; clock.text = Concourse.Clock(g.save.clock);
            state.text = s.cruise != CruiseState.Off ? "CRUISE DRIVE " + (s.cruise == CruiseState.Active ? "ENGAGED" : "CHARGING") : s.cruiseBlock != null && g.docking.State == DockState.None ? "CRUISE: " + s.cruiseBlock : g.docking.State != DockState.None ? "DOCKING: " + g.docking.State.ToString().ToUpperInvariant() : "ASSIST ON";
            // Attitude relative to the orbital plane
            gauge.segs.Clear(); Vector2 o = new Vector2(20, -6); float R = 88; gauge.Circle(o, R, 2, Tone.Line, 48); Vector3 up = Quaternion.Inverse(s.transform.rotation) * Vector3.up; float roll = Mathf.Atan2(up.x, up.y), pitch = Mathf.Asin(Mathf.Clamp(s.transform.forward.y, -1, 1)); Vector2 ax = new Vector2(Mathf.Cos(roll), -Mathf.Sin(roll)), ay = new Vector2(Mathf.Sin(roll), Mathf.Cos(roll));
            for (int i = -2; i <= 2; i++) { float y = i * 34 - pitch * 65; if (Mathf.Abs(y) > R * 0.8f) continue; float w = i == 0 ? 62 : 22; gauge.Line(o + ay * y - ax * w, o + ay * y - ax * 9, i == 0 ? 3 : 1.5f, Tone.Info.A(i == 0 ? 0.9f : 0.5f)); gauge.Line(o + ay * y + ax * 9, o + ay * y + ax * w, i == 0 ? 3 : 1.5f, Tone.Info.A(i == 0 ? 0.9f : 0.5f)); }
            gauge.Line(o - Vector2.right * 8, o + Vector2.right * 8, 2.5f, Tone.Accent); gauge.Line(o - Vector2.up * 8, o + Vector2.up * 8, 2.5f, Tone.Accent); gauge.SetVerticesDirty();
            // Miniature system chart
            nav.segs.Clear(); Vector2 no = new Vector2(-126, -16); var sys = g.system; double max = Data.MapScale.OuterKm(sys) * 1.05; float k = (float)(104 / max); nav.Circle(no, 7, 5, new Color(1, 0.35f, 0.15f), 14); foreach (var t in g.targets) if (t.body != null && t.body.kind == Data.BodyKind.Planet) { float r = (float)sys.OrbitKm(t.body) * k; nav.Circle(no, r, 1, Tone.Line.A(0.5f), 40); var p = no + new Vector2((float)t.position.x, (float)t.position.z) / 1000 * k; nav.Circle(p, 2.5f, 4, t == g.target ? Tone.Accent : Tone.Text, 8); }
            foreach (var t in g.targets) if (t.station || t.wreck) nav.Circle(no + new Vector2((float)t.position.x, (float)t.position.z) / 1000 * k, 2, 2.5f, t == g.target || t.station && g.WorkAt(t.Site.id) > 0 ? Tone.Accent : Tone.Info, 6); if (sys.HasBelt) nav.Circle(no, (float)sys.belt.orbitKm * k, 1.5f, Tone.Dim.A(0.5f), 48, 0, 360, true); var me = g.ship.WorldPosition / 1000; var mp = no + new Vector2((float)me.x, (float)me.z) * k; Vector3 f = s.transform.forward; nav.Circle(mp, 4, 2, Tone.Good, 10); nav.Line(mp, mp + new Vector2(f.x, f.z).normalized * 13, 2, Tone.Good); nav.SetVerticesDirty();
            tgt.text = g.target?.name.ToUpperInvariant() ?? "NO TARGET"; tgtInfo.text = g.target == null ? "[T] CYCLE\n[M] MAP" : $"{g.target.kind}\nRNG {Format.Distance(g.DistanceTo(g.target))}\nBRG {Vector3.Angle(s.transform.forward, g.DirectionTo(g.target)):0} DEG";
            var sb = new System.Text.StringBuilder(); hw.fontSize = s.hardware.mounts.Count > 8 ? 17 : 20; foreach (var m in s.hardware.mounts) { bool ok = m.module != null; if (!ok && m.point.type == Data.MountType.InteriorCargo) continue; sb.Append(ok ? "<color=#6FE0A0>\u25a0</color> " : "<color=#FF5A3C>\u25a1</color> ").Append(m.point.displayName.ToUpperInvariant().PadRight(15)).Append(ok ? m.module.def.displayName.ToUpperInvariant() : "<color=#FF5A3C>EMPTY</color>").Append('\n'); }
            sb.Append($"HOLD            {g.save.CargoUnits} / {s.Capacity}\n"); sb.Append($"<color=#869AA0>MASS {(s.hardware.Mass(s.def.hullMass) + s.CargoMass) / 1000:0.0} T   PWR {(s.hardware.PowerBalance < 0 ? $"<color=#FF5A3C>{s.hardware.PowerBalance:0}</color>" : $"+{s.hardware.PowerBalance:0}")} KW</color>"); hw.text = sb.ToString();
            var fd = g.fold; aiState.text = fd.State switch { FoldState.Plotting => $"PLOTTING FOLD {fd.Progress * 100:0}%\nINTERNETV4 LINK", FoldState.Aligning => "SOLUTION VALID\nTURNING THE SHIP", FoldState.Charging => $"CLOSING FOLD {fd.Progress * 100:0}%\nHOLD ON", FoldState.Folded => "IN THE FOLD\nKEEPING IT SHUT", FoldState.Leaving => "OPENING\nEXIT CONFIRMED", _ => g.course ? "COURSE SET\n[K] TO FOLD" : g.Tracked is Economy.Contract job ? "CONTRACT TRACKED\n" + (job.deadline > 0 ? $"{System.Math.Max(0, job.TimeLeft(g.save.clock)):0.0} H LEFT" : "NO DEADLINE") : "CERTIFIED, LISTENING\nINTERNETV4 LINK OK" }; float busy = fd.Busy ? 2.4f : 1;
            wave.segs.Clear(); for (int i = 0; i < 40; i++) { float x0 = -95 + i * 4.75f; float A(float q) => Mathf.Sin(q * 0.11f + Time.time * 1.3f * busy) * 3 * busy * Mathf.Exp(-q * q * 0.0004f); wave.Line(new Vector2(x0, A(x0) + 4), new Vector2(x0 + 4.75f, A(x0 + 4.75f) + 4), 2, Tone.Accent.A(0.5f)); } wave.SetVerticesDirty();
        }
    }
}
