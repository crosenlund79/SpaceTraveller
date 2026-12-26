using HumanityScattered.Combat;
using HumanityScattered.Data;
using UnityEngine;

namespace HumanityScattered.Audio
{
    /// <summary>
    /// What a fight sounds like from inside a hull. Own guns and hits shake the ship and are loud; other people's come
    /// through the sensors, further away and duller.
    /// </summary>
    public sealed class CombatAudio
    {
        readonly AudioDirector audio; public CombatAudio(AudioDirector a) { audio = a; }

        /// <summary>A round leaves a barrel. Own guns are placed by the ship itself.</summary>
        public void Fired(ComponentDefinition w, Vector3 at, bool own) { string id = string.IsNullOrEmpty(w.sound) ? "turret.cannon" : w.sound; if (!own) audio.PlayAt(id, null, at, 0.4f, 0.92f); }

        public void Struck(HitResult r, Vector3 at, bool own)
        {
            float v = own ? 1 : 0.45f; switch (r)
            {
                case HitResult.Shield: audio.PlayAt("shield.hit", null, at, v); break; case HitResult.ShieldDown: audio.PlayAt("shield.down", null, at, own ? 1 : 0.6f); break; case HitResult.Hull: audio.PlayAt("hull.hit", null, at, v); break;
            }
        }
        /// <summary>One system of a large ship fails. Vents blow off, everything else tears.</summary>
        public void SystemLost(HullSystem s, Vector3 at) => audio.PlayAt(s.kind == SystemKind.Vent ? "vent.blowout" : "system.destroyed", null, at, 1);
        /// <summary>A large hull complains when it is hurt.</summary>
        public void Groan(Vector3 at) => audio.PlayAt("warship.groan", null, at, 1);
        /// <summary>A big reactor takes its time.</summary>
        public void Exploded(Vector3 at, float radius) => audio.PlayAt(radius > 14 ? "explosion.large" : "explosion.small", null, at, 1);
    }
}
