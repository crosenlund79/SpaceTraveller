using System.Linq;
using HumanityScattered.Combat;
using HumanityScattered.Data;
using HumanityScattered.Economy;
using HumanityScattered.Ships;
using HumanityScattered.Space;
using Unity.Mathematics;
using UnityEngine;

namespace HumanityScattered
{
    /// <summary>Places nobody has charted, and equipment nobody can explain. The rules are in <see cref="Discoveries"/> and <see cref="Echo"/>.</summary>
    public sealed partial class Game
    {
        /// <summary>Metres at which a place counts as found.</summary>
        public const double Sight = 4000; public readonly Echo echo = new Echo(); float nextFind; /* seconds the listener goes on answering */ public float Answering { get; private set; } bool answered; public int Echoes { get; private set; }

        public InstalledModule Fitted(Quirk q) => ship.hardware?.mounts.Select(m => m.module).FirstOrDefault(m => m != null && m.online && m.def.quirk == q);
        public bool HasAnomaly => ship.hardware != null && ship.hardware.mounts.Any(m => m.module != null && m.module.def.tier == EquipmentTier.Anomaly);

        void TickDiscoveries(float dt)
        {
            if (Answering > 0) { Answering -= dt; if (!answered && Answering < AnswerFor - 6) { answered = true; Speak("listener_answer"); } } if (Docked || fold.Busy || Down || boarding.Busy) echo.Forget(); else if (fighter.Alive && ship.cruise != CruiseState.Active) echo.Remember(Time.time, ship.WorldPosition, ship.transform.rotation, fighter.Body.HullShare); else echo.Forget();
            if (Time.time < nextFind || Docked || fold.Busy) return; nextFind = Time.time + 0.5f; var ear = tools.Scanner; double3 at = ship.WorldPosition; foreach (var w in world.wrecks)
            {
                double d = math.distance(w.position, at); if (!w.Known) { if (Discoveries.Unasked(w.def, ear) && d < Discoveries.Heard(w.def, ear)) Notice(w, ear); continue; }
                if (w.def.discovery == DiscoveryKind.None || d > Sight || !Discoveries.Reach(save, w.def)) continue; audioDirector.Play("fold.strange"); hud.Message($"{Discoveries.Name(w.def.discovery)}: {w.def.displayName.ToUpperInvariant()}. IT IS IN YOUR JOURNAL [TAB]", 7); Speak(w.def.discovery switch { DiscoveryKind.Transmission => "transmission_near", DiscoveryKind.Cache => "cache_found", DiscoveryKind.Facility => "facility_near", _ => "derelict_seen" }); Save();
            }
        }

        const float AnswerFor = 30;
        void Notice(Wreck w, ModuleDefinition ear)
        {
            Reveal(w); if (Tracked == null && target == null) SetTarget(w.target); /* nobody asked, so it does not take the pilot's target away */ bool itself = ear.quirk == Quirk.Listener; string text = $"{(w.def.discovery == DiscoveryKind.None ? "METAL" : "A SIGNAL")}, {UI.Format.Distance(DistanceTo(w.target)).ToUpperInvariant()}. IT IS ON THE CHART AS {w.def.displayName.ToUpperInvariant()}"; Companion(itself ? "listener_heard" : "transmission_heard", text, 8); audioDirector.Play("ui.comm"); if (itself) { Answering = AnswerFor; answered = false; } Save();
        }

        /// <summary>A log goes into the journal, and what it names onto the chart.</summary>
        public void CopyLog(SalvageSiteDefinition d, string line)
        {
            bool first = Discoveries.Copy(save, d); Wreck lead = d.leadsTo ? world.wrecks.Find(w => w.def == d.leadsTo) : null; bool news = lead && !lead.Known; if (news) { Reveal(lead); if (Tracked == null) SetTarget(lead.target); }
            Companion(line, (first ? "COPIED INTO YOUR JOURNAL [TAB]" : "ALREADY IN YOUR JOURNAL") + (news ? $". IT NAMES A PLACE {UI.Format.Distance(DistanceTo(lead.target)).ToUpperInvariant()} FROM HERE" : ""), 9); Save();
        }
        public ContractResult AcceptRequest(SalvageSiteDefinition d) { var r = Discoveries.Accept(save, assets, d); if (r == ContractResult.Ok) { stepKey = ""; nextWork = 0; Save(); Speak("contract_new"); } return r; }

        /// <summary>Equipment of the last class has come aboard.</summary>
        public void AnomalyAboard(ModuleDefinition m) { if (m.tier != EquipmentTier.Anomaly) return; hud.Certify(m); audioDirector.Play("fold.strange"); Speak("anomaly_aboard"); }

        /// <summary>The ship was destroyed, and the keel disagrees. False when it cannot.</summary>
        bool EchoBack()
        {
            if (Fitted(Quirk.Echo) == null || !Echo.Ready(save.clock, save.echoUsed) || !echo.Recall(out var m)) return false; Echoes++; Debug.Log($"[HS] Echo: back {Time.time - m.t:0.0} s, {math.distance(m.at, ship.WorldPosition):0} m, hull {m.hull:0.00}");
            fx.Explosion(ship.transform.position, ship.state.velocity, 5); var body = fighter.Body; body.hull = body.hullMax * m.hull; body.shield = 0; body.energy = 0; save.echoUsed = System.Math.Max(save.clock, 1e-4); ship.Teleport(m.at, m.turn); echo.Forget(); rig.SnapChase(); rig.Shake(1.2f); hud.Blink(); audioDirector.Play("fold.exit"); hud.Message($"THE ECHO KEEL NEEDS {Echo.Rest:0} HOURS BEFORE IT CAN DO THAT AGAIN", 7); Speak("echo_back"); Save(); return true;
        }

        public void DevDiscover(SalvageSiteDefinition d) { if (!Cheat(d.displayName.ToUpperInvariant() + " ON THE CHART")) return; var w = world.wrecks.Find(x => x.def == d); if (!w) return; if (!w.Known) Reveal(w); SetTarget(w.target); }
        public void DevGo() { if (Docked || target?.wreck == null || boarding.Busy || !Cheat("BESIDE " + target.name.ToUpperInvariant())) return; var w = target.wreck; Vector3 off = new Vector3(0.5f, 0.2f, -1).normalized * (w.def.radius + 700); ship.Teleport(w.position + (double3)(float3)off, Quaternion.LookRotation(-off)); rig.SnapChase(); }
    }
}
