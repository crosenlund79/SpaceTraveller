using System.Collections.Generic;
using HumanityScattered.Player;
using HumanityScattered.Ships;
using UnityEngine;
using UnityEngine.UI;

namespace HumanityScattered.UI
{
    /// <summary>
    /// Pause, settings and controls. Settings come in three pages and the controls in eight tabs; the same tabs open beside
    /// the game with F1, at the one that fits what the pilot is doing.
    /// </summary>
    public sealed partial class Menus
    {
        public struct ControlTab { public string title; public string[] lines; }
        static ControlTab Tab(string title, params string[] lines) => new ControlTab { title = title, lines = lines };

        /// <summary>Every key of the game, in the order of the tabs. "key|what it does"; a line without | is a note.</summary>
        public static readonly ControlTab[] ControlTabs =
        {
            Tab("ON FOOT", "W A S D|Walk", "Mouse|Look around", "F|Use, open, talk, take the seat", "Q|In a station hall: wheel of services", "Q|Docked at a port you know: straight into the station", "Tab|Journal", "M|System map and star map", "The first visit to a port goes through hatch, tunnel and lock. After that you can choose: walk, or take the short way.", "RETURN TO SHIP on the wheel brings you back to the cockpit."),
            Tab("SPACEFLIGHT", "Mouse|Steer (pitch and yaw)", "W / S|Throttle up / down, S below zero reverses", "A / D|Slide left / right", "Space / C|Slide up / down", "Q / E|Roll", "Left Shift|Boost", "X|Brake to a stop", "Right mouse|Look around without steering", "V|Cockpit / exterior view", "Mouse wheel|Distance of the exterior camera", "L|Headlights", "F|Stand up"),
            Tab("NAVIGATION AND DOCKING", "T|Next target", "M|System map and star map, choose a target", "J|Cruise drive on / off", "G|Dock or land, go alongside, depart", "K|Fold to another star, chosen on the star map", "B|Track the next contract", "Tab|Journal: contracts, hold, ledger, discoveries", "In cruise the ship passes through asteroids. Stations, planets and wrecks still end it, and outside cruise every rock is solid."),
            Tab("MINING AND SALVAGE", "R|Scan the rock or wreck ahead, or survey the surroundings", "2|Mining laser", "3|Recovery beam", "Left mouse|Use the chosen tool", "The ring around the reticle closes when the next unit is ready. Marked seams are cut faster and give more of the rare part.", "Unknown signals are first heard by a survey. Scan them from close by to read them."),
            Tab("COMBAT", "1|Guns", "Left mouse|Fire", "H|Pick the next hostile ship, or any ship", "U|Pick a system of a large ship", "R|Scan the picked ship for its systems", "Left Shift|Boost, to get out of the way", "Right mouse|Look around", "Near the lead mark the guns follow it by themselves."),
            Tab("STEALTH AND BOARDING", "Z|Silent running on / off", "R|Scan a ship for ports, sensors and blind sides", "G|Go alongside a boarding port, let go", "F|Through the lock; pick up, copy, switch off, cover, bypass", "W A S D|Walk; whoever is in a cone of light is seen", "Being caught ends the visit, not the game."),
            Tab("INTERFACE", "Esc|Pause and settings, or close what is open", "Tab|Journal", "M|Map", "F1|These pages, beside the game", "Left / Right|Turn these pages", "F12|Screenshot"),
            Tab("DEVELOPER OPTIONS", "F6|Developer options: money, ships, equipment, places", "F2|Look over the ship's hardware", "F3|Performance overlay", "F4|Flight tuning", "F5|Environment lab", "For testing only. Using a developer option marks the saved game."),
        };

        /// <summary>The tab that fits the moment.</summary>
        public static int ControlsFor(bool seated, bool boarding, bool silent, bool fighting, Tool tool, bool atRocks, bool docked) => boarding ? 5 : !seated ? 0 : silent ? 5 : fighting ? 4 : docked ? 2 : tool != Tool.Guns && atRocks ? 3 : 1;
        int Fitting() => ControlsFor(g.Seated, g.boarding.Sealed && !g.Seated, g.ship.quiet, g.Locked != null && g.StanceOf(g.Locked) == Combat.Stance.Hostile, g.tools.tool, g.tools.LooksAtRock || g.tools.LookedWreck, g.Docked);

        // ------------------------------------------------------------------ pause
        static readonly string[] SettingPages = { "PICTURE", "HANDLING", "SOUND AND COMPANION", "CONTROLS" };
        const float PageWide = 1130; readonly List<(Image, System.Func<bool>)> choice = new List<(Image, System.Func<bool>)>(); readonly GameObject[] pages = new GameObject[4]; readonly Image[] pageTabs = new Image[4]; RectTransform keys; readonly Image[] keyTabs = new Image[8]; int page, keyTab;
        /// <summary>Which page of the pause menu is open: 0..2 settings, 3 controls.</summary>
        public int Page => page; public int KeyTab => keyTab; public int KeyRows { get; private set; }

        void BuildPause()
        {
            pause = Root("Pause"); Ui.Fill(Ui.Box(pause.transform, new Color(0.01f, 0.015f, 0.02f, 0.68f))).raycastTarget = true; var p = Ui.Place(Ui.Panel(pause.transform, "Menu"), new Vector2(.5f, .5f), Vector2.zero, new Vector2(1500, 880)); var t = p.transform;
            var side = Ui.Place(Ui.Box(t, new Color(0.05f, 0.075f, 0.09f, 1), "Side"), new Vector2(0, 1), new Vector2(0, -2), new Vector2(310, 878)).transform; Ui.Place(Ui.Label(side, "PAUSED", 38, Tone.Text, TextAnchor.MiddleLeft, Ui.Face.Bold), new Vector2(0, 1), new Vector2(26, -22), new Vector2(270, 46)); float y = -96;
            void B(string s, System.Action a, bool main = false) { var b = Ui.Place(Ui.Button(side, s, a, 21), new Vector2(0, 1), new Vector2(26, y), new Vector2(258, 50)); if (main) b.GetComponent<Image>().color = On; y -= 60; }
            B("RESUME  [ESC]", () => g.SetPaused(false), true); B("SAVE NOW", () => { if (g.Save()) { g.SetPaused(false); g.hud.Message("GAME SAVED"); } }); B("RETURN TO LAST PAD", () => { g.SetPaused(false); g.ReturnToDock(); }); B("TITLE SCREEN", () => { g.Save(); g.Reload(); }); B("QUIT", () => g.Quit()); y -= 26; Ui.Place(Ui.Box(side, Tone.Line), new Vector2(0, 1), new Vector2(26, y + 14), new Vector2(258, 1.5f)); B("DEVELOPER OPTIONS  [F6]", () => { g.SetPaused(false); ShowDeveloper(true); });
            Wrap(Ui.Place(Ui.Label(side, "The game saves itself when you dock, trade and jump, and once a minute.", 16, Tone.Dim, TextAnchor.LowerLeft), Vector2.zero, new Vector2(26, 54), new Vector2(258, 70))); Ui.Place(Ui.Label(side, "HUMANITY SCATTERED  " + Application.version, 14, Tone.Dim, TextAnchor.MiddleLeft, Ui.Face.Mono), Vector2.zero, new Vector2(26, 22), new Vector2(270, 20));
            for (int i = 0; i < SettingPages.Length; i++) { int k = i; pageTabs[i] = Ui.Place(Ui.Button(t, SettingPages[i], () => ShowPage(k), 19), new Vector2(0, 1), new Vector2(340 + i * 284, -26), new Vector2(278, 48)).GetComponent<Image>(); pages[i] = Ui.Place(Ui.Node(SettingPages[i], t), new Vector2(0, 1), new Vector2(340, -100), new Vector2(PageWide, 760)).gameObject; }
            Ui.Place(Ui.Box(t, Tone.Line), new Vector2(0, 1), new Vector2(340, -80), new Vector2(PageWide, 1.5f)); Ui.Place(Ui.Label(t, "LEFT / RIGHT TURNS THE PAGES", 14, Tone.Dim, TextAnchor.MiddleRight, Ui.Face.Heading), new Vector2(1, 0), new Vector2(-30, 14), new Vector2(400, 20)); Settings(); BuildKeys(); ShowPage(0);
        }

        /// <summary>The same settings as before, sorted by what they are about, each with a word on what it does.</summary>
        void Settings()
        {
            choice.Clear(); var s = g.settings; Transform t = pages[0].transform; float y = 0; const float X = 500, W = 630;
            void Name(string label, string about) { Ui.Place(Ui.Label(t, label, 21, Tone.Text, TextAnchor.MiddleLeft, Ui.Face.Heading), new Vector2(0, 1), new Vector2(0, y - 2), new Vector2(470, 26)); Ui.Place(Ui.Label(t, about, 16, Tone.Dim, TextAnchor.MiddleLeft), new Vector2(0, 1), new Vector2(0, y - 27), new Vector2(490, 22)); }
            void Row(string label, string about, System.Func<string> value, params (string, System.Action)[] acts)
            {
                Name(label, about); float w = (W - 8 * (acts.Length - 1)) / acts.Length, x = X; foreach (var (n, a) in acts) { var b = Ui.Place(Ui.Button(t, n, () => { a(); g.ApplySettings(); RefreshSettings(); }, 18), new Vector2(0, 1), new Vector2(x, y - 6), new Vector2(w, 40)); choice.Add((b.GetComponent<Image>(), () => value() == n)); x += w + 8; } y -= 66;
            }
            void Slide(string label, string about, float min, float max, System.Func<float> get, System.Action<float> set, string fmt) { Name(label, about); var v = Ui.Place(Ui.Label(t, get().ToString(fmt), 19, Tone.Text, TextAnchor.MiddleRight, Ui.Face.Mono), new Vector2(0, 1), new Vector2(X + W - 80, y - 8), new Vector2(80, 36)); Ui.Place(Ui.Slider(t, min, max, get(), x => { set(x); v.text = x.ToString(fmt); g.ApplySettings(); }), new Vector2(0, 1), new Vector2(X, y - 8), new Vector2(W - 96, 36)); y -= 66; }
            void To(int k) { t = pages[k].transform; y = 0; }
            Row("GRAPHICS", "Sets several of the choices below at once", () => s.quality.ToString().ToUpperInvariant(), ("LOW", () => s.SetPreset(Quality.Low)), ("MEDIUM", () => s.SetPreset(Quality.Medium)), ("HIGH", () => s.SetPreset(Quality.High))); Row("ANTI-ALIASING", "Smooth edges", () => s.msaa <= 1 ? "OFF" : "MSAA " + s.msaa, ("OFF", () => s.msaa = 1), ("MSAA 2", () => s.msaa = 2), ("MSAA 4", () => s.msaa = 4)); Row("SHADOWS", "Off saves the most on a weak graphics card", () => s.shadows == 0 ? "OFF" : s.shadows == 1 ? "NORMAL" : "FINE", ("OFF", () => s.shadows = 0), ("NORMAL", () => s.shadows = 1), ("FINE", () => s.shadows = 2));
            Row("BLOOM", "Glow around lamps and engines", () => s.bloom ? "ON" : "OFF", ("ON", () => s.bloom = true), ("OFF", () => s.bloom = false)); Row("V-SYNC", "Even picture, a little later", () => s.vsync ? "ON" : "OFF", ("ON", () => s.vsync = true), ("OFF", () => s.vsync = false)); Row("DISPLAY", "", () => Screen.fullScreen ? "FULL SCREEN" : "WINDOW", ("FULL SCREEN", () => Screen.fullScreenMode = FullScreenMode.FullScreenWindow), ("WINDOW", () => Screen.SetResolution(1600, 900, false)));
            Slide("RENDER SCALE", "Below 1: softer and faster", 0.5f, 1, () => s.renderScale, x => s.renderScale = Mathf.Round(x * 20) / 20, "0.00"); Slide("FIELD OF VIEW", "Degrees, top to bottom", 55, 85, () => s.fov, x => s.fov = x, "0"); To(1);
            Slide("MOUSE SENSITIVITY", "Steering and looking", 0.2f, 3, () => s.sensitivity, x => s.sensitivity = x, "0.00"); Slide("STICK CENTRING", "How quickly the ship settles when the hand rests", 0, 2, () => s.centring, x => s.centring = x, "0.00"); Row("INVERT PITCH", "Pull back to climb", () => s.invert ? "ON" : "OFF", ("OFF", () => s.invert = false), ("ON", () => s.invert = true)); Slide("CAMERA SHAKE", "Boost, impacts, guns. 0 switches it off", 0, 1.5f, () => s.shake, x => s.shake = x, "0.00"); To(2);
            Slide("MASTER VOLUME", "Everything", 0, 1, () => s.master, x => s.master = x, "0.00"); Slide("EFFECTS", "Ship, tools, weapons, doors", 0, 1, () => s.effects, x => s.effects = x, "0.00"); Slide("AMBIENCE", "Rooms, stations, weather", 0, 1, () => s.ambience, x => s.ambience = x, "0.00"); Slide("MUSIC", "", 0, 1, () => s.music, x => s.music = x, "0.00"); Slide("VOICES", "The companion, apart from everything else", 0, 1, () => s.voice, x => s.voice = x, "0.00");
            Row("COMPANION TALKS", "Warnings always come through", () => Talks(s.chatter), ("ONLY IF NEEDED", () => s.chatter = 0), ("RARELY", () => s.chatter = 1), ("NORMALLY", () => s.chatter = 2), ("OFTEN", () => s.chatter = 3)); Row("SUBTITLES", "What the companion says, in writing", () => s.subtitles ? "ON" : "OFF", ("ON", () => s.subtitles = true), ("OFF", () => s.subtitles = false)); RefreshSettings();
        }
        static string Talks(int chatter) => chatter switch { 0 => "ONLY IF NEEDED", 1 => "RARELY", 3 => "OFTEN", _ => "NORMALLY" };
        void RefreshSettings() { foreach (var (i, on) in choice) i.color = on() ? On : Tone.Button; }
        public void ShowPause(bool on) { pause.SetActive(on); if (on) { RefreshSettings(); if (HelpOpen) help.SetActive(false); ShowKeys(Fitting()); } }

        public void ShowPage(int k) { page = Mathf.Clamp(k, 0, SettingPages.Length - 1); for (int i = 0; i < pages.Length; i++) { pages[i].SetActive(i == page); pageTabs[i].color = i == page ? On : Tone.Button; } }

        // ------------------------------------------------------------------ controls
        void BuildKeys()
        {
            var t = pages[3].transform; for (int i = 0; i < ControlTabs.Length; i++) { int k = i; var b = Ui.Place(Ui.Button(t, "", () => ShowKeys(k)), new Vector2(0, 1), new Vector2(0, -i * 58), new Vector2(330, 50)); Ui.Place(Ui.Label(b.transform, ControlTabs[i].title, 19, Tone.Text, TextAnchor.MiddleLeft, Ui.Face.Heading), new Vector2(0, .5f), new Vector2(16, 0), new Vector2(310, 26)); keyTabs[i] = b.GetComponent<Image>(); }
            keys = Ui.Place(Ui.Node("Keys", t), new Vector2(0, 1), new Vector2(366, 0), new Vector2(PageWide - 366, 740)); ShowKeys(0);
        }

        public void ShowKeys(int k) { keyTab = Mathf.Clamp(k, 0, ControlTabs.Length - 1); for (int i = 0; i < keyTabs.Length; i++) keyTabs[i].color = i == keyTab ? On : Tone.Button; Clear(keys); KeyRows = Keys(keys, ControlTabs[keyTab], PageWide - 366, 20); }

        /// <summary>One tab as a table: the key in a cap, then what it does. Returns the number of rows.</summary>
        static int Keys(Transform t, ControlTab tab, float wide, int size)
        {
            float y = 0, cap = wide * 0.27f; int n = 0; foreach (var l in tab.lines)
            {
                var f = l.Split('|'); if (f.Length == 1) { y -= 8; var note = Wrap(Ui.Place(Ui.Label(t, l, size - 2, Tone.Dim, TextAnchor.UpperLeft), new Vector2(0, 1), new Vector2(0, y), new Vector2(wide, 60))); y -= note.preferredHeight + 8; continue; }
                var back = Ui.Place(Ui.Box(t, new Color(0.11f, 0.16f, 0.19f, 1)), new Vector2(0, 1), new Vector2(0, y), new Vector2(cap, size + 14)); Ui.Fill(Ui.Label(back.transform, f[0].ToUpperInvariant(), size - 2, Tone.Info, TextAnchor.MiddleCenter, Ui.Face.Heading)); var says = Wrap(Ui.Place(Ui.Label(t, f[1], size, Tone.Text), new Vector2(0, 1), new Vector2(cap + 18, y), new Vector2(wide - cap - 18, size + 14))); float tall = Mathf.Max(size + 14, says.preferredHeight); ((RectTransform)says.transform).sizeDelta = new Vector2(wide - cap - 18, tall); y -= tall + 7; n++;
            }
            return n;
        }

        // ---- the same beside the game (F1), without taking the mouse ----
        RectTransform helpPanel; int helpTab;
        void BuildHelp() { help = Root("Help"); helpPanel = Ui.Place(Ui.Panel(help.transform, "Controls"), new Vector2(1, .5f), new Vector2(-40, 0), new Vector2(620, 690)).rectTransform; }
        void ShowHelp(int k)
        {
            helpTab = (k + ControlTabs.Length) % ControlTabs.Length; for (int i = helpPanel.childCount - 1; i > 0; i--) { helpPanel.GetChild(i).gameObject.SetActive(false); Destroy(helpPanel.GetChild(i).gameObject); } var tab = ControlTabs[helpTab];
            Ui.Place(Ui.Label(helpPanel, tab.title, 28, Tone.Text, TextAnchor.MiddleLeft, Ui.Face.Bold), new Vector2(0, 1), new Vector2(24, -16), new Vector2(560, 36)); for (int i = 0; i < ControlTabs.Length; i++) Ui.Place(Ui.Box(helpPanel, i == helpTab ? Tone.Accent : Tone.Line), new Vector2(0, 1), new Vector2(24 + i * 72, -58), new Vector2(66, 4));
            var body = Ui.Place(Ui.Node("Keys", helpPanel), new Vector2(0, 1), new Vector2(24, -82), new Vector2(572, 560)); Keys(body, tab, 572, 19); Ui.Place(Ui.Label(helpPanel, "LEFT / RIGHT  OTHER PAGES        F1  CLOSE", 15, Tone.Dim, TextAnchor.MiddleLeft, Ui.Face.Heading), Vector2.zero, new Vector2(24, 14), new Vector2(560, 22));
        }
        public int HelpTab => helpTab; public void ToggleHelp() { help.SetActive(!help.activeSelf); if (help.activeSelf) ShowHelp(Fitting()); }

        /// <summary>Left and right: through the settings pages and on through all tabs of the controls.</summary>
        public void TurnPage(int by)
        {
            if (HelpOpen && !PauseOpen) { ShowHelp(helpTab + by); return; } if (!PauseOpen) return; int all = 3 + ControlTabs.Length, at = ((page < 3 ? page : 3 + keyTab) + by + all) % all; if (at >= 3) ShowKeys(at - 3); ShowPage(Mathf.Min(at, 3)); g.audioDirector.Play("ui.move", 0.6f);
        }
    }
}
