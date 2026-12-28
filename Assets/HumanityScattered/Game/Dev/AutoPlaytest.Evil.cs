using System.Collections;
using System.Linq;
using HumanityScattered.Audio;
using HumanityScattered.Combat;
using HumanityScattered.Data;
using HumanityScattered.Economy;
using HumanityScattered.Player;
using HumanityScattered.Ships;
using HumanityScattered.Space;
using HumanityScattered.UI;
using Unity.Mathematics;
using UnityEngine;

using Task = HumanityScattered.Combat.Task;

namespace HumanityScattered.Dev
{
    /// <summary>
    /// The necessary evil, played through the same input as a person's: the first and the second visit to a port, the wheel, the
    /// menus, the extraction meter, cruise through rock, the companion, all kinds of discoveries, and the devices found there.
    /// </summary>
    public sealed partial class AutoPlaytest
    {
        IEnumerator Evil()
        {
            if (stage == 1) { yield return AfterEvil(); yield break; }
            next.any = true; yield return Wait(1.5f); g.save.lastDock = "kessler7"; g.traffic.Raids = false; g.ReturnToDock(); yield return Wait(1.5f); g.DevCredits(200000); if (Part("station")) yield return StationWays(); if (Part("menus")) yield return MenuPages(); if (Part("companion")) yield return Talk();
            if (new[] { "mining", "cruise", "signal", "derelict", "facility", "anomaly", "gliese" }.Any(Part))
            {
                g.DevShip("nightjar"); g.SwitchShip("nightjar"); yield return WaitFor(() => g.ship.def.id == "nightjar" && g.hud.FadeLevel < 0.05f, 40); yield return Wait(1); if (!g.Seated) { g.SitDown(); yield return Wait(1.3f); } foreach (var (m, id) in new[] { ("gun_p", "mining_m1"), ("utility_2", "recovery_r2"), ("utility", "scanner_s2") }) Equip(m, id); yield return Depart(); yield return ClearOf(1500);
                if (Part("mining")) yield return Meter(); if (Part("cruise")) yield return Through(); if (Part("signal")) yield return Signals(); if (Part("derelict")) yield return DeadShip(); if (Part("facility")) yield return Unlisted(); if (Part("anomaly")) yield return Devices(); if (Part("gliese")) yield return Answer();
            }
            g.Save(); conflict = JsonUtility.ToJson(g.save); stage = 1; reloading = true; Application.logMessageReceived -= OnLog; g.Reload();
        }
        void Equip(string mount, string id) { var m = g.assets.Module(id); if (Equipment.Stored(g.save, id) == 0) Equipment.Store(g.save, m); var r = g.InstallModule(mount, m); if (r != FitResult.Ok) Check("Fits " + id, false, r.ToString()); }

        // ------------------------------------------------------------------ the port
        IEnumerator StationWays()
        {
            if (!g.Seated) { g.SitDown(); yield return Wait(1.3f); } next.wheel = true; yield return Wait(1.2f); Check("The first visit is made on foot", g.Seated && !g.menus.WheelOpen && !StationAccess.Visited(g.save, "kessler7") && g.DirectBlock != null, g.hud.LastMessage);
            yield return GoAshore(); Check("Walking in opens the short way", g.InStation && StationAccess.Visited(g.save, "kessler7"), g.hud.LastMessage); next.wheel = true; yield return Wait(0.3f); g.menus.PointAt(2); yield return Wait(0.2f); yield return Shot("evil-01-wheel"); Check("The wheel opens in the hall", g.menus.WheelOpen, ""); var seen = new System.Collections.Generic.List<string>();
            for (int i = 0; i < StationAccess.Wheel.Length; i++)
            {
                var k = StationAccess.Wheel[i]; if (k == ServiceKind.None) continue; if (!g.menus.WheelOpen) { next.wheel = true; yield return Wait(0.3f); } next.pick = i + 1; yield return Wait(0.3f); bool open = StationAccess.Open(g.station.site, k); if (open != (g.menus.ServiceOpen && g.menus.OpenServiceKind == k)) Check("The wheel opens " + k, false, $"{g.menus.OpenServiceKind}, {g.hud.LastMessage}"); else if (open) seen.Add(k.ToString()); if (k == ServiceKind.Commodities) yield return Shot("evil-02-service"); if (g.menus.ServiceOpen) yield return Leave();
            }
            Check("Every service of the port is on the wheel", seen.Count == g.station.hall.desks.Count(d => StationAccess.Wheel.Contains(d.bay.service)) && seen.Count >= 6, string.Join(", ", seen)); if (g.menus.WheelOpen) { next.wheel = true; yield return Wait(0.3f); } Check("The same key closes the wheel", !g.menus.WheelOpen, "");
            yield return Visit(ServiceKind.Engineer); Check("The counters still work", g.menus.OpenServiceKind == ServiceKind.Engineer, g.Prompt ?? ""); next.wheel = true; yield return Wait(0.3f); Check("From one service to the next", g.menus.WheelOpen && !g.menus.ServiceOpen, ""); next.pick = 5; yield return Wait(0.3f); yield return WaitFor(() => g.hud.FadeLevel < 0.05f, 6); Check("The wheel leads back aboard", !g.Ashore && g.Docked && !g.Seated && g.walker.position.x > g.ship.def.hatchPosition.x, $"{g.walker.position}");
            next.wheel = true; yield return Wait(0.4f); yield return WaitFor(() => g.hud.FadeLevel < 0.05f, 6); Check("The second visit goes straight in", g.InStation && !g.walker.Blocked(g.walker.position), $"{g.walker.InHall}"); yield return Shot("evil-03-hall"); yield return GoAboard(); Check("And back on foot, for those who like to walk", g.Seated, $"{g.walker.position}"); next.wheel = true; yield return Wait(0.4f); yield return WaitFor(() => g.hud.FadeLevel < 0.05f, 6); Check("Straight in from the seat", g.InStation && !g.Seated, $"{g.walker.InHall}"); next.wheel = true; yield return Wait(0.3f); next.pick = 5; yield return Wait(0.4f); yield return WaitFor(() => g.hud.FadeLevel < 0.05f, 6); g.SitDown(); yield return Wait(1.3f);
            yield return Depart(); next.wheel = true; yield return Wait(0.3f); Check("In space there is no way in", g.Seated && !g.menus.WheelOpen && !g.Ashore, g.hud.LastMessage); g.ReturnToDock(); yield return Wait(1);
        }

        // ------------------------------------------------------------------ menus and settings
        IEnumerator MenuPages()
        {
            string was = JsonUtility.ToJson(g.settings); g.SetPaused(true); yield return new WaitForSecondsRealtime(0.3f); int pages = 0; for (int i = 0; i < 4; i++) { g.menus.ShowPage(i); yield return null; if (g.menus.Page == i) pages++; if (i == 3) break; yield return Still("evil-04-pause-" + i); } int rows = 0; for (int i = 0; i < Menus.ControlTabs.Length; i++) { g.menus.ShowKeys(i); yield return null; if (g.menus.KeyRows > 0) rows++; if (i == 1 || i == 5) yield return Still("evil-05-keys-" + i); }
            Check("Every page of the menu can be opened", pages == 4 && rows == 8, $"{pages} pages, {rows} groups of controls"); g.menus.ShowPage(0); next.page = 1; yield return null; yield return null; Check("The arrow keys turn the pages", g.menus.Page == 1, "page " + g.menus.Page); Check("Looking at settings changes none", JsonUtility.ToJson(g.settings) == was, ""); g.SetPaused(false); yield return Wait(0.3f);
            next.help = true; yield return Wait(0.4f); int tab = g.menus.HelpTab; Check("Help opens where the pilot is", g.menus.HelpOpen && tab == 0 | tab == 2, Menus.ControlTabs[tab].title); yield return Shot("evil-06-help"); next.page = 1; yield return Wait(0.2f); Check("And turns its pages", g.menus.HelpTab != tab, Menus.ControlTabs[g.menus.HelpTab].title); next.help = true; yield return Wait(0.3f);
            next.dev = true; yield return Wait(0.4f); Check("The developer options are still there", g.menus.DevOpen && g.Developer, ""); yield return Shot("evil-07-developer"); next.dev = true; yield return Wait(0.3f);
        }
        /// <summary>A picture while the game stands still.</summary>
        IEnumerator Still(string n) { if (GameClock.Simulated) yield break; yield return new WaitForSecondsRealtime(0.15f); yield return new WaitForEndOfFrame(); ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(dir, n + ".png")); yield return null; yield return null; }

        // ------------------------------------------------------------------ the companion
        IEnumerator Talk()
        {
            yield return WaitFor(() => !g.director.Speaking(GameClock.Now), 20); int chatter = g.settings.chatter; g.settings.chatter = 3; g.director.Hush(); var note = g.Speak("records_old"); yield return Wait(0.4f); Check("The companion speaks in subtitles", note != null && g.hud.Spoken == note.text, g.hud.Spoken); yield return Shot("evil-08-subtitle"); var warning = g.Speak("hull_low"); yield return null; yield return null; Check("A warning ends what is being said", warning != null && g.hud.Spoken == warning.text && g.director.Current == warning, g.hud.Spoken); yield return Wait(0.3f); yield return Shot("evil-09-warning"); Check("No remark after a warning", g.Speak("idle_dock") == null, "");
            g.settings.subtitles = false; yield return null; yield return null; Check("Subtitles can be switched off", g.hud.Spoken == "", ""); g.settings.subtitles = true; g.director.Hush(); g.settings.chatter = 0; Check("It can be told to speak only if needed", g.Speak("records_sold") == null && g.Speak("murder") != null, g.director.Current.id); g.settings.chatter = chatter; float before = g.settings.voice; g.settings.voice = 0.35f; g.settings.effects = 0.8f; yield return null; Check("Voice has a volume of its own", g.settings.voice == 0.35f && g.settings.effects == 0.8f, ""); g.settings.voice = before; Check("What was said is remembered", g.save.heard.Contains(note.id) && g.save.heard.Contains(warning.id), g.save.heard.Count + " lines"); Check("Works without any recording", g.assets.voiceLines.Length > 0 || !g.audioDirector.voice.Speaking, g.assets.voiceLines.Length + " recordings");
        }

        // ------------------------------------------------------------------ mining and cruise
        IEnumerator ToField()
        {
            var f = g.targets.First(t => t.kind == "PROSPECTING FIELD"); g.ship.Teleport(f.position + new double3(0, 300, 0), Quaternion.identity); yield return WaitFor(() => g.field.Count > 40, 20); yield return Wait(1);
        }
        IEnumerator Meter()
        {
            yield return ToField(); ulong id = Choose(k => k == RockKind.Stony || k == RockKind.Metallic, 14, 60); if (id == 0) id = Choose(k => true, 8, 90); if (id == 0) { Check("Finds a rock to cut", false, g.field.Count + " rocks"); yield break; } int start = g.save.CargoUnits; string first = "", last = ""; float shown = 0; bool counted = false; int unit = -1; float rang = -1; var play = StartCoroutine(Mine(id, () => g.save.CargoUnits >= start + 3, 90)); float end = Time.time + 170; bool shot = false; while (Time.time < end && g.save.CargoUnits < start + 3)
            {
                if (g.hud.MeterShown) { shown += Time.deltaTime; if (first == "") first = g.hud.MeterText; last = g.hud.MeterText; int n = g.tools.NextUnit; if (n >= 0 && g.tools.SecondsTo(n) < 30) counted = true; if (g.tools.LastUnit >= 0 && unit < 0) { unit = g.tools.LastUnit; rang = g.tools.LastUnitAt; } if (!shot && g.save.CargoUnits > start) { shot = true; yield return Shot("evil-10-meter"); } } yield return null;
            }
            StopCoroutine(play); next.fire = false; next.throttle = 0; next.boost = false; Check("The meter shows what is coming out of the rock", shown > 2 && counted && last.Contains("HOLD"), $"{shown:0} s; first '{first}', last '{last}'"); Check("Every unit is announced and counted", g.save.CargoUnits >= start + 3 && rang > 0 && g.tools.FromRock.Sum() == g.save.CargoUnits - start, $"{g.tools.FromRock.Sum()} counted, {g.save.CargoUnits - start} aboard"); yield return Wait(4); Check("The meter goes when the work is over", !g.hud.MeterShown, "");
        }

        IEnumerator Through()
        {
            yield return ToField(); float hull = g.fighter.Body.hull; int passed = 0, tries = 0; string how = ""; while (tries < 4)
            {
                // A rock of good size two to six kilometres away, straight ahead, and nothing nearer than it.
                tries++; Vector3 me = g.ship.transform.position; int best = -1; float big = 0; for (int i = 0; i < g.field.Count; i++) { var r = g.field[i]; Vector3 to = WorldSpace.ToLocal(r.position) - me; if (r.radius <= big || to.magnitude < 1500 || to.magnitude > 7000) continue; var h = g.field.Raycast(me, to.normalized, 9000); if (h.any && h.rock.id != r.id) continue; best = i; big = r.radius; } if (best < 0) { yield return ToField(); continue; }
                var rock = g.field[best]; var at = rock.position; yield return TurnTo(() => WorldSpace.ToLocal(at) - g.ship.transform.position, 0.3f, 14); double3 from = g.ship.WorldPosition; next.cruise = true; yield return null; yield return null; bool began = g.ship.cruise != CruiseState.Off; float end = Time.time + 20; bool inside = false; double closest = 1e9; while (Time.time < end && math.dot(g.ship.WorldPosition - at, math.normalize(at - from)) < rock.radius * 2 + 400) { Aim(WorldSpace.ToLocal(at) - g.ship.transform.position); closest = math.min(closest, math.distance(g.ship.WorldPosition, at)); if (g.ship.cruise == CruiseState.Active) inside = true; if (!began || g.ship.cruise == CruiseState.Off) break; yield return null; }
                double beyond = math.dot(g.ship.WorldPosition - at, math.normalize(at - from)); how = $"{big:0} m rock at {math.distance(from, at):0} m, now {beyond:0} m beyond, cruise {g.ship.cruise}, {g.hud.LastMessage}"; if (inside && beyond > rock.radius) passed++; if (tries == 2) yield return Shot("evil-11-through"); if (g.ship.cruise != CruiseState.Off) next.cruise = true; yield return WaitFor(() => g.ship.cruise == CruiseState.Off, 4); yield return null; yield return null;
                float gap = 1e9f; for (int i = 0; i < g.field.Count; i++) if (g.field[i].radius > 0) gap = Mathf.Min(gap, (float)math.distance(g.field[i].position, g.ship.WorldPosition) - g.field[i].radius); if (gap < 9 || g.ship.Speed > 400) { Check("Comes out in free space", false, $"{gap:0} m to the nearest rock at {g.ship.Speed:0} m/s; {how}"); break; } next.brake = true; yield return Wait(2); next.brake = false; if (passed >= 2) break; if (g.field.InBelt(g.ship.WorldPosition) < 0.4f) yield return ToField();
            }
            Check("Cruise passes through asteroids", passed >= 2 && g.fighter.Body.hull >= hull - 0.01f, $"{passed} of {tries}: {how}"); yield return ToField(); ulong id = Choose(k => true, 10, 70); if (id == 0) { Check("Finds a rock to fly against", false, ""); yield break; } var wall = g.field[g.field.Find(id)]; yield return Approach(() => RockAt(id), wall.radius + 260, 60); float near = 1e9f, stop = Time.time + 14; yield return Throttle(0.7f); while (Time.time < stop) { Vector3 to = RockAt(id) - g.ship.transform.position; Aim(to); near = Mathf.Min(near, to.magnitude); yield return null; } Check("Without cruise a rock is solid", near > wall.radius * 0.45f && near < wall.radius * 1.6f + 25, $"came to {near:0} m of the middle of a {wall.radius:0} m rock"); yield return Throttle(0);
            var c = g.targets.First(t => t.body != null && t.body.kind == BodyKind.Planet); g.ship.Teleport(c.position + new double3(0, 0, -c.radius - 60000), Quaternion.identity); yield return Wait(1); next.cruise = true; float until = Time.time + 25; double least = 1e12; while (Time.time < until) { Aim(WorldSpace.ToLocal(c.position) - g.ship.transform.position); least = math.min(least, g.DistanceTo(c)); yield return null; } Check("A planet is not a rock", least > c.radius * 0.1, $"{least / 1000:0.0} km above {c.name}, cruise {g.ship.cruise}, {g.hud.LastMessage}"); if (g.ship.cruise != CruiseState.Off) next.cruise = true; yield return Wait(1); yield return Throttle(0);
        }

        // ------------------------------------------------------------------ discoveries
        Wreck Site(string id) => g.world.wrecks.First(w => w.def.id == id);
        IEnumerator Beside(Wreck w, float metres) { Vector3 off = new Vector3(0.45f, 0.25f, -1).normalized * metres; g.ship.Teleport(w.position + (double3)(float3)off, Quaternion.LookRotation(-off)); yield return WaitFor(() => w.Shown, 12); yield return Wait(1); }
        IEnumerator ReadOut(Wreck w) { yield return TurnTo(() => WorldSpace.ToLocal(w.position) - g.ship.transform.position, 1.5f, 8); for (int i = 0; i < 3 && !w.Scanned; i++) { g.Lock(null); yield return Scan(); } }

        IEnumerator Signals()
        {
            var w = Site("murmur"); double heard = Discoveries.Heard(w.def, g.tools.Scanner); g.ship.Teleport(w.position + new double3(0, 0, -heard * 1.3), Quaternion.identity); yield return Wait(2); bool early = w.Known; g.ship.Teleport(w.position + new double3(0, 0, -heard * 0.8), Quaternion.identity); yield return Wait(2); Check("A transmission is heard by itself, a silent ship is not", w.Known && !Site("patience").Known, $"with a better scanner already near the port: {early}; {g.hud.LastMessage}"); Check("Hidden places stay off the chart and out of the shops", !Site("blind_drop").Known && !Site("unlisted_station").Known && (g.Uncharted == null || g.Uncharted.def.discovery == DiscoveryKind.None), "");
            yield return Beside(w, 900); Check("Being there is noted in the journal", Discoveries.Known(g.save, w.def), g.hud.LastMessage); yield return Shot("evil-12-transmission"); yield return ReadOut(w); var drop = Site("blind_drop"); Check("A scan reads it and it names a place", Discoveries.Read(g.save, w.def) && drop.Known, g.hud.LastMessage + " / " + g.hud.Spoken); next.journal = true; yield return Wait(0.4f); g.menus.ShowJournal(true, 6); yield return Wait(0.3f); yield return Shot("evil-13-journal"); Check("The log can be read again", g.menus.PlaceText == w.def.log, ""); g.menus.ShowJournal(false); yield return Wait(0.3f);
            yield return Beside(drop, 420); yield return ReadOut(drop); yield return Shot("evil-14-cache"); int before = Equipment.Stored(g.save, "anomaly_listener"); bool card = false; for (int n = 0; n < 2; n++)
            {
                var l = drop.loot.Where(x => x.find.module || Salvage.Survives(x.find, g.tools.Recovery) <= g.ship.Capacity - g.save.CargoUnits).OrderByDescending(x => x.find.module ? 1 : 0).FirstOrDefault(); if (l == null) break; yield return Approach(() => l.root ? l.root.position : g.ship.transform.position, 90, 40); next.tool = 3; float end = Time.time + 45; while (Time.time < end && drop.loot.Contains(l)) { if (l.root && !l.loose) Aim(l.root.position - g.ship.transform.position); next.fire = !l.loose; yield return null; } next.fire = false; yield return Wait(0.6f); if (n == 0) { card = g.hud.CardShown; yield return Shot("evil-15-certificate"); }
            }
            Check("The cache holds equipment nobody can explain", Equipment.Stored(g.save, "anomaly_listener") == before + 1 && card, $"{drop.loot.Count} things left, certificate shown: {card}");
        }

        /// <summary>From outside to the port of a place that does not fly, and into its lock.</summary>
        IEnumerator Enter(Wreck w)
        {
            yield return Beside(w, 700); yield return ReadOut(w); BoardingPoint P() => B.Points().FirstOrDefault(p => p.wreck == w); if (P() == null) { Check("Finds the port of " + w.def.displayName, false, g.hud.LastMessage); yield break; } Vector3 Off(float m) { var p = P(); return p.WorldEnd + p.WorldOut * m; } var at = Off(420); g.ship.Teleport(WorldSpace.ToWorld(at), Quaternion.LookRotation(-P().WorldOut)); yield return Wait(0.6f); yield return Shot("evil-16-" + w.def.id); yield return Creep(() => Off(90), 40, 60); yield return Shot("evil-16-near-" + w.def.id); yield return WaitFor(() => B.Near != null && B.Block(B.Near) == null, 6); next.dock = true; yield return null; yield return null; yield return WaitFor(() => B.Sealed || B.State == BoardState.None, 40); if (!B.Sealed) { Check("Docks at " + w.def.displayName, false, B.Progress + ", " + g.hud.LastMessage); yield break; } yield return Cross();
        }
        IEnumerator ReadRecords(Wreck w)
        {
            if (!B.Sealed) { Check("Copies the log of " + w.def.displayName, false, "thrown out"); yield break; } var l = B.Inside.layout; yield return Sneak(Front(l.records), 120); yield return Use(l.records, "Copy", 12); Check("Copies the log of " + w.def.displayName, Discoveries.Read(g.save, w.def), g.hud.LastMessage + $", {R.state}, at {Feet}");
        }

        IEnumerator DeadShip()
        {
            var w = Site("patience"); g.ship.Teleport(w.position + new double3(0, 0, -35000), Quaternion.identity); yield return Wait(2); bool early = w.Known; g.Lock(null); yield return Scan(); Check("A survey finds the derelict", !early && w.Known, g.hud.LastMessage); yield return Enter(w); if (!B.Sealed) yield break; yield return Sneak(new Vector3(0, 0, 4.7f), 30); yield return Shot("evil-16-inside"); yield return Blindfold(0, new Vector3(0, 0, 4.7f)); yield return ReadRecords(w); Check("Her log names a station", Site("unlisted_station").Known, ""); yield return Return(); yield return LetGo(); Check("Leaves her behind", B.State == BoardState.None && g.Seated, B.Progress);
        }

        IEnumerator Unlisted()
        {
            var w = Site("unlisted_station"); if (!w.Known) g.CopyLog(Site("patience").def, "log_read"); yield return Enter(w); if (!B.Sealed) yield break; var l = B.Inside.layout; yield return Sneak(new Vector3(0, 0, 5.6f), 40); yield return Shot("evil-17-reception"); yield return Wait(1); yield return ReadRecords(w); yield return Shot("evil-18-machine-hall"); if (!B.Sealed) yield break; yield return Sneak(new Vector3(l.cradle.x, 0, l.cradle.z - 1.1f), 120); yield return Shot("evil-19-quiet-room"); yield return Use(l.cradle, "Release", 9); yield return Use(l.cradle, "Lift", 4); bool held = B.Carrying; yield return Return(); bool card = g.hud.CardShown; yield return LetGo();
            Check("Carries the device out of the station", held && g.save.aboard.Exists(i => i.module == "anomaly_echo") && card, $"held {held}, certificate {card}, {g.hud.LastMessage}"); g.ReturnToDock(); yield return Wait(1); B.Landed(g.station.site.id); yield return Wait(0.3f); Check("It goes to the store", Equipment.Stored(g.save, "anomaly_echo") == 1 && g.save.aboard.Count == 0, ""); if (!g.Seated) { g.SitDown(); yield return Wait(1.3f); } yield return Depart(); yield return ClearOf(1500); yield return Enter(w); Check("The cradle stays empty", B.Sealed && B.Prize == null && B.Record.records, B.Progress); yield return Return(); yield return LetGo();
        }

        // ------------------------------------------------------------------ what the devices do
        IEnumerator Devices()
        {
            g.ReturnToDock(); yield return Wait(1); g.save.visited.Add("kessler7"); Equip("shield", "anomaly_echo"); Equip("utility", "anomaly_listener"); Equip("utility_3", "anomaly_lantern"); Check("All three devices can be fitted", g.HasAnomaly && g.Fitted(Quirk.Echo) != null && g.Fitted(Quirk.Listener) != null && g.Fitted(Quirk.Lantern) != null, "");
            next.wheel = true; yield return Wait(0.4f); yield return WaitFor(() => g.InStation && g.hud.FadeLevel < 0.05f, 6); next.wheel = true; yield return Wait(0.3f); next.pick = System.Array.IndexOf(StationAccess.Wheel, ServiceKind.Engineer) + 1; yield return Wait(0.4f); g.menus.ShowShelf("shield", "anomaly_echo"); yield return Wait(0.4f); yield return Shot("evil-20-workshop"); g.menus.ShowShelf("utility", "anomaly_listener"); yield return Wait(0.3f); yield return Shot("evil-21-listener"); yield return Leave(); next.wheel = true; yield return Wait(0.3f); next.pick = 5; yield return Wait(0.4f); yield return WaitFor(() => g.hud.FadeLevel < 0.05f, 6); g.SitDown(); yield return Wait(1.3f); g.rig.mode = ViewMode.Chase; g.rig.SnapChase(); yield return Wait(0.6f); yield return Shot("evil-22-fitted"); g.rig.mode = ViewMode.Cockpit; yield return Depart(); yield return ClearOf(1500);
            var cinder = Site("cinder"); bool known = cinder.Known; g.ship.Teleport(cinder.position + new double3(0, 0, -60000), Quaternion.identity); g.ship.quiet = true; yield return Wait(2); float loud = g.hiding.now.sensors; Check("The listener hears without being asked, and answers", !known && cinder.Known && g.Answering > 0 && loud >= Signature.ActiveScan, $"{g.hud.LastMessage}; scanner signature {loud:0} in silent running"); g.ship.quiet = false; yield return WaitFor(() => g.Answering <= 0, 40); if (g.shipFx.headlights) next.lights = true; yield return Throttle(0); yield return Wait(45); /* until she is cold */ float still = g.hiding.now.Total; yield return Throttle(1); yield return Wait(2); float under = g.hiding.now.Total; Check("The lantern hides a ship that keeps still", still < 6 && under > still * 6, $"signature {still:0.0} at rest, {under:0} under way");
            g.fighter.Body.hull = g.fighter.Body.hullMax * 0.8f; yield return Wait(Echo.Back + 2); double3 at = g.ship.WorldPosition; float speed = g.ship.Speed; var blow = new Blow { damage = 1e6f, shieldFactor = 1, hullFactor = 1 }; Vector3 here = g.ship.transform.position; g.PlayerStruck(blow, here, Vector3.up, null); yield return null; double back = math.distance(at, g.ship.WorldPosition); Check("The keel refuses to end", g.Echoes == 1 && g.fighter.Alive && !g.Down && back > speed * 3 && back < speed * 7 && g.fighter.Body.HullShare > 0.7f && g.fighter.Body.energy < 5, $"{back:0} m back at {speed:0} m/s, hull {g.fighter.Body.HullShare * 100:0}%, {g.hud.Spoken}"); yield return Shot("evil-23-echo"); yield return Wait(Echo.Back + 1); double hour = g.save.echoUsed; string kept = string.Join(",", Equipment.Fit(g.save, g.ship.def).Select(f => f.module)); g.PlayerStruck(blow, g.ship.transform.position, Vector3.up, null); yield return Wait(1); bool down = g.Down; yield return WaitFor(() => !g.Down && g.Docked, 30); Check("But only once in six hours", down && g.Docked && g.Echoes == 1 && hour > 0, g.hud.LastMessage); Check("Being shot down does not cost the devices", string.Join(",", Equipment.Fit(g.save, g.ship.def).Select(f => f.module)) == kept, kept);
        }

        /// <summary>The other star: the answer, what it points at, and an errand for somebody who does not give a name.</summary>
        IEnumerator Answer()
        {
            if (!g.Seated) { g.SitDown(); yield return Wait(1.3f); } if (g.Docked) { yield return Depart(); yield return ClearOf(1500); } g.ship.Teleport(g.ship.WorldPosition + new double3(0, 26000, 52000), Quaternion.identity); yield return Wait(1); yield return Fold(g.assets.systems.First(s => s.id == "gliese687")); if (g.system.id != "gliese687") { Check("Folds to Gliese 687", false, g.FoldBlock() ?? g.hud.LastMessage); yield break; }
            var w = Site("answer"); yield return Beside(w, 700); yield return ReadOut(w); var cellar = Site("cold_cellar"); Check("The second transmission names the second cache", w.Known && Discoveries.Read(g.save, w.def) && cellar.Known, g.hud.LastMessage); yield return Shot("evil-24-answer"); var ask = Discoveries.Request(g.save, g.assets, w.def); g.menus.ShowJournal(true, 6); yield return Wait(0.3f); yield return Shot("evil-25-request"); g.menus.ShowJournal(false); var r = g.AcceptRequest(w.def); var c = ask == null ? null : Contracts.Find(g.save, ask.id); Check("It has a request, once", r == ContractResult.Ok && c != null && c.Open && c.origin == "farlight" && Discoveries.Request(g.save, g.assets, w.def) == null, $"{r}, {c?.reward} credits"); if (c == null) yield break;
            yield return Beside(cellar, 420); yield return ReadOut(cellar); var l = cellar.loot.FirstOrDefault(x => x.find.module); if (l != null) { yield return Approach(() => l.root ? l.root.position : g.ship.transform.position, 90, 40); next.tool = 3; float end = Time.time + 45; while (Time.time < end && cellar.loot.Contains(l)) { if (l.root && !l.loose) Aim(l.root.position - g.ship.transform.position); next.fire = !l.loose; yield return null; } next.fire = false; yield return Wait(0.6f); } Check("The cellar holds the lantern", Equipment.Stored(g.save, "anomaly_lantern") == 1 && g.hud.CardShown, g.hud.LastMessage); yield return Shot("evil-26-cellar");
            g.Track(c); yield return Board(c); if (!B.Sealed) { Check("Boards the ship that no longer needs it", false, g.hud.LastMessage + "; " + Quietness); yield break; } yield return Cross(); var plan = B.Inside.layout; yield return Sneak(new Vector3(0, 0, 4.7f), 30); if (B.Sealed) yield return Sneak(new Vector3(plan.cradle.x, 0, plan.cradle.z - 1.1f), 120); yield return Use(plan.cradle, "Release", 9); yield return Use(plan.cradle, "Lift", 4); yield return Return(); yield return LetGo(); bool aboard = g.save.aboard.Exists(i => i.contract == c.id); long had = g.save.credits; yield return GoHome(c); Check("Farlight takes it and nobody asks", aboard && c.state == ContractState.Completed && g.save.credits == had + c.reward, $"aboard {aboard}, {c.state}, {g.save.credits - had} of {c.reward} credits, {g.hud.LastMessage}");
        }

        IEnumerator AfterEvil()
        {
            var was = JsonUtility.FromJson<SaveData>(conflict); var now = g.save; next.any = true; g.traffic.Raids = false; yield return Wait(1.5f); string L(System.Collections.Generic.List<string> l) => string.Join(",", l); Check("Loading keeps ports, places and what was said", Differs(was, now) == null && L(was.visited) == L(now.visited) && L(was.found) == L(now.found) && was.heard.Take(20).All(now.heard.Contains) && was.echoUsed == now.echoUsed, $"{L(now.found)}; {Differs(was, now) ?? "nothing lost"}"); if (now.activeShip != "nightjar") yield break;
            string F(SaveData s) => string.Join(",", Equipment.Fit(s, g.assets.Ship("nightjar")).Select(f => f.mount + ":" + f.module)); Check("And the devices on the ship", F(was) == F(now) && Equipment.Fit(now, g.ship.def).Where(f => f.module != "").All(f => g.ship.hardware.Mount(f.mount).module?.def.id == f.module), F(now)); foreach (var w in g.world.wrecks) if (w.def.discovery != DiscoveryKind.None && was.Wreck(w.def.id) != null && !w.Known) Check("The chart still shows " + w.def.id, false, "");
        }
    }
}
