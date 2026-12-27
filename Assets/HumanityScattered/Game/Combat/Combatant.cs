using System;
using System.Collections.Generic;
using HumanityScattered.Data;
using HumanityScattered.Ships;
using Unity.Mathematics;

namespace HumanityScattered.Combat
{
    /// <summary>On whose side a ship is. Civilians work, the law protects them, pirates live off them.</summary>
    public enum Side { Player, Civil, Law, Pirate }
    public enum Stance { Friendly, Neutral, Hostile }
    public enum HitResult { None, Shield, ShieldDown, Hull, Destroyed }

    /// <summary>One hit, as the weapon delivers it.</summary>
    public struct Blow
    {
        public float damage, shieldFactor, hullFactor;
        public static Blow From(ComponentDefinition w, float share = 1) => new Blow { damage = w.damage * share, shieldFactor = w.shieldFactor, hullFactor = w.hullFactor };
    }

    /// <summary>
    /// What a ship can take and spend: shield, hull integrity and the weapon capacitor. The limits come only from the hull
    /// and the modules fitted to it, for the player and for everybody else alike.
    /// </summary>
    public sealed class Combatant
    {
        /// <summary>Seconds the shield stays down after it broke, on top of the generator's own delay.</summary>
        public const float BrokenPause = 3;
        public float hull, hullMax = 1, shield, shieldMax, shieldRegen, shieldDelay = 5, energy = 100, energyMax = 100, energyRate = 20; float quiet; bool broken;
        public bool Dead => hull <= 0; public float HullShare => hullMax > 0 ? math.saturate(hull / hullMax) : 0; public float ShieldShare => shieldMax > 0 ? math.saturate(shield / shieldMax) : 0; public float EnergyShare => energyMax > 0 ? math.saturate(energy / energyMax) : 0;
        /// <summary>Hull and shield together, 0..1: how much fight is left.</summary>
        public float Strength => (hull + shield) / math.max(1, hullMax + shieldMax);

        /// <summary>Reads the limits from what is fitted. Damage already taken stays; fresh: starts whole.</summary>
        public void Fit(ShipDefinition d, IEnumerable<InstalledModule> modules, float powerShare, bool fresh = false)
        {
            float hullWas = HullShare, shieldWas = ShieldShare, capacity = 0, regen = 0, delay = 0, armour = 0, supply = 0; int generators = 0;
            foreach (var m in modules) { if (m == null) continue; armour += m.def.armour; if (!m.online) continue; supply += math.max(0, m.Power); if (m.def.shield <= 0) continue; capacity += m.def.shield * m.condition; regen += m.def.shieldRegen * m.condition; delay += m.def.shieldDelay; generators++; }
            hullMax = d.hullPoints + armour; shieldMax = capacity; shieldRegen = regen * powerShare; shieldDelay = generators > 0 ? delay / generators : 5; energyMax = 60 + supply * 0.35f; energyRate = (6 + supply * 0.11f) * powerShare;
            hull = fresh ? hullMax : hullMax * hullWas; shield = fresh ? shieldMax : shieldMax * shieldWas; energy = fresh ? energyMax : math.min(energy, energyMax);
        }

        public void Tick(float dt)
        {
            if (dt <= 0 || Dead) return; quiet += dt; energy = math.min(energyMax, energy + energyRate * dt); if (shieldMax <= 0) { shield = 0; return; }
            if (quiet < shieldDelay + (broken ? BrokenPause : 0)) return; broken = false; shield = math.min(shieldMax, shield + shieldRegen * dt);
        }

        /// <summary>Takes a hit. The shield goes first; what it cannot hold reaches the hull.</summary>
        public HitResult Take(in Blow b)
        {
            if (Dead || !(b.damage > 0)) return HitResult.None; quiet = 0; float left = b.damage; if (shield > 0)
            {
                float against = left * b.shieldFactor; if (against < shield) { shield -= against; return HitResult.Shield; } left = b.shieldFactor > 0 ? left - shield / b.shieldFactor : 0; shield = 0; broken = true; hull = math.max(0, hull - left * b.hullFactor); return Dead ? HitResult.Destroyed : HitResult.ShieldDown;
            }
            hull = math.max(0, hull - left * b.hullFactor); return Dead ? HitResult.Destroyed : HitResult.Hull;
        }

        /// <summary>Pays for a shot. False: the capacitor has not enough left.</summary>
        public bool Spend(float amount) { if (amount <= 0) return true; if (energy < amount) return false; energy -= amount; return true; }
        public void Restore() { hull = hullMax; shield = shieldMax; energy = energyMax; quiet = 99; broken = false; }

        /// <summary>Damage per second a weapon does to an average target, for abstract fights and for comparison.</summary>
        public static float Dps(ComponentDefinition w) => w == null || w.damage <= 0 ? 0 : w.damage * (w.weapon == WeaponKind.Beam ? 1 : w.shotsPerSecond) * (w.shieldFactor + w.hullFactor) / 2;
        /// <summary>Damage per second a weapon can keep up on a capacitor that refills at this rate.</summary>
        public static float Sustained(ComponentDefinition w, float energyRate) { float full = Dps(w); if (full <= 0 || w.energy <= 0) return full; float need = w.energy * (w.weapon == WeaponKind.Beam ? 1 : w.shotsPerSecond); return full * math.min(1, energyRate / need); }
    }

    /// <summary>Who shoots at whom.</summary>
    public static class Sides
    {
        public static bool Enemies(Side a, Side b) => a != b && (a == Side.Pirate || b == Side.Pirate);
        /// <summary>
        /// Shots at people who are not hostile. In a fight somebody friendly gets in the way: the first hit, with the rest of its
        /// burst, brings a warning. Whoever hits the same ship again after that means it.
        /// </summary>
        public sealed class Offences
        {
            public const float Burst = 2.5f; readonly System.Collections.Generic.Dictionary<int, float> warned = new System.Collections.Generic.Dictionary<int, float>();
            public enum Verdict { Warning, Same, Assault }
            public Verdict Hit(int ship, float now) { if (!warned.TryGetValue(ship, out float first)) { warned[ship] = now; return Verdict.Warning; } return now - first < Burst ? Verdict.Same : Verdict.Assault; }
            public void Clear() => warned.Clear();
        }

        /// <summary>How the player sees a ship. wanted: the player has attacked people who live here.</summary>
        public static Stance Toward(Side s, bool wanted, bool companion = false) => s == Side.Pirate ? Stance.Hostile : s == Side.Law ? wanted ? Stance.Hostile : Stance.Friendly : companion ? Stance.Friendly : Stance.Neutral;
    }

    /// <summary>Where to shoot so that a round and a moving target arrive together.</summary>
    public static class Lead
    {
        /// <summary>Offset, speed: the target as seen from the gun, with the gun's own movement taken out. Returns seconds, or -1 when out of reach.</summary>
        public static float Time(float3 offset, float3 velocity, float roundSpeed)
        {
            float a = math.dot(velocity, velocity) - roundSpeed * roundSpeed, b = 2 * math.dot(offset, velocity), c = math.dot(offset, offset); if (math.abs(a) < 1e-3f) return math.abs(b) < 1e-3f ? -1 : math.max(-1, -c / b);
            float q = b * b - 4 * a * c; if (q < 0) return -1; q = math.sqrt(q); float t0 = (-b - q) / (2 * a), t1 = (-b + q) / (2 * a), t = math.min(t0, t1); if (t < 0) t = math.max(t0, t1); return t < 0 ? -1 : t;
        }
        public static float3 Point(float3 from, float3 fromVelocity, float3 target, float3 targetVelocity, float roundSpeed) { float3 v = targetVelocity - fromVelocity; float t = Time(target - from, v, roundSpeed); return t < 0 ? target : target + v * math.min(t, 6); }
    }
}
