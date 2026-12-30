using UnityEngine;
using HumanityScattered.Data;

namespace HumanityScattered
{
    /// <summary>References to every imported asset the game needs. Created by the project setup tool.</summary>
    public sealed class GameAssets : ScriptableObject
    {
        [Header("Shaders")]
        public Shader voxelLit, voxelGlass, spaceBake, planet, atmosphere, redDwarf, corona, spaceSky, farPoints, asteroid, fx, decal, terrain, skyDome, fold, rings;
        [Header("Textures")]
        public Texture2D detail, detailNormal, glow, puff, decals;
        [Header("Fonts")]
        public Font heading, headingBold, body, mono;
        [Header("Data")]
        public StarSystemDefinition system; public ShipDefinition starterShip; // where and with what a new game begins
        public StarSystemDefinition[] systems; public ShipDefinition[] ships; public CommodityDefinition[] commodities; public EnvironmentProfile[] environments; public StarCatalogue catalogue;
        [Tooltip("Ships only others fly: they are never for sale")] public ShipDefinition[] npcShips = new ShipDefinition[0]; public ModuleDefinition[] modules; public ComponentDefinition[] components;
        [Header("Rendering: low, medium, high")]
        public UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset[] pipelines;
        [Header("Audio")]
        public HumanityScattered.Audio.SoundBank sounds; [Tooltip("Everything the companion says, see the top of the file")] public TextAsset dialogue; [Tooltip("Recorded lines, named by the id of the line. Not in the repository; without them there are only subtitles")] public AudioClip[] voiceLines = new AudioClip[0];

        public ShipDefinition Ship(string id) => System.Array.Find(ships, s => s.id == id);
        public ShipDefinition Npc(string id) => System.Array.Find(npcShips, s => s.id == id);
        public StarSystemDefinition FindSystem(string id) => System.Array.Find(systems, s => s.id == id);
        public CommodityDefinition Commodity(string id) => System.Array.Find(commodities, c => c.id == id);
        public ModuleDefinition Module(string id) => string.IsNullOrEmpty(id) ? null : System.Array.Find(modules, m => m.id == id);
        public ComponentDefinition Component(string id) => System.Array.Find(components, c => c.id == id);
        public SettlementDefinition Site(string id) { foreach (var s in Sites) if (s.id == id) return s; return null; }
        public StarSystemDefinition SystemOf(string siteId) => System.Array.Find(systems, s => s.Site(siteId));
        public System.Collections.Generic.IEnumerable<SettlementDefinition> Sites { get { foreach (var s in systems) foreach (var x in s.sites) yield return x; } }
    }
}
