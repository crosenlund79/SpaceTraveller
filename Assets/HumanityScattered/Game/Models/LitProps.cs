using System.Collections.Generic;
using HumanityScattered.Voxels;
using UnityEngine;

namespace HumanityScattered.Models
{
    /// <summary>
    /// Separate models inside a ship or concourse (furniture, doors, cargo, people), lit by the lamps of the room they stand
    /// in through that room's voxels. One host per interior; it owns the meshes and the shared materials.
    /// </summary>
    public sealed class LitProps : System.IDisposable
    {
        readonly VoxelModel host; readonly List<VoxelLight> lights; readonly Dictionary<string, VoxelModel> cache = new Dictionary<string, VoxelModel>(); readonly Dictionary<float, Material> mats = new Dictionary<float, Material>(); float lamp = 1;

        public LitProps(string hostId) { host = ModelLibrary.Model(hostId); lights = ModelLibrary.Get(hostId).make().lights; }

        /// <summary>Builds the model for a place in the host's space. The same model and place are built only once.</summary>
        public GameObject Spawn(string model, Vector3 pos, Quaternion rot, float scale, Transform parent, bool asChild = false)
        {
            string key = $"{model}@{pos}{rot.eulerAngles}{scale}"; var e = ModelLibrary.Get(model);
            if (!cache.TryGetValue(key, out var m))
            {
                var s = BuildSettings.Default(e.cell); s.chunk = 1024; s.litBy = host; s.aoRadius = 0.3f; s.toLitBy = Matrix4x4.TRS(pos, rot, Vector3.one * scale);
                m = new VoxelBuild(e.make(), s).LitWith(lights).Complete(); cache[key] = m;
            }
            var go = new GameObject(model); go.transform.SetParent(parent, false);
            if (!asChild) { go.transform.localPosition = pos; go.transform.localRotation = rot; go.transform.localScale = Vector3.one * scale; }
            // Interior parts cast no sun shadow (the hull does) and vanish once they are too small to see through a window.
            var parts = ModelLibrary.AddRenderers(go.transform, m, Material(e.cell), false); ModelLibrary.SetLods(go, new[] { parts }, e.cell, m.bounds, Mathf.Clamp(Mathf.Max(m.bounds.size.x, m.bounds.size.y, m.bounds.size.z) * scale / 22, 0.004f, 0.08f));
            return go;
        }

        Material Material(float cell)
        {
            if (!mats.TryGetValue(cell, out var m)) { m = new Material(ModelLibrary.LitMaterial(cell)) { name = "Interior " + cell }; m.SetFloat("_LampScale", lamp); mats[cell] = m; }
            return m;
        }

        /// <summary>Brightness of the baked lamps, 0..1.</summary>
        public float Lamp { set { lamp = value; foreach (var m in mats.Values) m.SetFloat("_LampScale", value); } }

        public void Dispose() { foreach (var m in cache.Values) m.Dispose(); cache.Clear(); foreach (var m in mats.Values) Object.Destroy(m); mats.Clear(); }
    }
}
