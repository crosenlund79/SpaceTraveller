using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace HumanityScattered.EditorTools
{
    /// <summary>Creates or refreshes the generated project assets. Safe to run repeatedly.</summary>
    public static partial class ProjectSetup
    {
        public const string Root = "Assets/HumanityScattered/";

        public static void RunBatch()
        {
            int code = 0;
            try { Run(); } catch (Exception e) { Debug.LogError("[HS] Setup failed: " + e); code = 1; }
            EditorApplication.Exit(code);
        }

        /// <summary>Like RunBatch, but overwrites every data asset with the values in code.</summary>
        public static void RebuildBatch()
        {
            int code = 0;
            try { Rebuild(); } catch (Exception e) { Debug.LogError("[HS] Rebuild failed: " + e); code = 1; }
            EditorApplication.Exit(code);
        }

        [MenuItem("Humanity Scattered/Refresh generated assets")]
        public static void Run()
        {
            ImportSettings();
            var assets = LoadOrCreate<GameAssets>(Root + "Data/GameAssets.asset");
            assets.voxelLit = Load<Shader>("Shaders/VoxelLit.shader");
            assets.voxelGlass = Load<Shader>("Shaders/VoxelGlass.shader");
            assets.detail = Load<Texture2D>("Textures/Detail.png");
            assets.detailNormal = Load<Texture2D>("Textures/DetailNormal.png");
            assets.glow = Load<Texture2D>("Textures/Glow.png");
            assets.puff = Load<Texture2D>("Textures/Puff.png");
            assets.decals = Load<Texture2D>("Textures/Decals.png");
            assets.spaceBake = Load<Shader>("Shaders/SpaceBake.shader"); assets.planet = Load<Shader>("Shaders/Planet.shader"); assets.atmosphere = Load<Shader>("Shaders/Atmosphere.shader");
            assets.redDwarf = Load<Shader>("Shaders/RedDwarf.shader"); assets.corona = Load<Shader>("Shaders/Corona.shader"); assets.spaceSky = Load<Shader>("Shaders/SpaceSky.shader");
            assets.farPoints = Load<Shader>("Shaders/FarPoints.shader"); assets.asteroid = Load<Shader>("Shaders/Asteroid.shader"); assets.fx = Load<Shader>("Shaders/Fx.shader"); assets.decal = Load<Shader>("Shaders/Decal.shader");
            assets.terrain = Load<Shader>("Shaders/Terrain.shader"); assets.skyDome = Load<Shader>("Shaders/SkyDome.shader"); assets.fold = Load<Shader>("Shaders/Fold.shader");
            assets.heading = Load<Font>("Fonts/Rajdhani-SemiBold.ttf"); assets.headingBold = Load<Font>("Fonts/Rajdhani-Bold.ttf"); assets.body = Load<Font>("Fonts/Rajdhani-Medium.ttf"); assets.mono = Load<Font>("Fonts/ShareTechMono-Regular.ttf");
            AudioImport();
            assets.clips = AssetDatabase.FindAssets("t:AudioClip", new[] { Root + "Audio" }).Select(g => AssetDatabase.LoadAssetAtPath<AudioClip>(AssetDatabase.GUIDToAssetPath(g))).OrderBy(c => c.name, StringComparer.Ordinal).ToArray();
            BuildData(assets); BuildPipelines(assets); PlayerDefaults();
            EditorUtility.SetDirty(assets);
            AssetDatabase.SaveAssets();
            BuildScene(assets);
            AssetDatabase.SaveAssets();
        }

        static void ImportSettings()
        {
            foreach (var name in new[] { "Detail", "DetailNormal", "Glow", "Puff", "Decals" })
            {
                var ti = (TextureImporter)AssetImporter.GetAtPath(Root + "Textures/" + name + ".png");
                if (ti == null) continue;
                bool data = name.StartsWith("Detail");
                bool clamp = !data;
                if (ti.sRGBTexture == data || ti.anisoLevel != 4)
                {
                    ti.sRGBTexture = !data; ti.anisoLevel = 4; ti.mipmapEnabled = true; ti.alphaIsTransparency = !data;
                    ti.wrapMode = clamp ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
                    ti.textureCompression = TextureImporterCompression.CompressedHQ;
                    ti.SaveAndReimport();
                }
            }
        }

        public static T Load<T>(string rel) where T : UnityEngine.Object
        {
            var a = AssetDatabase.LoadAssetAtPath<T>(Root + rel);
            if (!a) throw new FileNotFoundException("Missing asset " + rel);
            return a;
        }

        public static T LoadOrCreate<T>(string path) where T : ScriptableObject
        {
            var a = AssetDatabase.LoadAssetAtPath<T>(path);
            if (a) return a;
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            a = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(a, path);
            return a;
        }
    }
}
