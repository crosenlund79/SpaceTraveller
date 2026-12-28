using HumanityScattered.Data;
using HumanityScattered.Economy;
using HumanityScattered.Models;
using UnityEngine;

namespace HumanityScattered.Player
{
    /// <summary>
    /// Who may take the short way in a port. The first visit goes through hatch, tunnel and lock like a person; after that
    /// the pilot knows the place. Walking stays possible every time. Rules only, so they can be tested without a scene.
    /// </summary>
    public static class StationAccess
    {
        /// <summary>The order of the wheel, clockwise from the top. None: back to the ship.</summary>
        public static readonly ServiceKind[] Wheel = { ServiceKind.Commodities, ServiceKind.ShipBroker, ServiceKind.Engineer, ServiceKind.Mining, ServiceKind.None, ServiceKind.Freight, ServiceKind.Mercenary, ServiceKind.Administration };
        /// <summary>Metres behind the hall door at which somebody counts as being inside.</summary>
        public const float Inside = 0.35f, Arrival = 1.7f;

        public static bool Visited(SaveData s, string site) => s.visited.Contains(site);
        /// <summary>Remembers a port. True the first time.</summary>
        public static bool Visit(SaveData s, string site) { if (string.IsNullOrEmpty(site) || Visited(s, site)) return false; s.visited.Add(site); return true; }

        /// <summary>Is a place in the concourse the actual interior, not the tunnel or the lock before it?</summary>
        public static bool Within(Vector3 inHall) => inHall.z > ConcourseKit.DoorZ + Inside;
        /// <summary>Where somebody stands who has just come in, looking into the hall.</summary>
        public static Vector3 Entrance => new Vector3(0, 0, ConcourseKit.DoorZ + Arrival);

        /// <summary>Why the wheel stays shut, or null.</summary>
        public static string WheelBlock(bool docked, bool ashore, Vector3 inHall) => !docked ? "ONLY IN PORT" : !ashore || !Within(inHall) ? "STATION SERVICES ARE INSIDE. GO THROUGH THE HALL DOOR FIRST" : null;
        /// <summary>Why the pilot cannot go straight into the station, or null.</summary>
        public static string DirectBlock(SaveData s, bool docked, bool sealedOutside, string site) => !docked ? "ONLY IN PORT" : !sealedOutside ? "WAIT FOR THE GANGWAY" : !Visited(s, site) ? "FIRST TIME HERE. THE WAY IN IS THROUGH THE HATCH" : null;
        /// <summary>The way back exists for anybody who is ashore.</summary>
        public static bool Open(SettlementDefinition site, ServiceKind k) => k == ServiceKind.None || site && site.Offers(k);
    }
}
