using System.Collections;
using HumanityScattered.Data;
using HumanityScattered.Player;
using HumanityScattered.Space;
using HumanityScattered.UI;
using UnityEngine;

namespace HumanityScattered
{
    /// <summary>The short ways in a port: straight into the hall and back once the pilot knows it, and the wheel of services inside.</summary>
    public sealed partial class Game
    {
        /// <summary>Why there is no short way into the station now, or null.</summary>
        public string DirectBlock => StationAccess.DirectBlock(save, Docked, SealedOutside, station ? station.site.id : "");
        /// <summary>Is the pilot standing in the hall itself, behind the inner door?</summary>
        public bool InStation => Ashore && StationAccess.Within(walker.InHall);

        /// <summary>One key: in the hall the wheel, anywhere else in port the short way in.</summary>
        void StationKey()
        {
            if (!Docked || switching || rig.Transitioning) return; if (InStation) { menus.ShowWheel(true); return; }
            var why = DirectBlock; if (why != null) { hud.Message(why, 5); audioDirector.Play("ui.deny"); return; } StartCoroutine(EnterStation());
        }

        /// <summary>Called while somebody is on foot. The first time through the inner door is remembered.</summary>
        void TickVisit()
        {
            if (!InStation || !StationAccess.Visit(save, station.site.id)) return; hud.Message($"{station.site.shortName}: YOU KNOW THE WAY NOW. [Q] OPENS THE STATION SERVICES", 7); audioDirector.Play("ui.ok"); Save();
        }

        IEnumerator Dark() { hud.FadeTo(1); while (hud.FadeLevel < 0.99f) yield return null; }

        /// <summary>Through hatch, tunnel and lock without walking it again.</summary>
        IEnumerator EnterStation()
        {
            busy = true; audioDirector.Play("door.hatch.open", 0.7f); yield return Dark(); if (seated) { seated = false; stick = Vector2.zero; } rig.mode = ViewMode.Walking; ship.throttle = 0;
            ship.hatchOpen = ship.hatchTarget = 1; walker.position = Concourse.ToShip(StationAccess.Entrance, ship.def); walker.yaw = -90; walker.pitch = 2; walker.velocity = Vector3.zero; yield return null; yield return null; hud.FadeTo(0); busy = false; TickVisit();
        }

        /// <summary>Back aboard, beside the seat, with the hatch shut behind.</summary>
        IEnumerator LeaveStation()
        {
            busy = true; menus.ShowWheel(false); menus.CloseService(); yield return Dark(); walker.position = ship.def.standUpPosition; walker.yaw = 0; walker.pitch = 4; walker.velocity = Vector3.zero; ship.hatchTarget = ship.hatchOpen = 0; audioDirector.Play("door.hatch.close", 0.7f); yield return null; yield return null; hud.FadeTo(0); busy = false;
        }

        /// <summary>A field of the wheel has been chosen.</summary>
        public void PickService(int field)
        {
            if (!menus.WheelOpen || field < 0 || field >= StationAccess.Wheel.Length) return; var kind = StationAccess.Wheel[field]; if (!InStation) { menus.ShowWheel(false); return; }
            if (kind == ServiceKind.None) { StartCoroutine(LeaveStation()); return; } var desk = station.hall.desks.Find(d => d.bay.service == kind); if (desk == null) { audioDirector.Play("ui.deny"); return; }
            menus.ShowWheel(false); audioDirector.Play("ui.comm", 0.7f); menus.OpenService(desk);
        }
    }
}
