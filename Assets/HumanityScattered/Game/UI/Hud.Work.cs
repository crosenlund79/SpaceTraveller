using System.Collections.Generic;
using HumanityScattered.Economy;
using HumanityScattered.Player;
using HumanityScattered.Ships;
using HumanityScattered.Space;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.UI;

namespace HumanityScattered.UI
{
    /// <summary>Working instruments: the tracked contract, the chosen tool, scan results and marks on rocks and wreckage.</summary>
    public sealed partial class Hud
    {
        RectTransform job, bench; Text jobTitle, jobStep, jobInfo, toolName, toolInfo, scanTitle, scanInfo, yields, blocked; Image jobBar; readonly List<Text> marks = new List<Text>(); float jobNext; const int MarkCount = 14;

        void InitWork()
        {
            job = Ui.Place(Ui.Node("Contract", root), new Vector2(0, 1), new Vector2(40, -34), new Vector2(520, 110)); jobBar = Ui.Place(Ui.Box(job, Tone.Accent), new Vector2(0, 1), Vector2.zero, new Vector2(3, 84)); jobTitle = Ui.Place(Ui.Label(job, "", 17, Tone.Dim, TextAnchor.MiddleLeft, Ui.Face.Heading), new Vector2(0, 1), new Vector2(16, 0), new Vector2(500, 24)); jobStep = Ui.Place(Ui.Label(job, "", 24, Tone.Text, TextAnchor.MiddleLeft, Ui.Face.Heading), new Vector2(0, 1), new Vector2(16, -24), new Vector2(560, 32)); jobInfo = Ui.Place(Ui.Label(job, "", 17, Tone.Info, TextAnchor.UpperLeft, Ui.Face.Heading), new Vector2(0, 1), new Vector2(16, -58), new Vector2(560, 48)); jobInfo.supportRichText = true;
            bench = Ui.Place(Ui.Node("Tools", flight), new Vector2(1, 1), new Vector2(-40, -34), new Vector2(460, 300)); toolName = Ui.Place(Ui.Label(bench, "", 22, Tone.Accent, TextAnchor.MiddleRight, Ui.Face.Heading), Vector2.one, Vector2.zero, new Vector2(460, 28)); toolInfo = Ui.Place(Ui.Label(bench, "", 17, Tone.Dim, TextAnchor.UpperRight, Ui.Face.Heading), Vector2.one, new Vector2(0, -30), new Vector2(460, 48)); scanTitle = Ui.Place(Ui.Label(bench, "", 20, Tone.Text, TextAnchor.MiddleRight, Ui.Face.Heading), Vector2.one, new Vector2(0, -92), new Vector2(460, 26)); scanInfo = Ui.Place(Ui.Label(bench, "", 17, Tone.Info, TextAnchor.UpperRight, Ui.Face.Heading), Vector2.one, new Vector2(0, -122), new Vector2(460, 180)); scanInfo.supportRichText = true;
            var c = new Vector2(.5f, .5f); yields = Ui.Place(Ui.Label(flight, "", 21, Tone.Good, TextAnchor.MiddleCenter, Ui.Face.Heading), c, new Vector2(0, 196), new Vector2(900, 28)); blocked = Ui.Place(Ui.Label(flight, "", 19, Tone.Bad, TextAnchor.MiddleCenter, Ui.Face.Heading), c, new Vector2(0, 170), new Vector2(700, 26));
            for (int i = 0; i < MarkCount; i++) marks.Add(Ui.Place(Ui.Label(flight, "", 15, Tone.Info, TextAnchor.UpperCenter, Ui.Face.Heading), c, Vector2.zero, new Vector2(260, 40), new Vector2(.5f, 1))); foreach (var t in new[] { jobTitle, jobStep, jobInfo, toolName, toolInfo, scanTitle, scanInfo, yields, blocked }) Ui.Shadow(t); foreach (var t in marks) Ui.Shadow(t);
        }

        void TickObjective()
        {
            var c = g.Started && !g.Paused && !g.menus.NeedsCursor && g.rig.mode != ViewMode.Inspect && !g.fold.InTunnel ? g.Tracked : null; if (job.gameObject.activeSelf != (c != null)) { job.gameObject.SetActive(c != null); jobNext = 0; } if (c == null || GameClock.Now < jobNext) return; jobNext = GameClock.Now + 0.2f;
            var s = g.Step(c); jobTitle.text = $"{g.Describe(c).ToUpperInvariant()}   {c.reward:#,0} CR"; jobStep.text = s.text; double left = c.TimeLeft(g.save.clock); string line = s.target != null && s.key != "hand" ? Format.Distance(g.DistanceTo(s.target)).ToUpperInvariant() + "    " : ""; if (c.deadline > 0) line += left < 3 ? $"<color=#FF5A3C>{math.max(0, left):0.0} H LEFT</color>" : $"{left:0.0} H LEFT"; if (c.kind == ContractKind.Mining) line += $"    {math.min(c.units, c.delivered + g.save.Mined(c.commodity))} / {c.units}"; if (c.Security) line = line.TrimEnd(); jobInfo.text = line + "\n<color=#869AA0>" + s.detail + "</color>"; jobBar.color = left < 3 ? Tone.Bad : Tone.Accent;
        }

        int used; void Mark(Vector3 at, string text, Color c, float drop = 14) { if (used >= MarkCount || !Project(at, out var q)) return; var m = marks[used++]; m.enabled = true; Set(m, q + Vector2.down * drop); m.text = text; m.color = c; }
        void Brackets(Vector2 q, float r, Color c) { float k = r * 0.35f; foreach (int sx in new[] { -1, 1 }) foreach (int sy in new[] { -1, 1 }) { var p = q + new Vector2(sx * r, sy * r); lines.Line(p, p - new Vector2(sx * k, 0), 1.4f, c); lines.Line(p, p - new Vector2(0, sy * k), 1.4f, c); } }
        float Radius(Vector3 at, float r) => Mathf.Clamp(r / Mathf.Max(1, Vector3.Distance(at, g.rig.transform.position)) / Mathf.Tan(g.rig.cam.fieldOfView * Mathf.Deg2Rad / 2) * 540, 8, 420);

        /// <summary>Tool, scanner and marks. Drawn only in open space at normal speed.</summary>
        void TickTools(Vector2 nose, bool away)
        {
            var t = g.tools; var s = g.ship; used = 0; bool open = s.cruise == CruiseState.Off && !s.controlsLocked && !g.fold.Busy && !g.Docked && g.docking.State == DockState.None; if (bench.gameObject.activeSelf != open) bench.gameObject.SetActive(open); yields.enabled = blocked.enabled = open; bool rock = open && t.LooksAtRock;
            if (open)
            {
                toolName.text = "[" + ((int)t.tool + 1) + "]  " + ShipTools.Name(t.tool); toolInfo.text = $"HOLD {g.save.CargoUnits} / {s.Capacity}" + (t.Power < 0.995f ? $"\nPOWER SHORT: TOOLS AT {t.Power * 100:0}%" : ""); toolInfo.color = g.save.CargoUnits >= s.Capacity || t.Power < 0.995f ? Tone.Accent : Tone.Dim; yields.text = Time.time < t.yieldUntil && t.Cutting == 0 ? t.LastYield : ""; blocked.text = t.Blocked ?? "";
                if (t.scanning != ScanKind.None) { scanTitle.text = $"{(t.scanning == ScanKind.Survey ? "SURVEYING" : "SCANNING")}  {t.ScanProgress * 100:0}%"; scanInfo.text = ""; lines.Circle(nose, 60, 2.5f, Tone.Info.A(0.9f), 40, 90 - 360 * t.ScanProgress, 90); if (t.scanning == ScanKind.Survey) lines.Circle(nose, 60 + 240 * t.ScanProgress, 1.2f, Tone.Info.A(0.5f * (1 - t.ScanProgress)), 64); }
                else if (t.LookedWreck) Wreckage(t.LookedWreck); else if (rock) Rock(t); else { scanTitle.text = ""; scanInfo.text = t.Scanner ? "[R]  SURVEY" : "NO SCANNER"; }
                if (t.Freed > 0) lines.Circle(nose, 60, 3, Tone.Info, 40, 90 - 360 * t.Freed, 90);
                if (Time.time < t.marksUntil) foreach (var m in t.marks) { int i = g.field.Find(m.id); if (i < 0 || g.field[i].radius <= 0 || rock && t.looked.id == m.id) continue; Vector3 at = WorldSpace.ToLocal(m.position); if (!Project(at, out var q)) continue; float r = Radius(at, m.radius * 0.8f); Brackets(q, r, Tone.Info.A(0.5f)); Mark(at, $"{Minerals.Name(m.kind)}  {m.grade}\n{Format.Distance(Vector3.Distance(at, s.transform.position))}", Tone.Info.A(0.85f), r + 6); }
            }
            TickMeter(nose, open); for (int i = used; i < MarkCount; i++) marks[i].enabled = false;
        }

        void Rock(ShipTools t)
        {
            var r = t.looked; Vector3 at = WorldSpace.ToLocal(r.position); if (Project(at, out var q)) Brackets(q, Radius(at, r.radius * 0.85f), Tone.Text.A(0.35f)); if (!t.Scanned(r.id)) { scanTitle.text = Minerals.Name(Minerals.Kind(r.variant)) + "?"; scanInfo.text = $"{t.LookDistance:0} M" + (t.Scanner ? "    [R]  SCAN" : ""); return; }
            var c = g.field.Content(r); float left = Mathf.Max(0, c.units - g.field.Taken(r.id)); scanTitle.text = $"{Minerals.Name(c.kind)}   {c.Grade}"; var sb = new System.Text.StringBuilder(); sb.Append($"{t.LookDistance:0} M    {left:0} OF {c.units:0} UNITS LEFT\n"); for (int i = 0; i < c.shares.Length; i++) if (c.shares[i] > 0.004f) { var good = g.assets.Commodity(Minerals.Ids[i]); sb.Append($"<color=#{ColorUtility.ToHtmlStringRGB(good.color)}>{good.displayName.ToUpperInvariant()}</color>  {c.shares[i] * 100:0}%\n"); } scanInfo.text = sb.ToString(); if (left < 1) return;
            // Seams: the marked places that face the ship. The laser works faster and richer on them.
            var turn = g.field.RotationOf(r); for (int i = 0; i < t.SeamsShown(r.id); i++) { Vector3 d = turn * (Vector3)Minerals.Seam(r.id, i); if (Vector3.Dot(d, (g.rig.transform.position - at).normalized) < 0.12f || !Project(at + d * r.radius * 0.74f, out var p)) continue; bool hot = t.Working && t.OnSeam && t.tool == Tool.Mining; float w = 11 + 3 * Mathf.Sin(Time.time * 5); var col = hot ? Tone.Good : Tone.Accent; lines.Circle(p, w, 2.2f, col.A(0.9f), 6); lines.Circle(p, 3, 3, col, 6); }
        }

        void Wreckage(Wreck w)
        {
            var beam = g.tools.Recovery; scanTitle.text = w.def.displayName.ToUpperInvariant(); float d = Vector3.Distance(g.ship.transform.position, WorldSpace.ToLocal(w.position)); if (!w.Scanned) { scanInfo.text = $"{Format.Distance(d)}    [R]  SCAN"; return; } var sb = new System.Text.StringBuilder(w.def.vessel ? "BOARDING PORT MARKED. [G] ALONGSIDE\n" : ""); sb.Append(w.loot.Count == 0 ? w.def.vessel ? "" : "PICKED CLEAN" : $"{w.loot.Count} THINGS TO RECOVER\n" + (beam ? "" : "<color=#FF5A3C>NO RECOVERY BEAM FITTED</color>\n"));
            foreach (var l in w.loot) { if (!l.root) continue; float far = Vector3.Distance(g.ship.transform.position, l.root.position); bool it = l == g.tools.Looked, reach = beam && far < beam.salvageRange; var col = l.find.module ? Tone.Info : Tone.Accent; if (it || far < 220) Mark(l.root.position, it || l.find.module ? $"{l.find.Name.ToUpperInvariant()}\n{far:0} M" : $"{far:0} M", (reach ? Tone.Good : col).A(it ? 1 : 0.7f), 16); if (Project(l.root.position, out var q)) lines.Circle(q, it ? 15 : 9, it ? 2.2f : 1.4f, (reach ? Tone.Good : col).A(0.9f), 4); if (it && l.find.label != "") sb.Append(l.find.label).Append('\n'); } scanInfo.text = sb.ToString();
        }
    }
}
