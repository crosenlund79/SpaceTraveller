using System;
using System.Linq;
using HumanityScattered.Data;
using HumanityScattered.Models;
using UnityEditor;
using UnityEngine;

namespace HumanityScattered.EditorTools
{
    /// <summary>
    /// Equipment of the anomaly class and the places where it lies. The logs only ever say what somebody saw. Nobody in them
    /// knows where the devices come from, and no text here may claim to.
    /// </summary>
    public static partial class ProjectSetup
    {
        /// <summary>Has to run before the ships, like all equipment.</summary>
        static void BuildAnomalies(GameAssets g) => g.modules = g.modules.Concat(new[]
        {
            Module("Anomaly Echo Keel", "anomaly_echo", "Echo keel", MountType.Defensive, MountSize.Small, ModuleRole.Armour, "anomaly_keel", 1400, -34, 0, 6, EquipmentTier.Anomaly, 60000, "It has no controls. It sits where the shield should be, and it does not agree with endings.", m => m.quirk = Quirk.Echo),
            Module("Anomaly Listener", "anomaly_listener", "Listener", MountType.Utility, MountSize.Small, ModuleRole.Scanner, "anomaly_listener", 310, -12, 1, 12, EquipmentTier.Anomaly, 45000, "It hears everything. It was never told that listening is something one does quietly.", m => { m.scanRange = 3600; m.scanSeconds = 0.9f; m.signalKm = 220; m.seams = 3; m.quirk = Quirk.Listener; }),
            Module("Anomaly Cold Lantern", "anomaly_lantern", "Cold lantern", MountType.Utility, MountSize.Small, ModuleRole.Damper, "anomaly_lantern", 340, -18, 0, 0, EquipmentTier.Anomaly, 52000, "Hold still and it puts you out like a lamp. It does not like to be carried about.", m => m.quirk = Quirk.Lantern),
        }).ToArray();

        static void BuildDiscoveries(GameAssets g)
        {
            var barnard = g.systems.First(s => s.id == "barnard"); var gliese = g.systems.First(s => s.id == "gliese687"); const float Large = 1.9f;
            SalvageItem Goods(string label, string id, int least, int most, float x, float y, float z, float work = 1) => new SalvageItem { label = label, commodity = g.commodities.First(c => c.id == id), least = least, most = most, position = new Vector3(x, y, z), chance = 1, work = work };
            SalvageItem Gear(string label, string id, float x, float y, float z, float work) => new SalvageItem { label = label, modules = new[] { Find(g, id) }, position = new Vector3(x, y, z), chance = 1, work = work };
            WreckPiece W(string model, float x, float y, float z, float ex, float ey, float ez, float scale = Large) => new WreckPiece { model = model, position = new Vector3(x, y, z), euler = new Vector3(ex, ey, ez), scale = scale };
            WreckPiece Port(ShipDefinition d) { var m = d.mounts.First(p => p.defaultModule && p.defaultModule.role == ModuleRole.Port); return new WreckPiece { model = "war_port", position = m.position, euler = m.euler, scale = 1 }; }
            SalvageSiteDefinition Site(string file, Action<SalvageSiteDefinition> fill) => Data<SalvageSiteDefinition>("Discoveries/" + file, s => { s.restockHours = 0; fill(s); });

            // Not among the ships of the traffic: this hull never flies.
            var station = Data<ShipDefinition>("Discoveries/Unlisted Station Hull", s => { s.id = "unlisted_station"; s.displayName = "Unlisted station"; s.hullModel = "facility_hull"; s.hullMass = 900000; s.interior = "facility"; s.mounts = new[] { Gate(g, "port", "Boarding port stbd", 6.4f, 0, 0) }; s.collision = new[] { Box(0, 0, 0, 12.6f, 6.8f, 16) }; });
            var hauler = g.npcShips.First(s => s.id == "hauler");

            // ---- Barnard's Star: a voice, what it points at, a dead ship, and the place she came from
            var drop = Site("Blind Drop", s =>
            {
                s.id = "blind_drop"; s.displayName = "Blind Drop"; s.kind = "HIDDEN CACHE"; s.discovery = DiscoveryKind.Cache; s.hidden = true; s.description = "A coolant tank with a false bottom, tied to a length of truss and painted the colour of nothing. Whoever filled it expected to be back within the month."; s.offsetKm = new Vector3(18, -9, 62); s.radius = 60; s.seed = 6102;
                s.pieces = new[] { W("wreck_tank", 0, 0, 0, 20, 35, 0), W("wreck_truss", -14, -6, 4, 10, 80, 0), W("wreck_panel", 16, 8, -12, 40, 20, 60, 1.4f) };
                s.items = new[] { Goods("Rations for one, for a year", "food", 3, 4, 9, 7, 8), Goods("Cells, still full", "energy_cells", 3, 5, -10, 8, -6), Goods("Medicine without labels", "pharma", 1, 2, -20, -2, 14, 1.2f), Gear("Wrapped in four blankets, one inside the other", "anomaly_listener", 2, -11, 2, 4) };
            });
            var murmur = Site("The Murmur", s =>
            {
                s.id = "murmur"; s.displayName = "The Murmur"; s.kind = "UNKNOWN SIGNAL"; s.discovery = DiscoveryKind.Transmission; s.leadsTo = drop; s.description = "A dish on a broken mast, far too small to be heard as far as it is. Nothing on it says who built it. It has no receiver, so it cannot know whether anybody ever answered."; s.offsetKm = new Vector3(-30, 6, 70); s.radius = 70; s.signal = 2.2f; s.seed = 6101;
                s.pieces = new[] { W("wreck_dish", 0, 0, 0, 25, 0, 15, 1.5f), W("wreck_truss", 3, -20, 2, 80, 20, 0, 1.4f), W("wreck_panel", -15, -14, 6, 20, 70, 10, 1.4f) }; s.items = new[] { Goods("A transmitter without a maker's plate", "electronics", 1, 2, 8, -12, -8, 1.6f), Goods("Its cells. They should have died long ago", "energy_cells", 1, 2, -8, -24, 8) };
                s.logTitle = "REPEATING, NO CALL SIGN"; s.log = "\"...left it where the lane used to be, in the tank, under the floor. I did not sell it. I want that written down.\n\nIt found eleven ships for me that nobody had reported missing. On the way home it found a twelfth. That one was us, from the outside, about an hour ahead.\n\nI switched it off. It thanked me.\"\n\nThe message is forty seconds long. Between the repeats there is a pause, and the pause gets shorter whenever a ship comes near.";
            });
            var unlisted = Site("Unlisted Station", s =>
            {
                s.id = "unlisted_station"; s.displayName = "Unlisted Station"; s.kind = "NOT ON ANY CHART"; s.discovery = DiscoveryKind.Facility; s.hidden = true; s.vessel = station; s.prize = Find(g, "anomaly_echo"); s.description = "A small station above Barnard b. It was closed in good order: the ports are sealed, the beds are made, one window is lit. No authority in this system admits to having paid for it."; s.body = barnard.planets.First(p => p.id == "barnard_b"); s.offsetKm = new Vector3(260, -60, -190); s.euler = new Vector3(0, 62, 0); s.radius = 95; s.seed = 6104;
                s.pieces = new[] { W("facility_hull", 0, 0, 0, 0, 0, 0, 1), Port(station), W("wreck_panel", -26, 6, -14, 0, 20, 12, 1.6f), W("wreck_dish", -20, 22, 20, 30, 200, 0, 1.1f) }; s.items = new[] { Goods("Instruments, packed for a move that never came", "electronics", 2, 4, -18, -12, 14, 1.3f), Goods("Spare radiation tiles", "shielding", 2, 4, -16, 10, -20) };
                s.logTitle = "SHIFT LOG, LAST PAGE THAT IS LEFT"; s.log = "Day 212. The device in the quiet room passed again. Ninety-nine percent. We asked what the other one is. The answer was that the question had been withdrawn.\n\nDay 213. Ran the drop test. Ruth says it fell and broke. The recording shows it on the table the whole time. We have both the pieces and the device.\n\nDay 214. We were told to leave the lights on.\n\nDay 214. We were told to leave the lights on.\n\n(Pages 215 to 380 have been removed. The cuts are very straight.)";
            });
            var patience = Site("The Patience", s =>
            {
                s.id = "patience"; s.displayName = "The Patience"; s.kind = "SILENT SHIP"; s.discovery = DiscoveryKind.Derelict; s.vessel = hauler; s.prize = Find(g, "damper_lx"); s.leadsTo = unlisted; s.description = "A lane freighter without a scratch on her. Both lifeboats are in their cradles and the galley table is laid for five. The insurers list her as delivered."; s.offsetKm = new Vector3(30, 14, -110); s.euler = new Vector3(9, 130, -22); s.radius = 95; s.signal = 2; s.seed = 6103;
                s.pieces = new[] { W("hauler_hull", 0, 0, 0, 0, 0, 0, 1), Port(hauler) }; s.items = new[] { Goods("Ingots, lashed by somebody careful", "metals", 3, 5, -9, 4, 6), Goods("Drinking water", "water", 2, 4, -9, -5, -6), Goods("The galley stores", "food", 2, 3, -2, 9, 12) };
                s.logTitle = "MASTER'S LOG, THE PATIENCE"; s.log = "Took on one crate at a station that is not in the almanac. The people were polite and did not ask our names. They knew them.\n\nThird day. The crate is lighter than on the first. Nobody has opened it.\n\nFourth day. The navigation computer offers a better course every hour. It is always the same one, and it is always back.\n\nFifth day. We voted. We are going to do as it says. It has been so patient with us.\n\n(The position of the station is written in the margin, in a different hand.)";
            });

            // ---- Gliese 687: something has answered
            var cellar = Site("Cold Cellar", s =>
            {
                s.id = "cold_cellar"; s.displayName = "Cold Cellar"; s.kind = "HIDDEN CACHE"; s.discovery = DiscoveryKind.Cache; s.hidden = true; s.description = "Half a hull in the shadow side of a dead panel, two degrees colder than the space around it. The stores are arranged by date. Some of the dates have not come yet."; s.body = gliese.planets.First(p => p.id == "gj687_c"); s.offsetKm = new Vector3(-300, -90, 700); s.radius = 75; s.seed = 6202;
                s.pieces = new[] { W("wreck_hull", 0, 0, 0, 0, 25, 0, 1.3f), W("wreck_panel", 18, 14, 4, 0, 40, 80), W("wreck_tank", -20, -8, -10, 0, 0, 25, 1.2f) }; s.items = new[] { Goods("Instrument mirrors", "platinoids", 2, 3, 12, -9, 14, 1.4f), Goods("Boards, vacuum packed", "electronics", 2, 4, -12, 9, 8), Goods("Sealed medicine", "pharma", 2, 3, -18, 4, -14), Gear("The coldest thing in the room", "anomaly_lantern", 3, 11, -10, 4) };
            });
            var answer = Site("The Answer", s =>
            {
                s.id = "answer"; s.displayName = "The Answer"; s.kind = "UNKNOWN SIGNAL"; s.discovery = DiscoveryKind.Transmission; s.leadsTo = cellar; s.request = gliese.Site("farlight"); s.description = "The same dish, on the same broken mast, thirteen light-years away from the first. It started to transmit about when the other one was heard."; s.body = gliese.planets.First(p => p.id == "gj687_c"); s.offsetKm = new Vector3(-620, 80, 300); s.radius = 70; s.signal = 14; s.seed = 6201;
                s.pieces = new[] { W("wreck_dish", 0, 0, 0, 25, 0, 15, 1.5f), W("wreck_truss", 3, -20, 2, 80, 20, 0, 1.4f), W("wreck_panel", -15, -14, 6, 20, 70, 10, 1.4f) }; s.items = new[] { Goods("A transmitter without a maker's plate", "electronics", 1, 2, 8, -12, -8, 1.6f), Goods("Contacts, polished by use", "platinoids", 1, 1, -8, -24, 8, 1.3f) };
                s.logTitle = "ADDRESSED TO THIS SHIP"; s.log = "\"Thank you for listening. We had not expected it to be you.\n\nA cellar is kept near here, and what is in it is yours. Move slowly when you carry it.\n\nWe would also like something fetched from a ship that no longer needs it. Leave it at Farlight. Nobody there will ask who it is for, and we ask you not to ask either. You will be paid from an account that has always existed.\"\n\nThere is a second voice under the first. It is reading out the names of ships. Yours has not come up yet.";
            });
            void Place(StarSystemDefinition y, params SalvageSiteDefinition[] all) { if (y.discoveries.SequenceEqual(all)) return; y.discoveries = all; EditorUtility.SetDirty(y); } Place(barnard, murmur, drop, patience, unlisted); Place(gliese, answer, cellar);
        }
    }
}
