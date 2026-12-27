using HumanityScattered.Combat;
using HumanityScattered.Player;
using HumanityScattered.Ships;
using HumanityScattered.Space;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.UI;

using Security = HumanityScattered.Combat.Security;
using Task = HumanityScattered.Combat.Task;

namespace HumanityScattered.UI
{
    /// <summary>
    /// Stealth instruments. Outside: how loud the ship is and why, what the nearest crew makes of it, and a plan of the space
    /// she watches once her sensors are known. Inside another ship: what the security there knows, and the work in hand.
    /// </summary>
    public sealed partial class Hud
    {
        RectTransform inside; LineGraphic work; Text signalText, signalWhy, watchName, watchInfo, planText, planNote, wayText, guardState, guardInfo, workText; const int PlanSteps = 48; readonly float[] plan = new float[PlanSteps]; int planAt; Vessel planOf; float insideNext;
        /// <summary>What the stealth instruments say at the moment, for tests.</summary>
        public string WatchText => watchName.enabled ? watchName.text + " " + watchInfo.text : ""; public string GuardText => inside.gameObject.activeSelf ? guardState.text + " " + guardInfo.text : ""; public bool PlanShown => planText.enabled; public string WayText => wayText.enabled ? wayText.text : "";
        public static Color AlertColour(Alertness a) => a == Alertness.Detected ? Tone.Bad : a == Alertness.Investigating ? Tone.Accent : a == Alertness.Suspicious ? new Color(0.95f, 0.85f, 0.45f) : Tone.Good;
        public static Color GuardColour(Security s) => s == Security.Alarm ? Tone.Bad : s == Security.Searching ? Tone.Accent : s == Security.Curious ? new Color(0.95f, 0.85f, 0.45f) : Tone.Good;

        void InitStealth()
        {
            var c = new Vector2(.5f, .5f); signalText = Ui.Place(Ui.Label(flight, "SIGNATURE", 15, Tone.Dim, TextAnchor.MiddleRight, Ui.Face.Heading), c, new Vector2(-306, -158), new Vector2(160, 18), new Vector2(1, .5f)); signalWhy = Ui.Place(Ui.Label(flight, "", 14, Tone.Dim, TextAnchor.MiddleRight, Ui.Face.Heading), c, new Vector2(-196, -177), new Vector2(300, 18), new Vector2(1, .5f));
            watchName = Ui.Place(Ui.Label(flight, "", 19, Tone.Text, TextAnchor.MiddleCenter, Ui.Face.Heading), c, new Vector2(0, 246), new Vector2(700, 24)); watchInfo = Ui.Place(Ui.Label(flight, "", 16, Tone.Dim, TextAnchor.MiddleCenter, Ui.Face.Heading), c, new Vector2(0, 218), new Vector2(700, 20)); wayText = Ui.Place(Ui.Label(flight, "", 16, Tone.Info, TextAnchor.UpperCenter, Ui.Face.Heading), c, Vector2.zero, new Vector2(420, 44), new Vector2(.5f, 1));
            planText = Ui.Place(Ui.Label(flight, "", 15, Tone.Dim, TextAnchor.MiddleLeft, Ui.Face.Heading), new Vector2(0, 1), new Vector2(40, -160), new Vector2(360, 20)); planNote = Ui.Place(Ui.Label(flight, "", 14, Tone.Dim, TextAnchor.UpperLeft, Ui.Face.Heading), new Vector2(0, 1), new Vector2(40, -398), new Vector2(360, 40));
            inside = Ui.Fill(Ui.Node("Inside", root)); work = Ui.Fill(Ui.Node("Work", inside).gameObject.AddComponent<LineGraphic>()); work.raycastTarget = false; guardState = Ui.Place(Ui.Label(inside, "", 26, Tone.Good, TextAnchor.MiddleRight, Ui.Face.Heading), Vector2.one, new Vector2(-40, -34), new Vector2(520, 32)); guardInfo = Ui.Place(Ui.Label(inside, "", 18, Tone.Dim, TextAnchor.UpperRight, Ui.Face.Heading), Vector2.one, new Vector2(-40, -88), new Vector2(520, 110)); guardInfo.supportRichText = true; workText = Ui.Place(Ui.Label(inside, "", 20, Tone.Text, TextAnchor.MiddleCenter, Ui.Face.Heading), c, new Vector2(0, -92), new Vector2(700, 26));
            foreach (var t in new Graphic[] { signalText, signalWhy, watchName, watchInfo, wayText, planText, planNote, guardState, guardInfo, workText }) Ui.Shadow(t); inside.gameObject.SetActive(false);
        }

        /// <summary>Signature that fills the bar: a freighter in cruise is far beyond it, a silent Nightjar hardly shows.</summary>
        const float FullBar = 150;
        void TickStealth(Vector2 nose, bool away)
        {
            var h = g.hiding; bool open = !g.Docked && !g.fold.Busy && !g.docking.InTransit && !g.boarding.Attached; signalText.enabled = signalWhy.enabled = open && !away; if (open && !away)
            {
                float share = Mathf.Sqrt(Mathf.Clamp01(h.now.Total / FullBar)); var c = h.now.Total < Hiding.Prey ? Tone.Good : h.now.Total < Signature.Nominal ? Tone.Accent : Tone.Bad; Bar(new Vector2(-296, -158), 100, share, c); signalText.text = g.ship.quiet ? "SILENT" : "SIGNATURE"; signalText.color = g.ship.quiet ? Tone.Good : Tone.Dim; signalWhy.text = $"{h.now.Total:0}   MOST FROM {h.now.Loudest}";
            }
            var v = h.Closest; bool eyes = open && v != null && v.foe != g.fighter; watchName.enabled = watchInfo.enabled = eyes; if (eyes)
            {
                var w = v.watch; var c = AlertColour(w.state); watchName.text = $"{v.name.ToUpperInvariant()}: {w.state.ToString().ToUpperInvariant()}"; watchName.color = c; float range = h.NoticedAt(v); double far = math.distance(v.position, g.ship.WorldPosition); watchInfo.text = w.Sees ? "SHE CAN SEE US WHERE WE ARE" : $"WOULD NOTICE US AT {Format.Distance(range).ToUpperInvariant()}   NOW {Format.Distance(far).ToUpperInvariant()}"; watchInfo.color = w.Sees ? c : Tone.Dim; Bar(new Vector2(-80, 232), 160, w.level, c, 4);
            }
            Plan(open); Way(open);
        }

        /// <summary>Seen from above her, bow up: the space in which this ship would be noticed as loud as it is now.</summary>
        void Plan(bool open)
        {
            var v = g.Locked; bool on = open && v != null && v.eyesKnown && v.Alive && v.eyes != null && g.StanceOf(v) == Stance.Hostile; planText.enabled = planNote.enabled = on; if (!on) { planOf = null; return; }
            float total = g.hiding.now.Total; bool fresh = planOf != v; planOf = v; for (int i = 0; i < (fresh ? PlanSteps : 2); i++) { planAt = (planAt + 1) % PlanSteps; float a = planAt * 360f / PlanSteps; plan[planAt] = Coverage.RangeFrom(v.def, v.eyes, Quaternion.Euler(0, a, 0) * Vector3.forward, total); }
            float widest = 1; foreach (float r in plan) widest = Mathf.Max(widest, r); Vector3 me = g.hiding.Local(v); float scale = 96 / Mathf.Max(600, widest); var o = new Vector2(-root.rect.width / 2 + 150, root.rect.height / 2 - 286); lines.Circle(o, 100, 1, Tone.Line.A(0.6f), 48); var c = AlertColour(v.watch.state); Vector2 P(int i) { float a = i * Mathf.PI * 2 / PlanSteps; return o + new Vector2(Mathf.Sin(a), Mathf.Cos(a)) * Mathf.Max(3, plan[i % PlanSteps] * scale); } for (int i = 0; i < PlanSteps; i++) lines.Line(P(i), P(i + 1), 2, c.A(0.85f));
            lines.Line(o + new Vector2(0, 9), o + new Vector2(-5, -8), 2, Tone.Text); lines.Line(o + new Vector2(0, 9), o + new Vector2(5, -8), 2, Tone.Text); lines.Line(o + new Vector2(-5, -8), o + new Vector2(5, -8), 2, Tone.Text); var flat = new Vector2(me.x, me.z) * scale; bool off = flat.magnitude > 100; if (off) flat = flat.normalized * 100; lines.Circle(o + flat, off ? 3 : 5, 2.5f, Tone.Info, 12);
            planText.text = $"{v.name.ToUpperInvariant()}: WHAT SHE WATCHES"; planNote.text = $"{Format.Distance(widest).ToUpperInvariant()} AT MOST. WE ARE {(Mathf.Abs(me.y) < 150 ? "LEVEL WITH HER" : me.y > 0 ? $"{Format.Distance(me.y).ToUpperInvariant()} ABOVE" : $"{Format.Distance(-me.y).ToUpperInvariant()} BELOW")}";
        }

        /// <summary>Known boarding ports. The nearest says what the docking key would do.</summary>
        void Way(bool open)
        {
            var b = g.boarding; wayText.enabled = false; if (!open || g.ship.cruise != CruiseState.Off) return; if (b.State == BoardState.Approach) { wayText.enabled = true; Set(wayText, new Vector2(0, -240)); wayText.text = "BOARDING COMPUTER HAS THE HELM\n[G]  BREAK OFF"; wayText.color = Tone.Info; return; }
            foreach (var p in b.Known) { if (!p.Hull) continue; Vector3 at = p.WorldEnd; float d = Vector3.Distance(at, g.ship.transform.position); if (d > 6000 || !Project(at, out var q)) continue; bool near = p == b.Near && d < 700; string why = near ? b.Block(p) : null; bool facing = Vector3.Angle(g.rig.transform.position - at, p.WorldOut) < 88; var c = (near && why == null ? Tone.Good : Tone.Info).A(facing ? 0.95f : 0.3f); lines.Circle(q, 12, 2, c, 4); lines.Circle(q, 5, 2, c, 4); if (!near) continue; wayText.enabled = true; Set(wayText, q + Vector2.down * 18); wayText.text = $"BOARDING PORT  {Mathf.Max(0, d - BoardedShip.Gap):0} M\n" + (why ?? "[G]  GO ALONGSIDE"); wayText.color = why == null ? Tone.Good : Tone.Text; }
        }

        /// <summary>On foot in another ship.</summary>
        void TickInside()
        {
            var b = g.boarding; var r = b.Rules; bool on = g.Started && r != null && b.Attached && !g.Seated && !g.Paused && !g.menus.NeedsCursor && g.walker.OutsideShip; if (inside.gameObject.activeSelf != on) inside.gameObject.SetActive(on); if (!on) return; work.Clear();
            var c = GuardColour(r.state); guardState.color = c; guardState.text = r.state switch { Security.Alarm => r.crew ? $"ALARM   CREW IN {Mathf.Max(0, r.alarmLeft):0} S" : "ALARM   THE GUARD IS AFTER YOU", Security.Searching => "GUARDS ARE SEARCHING", Security.Curious => "SOMETHING WAS NOTICED", _ => "NOBODY KNOWS YOU ARE HERE" }; var o = new Vector2(root.rect.width / 2 - 240, root.rect.height / 2 - 78); work.Line(o, o + Vector2.right * 200, 6, Tone.Line.A(0.55f)); if (r.level > 0.004f) work.Line(o + Vector2.right * 200 * (1 - r.level), o + Vector2.right * 200, 6, c);
            if (Time.unscaledTime >= insideNext) { insideNext = Time.unscaledTime + 0.2f; string s = r.Seen ? "<color=#FF5A3C>IN VIEW</color>\n" : ""; if (r.camerasOff > 0) s += $"CAMERAS BLIND  {r.camerasOff:0} S\n"; foreach (var d in r.drones) if (!d.On) s += $"GUARD OFF  {d.offFor:0} S\n"; if (b.Carrying) s += $"CARRYING  {b.Carrying.displayName.ToUpperInvariant()}\n"; guardInfo.text = s; }
            bool busy = r.Doing != Task.None; workText.enabled = busy; if (!busy) return; workText.text = r.Doing switch { Task.Bypass => "BYPASSING THE LOCK", Task.Terminal => "AT THE SECURITY TERMINAL", Task.Cover => "COVERING THE CAMERA", Task.Breaker => "PULLING THE BREAKER", Task.Records => "COPYING THE RECORDS", Task.Coupling => "PREPARING THE COUPLING", Task.Clamps => "RELEASING THE CLAMPS", _ => "LIFTING" }; work.Line(new Vector2(-110, -112), new Vector2(110, -112), 7, Tone.Line.A(0.6f)); work.Line(new Vector2(-110, -112), new Vector2(-110 + 220 * r.Progress, -112), 7, Tone.Accent);
        }
    }
}
