using System;
using System.Collections.Generic;
using System.Linq;
using HumanityScattered.Data;
using Unity.Mathematics;

namespace HumanityScattered.Economy
{
    /// <summary>
    /// What the player has found out there. A discovery is a salvage site that nobody sells a chart for: it is heard, read,
    /// or named by another one, it stays where it is for good, and what was taken from it stays taken.
    /// </summary>
    public static class Discoveries
    {
        /// <summary>Boarding records of permanent places begin with this, so they are never tidied away like those of wrecks.</summary>
        public const string Place = "place:"; const string Log = ".log";
        public static string Key(SalvageSiteDefinition d) => Place + d.id;

        public static bool Known(SaveData s, SalvageSiteDefinition d) => s.found.Contains(d.id);
        public static bool Read(SaveData s, SalvageSiteDefinition d) => s.found.Contains(d.id + Log);
        static bool Add(SaveData s, string what) { if (s.found.Contains(what)) return false; s.found.Add(what); return true; }
        /// <summary>The player has been there. True the first time.</summary>
        public static bool Reach(SaveData s, SalvageSiteDefinition d) => d.discovery != DiscoveryKind.None && Add(s, d.id);
        /// <summary>The log of a place is copied into the journal. True the first time; from then on the place it names is on the chart.</summary>
        public static bool Copy(SaveData s, SalvageSiteDefinition d)
        {
            if (string.IsNullOrEmpty(d.log)) return false; Reach(s, d); bool first = Add(s, d.id + Log); if (d.leadsTo) Salvage.Discover(s, d.leadsTo); return first;
        }

        /// <summary>Metres from which a scanner notices a site by itself. Hidden ones make no sound at all.</summary>
        public static double Heard(SalvageSiteDefinition d, ModuleDefinition scanner) => d.hidden || !scanner ? 0 : scanner.signalKm * 1000.0 * d.signal;
        /// <summary>A transmission wants to be heard, so it needs no survey. A listener hears everything that way.</summary>
        public static bool Unasked(SalvageSiteDefinition d, ModuleDefinition scanner) => !d.hidden && (d.discovery == DiscoveryKind.Transmission || scanner && scanner.quirk == Quirk.Listener);

        // ---- the request that comes without a sender ----
        public static string RequestId(SalvageSiteDefinition d, SettlementDefinition port) => $"S-{port.id}-unsigned-{d.id}";
        /// <summary>What a transmission asks for, once: ordinary recovery work, except that nobody has signed it. Null when there is nothing (left) to accept.</summary>
        public static Contract Request(SaveData s, GameAssets a, SalvageSiteDefinition d)
        {
            if (!d.request || !Read(s, d) || Contracts.Find(s, RequestId(d, d.request)) != null) return null; var c = Contracts.Unsigned(a, d.request, RequestId(d, d.request)); return c;
        }
        public static ContractResult Accept(SaveData s, GameAssets a, SalvageSiteDefinition d)
        {
            var c = Request(s, a, d); if (c == null) return ContractResult.Gone; if (Contracts.Open(s).Count() >= Contracts.MostOpen) return ContractResult.TooMany; c.state = ContractState.Accepted; c.accepted = s.clock; s.contracts.Add(c); if (Contracts.Tracked(s) == null) s.tracked = c.id; return ContractResult.Ok;
        }

        /// <summary>All places of a game, in the order they were found.</summary>
        public static List<(SalvageSiteDefinition site, StarSystemDefinition system)> List(SaveData s, GameAssets a) => s.found.SelectMany(id => a.systems.SelectMany(y => y.discoveries.Where(d => d.id == id).Select(d => (d, y)))).ToList();
        public static int Total(GameAssets a) => a.systems.Sum(y => y.discoveries.Length);
        public static string Name(DiscoveryKind k) => k switch { DiscoveryKind.Transmission => "UNIDENTIFIED TRANSMISSION", DiscoveryKind.Cache => "HIDDEN CACHE", DiscoveryKind.Facility => "ABANDONED FACILITY", DiscoveryKind.Derelict => "DERELICT VESSEL", _ => "" };

        // ---- the classification ----
        public static readonly string[] Certificate = { "ANOMALY CLASS", "Suspected AI technology", "Safety certification: 99% safe" };
        /// <summary>What a device of this class does, in the words of somebody who has only watched it.</summary>
        public static string Explain(Quirk q) => q switch
        {
            Quirk.Echo => $"Refuses to be destroyed: puts the ship back where she was {Combat.Echo.Back:0} seconds ago\nThen rests {Combat.Echo.Rest:0} hours. Empties the capacitor. No shield",
            Quirk.Listener => "Hears every signal and scans the rock ahead by itself\nAnswers what it hears, also in silent running",
            Quirk.Lantern => "Drive below 10%: hides nine tenths of the ship, but not her lights\nUnder way: 35% louder than without it",
            _ => ""
        };
    }
}
