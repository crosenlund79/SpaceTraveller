using System.Collections.Generic;
using HumanityScattered.Data;
using HumanityScattered.Economy;
using HumanityScattered.Fx;
using HumanityScattered.Models;
using Unity.Mathematics;
using UnityEngine;

namespace HumanityScattered.Space
{
    /// <summary>One recoverable thing floating at a wreck.</summary>
    public sealed class Loot { public SalvageFind find; public Transform root, glow; public Material glowMat; public Vector3 home, axis; /* 0..1: how far it has been cut free */ public float freed; /* on its way to the ship */ public bool loose; public float speed; }

    /// <summary>
    /// A wreck or debris field in space, built from a <see cref="SalvageSiteDefinition"/>. It only exists as objects while
    /// the ship is near; what has been taken is in the saved game.
    /// </summary>
    public sealed class Wreck : MonoBehaviour
    {
        const float ShowAt = 14000, HideAt = 17000;
        public SalvageSiteDefinition def; public double3 position; public NavTarget target; public readonly List<Loot> loot = new List<Loot>(); public bool Shown => body; SaveData save; GameAssets assets; GameObject body; int cycle = -1;
        public bool Known => target != null; public int LeftCount => Salvage.Left(save, def).Count; public bool Scanned => save.Wreck(def.id)?.scanned ?? false;

        public void Init(SalvageSiteDefinition d, double3 at, SaveData s, GameAssets a) { def = d; position = at; save = s; assets = a; }

        public void Tick(double3 ship, Camera cam, float dt)
        {
            double d = math.distance(ship, position); if (!body && d < ShowAt) Build(); else if (body && d > HideAt) Clear(); if (!body) return;
            transform.SetPositionAndRotation(WorldSpace.ToLocal(position), Quaternion.Euler(def.euler)); if ((save.Wreck(def.id)?.cycle ?? 0) != cycle) { DropLoot(); SpawnLoot(); }
            bool scanned = Scanned; foreach (var l in loot)
            {
                if (!l.root) continue; l.root.Rotate(l.axis, dt * (l.loose ? 40 : 7), UnityEngine.Space.Self); if (!l.loose) l.root.position = transform.TransformPoint(l.home);
                float far = Vector3.Distance(l.root.position, cam.transform.position), blink = 0.55f + 0.45f * Mathf.Sin(Time.time * 3 + l.find.index); ShipEffects.Face(l.glow, cam); l.glow.localScale = Vector3.one * (scanned ? 1.3f + far * 0.011f : 0.8f + far * 0.004f) * (0.7f + 0.3f * blink) / Mathf.Max(0.01f, l.root.lossyScale.x);
                var c = l.find.module ? new Color(0.5f, 1.5f, 2.2f) : new Color(2.0f, 1.0f, 0.35f); c.a = (scanned ? 0.75f : 0.25f) * blink; l.glowMat.SetColor("_Color", c);
            }
        }

        void Build()
        {
            body = new GameObject("Wreckage"); body.transform.SetParent(transform, false);
            foreach (var p in def.pieces)
            {
                var g = ModelLibrary.Spawn(p.model, body.transform); g.transform.localPosition = p.position; g.transform.localEulerAngles = p.euler; g.transform.localScale = Vector3.one * (p.scale <= 0 ? 1 : p.scale);
                int lod = ModelLibrary.CollisionLod(p.model); if (lod >= 0) foreach (var mesh in ModelLibrary.Model(p.model, lod).chunks) g.AddComponent<MeshCollider>().sharedMesh = mesh;
            }
            transform.SetPositionAndRotation(WorldSpace.ToLocal(position), Quaternion.Euler(def.euler)); SpawnLoot(); Physics.SyncTransforms();
        }

        void SpawnLoot()
        {
            cycle = save.Wreck(def.id)?.cycle ?? 0; foreach (var f in Salvage.Left(save, def))
            {
                var root = new GameObject("Loot " + f.Name).transform; root.SetParent(transform, false); root.localPosition = f.position; if (f.module) Show(f.module, root); else { var m = ModelLibrary.Spawn(f.commodity.model, root); m.transform.localPosition = -ModelLibrary.Model(f.commodity.model).bounds.center; }
                var mat = new Material(assets.fx); mat.SetTexture("_Tex", assets.glow); var glow = ShipEffects.Render("Glow", root, SolarSystemView.QuadMesh(), mat); var r = new System.Random(def.seed + f.index); loot.Add(new Loot { find = f, root = root, glow = glow, glowMat = mat, home = f.position, axis = new Vector3((float)r.NextDouble() - .5f, 1, (float)r.NextDouble() - .5f).normalized });
            }
        }

        /// <summary>The module itself, as it would look on a mount.</summary>
        internal static void Show(ModuleDefinition d, Transform root)
        {
            var made = new Dictionary<string, Transform>(); foreach (var p in d.parts)
            {
                var t = new GameObject(p.id).transform; t.SetParent(!string.IsNullOrEmpty(p.parent) && made.TryGetValue(p.parent, out var up) ? up : root, false); t.localPosition = p.position; made[p.id] = t; string model = p.model; if (string.IsNullOrEmpty(model) && !string.IsNullOrEmpty(p.slot)) foreach (var c in d.defaultComponents) if (c.slot == p.slot) model = c.model;
                if (!string.IsNullOrEmpty(model)) ModelLibrary.Spawn(model, t);
            }
        }

        public void Remove(Loot l) { if (l.root) Destroy(l.root.gameObject); Destroy(l.glowMat); loot.Remove(l); }
        void DropLoot() { foreach (var l in loot) { if (l.root) Destroy(l.root.gameObject); Destroy(l.glowMat); } loot.Clear(); }
        void Clear() { DropLoot(); Destroy(body); body = null; cycle = -1; }
        void OnDestroy() => DropLoot();
    }
}
