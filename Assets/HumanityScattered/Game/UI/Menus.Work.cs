using System.Collections.Generic;
using System.Linq;
using HumanityScattered.Combat;
using HumanityScattered.Data;
using HumanityScattered.Economy;
using HumanityScattered.Ships;
using HumanityScattered.Space;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.UI;

namespace HumanityScattered.UI
{
    /// <summary>The working life: engineer's shop, mining and freight offices, contract journal, developer options.</summary>
    public sealed partial class Menus
    {
        // ------------------------------------------------------------------ small pieces
        static Transform Row(Transform t, float x, float y, float w, float h, bool on, System.Action click) { var b = Ui.Place(Ui.Button(t, "", click), new Vector2(0, 1), new Vector2(x, y), new Vector2(w, h)); b.GetComponent<Image>().color = on ? On : Tone.Button; return b.transform; }
        static Text In(Transform t, string s, float x, float y, float w, int size, Color c, TextAnchor a = TextAnchor.MiddleLeft, Ui.Face f = Ui.Face.Body) { var l = Ui.Place(Ui.Label(t, s, size, c, a, f), new Vector2(0, .5f), new Vector2(x, y), new Vector2(w, 24)); l.supportRichText = true; return l; }
        static void Title(Transform t, string s, float x, float y, float w = 500) => Cell(t, s, x, y, w, 16, Tone.Accent, TextAnchor.MiddleLeft, Ui.Face.Heading);
        Button Do(Transform t, string s, float x, float y, float w, System.Action a, bool can = true, float h = 50) { var b = Ui.Place(Ui.Button(t, s, a, 20), new Vector2(0, 1), new Vector2(x, y), new Vector2(w, h)); b.interactable = can; if (!can) b.GetComponentInChildren<Text>().color = Tone.Dim; return b; }
        static Text Para(Transform t, string s, float x, float y, float w, float h, int size = 19) => Wrap(Ui.Place(Ui.Label(t, s, size, Tone.Text, TextAnchor.UpperLeft), new Vector2(0, 1), new Vector2(x, y), new Vector2(w, h)));
        static string Hours(double h) => double.IsInfinity(h) ? "no deadline" : h < 0 ? "overdue" : h < 1 ? $"{h * 60:0} min" : $"{h:0.0} h"; static string Pips(int n) => new string('\u25a0', n) + "<color=#33464C>" + new string('\u25a0', Mathf.Max(0, 4 - n)) + "</color>";
        public static Color TierColour(EquipmentTier t) => t switch { EquipmentTier.Standard => Tone.Dim, EquipmentTier.Enhanced => Tone.Good, EquipmentTier.Advanced => Tone.Info, EquipmentTier.Prototype => Tone.Accent, EquipmentTier.Legacy => new Color(0.95f, 0.85f, 0.6f), _ => new Color(0.8f, 0.6f, 1f) };
        static string TierName(EquipmentTier t) => t.ToString().ToUpperInvariant();

        // ------------------------------------------------------------------ equipment
        string shopMount = "", shopNote = ""; ModuleDefinition shopPick; bool Selling => shopMount == "";
        /// <summary>Numbers that matter for one module, in the order of its trade.</summary>
        public static string Facts(ModuleDefinition m)
        {
            var c = m.defaultComponents != null && m.defaultComponents.Length > 0 ? m.defaultComponents[0] : null; if (m.quirk != Quirk.None) return $"Mass {m.mass:#,0} kg     Power {m.power:+0;-0;0} kW\n" + Discoveries.Explain(m.quirk); float mass = m.mass + (c ? c.mass : 0), power = m.power + (c ? c.power : 0); string s = $"Mass {mass:#,0} kg     Power {power:+0;-0;0} kW\n";
            if (c && c.damage > 0) return s + $"{c.damage:0.#} damage, {c.shotsPerSecond:0.#} a second: {c.damage * c.shotsPerSecond:0} a second\nShield {c.shieldFactor * 100:0}%, hull {c.hullFactor * 100:0}%. Reach {c.range:0} m at {c.projectileSpeed:0} m/s\nTakes {c.energy * c.shotsPerSecond:0.#} a second from the capacitor"; if (c && c.weapon == WeaponKind.Beam) s += $"Cuts {c.mining:0.#} units a minute, {c.efficiency * 100:0}% reaches the hold\nReach {c.range:0} m"; else if (c) s += $"{c.shotsPerSecond:0.#} rounds a second, {c.projectileSpeed:0} m/s\nReach {c.range:0} m";
            else s += m.role switch { ModuleRole.Scanner => $"Scans at {m.scanRange:#,0} m in {m.scanSeconds:0.0} s, shows {m.seams} seam{(m.seams == 1 ? "" : "s")}\nHears wreck signals at {m.signalKm:0} km", ModuleRole.Salvage => $"Reaches {m.salvageRange:0} m, works at {m.salvageRate * 100:0}%\n{m.efficiency * 100:0}% of the goods survive", ModuleRole.MainEngine => $"Thrust {m.thrust * 100:0}%, cruise {m.performance * 100:0}%", ModuleRole.Booster => $"Push {m.performance * 100:0}%", ModuleRole.Cargo => $"+{m.cargoUnits} units of hold", ModuleRole.Shield => $"Holds {m.shield:0}, recovers {m.shieldRegen:0} a second\nWakes {m.shieldDelay:0.#} s after the last hit", ModuleRole.Armour => $"+{m.armour:0} hull integrity", ModuleRole.Damper => $"Hides {m.dampEngine * 100:0}% of the drive, {m.dampHeat * 100:0}% of the heat\nand {m.dampField * 100:0}% of what hull and power show", _ => "" }; return s;
        }

        void Workshop(RectTransform b, System.Func<ModuleDefinition, bool> sold)
        {
            shopNote = ""; shopPick = shopWish; if (!Selling && g.ship.def.FindMount(shopMount) < 0) shopMount = ""; if (Selling) shopMount = g.ship.def.mounts.First(m => m.type == MountType.Weapon).id; void Fill()
            {
                Clear(b); var d = g.ship.def; var fit = Equipment.Fit(g.save, d); Title(b, d.displayName.ToUpperInvariant() + ": MOUNTS", 4, 0); float y = -30; float h = d.mounts.Length > 9 ? 44 : 49;
                foreach (var m in d.mounts) { var x = m; var on = g.assets.Module(fit.Find(r => r.mount == m.id).module); var t = Row(b, 0, y, 400, h - 5, shopMount == m.id, () => { shopMount = x.id; shopPick = null; shopNote = ""; Fill(); }); In(t, m.displayName, 14, 9, 200, 18, Tone.Text, TextAnchor.MiddleLeft, Ui.Face.Heading); In(t, on ? on.displayName : "empty", 14, -10, 250, 15, on ? TierColour(on.tier) : Tone.Dim); In(t, $"{m.size}".ToUpperInvariant(), 250, 0, 136, 14, Tone.Dim, TextAnchor.MiddleRight, Ui.Face.Heading); y -= h; }
                { var t = Row(b, 0, y - 6, 400, 44, Selling, () => { shopMount = ""; shopPick = null; shopNote = ""; Fill(); }); In(t, "YOUR STORE", 14, 0, 200, 18, Tone.Text, TextAnchor.MiddleLeft, Ui.Face.Heading); In(t, g.save.stores.Count == 1 ? "1 piece" : g.save.stores.Count + " pieces", 250, 0, 136, 15, Tone.Dim, TextAnchor.MiddleRight); }
                // the shelf: what fits this mount, from the store and from the shop
                int at = d.FindMount(shopMount); var now = Selling ? null : g.assets.Module(fit.Find(r => r.mount == shopMount).module); var list = g.assets.modules.Where(m => (Equipment.Stored(g.save, m.id) > 0 || g.OnShelf(m) && m.forSale && sold(m)) && (Selling ? Equipment.Stored(g.save, m.id) > 0 : ShipHardware.Compatible(d.mounts[at], m, out _))).OrderBy(m => m.price).ToList();
                Title(b, Selling ? "NOT FITTED TO ANY SHIP" : "FITS HERE", 424, 0); y = -30; if (now && !list.Contains(now)) list.Insert(0, now); if (shopPick && !list.Contains(shopPick)) shopPick = null; if (!shopPick) shopPick = now ? now : list.FirstOrDefault();
                foreach (var m in list.Take(10)) { var x = m; int own = Equipment.Stored(g.save, m.id); var t = Row(b, 420, y, 500, 50, shopPick == m, () => { shopPick = x; shopNote = ""; Fill(); }); Ui.Place(Ui.Box(t, TierColour(m.tier)), new Vector2(0, .5f), Vector2.zero, new Vector2(5, 50)); In(t, m.displayName, 16, 10, 330, 19, Tone.Text, TextAnchor.MiddleLeft, Ui.Face.Heading); In(t, TierName(m.tier) + "  /  " + m.size.ToString().ToUpperInvariant(), 16, -11, 330, 14, TierColour(m.tier)); In(t, m == now ? "FITTED" : own > 0 ? own == 1 ? "IN STORE" : own + " IN STORE" : $"{m.price:#,0} CR", 340, 0, 146, 18, m == now ? Tone.Good : own > 0 ? Tone.Info : g.save.credits >= m.price ? Tone.Text : Tone.Bad, TextAnchor.MiddleRight, Ui.Face.Mono); y -= 55; }
                if (list.Count == 0) Para(b, Selling ? "The store is empty. Equipment you take off a mount or recover from wrecks is kept here for you, at every port." : "Nothing for this mount is on the shelf here. Other ports have other stock.", 424, -40, 480, 120);
                Detail(b, now, at, Fill);
            }
            Fill();
        }

        /// <summary>The modules a ship comes with, for figures about a ship nobody flies at the moment.</summary>
        static IEnumerable<InstalledModule> Fitted(ShipDefinition d) => d.mounts.Where(m => m.defaultModule).Select(m => new InstalledModule { def = m.defaultModule });
        /// <summary>Signature of the present ship at half throttle, with one mount changed.</summary>
        float Shown(string mount = null, ModuleDefinition with = null) => Signature.Of(g.ship.def, Equipment.Fit(g.save, g.ship.def).Select(f => f.mount == mount ? with : g.assets.Module(f.module)).Where(m => m).Select(m => new InstalledModule { def = m }), new Conduct { throttle = 0.5f, heat = 0.5f, shield = 1 }).Total;

        void Detail(RectTransform b, ModuleDefinition now, int at, System.Action fill)
        {
            var c = Ui.Place(Ui.Box(b, new Color(0.07f, 0.10f, 0.12f, 0.95f)), new Vector2(0, 1), new Vector2(940, 0), new Vector2(428, 614)).transform; var m = shopPick; float y; void Act(System.Func<FitResult> f, string done) { var r = f(); shopNote = r == FitResult.Ok ? done : Equipment.Explain(r); if (service) { fill(); RefreshNow(); } }
            if (m)
            {
                Ui.Place(Ui.Box(c, TierColour(m.tier)), new Vector2(0, 1), Vector2.zero, new Vector2(428, 3)); Cell(c, m.displayName.ToUpperInvariant(), 20, -14, 390, 25, Tone.Text, TextAnchor.MiddleLeft, Ui.Face.Bold); bool strange = m.tier == EquipmentTier.Anomaly; if (strange) for (int i = 0; i < 3; i++) Cell(c, Discoveries.Certificate[i], 20, -42 - 19 * i, 390, i == 0 ? 17 : 15, TierColour(m.tier), TextAnchor.MiddleLeft, i == 0 ? Ui.Face.Heading : Ui.Face.Body); else Cell(c, $"{TierName(m.tier)}: {Equipment.Explain(m.tier).ToLowerInvariant()}", 20, -42, 390, 15, TierColour(m.tier), TextAnchor.MiddleLeft, Ui.Face.Body); Para(c, m.description, 20, strange ? -104 : -72, 390, 64, strange ? 15 : 17); Para(c, Facts(m), 20, strange ? -148 : -138, 390, 84, strange ? 15 : 17).color = Tone.Info;
                if (!Selling)
                {
                    var a = Equipment.Sheet(g.save, g.ship.def, g.assets); var n = Equipment.Sheet(g.save, g.ship.def, g.assets, shopMount, m); y = -222; Cell(c, m == now ? "YOUR SHIP" : "YOUR SHIP WITH THIS FITTED", 20, y, 390, 15, Tone.Accent, TextAnchor.MiddleLeft, Ui.Face.Heading); y -= 24; /* up to twelve lines above the button */
                    void Line(string name, float was, float then, string fmt, int better, string unit) { if (was == 0 && then == 0) return; Cell(c, name, 20, y, 180, 15, Tone.Dim, TextAnchor.MiddleLeft, Ui.Face.Body); bool same = Mathf.Abs(was - then) < 0.005f; Cell(c, same ? then.ToString(fmt) + unit : $"{was.ToString(fmt)}  >  {then.ToString(fmt)}{unit}", 160, y, 248, 15, same || better == 0 ? Tone.Text : (then - was) * better > 0 ? Tone.Good : Tone.Bad, TextAnchor.MiddleRight); y -= 17; }
                    float bonus = g.ship.def.miningBonus; Line("Mass, empty", a.mass / 1000, n.mass / 1000, "0.0", -1, " t"); Line("Power to spare", a.Balance, n.Balance, "0", 1, " kW"); Line("Tools and engines run at", a.Power * 100, n.Power * 100, "0", 1, "%"); Line("Hold", a.cargo, n.cargo, "0", 1, " units"); Line("Cruise speed", a.cruise * g.ship.tuning.cruiseSpeed / 1000, n.cruise * g.ship.tuning.cruiseSpeed / 1000, "0.0", 1, " km/s"); Line("Boost", a.boost * 100, n.boost * 100, "0", 1, "%"); Line("Shield", a.shield, n.shield, "0", 1, ""); Line("Hull integrity", a.hull, n.hull, "0", 1, ""); Line("Signature, half throttle", Shown(), Shown(shopMount, m), "0", -1, ""); Line("Damage a second", a.damage, n.damage, "0", 1, ""); Line("Mining", a.mining * a.miningYield * a.Power * bonus, n.mining * n.miningYield * n.Power * bonus, "0.0", 1, " units/min"); if (n.Balance < 0) Cell(c, "The reactor cannot feed all of this at once.", 20, y, 390, 15, Tone.Bad, TextAnchor.MiddleLeft, Ui.Face.Body);
                }
                int own = Equipment.Stored(g.save, m.id); bool shelf = g.OnShelf(m) && m.forSale; y = -450; if (Selling) Do(c, $"SELL FOR {Equipment.ResaleValue(m):#,0}", 20, y, 388, () => Act(() => g.SellModule(m), m.displayName + " sold."));
                else if (m == now) Do(c, "TAKE IT OFF", 20, y, 388, () => Act(() => g.RemoveModule(shopMount), m.displayName + " is in your store."), !Equipment.Essential(g.ship.def.mounts[at].type));
                else { if (own > 0) Do(c, now ? "EXCHANGE" : "FIT IT", 20, y, 388, () => Act(() => g.InstallModule(shopMount, m), m.displayName + " fitted.")); else if (shelf) Do(c, $"BUY AND FIT FOR {m.price:#,0}", 20, y, 388, () => Act(() => g.BuyAndInstall(shopMount, m), m.displayName + " fitted."), g.save.credits >= m.price); y -= 56; if (shelf) Do(c, "BUY FOR THE STORE", 20, y, 388, () => Act(() => g.BuyModule(m), m.displayName + " is in your store."), g.save.credits >= m.price, 42); }
            }
            var note = Para(c, shopNote != "" ? shopNote : now && Selling == false && Equipment.Essential(g.ship.def.mounts[at].type) ? "This mount must never be empty. Fit another piece to exchange it." : "What you take off goes to your store. Used pieces sell for 55% of their price.", 20, -556, 390, 50, 16); note.color = shopNote != "" ? Tone.Accent : Tone.Dim;
        }

        public void ShowShelf(string mount, string module) { shopMount = mount; Reopen(g.assets.Module(module)); }
        ModuleDefinition shopWish; bool reopening; void Reopen(ModuleDefinition pick = null) { shopWish = pick; reopening = true; OpenService(desk); reopening = false; shopWish = null; }

        // ------------------------------------------------------------------ offices with contracts
        int officePage; string picked = ""; string boardNote = "";
        void Office(RectTransform b, ContractKind kind)
        {
            if (kind != ContractKind.Mining) { Board(b, kind); return; } string[] pages = { "CONTRACTS", "MINING EQUIPMENT", "ABOUT THE BELT" }; var inner = Ui.Place(Ui.Node("Page", b), new Vector2(0, 1), Vector2.zero, new Vector2(1368, 620)); // tabs sit in the panel's foot, beside LEAVE
            var foot = b.parent; for (int i = 0; i < pages.Length; i++) { int k = i; var t = Ui.Place(Ui.Button(foot, pages[i], () => { officePage = k; shopMount = ""; Reopen(); }, 19), Vector2.zero, new Vector2(26 + i * 246, 24), new Vector2(238, 50)); if (i == officePage) t.GetComponent<Image>().color = On; }
            if (officePage == 1) Workshop(inner, m => m.role == ModuleRole.Scanner || m.role == ModuleRole.Salvage || m.role == ModuleRole.Cargo || m.role == ModuleRole.Turret && m.defaultComponents.Any(c => c.mining > 0 && c.weapon == WeaponKind.Beam)); else if (officePage == 2) Belt(inner); else Board(inner, kind);
        }
        public void OfficePage(int page) { officePage = page; Reopen(); }

        void Belt(RectTransform b)
        {
            string H(string x) => $"<color=#F2A03D>{x}</color>\n"; Para(b, H("WHAT IS OUT THERE") + "<color=#D6E4E6>Stony</color>  grey, everywhere. Mostly ore, a little nickel-iron.\n<color=#D6E4E6>Stony-iron</color>  twin lobes and flat slabs. Ore and nickel-iron, half and half.\n<color=#D6E4E6>Metallic</color>  dark, with bright flecks. Nickel-iron, and the only good source of platinum metals.\n<color=#D6E4E6>Carbonaceous</color>  black shards and cratered balls. Water, ore, and rare earths.\n<color=#D6E4E6>Icy</color>  pale blue. Water, and little else.\n\n" + H("HOW IT IS DONE") + "Fit a mining laser. In the belt, press R once for a survey: it marks good rocks. Point at one, press R again to scan it. The scan shows what is left inside and where the seams are.\nHold the left mouse button and keep the laser on a seam: it cuts 1.7 times as fast there, and richer. A rock shrinks as you cut. Small ones fall apart in the end.\n\nStay out of the way of the rock while you cut. It turns.", 4, 0, 760, 600, 19);
            var w = g.Uncharted; Para(b, H("PROSPECTING FIELDS") + (g.system.HasBelt ? string.Join("\n", g.system.fields.Select(f => $"<color=#D6E4E6>{f.displayName}</color>  {f.offsetKm.magnitude:0} km from {g.system.sites[0].displayName}. {f.description}")) : "None in this system.") + "\n\n" + H("DRIFT CHARTS") + (w ? "Somebody saw a wreck and did not have the beam for it. We sell the bearing. Scanning for signals yourself costs nothing, but you have to be close." : "Every wreck we know of in this system is already on your chart."), 810, 0, 550, 400, 19); if (w) Do(b, $"BUY A DRIFT CHART FOR {Game.DriftChart:#,0}", 810, -420, 420, () => { if (g.BuyDriftChart()) Reopen(); }, g.save.credits >= Game.DriftChart);
        }

        void Board(RectTransform b, ContractKind kind)
        {
            boardNote = ""; var site = g.station.site; void Fill()
            {
                Clear(b); bool arms = kind >= ContractKind.Bounty; var mine = Contracts.Open(g.save).Where(c => arms ? c.Security && c.origin == site.id : c.destination == site.id && c.kind == kind).ToList(); var offers = OnBoard(kind); var all = mine.Concat(offers).ToList(); if (all.All(c => c.id != picked)) picked = (mine.FirstOrDefault(c => Contracts.Deliverable(g.save, c, site.id) > 0) ?? offers.FirstOrDefault() ?? mine.FirstOrDefault())?.id ?? ""; float y = 0;
                void Section(string s) { Title(b, s, 4, y, 860); y -= 28; } if (mine.Count > 0) { Section(arms ? "YOURS, PAID BY WIRE WHEN DONE" : "YOURS, DUE HERE"); foreach (var c in mine) Line(c); y -= 8; }
                Section(offers.Count > 0 ? $"ON THE BOARD    NEW BOARD IN {Hours(Contracts.BoardHours - g.save.clock % Contracts.BoardHours).ToUpperInvariant()}" : "THE BOARD IS EMPTY. COME BACK LATER"); foreach (var c in offers) Line(c); if (arms) Para(b, $"Your name in {g.system.displayName}: <color=#D6E4E6>{Standing.Name(g.ReputationHere)}</color> ({g.ReputationHere:+0;-0;0}). Finished work and dead raiders raise it. Broken promises and shots at honest ships lower it. Better known pilots get the harder work.", 4, y - 14, 880, 70, 17).color = Tone.Dim;
                void Line(Contract c)
                {
                    if (c.Security) { bool trusted = g.ReputationHere >= Standing.Needed(c.difficulty); var q = Row(b, 0, y, 900, Step - 4, picked == c.id, () => { picked = c.id; boardNote = ""; Fill(); }); Ui.Place(Ui.Box(q, KindColour(c.kind)), new Vector2(0, .5f), Vector2.zero, new Vector2(6, Step - 4)); In(q, g.Describe(c), 18, 0, 420, 20, trusted || c.Open ? Tone.Text : Tone.Dim, TextAnchor.MiddleLeft, Ui.Face.Heading); In(q, c.Open ? "in hand" : trusted ? c.hours > 0 ? $"within {c.hours:0} h" : "no deadline" : "for " + Standing.Name(Standing.Needed(c.difficulty)).ToLowerInvariant() + " pilots", 450, 0, 210, 17, trusted ? Tone.Dim : Tone.Bad); In(q, Pips(c.difficulty), 672, 0, 70, 15, Tone.Accent); In(q, $"{c.reward:#,0} CR", 740, 0, 146, 19, Tone.Good, TextAnchor.MiddleRight, Ui.Face.Mono); y -= Step; return; }
                    var good = g.assets.Commodity(c.commodity); var t = Row(b, 0, y, 900, 46, picked == c.id, () => { picked = c.id; boardNote = ""; Fill(); }); Ui.Place(Ui.Box(t, good.color), new Vector2(0, .5f), Vector2.zero, new Vector2(6, 46)); In(t, $"{c.units} {good.displayName}", 18, 0, 240, 20, Tone.Text, TextAnchor.MiddleLeft, Ui.Face.Heading); var to = g.assets.Site(c.destination); bool far = !g.system.sites.Contains(to);
                    In(t, kind == ContractKind.Mining ? "mined by you" : "to " + to.displayName + (far ? $"  <color=#7FD6D8>{g.system.LightYearsTo(g.assets.SystemOf(c.destination)):0} ly</color>" : ""), 262, 0, 270, 18, Tone.Text); In(t, c.Open ? $"{Contracts.Deliverable(g.save, c, site.id)} ready of {c.Left}" : c.hours > 0 ? $"within {c.hours:0} h" : "no deadline", 530, 0, 140, 17, c.hours > 0 && !c.Open ? Tone.Accent : Tone.Dim); In(t, Pips(c.difficulty), 672, 0, 70, 15, Tone.Accent); In(t, $"{c.reward:#,0} CR", 740, 0, 146, 19, Tone.Good, TextAnchor.MiddleRight, Ui.Face.Mono); y -= 50;
                }
                var p = Ui.Place(Ui.Box(b, new Color(0.07f, 0.10f, 0.12f, 0.95f)), new Vector2(0, 1), new Vector2(920, 0), new Vector2(448, 560)).transform; var o = all.Find(c => c.id == picked); if (o == null) { Para(p, "Nothing selected.", 20, -20, 400, 40); return; }
                Contracted(p, o, 408); if (o.Open && o.Security) Do(p, o.id == g.save.tracked ? "TRACKED" : "TRACK IT", 20, -430, 408, () => { g.Track(o); Fill(); }, o.id != g.save.tracked); else if (o.Open) Do(p, "HAND OVER", 20, -430, 408, () => HandOver(), Contracts.Deliverable(g.save, o, site.id) > 0); else { var can = Contracts.CanAccept(g.save, o, g.ship.Capacity); Do(p, "SIGN THE CONTRACT", 20, -430, 408, () => Sign(), can == ContractResult.Ok); if (boardNote == "" && can != ContractResult.Ok) boardNote = Contracts.Explain(can) + "."; } Para(p, boardNote, 20, -494, 408, 60, 17).color = Tone.Accent; boardNote = "";
            }
            boardFill = Fill; Fill();
        }
        /// <summary>Height of a line of security work: twelve of them have to fit.</summary>
        const float Step = 41; System.Action boardFill;
        /// <summary>Contract the board shows, by number.</summary>
        public void Pick(string id) { picked = id; boardNote = ""; boardFill?.Invoke(); }
        public string Picked => picked;
        static Color KindColour(ContractKind k) => k switch { ContractKind.Bounty => Tone.Bad, ContractKind.Escort => Tone.Info, ContractKind.Protection => Tone.Good, ContractKind.Warship => new Color(0.85f, 0.45f, 0.95f), ContractKind.Retrieval => new Color(0.35f, 0.65f, 0.95f), ContractKind.Intelligence => new Color(0.35f, 0.65f, 0.95f), ContractKind.Sabotage => new Color(0.35f, 0.65f, 0.95f), ContractKind.Recovery => new Color(0.35f, 0.65f, 0.95f), _ => Tone.Accent };
        /// <summary>What hangs on a board here. All security work shares one.</summary>
        List<Contract> OnBoard(ContractKind kind) => kind >= ContractKind.Bounty ? Contracts.SecurityBoard(g.save, g.assets, g.station.site) : Contracts.Offers(g.save, g.assets, g.station.site, kind);
        public ContractResult Sign()
        {
            var site = g.station.site; var o = OnBoard(desk.bay.service == ServiceKind.Freight ? ContractKind.Freight : desk.bay.service == ServiceKind.Mercenary ? ContractKind.Bounty : ContractKind.Mining).Find(c => c.id == picked); var r = o == null ? ContractResult.Gone : g.Accept(o); g.audioDirector.Play(r == ContractResult.Ok ? "ui.trade" : "ui.deny"); boardNote = r == ContractResult.Ok ? (o.Security ? "Signed. The place is on your chart, and the money comes by wire." : o.kind == ContractKind.Freight ? "Signed. The cargo is aboard, under seal." : "Signed. Bring what you have mined here.") : Contracts.Explain(r) + "."; if (service) { boardFill(); RefreshNow(); } return r;
        }
        public ContractResult HandOver() { var c = Contracts.Find(g.save, picked); var r = c == null ? ContractResult.NotAccepted : g.Deliver(c); g.audioDirector.Play(r == ContractResult.Ok ? "ui.trade" : "ui.deny"); boardNote = r == ContractResult.Ok ? c.state == ContractState.Completed ? $"Paid: {c.reward:#,0} credits." : $"Taken over. {c.Left} still to come." : Contracts.Explain(r) + "."; if (service) { boardFill(); RefreshNow(); } return r; }

        /// <summary>Everything a contract says, for the boards and the journal.</summary>
        void Contracted(Transform p, Contract c, float w)
        {
            if (c.Security) { Security(p, c, w); return; }
            var good = g.assets.Commodity(c.commodity); var to = g.assets.Site(c.destination); var from = g.assets.Site(c.origin); Ui.Place(Ui.Box(p, good.color), new Vector2(0, 1), Vector2.zero, new Vector2(w + 40, 3)); Cell(p, $"{c.units} {good.displayName}".ToUpperInvariant(), 20, -18, w, 30, Tone.Text, TextAnchor.MiddleLeft, Ui.Face.Bold); Cell(p, (c.kind == ContractKind.Freight ? "FREIGHT" : "MINING") + (c.state == ContractState.Completed || c.state == ContractState.Failed ? "" : "  /  " + c.note.ToUpperInvariant()), 20, -50, w, 16, Tone.Dim, TextAnchor.MiddleLeft, Ui.Face.Heading); float y = -88;
            void Fact(string n, string v, Color? col = null) { Cell(p, n, 20, y, 150, 17, Tone.Dim, TextAnchor.MiddleLeft, Ui.Face.Heading); Cell(p, v, 150, y, w - 130, 17, col ?? Tone.Text, TextAnchor.MiddleRight, Ui.Face.Body); y -= 27; }
            var home = g.assets.SystemOf(c.destination); if (c.kind == ContractKind.Freight) Fact("FROM", from.displayName); Fact(c.kind == ContractKind.Freight ? "TO" : "FOR", $"{to.displayName}, {home.displayName}"); if (c.kind == ContractKind.Freight) Fact("SPACE NEEDED", $"{c.units} units, {good.mass * c.units / 1000:0.0} t"); else Fact("DELIVERED", $"{c.delivered} of {c.units}"); Fact("DIFFICULTY", Pips(c.difficulty), Tone.Accent);
            Fact("DEADLINE", c.Open ? Hours(c.TimeLeft(g.save.clock)) + (c.deadline > 0 ? " left" : "") : c.state == ContractState.Available ? c.hours > 0 ? $"{c.hours:0} hours after signing" : "none" : "closed", c.Open && c.TimeLeft(g.save.clock) < 3 ? Tone.Bad : Tone.Text); bool failed = c.state == ContractState.Failed; if (!failed) Fact(c.state == ContractState.Completed ? "PAID" : "PAYS", $"{c.reward:#,0} credits", Tone.Good); if (c.penalty > 0 && c.state != ContractState.Completed) Fact(failed ? "COST YOU UP TO" : "IF IT FAILS", $"{c.penalty:#,0} credits", Tone.Bad); if (!c.Open && c.state != ContractState.Available) return;
            Para(p, c.kind == ContractKind.Freight ? "The cargo is loaded when you sign and stays the shipper's. It takes space in your hold, but it cannot be sold." : "Only units you mined yourself count. Hand them over in as many trips as you like. Extra units are yours to sell.", 20, y - 10, w, 80, 16).color = Tone.Dim;
        }

        void Security(Transform p, Contract c, float w)
        {
            Ui.Place(Ui.Box(p, KindColour(c.kind)), new Vector2(0, 1), Vector2.zero, new Vector2(w + 40, 3)); Cell(p, (c.kind == ContractKind.Bounty || c.kind == ContractKind.Warship || c.Boarding && c.foe != "" ? c.foe : c.kind == ContractKind.Protection ? "Guard duty" : c.ward).ToUpperInvariant(), 20, -18, w, 30, Tone.Text, TextAnchor.MiddleLeft, Ui.Face.Bold); Cell(p, c.kind.ToString().ToUpperInvariant() + (c.state == ContractState.Completed || c.state == ContractState.Failed ? "" : "  /  " + c.note.ToUpperInvariant()), 20, -50, w, 16, Tone.Dim, TextAnchor.MiddleLeft, Ui.Face.Heading); float y = -88;
            void Fact(string n, string v, Color? col = null) { Cell(p, n, 20, y, 150, 17, Tone.Dim, TextAnchor.MiddleLeft, Ui.Face.Heading); Cell(p, v, 150, y, w - 130, 17, col ?? Tone.Text, TextAnchor.MiddleRight, Ui.Face.Body); y -= 27; }
            if (c.item != "") Fact("WANTED", g.assets.Module(c.item).displayName, Tone.Info); var home = g.assets.SystemOf(c.origin); var site = g.assets.Site(c.origin); Fact("SIGNED WITH", $"{site.displayName}, {home.displayName}"); if (c.kind == ContractKind.Escort) Fact("TO", g.assets.Site(c.destination).displayName); else Fact("PLACE", $"{math.distance(c.Place, home.Place(site).position) / 1000:0} km from {site.displayName}"); Fact("OPPONENTS", c.kind == ContractKind.Recovery ? c.foes == 0 ? "a guard drone" : "a guard drone, and a raider outside" : c.kind == ContractKind.Warship || c.Boarding ? g.assets.Npc(c.vessel).displayName + (c.foes > 1 ? " and a raider" : "") : c.kind == ContractKind.Bounty ? c.foes == 1 ? "one" : $"{c.foes}, one of them worth money" : $"{c.foes} expected", Tone.Bad); Fact("DIFFICULTY", Pips(c.difficulty), Tone.Accent); Fact("ASKS FOR", Standing.Needed(c.difficulty) <= Standing.Least ? "anybody" : "a pilot who is " + Standing.Name(Standing.Needed(c.difficulty)).ToLowerInvariant());
            Fact("DEADLINE", c.Open ? Hours(c.TimeLeft(g.save.clock)) + (c.deadline > 0 ? " left" : "") : c.state == ContractState.Available ? c.hours > 0 ? $"{c.hours:0} hours after signing" : "none" : "closed"); bool failed = c.state == ContractState.Failed; if (!failed) Fact(c.state == ContractState.Completed ? "PAID" : "PAYS", $"{c.reward:#,0} credits", Tone.Good); if (c.penalty > 0 && c.state != ContractState.Completed) Fact(failed ? "COST YOU UP TO" : "IF IT FAILS", $"{c.penalty:#,0} credits", Tone.Bad); if (!c.Open && c.state != ContractState.Available) return; Para(p, Combat.Missions.Brief(c), 20, y - 6, w, 110, 15).color = Tone.Dim;
        }

        // ------------------------------------------------------------------ journal
        GameObject journal; int journalPage; string journalPick = "", confirm = ""; public bool JournalOpen => journal; System.Action journalFill; float journalNext;
        static readonly string[] Pages = { "ACCEPTED", "AVAILABLE", "COMPLETED", "FAILED", "HOLD", "LEDGER", "DISCOVERIES" };
        public void ShowJournal(bool on, int page = 0)
        {
            if (journal) { Destroy(journal); journal = null; journalFill = null; } if (!on) return; journalPage = page; confirm = ""; journal = Root("Journal"); Ui.Fill(Ui.Box(journal.transform, new Color(0.01f, 0.015f, 0.02f, 0.45f))).raycastTarget = true; var t = Ui.Place(Ui.Panel(journal.transform, "Panel", "JOURNAL"), new Vector2(.5f, .5f), new Vector2(0, -10), new Vector2(1420, 860)).transform; g.audioDirector.Play("ui.ok");
            var clock = Ui.Place(Ui.Label(t, "", 22, Tone.Accent, TextAnchor.UpperRight, Ui.Face.Heading), Vector2.one, new Vector2(-26, -18), new Vector2(640, 30)); Ui.Place(Ui.Button(t, "CLOSE  [TAB]", () => ShowJournal(false)), new Vector2(1, 0), new Vector2(-26, 24), new Vector2(220, 50)); var tabs = Ui.Place(Ui.Node("Tabs", t), new Vector2(0, 1), new Vector2(26, -62), new Vector2(1368, 46)); var b = Ui.Place(Ui.Node("Body", t), new Vector2(0, 1), new Vector2(26, -128), new Vector2(1368, 640));
            journalFill = () =>
            {
                clock.text = $"{Concourse.Clock(g.save.clock)}     {g.save.credits:#,0} CREDITS"; Clear(tabs); Clear(b); for (int i = 0; i < Pages.Length; i++) { int k = i, n = i == 0 ? Contracts.Open(g.save).Count() : i == 2 ? g.save.contracts.Count(c => c.state == ContractState.Completed) : i == 3 ? g.save.contracts.Count(c => c.state == ContractState.Failed) : i == 6 ? Discoveries.List(g.save, g.assets).Count : 0; var q = Ui.Place(Ui.Button(tabs, Pages[i] + (n > 0 ? $"  {n}" : ""), () => { journalPage = k; journalPick = ""; confirm = ""; journalFill(); }, 17), new Vector2(0, 1), new Vector2(i * 196, 0), new Vector2(190, 44)); if (i == journalPage) q.GetComponent<Image>().color = On; }
                if (journalPage == 4) HoldPage(b); else if (journalPage == 5) Ledger(b); else if (journalPage == 6) Places(b); else Entries(b);
            }; journalFill();
        }

        void Entries(RectTransform b)
        {
            List<Contract> list = journalPage switch { 0 => Contracts.Open(g.save).OrderBy(c => c.TimeLeft(g.save.clock)).ToList(), 1 => g.Docked ? Contracts.Offers(g.save, g.assets, g.station.site, ContractKind.Freight).Concat(Contracts.Offers(g.save, g.assets, g.station.site, ContractKind.Mining)).Concat(Contracts.SecurityBoard(g.save, g.assets, g.station.site)).ToList() : new List<Contract>(), 2 => g.save.contracts.Where(c => c.state == ContractState.Completed).OrderByDescending(c => c.closed).ToList(), _ => g.save.contracts.Where(c => c.state == ContractState.Failed).OrderByDescending(c => c.closed).ToList() };
            if (list.Count == 0) { Para(b, journalPage switch { 0 => "No open contracts.\n\nFreight offices hand out sealed cargo. Mining offices buy what you cut yourself. Mercenary offices pay for protection. You can hold up to six contracts at once.", 1 => g.Docked ? "Nothing is on the boards here right now." : "Contracts are offered at ports. Dock somewhere to read the boards.", 2 => "Nothing delivered yet.", _ => "Nothing has gone wrong yet." }, 4, -10, 900, 200, 22); return; }
            var sel = list.Find(c => c.id == journalPick) ?? list.Find(c => c.id == g.save.tracked) ?? list[0]; float y = 0; foreach (var c in list.Take(11))
            {
                var x = c; var good = g.assets.Commodity(c.commodity); var t = Row(b, 0, y, 860, 52, c == sel, () => { journalPick = x.id; confirm = ""; journalFill(); }); Ui.Place(Ui.Box(t, c.Security ? KindColour(c.kind) : good.color), new Vector2(0, .5f), Vector2.zero, new Vector2(6, 52)); In(t, (c.id == g.save.tracked ? "<color=#F2A03D>\u25a0</color> " : "") + g.Describe(c), 18, 11, 540, 19, Tone.Text, TextAnchor.MiddleLeft, Ui.Face.Heading);
                In(t, c.Open ? g.Step(c).text.ToLowerInvariant() : c.state == ContractState.Available ? "sign at the " + (c.kind == ContractKind.Freight ? "freight" : c.Security ? "mercenary" : "mining") + " office" : $"{c.note.ToLowerInvariant()}, {Concourse.Clock(c.closed).ToLowerInvariant()}", 18, -12, 540, 15, Tone.Dim); In(t, c.Open ? Hours(c.TimeLeft(g.save.clock)) : "", 540, 0, 150, 17, c.Open && c.TimeLeft(g.save.clock) < 3 ? Tone.Bad : Tone.Accent, TextAnchor.MiddleRight); In(t, c.state == ContractState.Failed ? $"-{c.penalty:#,0}" : $"{c.reward:#,0} CR", 700, 0, 146, 19, c.state == ContractState.Failed ? Tone.Bad : Tone.Good, TextAnchor.MiddleRight, Ui.Face.Mono); y -= 56;
            }
            var p = Ui.Place(Ui.Box(b, new Color(0.07f, 0.10f, 0.12f, 0.95f)), new Vector2(0, 1), new Vector2(880, 0), new Vector2(488, 634)).transform; Contracted(p, sel, 448); if (!sel.Open) return; var s = g.Step(sel); Title(p, "NEXT", 20, -400, 440); Cell(p, s.text, 20, -424, 448, 22, Tone.Text, TextAnchor.MiddleLeft, Ui.Face.Bold); Para(p, s.detail + (s.target != null ? $"\n{Format.Distance(g.DistanceTo(s.target))} from here" : ""), 20, -454, 448, 50, 16).color = Tone.Info;
            bool tr = sel.id == g.save.tracked; Do(p, tr ? "STOP TRACKING" : "TRACK AND SET COURSE", 20, -516, 448, () => { g.Track(sel, !tr); g.audioDirector.Play("ui.ok"); journalFill(); }); if (tr) { Do(p, "SET COURSE AGAIN", 20, -572, 220, () => { g.Track(sel); journalFill(); }, s.target != null || s.system != null, 44); } bool sure = confirm == sel.id; Do(p, sure ? "YES, GIVE IT UP" : "GIVE UP", tr ? 248 : 20, -572, tr ? 220 : 448, () => { if (sure) { g.Abandon(sel); confirm = ""; journalPick = ""; g.audioDirector.Play("ui.deny"); } else confirm = sel.id; journalFill(); }, true, 44);
        }

        void HoldPage(RectTransform b)
        {
            Cell(b, "CARGO", 14, 0, 300, 16, Tone.Dim, TextAnchor.MiddleLeft, Ui.Face.Heading); Cell(b, "UNITS", 330, 0, 90, 16, Tone.Dim, TextAnchor.MiddleRight, Ui.Face.Heading); Cell(b, "MASS", 440, 0, 100, 16, Tone.Dim, TextAnchor.MiddleRight, Ui.Face.Heading); Cell(b, "WHERE FROM", 580, 0, 400, 16, Tone.Dim, TextAnchor.MiddleLeft, Ui.Face.Heading); float y = -30;
            foreach (var l in g.save.cargo.Take(13).ToArray())
            {
                var lot = l; var c = g.assets.Commodity(l.id); var t = Ui.Place(Ui.Box(b, Tone.Button), new Vector2(0, 1), new Vector2(0, y), new Vector2(1368, 40)).transform; Ui.Place(Ui.Box(t, c.color), new Vector2(0, .5f), Vector2.zero, new Vector2(6, 40)); In(t, c.displayName, 18, 0, 300, 20, Tone.Text, TextAnchor.MiddleLeft, Ui.Face.Heading); In(t, l.units.ToString(), 330, 0, 90, 19, Tone.Text, TextAnchor.MiddleRight, Ui.Face.Mono); In(t, $"{c.mass * l.units / 1000:0.0} t", 440, 0, 100, 17, Tone.Dim, TextAnchor.MiddleRight, Ui.Face.Mono);
                var k = l.Own ? null : Contracts.Find(g.save, l.contract); string from = k != null ? $"<color=#F2A03D>SEALED</color>  for {g.assets.Site(k.destination).displayName}, not yours to sell" : string.Join(", ", new[] { l.mined > 0 ? l.mined + " mined" : "", l.salvaged > 0 ? l.salvaged + " recovered" : "", l.units - l.mined - l.salvaged > 0 ? $"{l.units - l.mined - l.salvaged} bought for {l.paid:#,0}" : "" }.Where(q => q != "")); In(t, from, 580, 0, 480, 17, Tone.Text);
                if (l.Own && !g.Docked) { bool sure = confirm == "drop" + l.id; Ui.Place(Ui.Button(t, sure ? "SURE? THROW IT OUT" : "JETTISON", () => { if (sure) { g.Jettison(lot.id, lot.units); confirm = ""; } else confirm = "drop" + lot.id; journalFill(); }, 16), new Vector2(1, .5f), new Vector2(-6, 0), new Vector2(230, 30)); } y -= 44;
            }
            foreach (var i in g.save.aboard.Take(3)) { var m = g.assets.Module(i.module); var c = i.contract != "" ? Contracts.Find(g.save, i.contract) : null; var t = Ui.Place(Ui.Box(b, Tone.Button), new Vector2(0, 1), new Vector2(0, y), new Vector2(1368, 40)).transform; Ui.Place(Ui.Box(t, TierColour(m.tier)), new Vector2(0, .5f), Vector2.zero, new Vector2(6, 40)); In(t, m.displayName, 18, 0, 300, 20, Tone.Text, TextAnchor.MiddleLeft, Ui.Face.Heading); In(t, i.units.ToString(), 330, 0, 90, 19, Tone.Text, TextAnchor.MiddleRight, Ui.Face.Mono); In(t, $"{m.mass / 1000:0.0} t", 440, 0, 100, 17, Tone.Dim, TextAnchor.MiddleRight, Ui.Face.Mono); In(t, c != null ? $"<color=#F2A03D>PROMISED</color>  to {g.assets.Site(c.origin).displayName}" : "taken out of another ship. Goes to your store at the next port", 580, 0, 700, 17, Tone.Text); y -= 44; }
            Cell(b, $"HOLD {g.save.CargoUnits} OF {g.ship.Capacity} UNITS" + (g.save.CargoUnits == 0 ? ". EMPTY" : ""), 14, y - 10, 700, 20, Tone.Accent, TextAnchor.MiddleLeft, Ui.Face.Heading);
        }

        void Ledger(RectTransform b)
        {
            var s = g.save; string H(string x) => $"<color=#F2A03D>{x}</color>\n"; string L(string n, long v) => $"{n.PadRight(12)}<color={(v < 0 ? "#FF5A3C" : "#6FE0A0")}>{v,12:#,0}</color>\n"; var t = Para(b, H("EARNED SINCE THE BEGINNING, AFTER THE COST OF GOODS") + L("Trading", s.fromTrade) + L("Mining", s.fromMining) + L("Freight", s.fromFreight) + L("Salvage", s.fromSalvage) + L("Security", s.fromSecurity) + "\n" + H("SHIPS") + string.Join("\n", s.ships.Select(o => g.assets.Ship(o.id).displayName + (o.id == s.activeShip ? "  (flying)" : ""))), 4, -6, 640, 600, 20); t.font = g.assets.mono;
            Para(b, H("EQUIPMENT IN STORE") + (s.stores.Count == 0 ? "None." : string.Join("\n", s.stores.GroupBy(m => m.module).Take(16).Select(q => $"{(q.Count() > 1 ? q.Count() + " x " : "")}{g.assets.Module(q.Key)?.displayName}"))) + "\n\n" + H("RECORD") + $"Trades  {s.trades}\nJumps  {s.jumps}\nRaiders destroyed  {s.kills}\nTimes shot down  {s.losses}\nContracts delivered  {s.contracts.Count(c => c.state == ContractState.Completed)}" + string.Concat(s.standing.Select(r => $"\n{g.assets.systems.FirstOrDefault(q => q.id == r.with)?.displayName}: {Standing.Name(r.value).ToLowerInvariant()} ({r.value:+0;-0;0})")) + (s.developer ? "\n<color=#FF5A3C>Developer options were used in this game.</color>" : ""), 700, -6, 640, 600, 20);
        }

        void TickJournal() { if (journal && GameClock.Now > journalNext) { journalNext = GameClock.Now + 5; if (confirm == "" && !Input.GetMouseButton(0)) journalFill?.Invoke(); } }

        void Combatants(System.Action<string> H, System.Action<string, System.Action, int, int> B, System.Action y1)
        {
            var f = DevFoes[devFoe % DevFoes.Length]; H("PUT SHIPS IN FRONT OF ME (IN SPACE)"); B("<", () => devFoe += DevFoes.Length - 1, 0, 2); B(">", () => devFoe++, 1, 2); foreach (int n in new[] { 1, 2, 4 }) { int k = n; B($"{k} {f.id.ToUpperInvariant()}", () => g.DevSpawn(f.id, f.side, k), n == 1 ? 0 : n == 2 ? 1 : 2, 3); } B(g.traffic.Raids ? "RAIDS ARE ON: SWITCH OFF" : "RAIDS ARE OFF: SWITCH ON", () => g.traffic.Raids = !g.traffic.Raids, 0, 1);
            H("SIGN A SECURITY CONTRACT"); int i = 0; foreach (var k in new[] { ContractKind.Bounty, ContractKind.Escort, ContractKind.Protection, ContractKind.Distress, ContractKind.Warship, ContractKind.Recovery, ContractKind.Intelligence, ContractKind.Retrieval, ContractKind.Sabotage }) { var x = k; B(k.ToString().ToUpperInvariant(), () => g.DevContract(x), i++ % 3, 3); } if (i % 3 != 0) y1();
            H("SYSTEMS OF THE PICKED LARGE SHIP"); B("SHOW ALL", g.DevReadAll, 0, 3); B("PICKED: HALF", () => g.DevSystems(null, 0.5f), 1, 3); B("PICKED: OUT", () => g.DevSystems(null), 2, 3); B("GUNS OUT", () => g.DevSystems(SystemKind.Turret), 0, 4); B("DRIVE", () => g.DevSystems(SystemKind.Engine), 1, 4); B("SENSORS", () => g.DevSystems(SystemKind.Sensor), 2, 4); B("SHIELD", () => g.DevSystems(SystemKind.Shield), 3, 4);
            H("MY SHIP"); B("REPAIR AND RECHARGE", g.DevHeal, 0, 1); H("DISCOVERIES OF THIS SYSTEM"); { int n = 0; foreach (var q in g.system.discoveries) { var d = q; B(d.displayName.ToUpperInvariant(), () => g.DevDiscover(d), n++ % 2, 2); } if (n % 2 != 0) y1(); B("TAKE ME TO THE PICKED WRECK", g.DevGo, 0, 1); } H("STANDING HERE"); B("-20", () => g.DevStanding(-20), 0, 2); B("+20", () => g.DevStanding(20), 1, 2);
        }

        // ------------------------------------------------------------------ developer options
        GameObject dev; int devModule, devFoe; static readonly (string id, Side side)[] DevFoes = { ("raider", Side.Pirate), ("brute", Side.Pirate), ("patrol", Side.Law), ("hauler", Side.Civil), ("digger", Side.Civil), ("harrow", Side.Pirate), ("harrow_refit", Side.Pirate), ("palisade", Side.Pirate) }; public bool DevOpen => dev;
        public void ShowDeveloper(bool on)
        {
            if (dev) { Destroy(dev); dev = null; } if (!on) return; dev = Root("Developer options"); var t = Ui.Place(Ui.Panel(dev.transform, "Panel", "DEVELOPER OPTIONS"), new Vector2(0, .5f), new Vector2(40, 0), new Vector2(450, g.Developer ? 850 : 300)).transform; Ui.Place(Ui.Box(t, Tone.Bad), new Vector2(0, 1), Vector2.zero, new Vector2(450, 4)); void Again() => ShowDeveloper(true); float y = -58;
            if (!g.Developer) { Para(t, "For testing only. These options give away money, ships and equipment, which is not how the game is meant to be played.\n\nThe saved game is marked for good once you switch them on.", 24, y, 402, 150, 18); Do(t, "SWITCH ON FOR THIS GAME", 24, -220, 402, () => { g.DevEnable(); Again(); }); return; }
            Para(t, "Not part of normal play. This saved game is marked.", 24, y, 402, 30, 16).color = Tone.Bad; y -= 34; void H(string s) { Title(t, s, 24, y, 400); y -= 26; } void B(string s, System.Action a, int col = 0, int cols = 1) { float w = (402 - 8 * (cols - 1)) / (float)cols; Do(t, s, 24 + col * (w + 8), y, w, () => { a(); if (dev) Again(); }, true, 38).GetComponentInChildren<Text>().fontSize = 17; if (col == cols - 1) y -= 44; }
            H("MONEY"); B("+5,000", () => g.DevCredits(5000), 0, 3); B("+50,000", () => g.DevCredits(50000), 1, 3); B("TO ZERO", () => g.DevCredits(-g.save.credits), 2, 3); H("SHIPS, FREE OF CHARGE"); foreach (var s in g.assets.ships) { var x = s; B((g.save.Ship(s.id) != null ? "OWNED: " : "GRANT ") + s.displayName.ToUpperInvariant(), () => g.DevShip(x.id)); }
            H("EQUIPMENT"); var m = g.assets.modules[devModule % g.assets.modules.Length]; B("<", () => devModule += g.assets.modules.Length - 1, 0, 2); B(">", () => devModule++, 1, 2); B("GRANT " + m.displayName.ToUpperInvariant(), () => g.DevModule(m)); B("FREE HARDWARE BENCH  [F2]", () => { ShowDeveloper(false); ShowBench(true); });
            H("CONTRACTS"); B("ADD THE GOODS THE TRACKED ONE NEEDS", g.DevGoods); B("LET ITS DEADLINE PASS", g.DevExpire); B("NEW BOARDS (+8 HOURS)", g.DevBoards); H("ROCKS AND WRECKS"); B("CHART ALL WRECKS", g.DevReveal, 0, 2); B("RENEW ALL", g.DevRestock, 1, 2);
            // A second panel for everything that shoots
            t = Ui.Place(Ui.Panel(dev.transform, "Panel 2", "CONFLICT"), new Vector2(0, .5f), new Vector2(500, 0), new Vector2(450, 850)).transform; Ui.Place(Ui.Box(t, Tone.Bad), new Vector2(0, 1), Vector2.zero, new Vector2(450, 4)); y = -58; Combatants(H, (n, a, col, cols) => B(n, a, col, cols), () => y -= 44);
        }
    }
}
