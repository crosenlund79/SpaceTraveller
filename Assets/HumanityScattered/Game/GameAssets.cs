using UnityEngine;
using HumanityScattered.Data;

namespace HumanityScattered
{
    /// <summary>References to every imported asset the game needs. Created by the project setup tool.</summary>
    public sealed class GameAssets : ScriptableObject
    {
        [Header("Shaders")]
        public Shader voxelLit, voxelGlass, spaceBake, planet, atmosphere, redDwarf, corona, spaceSky, farPoints, asteroid, fx, decal;
        [Header("Textures")]
        public Texture2D detail, detailNormal, glow, puff, decals;
        [Header("Fonts")]
        public Font heading, headingBold, body, mono;
        [Header("Data")]
        public StarSystemDefinition system; public ShipDefinition starterShip;
        public ModuleDefinition[] modules; public ComponentDefinition[] components;
        [Header("Rendering: low, medium, high")]
        public UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset[] pipelines;
        [Header("Audio")]
        public AudioClip[] clips;
    }
}
