using System;
using System.Collections.Generic;
using System.Linq;
using HumanityScattered.Data;
using HumanityScattered.Models;
using HumanityScattered.Voxels;
using UnityEngine;

namespace HumanityScattered.Ships
{
    /// <summary>One physical piece of an installed module.</summary>
    public sealed class ModulePartInstance { public ModulePart def; public Transform transform; public GameObject visual; public float angle; public ComponentDefinition component; }

    /// <summary>
    /// A module that sits on a mount. Knows its pieces, condition and state, so it can later be identified, damaged,
    /// disabled or salvaged individually. Nothing here refers to the player's ship.
    /// </summary>
    public sealed class InstalledModule
    {
        public ModuleDefinition def; public GameObject root; public readonly List<ModulePartInstance> parts = new List<ModulePartInstance>();
        public float condition = 1; public bool online = true;
        public ModulePartInstance Part(string id) => parts.Find(p => p.def.id == id);
        public ModulePartInstance Slot(string slot) => parts.Find(p => p.def.slot == slot);
        public float Mass => def.mass + parts.Sum(p => p.component ? p.component.mass : 0);
        public float Power => def.power + parts.Sum(p => p.component ? p.component.power : 0);
        public float Heat => def.heat + parts.Sum(p => p.component ? p.component.heat : 0);
    }

    public sealed class HardwareMount { public MountPoint point; public Transform transform; public InstalledModule module; }

    /// <summary>The mounts of one hull and what is attached to them. Works for any ship or station definition.</summary>
    public sealed class ShipHardware
    {
        public readonly List<HardwareMount> mounts = new List<HardwareMount>();
        public event Action Changed;
        readonly Func<string, Transform, bool, GameObject> spawn; // model id, parent, interior

        public ShipHardware(ShipDefinition def, Transform hull, Func<string, Transform, bool, GameObject> spawnModel)
        {
            spawn = spawnModel;
            foreach (var p in def.mounts)
            {
                var t = new GameObject("Mount " + p.id).transform;
                t.SetParent(hull, false); t.localPosition = p.position; t.localEulerAngles = p.euler;
                if (p.mirrored) t.localScale = new Vector3(-1, 1, 1);
                mounts.Add(new HardwareMount { point = p, transform = t });
            }
            foreach (var m in mounts) if (m.point.defaultModule) Install(m, m.point.defaultModule);
        }

        public HardwareMount Mount(string id) => mounts.Find(m => m.point.id == id);
        public IEnumerable<InstalledModule> Modules(ModuleRole role) => mounts.Where(m => m.module != null && m.module.online && m.module.def.role == role).Select(m => m.module);

        public static bool Compatible(in MountPoint mount, ModuleDefinition module, out string reason)
        {
            reason = module.type != mount.type ? $"{module.type} module does not fit a {mount.type} mount" : module.size > mount.size ? $"{module.size} module is too large for a {mount.size} mount" : null;
            return reason == null;
        }

        public bool Install(HardwareMount mount, ModuleDefinition def)
        {
            if (mount.module != null || !Compatible(mount.point, def, out _)) return false;
            var m = new InstalledModule { def = def, root = new GameObject(def.id) };
            m.root.transform.SetParent(mount.transform, false);
            bool interior = mount.point.type == MountType.InteriorReactor || mount.point.type == MountType.InteriorCargo;
            foreach (var p in def.parts)
            {
                var t = new GameObject(p.id).transform;
                var parent = string.IsNullOrEmpty(p.parent) ? null : m.Part(p.parent);
                if (parent == null && !string.IsNullOrEmpty(p.parent)) throw new InvalidOperationException($"{def.id}: part '{p.id}' has unknown parent '{p.parent}'");
                t.SetParent(parent != null ? parent.transform : m.root.transform, false);
                t.localPosition = p.position;
                var part = new ModulePartInstance { def = p, transform = t };
                m.parts.Add(part);
                if (!string.IsNullOrEmpty(p.model)) part.visual = spawn(p.model, t, interior);
                if (!string.IsNullOrEmpty(p.slot))
                {
                    var c = def.defaultComponents.FirstOrDefault(x => x && x.slot == p.slot);
                    if (c) SetComponent(part, c);
                }
            }
            mount.module = m;
            Changed?.Invoke();
            return true;
        }

        public InstalledModule Remove(HardwareMount mount)
        {
            var m = mount.module; if (m == null) return null;
            mount.module = null; Discard(m.root); Changed?.Invoke(); return m;
        }

        public bool SwapComponent(InstalledModule m, ComponentDefinition c)
        {
            var part = m.Slot(c.slot); if (part == null) return false;
            SetComponent(part, c); Changed?.Invoke(); return true;
        }

        static void Discard(GameObject g) { if (Application.isPlaying) UnityEngine.Object.Destroy(g); else UnityEngine.Object.DestroyImmediate(g); }

        void SetComponent(ModulePartInstance part, ComponentDefinition c)
        {
            if (part.visual) Discard(part.visual);
            part.component = c; part.visual = spawn(c.model, part.transform, false);
        }

        public float Mass(float hull) => hull + mounts.Sum(m => m.module?.Mass ?? 0);
        public float PowerSupply => mounts.Sum(m => Mathf.Max(0, m.module?.Power ?? 0)); public float PowerDemand => -mounts.Sum(m => Mathf.Min(0, m.module?.Power ?? 0));
        public float PowerBalance => PowerSupply - PowerDemand;
        /// <summary>1 while the reactor covers everything; below that, every consumer gets this share of what it asks for.</summary>
        public float PowerShare => HumanityScattered.Economy.FitSheet.Share(PowerSupply, PowerDemand);
        public int CargoUnits => mounts.Sum(m => m.module?.def.cargoUnits ?? 0);
        /// <summary>The best installed module of a kind.</summary>
        public ModuleDefinition Best(ModuleRole role, Func<ModuleDefinition, float> by) => Modules(role).Select(m => m.def).OrderByDescending(by).FirstOrDefault();

        /// <summary>Makes the hardware match a written fit: only what differs is exchanged.</summary>
        public void Match(IEnumerable<HumanityScattered.Economy.MountRecord> fit, GameAssets a)
        {
            foreach (var r in fit)
            {
                var m = Mount(r.mount); if (m == null) continue; if ((m.module?.def.id ?? "") != (r.module ?? "")) { Remove(m); var d = a.Module(r.module); if (d) Install(m, d); }
                if (m.module != null) foreach (var c in r.components ?? new string[0]) { var d = a.Component(c); if (d && m.module.Slot(d.slot) is ModulePartInstance p && p.component != d) SwapComponent(m.module, d); }
            }
        }
        public float Heat => mounts.Sum(m => m.module?.Heat ?? 0);

        public FlightPerformance Performance(ShipDefinition def, in FlightValues v, float cargo = 0)
        {
            int boosterMounts = mounts.Count(m => m.point.type == MountType.Booster);
            return FlightModel.Evaluate(v, Mass(def.hullMass) + cargo, Modules(ModuleRole.MainEngine).Count(), Modules(ModuleRole.MainEngine).Sum(m => m.def.thrust), Modules(ModuleRole.Booster).Sum(m => m.def.performance), boosterMounts,
                Modules(ModuleRole.MainEngine).Select(m => m.def.performance).DefaultIfEmpty(1).Average(), PowerShare);
        }
    }

    /// <summary>Drives the joints of a turret module and fires its weapon component.</summary>
    public sealed class TurretController
    {
        public readonly InstalledModule module; readonly ModulePartInstance yaw, pitch;
        public ComponentDefinition Weapon => module.Slot("weapon")?.component;
        public bool OnTarget { get; private set; }
        public Vector3 AimPoint { get; private set; }
        public float Motion { get; private set; }
        float cooldown, recoil; int muzzle; Vector3 rest;

        public TurretController(InstalledModule m) { module = m; yaw = m.parts.Find(p => p.def.joint == JointKind.Yaw); pitch = m.parts.Find(p => p.def.joint == JointKind.Pitch); }
        public Transform Barrel => pitch.transform;
        public float YawAngle => yaw.angle; public float PitchAngle => pitch.angle;

        public void Aim(Vector3 worldPoint, float dt)
        {
            float move = 0;
            Vector3 l = yaw.transform.parent.InverseTransformPoint(worldPoint) - yaw.transform.localPosition;
            float wantYaw = Mathf.Atan2(l.x, l.z) * Mathf.Rad2Deg;
            move += Turn(yaw, wantYaw, dt);
            yaw.transform.localRotation = Quaternion.Euler(0, yaw.angle, 0);
            Vector3 k = yaw.transform.InverseTransformPoint(worldPoint) - pitch.transform.localPosition;
            float wantPitch = Mathf.Atan2(k.y, new Vector2(k.x, k.z).magnitude) * Mathf.Rad2Deg;
            move += Turn(pitch, wantPitch, dt);
            pitch.transform.localRotation = Quaternion.Euler(-pitch.angle, 0, 0);
            Motion = dt > 0 ? Mathf.Clamp01(move / dt / 60) : 0;
            float dist = Vector3.Distance(worldPoint, pitch.transform.position);
            AimPoint = pitch.transform.position + pitch.transform.forward * dist;
            OnTarget = Vector3.Angle(pitch.transform.forward, worldPoint - pitch.transform.position) < 0.8f;
            recoil = Mathf.MoveTowards(recoil, 0, dt * 6);
            if (pitch.visual) pitch.visual.transform.localPosition = Vector3.back * recoil * 0.06f;
        }

        static float Turn(ModulePartInstance p, float want, float dt)
        {
            bool full = p.def.maxAngle - p.def.minAngle >= 360;
            if (!full) want = Mathf.Clamp(want, p.def.minAngle, p.def.maxAngle);
            float old = p.angle;
            p.angle = full ? Mathf.MoveTowardsAngle(p.angle, want, p.def.speed * dt) : Mathf.MoveTowards(p.angle, want, p.def.speed * dt);
            float moved = Mathf.Abs(Mathf.DeltaAngle(old, p.angle));
            if (full) p.angle = Mathf.Repeat(p.angle + 180, 360) - 180;
            return moved;
        }

        /// <summary>Returns true when a round leaves (projectile weapons) or the beam is live (beam weapons).</summary>
        public bool TryFire(bool trigger, float dt, out Vector3 from, out Vector3 dir)
        {
            from = dir = default; cooldown -= dt; var w = Weapon;
            if (!trigger || !w || !module.online || w.muzzles.Length == 0) return false;
            from = pitch.transform.TransformPoint(w.muzzles[muzzle % w.muzzles.Length]); dir = pitch.transform.forward;
            if (w.weapon == WeaponKind.Beam) return true;
            if (cooldown > 0) return false;
            cooldown = 1f / w.shotsPerSecond; muzzle++; recoil = 1; return true;
        }
    }
}
