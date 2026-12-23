using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using HumanityScattered.Models;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace HumanityScattered.EditorTools
{
    /// <summary>
    /// Renders voxel models to PNG without building the player. Reads Logs/preview.txt, one shot per line:
    /// name | model@x,y,z,yaw;model... | camX,camY,camZ | lookX,lookY,lookZ | fov | sun euler | exposure
    /// </summary>
    public static class ModelPreview
    {
        public static void RunBatch()
        {
            int code = 0;
            try { Run(); } catch (Exception e) { Debug.LogError("[HS] Preview failed: " + e); code = 1; }
            EditorApplication.Exit(code);
        }

        static float F(string s) => float.Parse(s, CultureInfo.InvariantCulture);
        static Vector3 V(string s) { var p = s.Split(','); return new Vector3(F(p[0]), F(p[1]), F(p[2])); }

        static void Run()
        {
            ProjectSetup.Run();
            Unity.Burst.BurstCompiler.Options.EnableBurstCompileSynchronously = true;
            var assets = AssetDatabase.LoadAssetAtPath<GameAssets>(ProjectSetup.Root + "Data/GameAssets.asset");
            foreach (var line in File.ReadAllLines("Logs/preview.txt"))
            {
                if (line.Trim().Length == 0 || line[0] == '#') continue;
                var f = line.Split('|');
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
                ModelLibrary.Init(assets); StationModels.Register(); HumanityScattered.Space.AsteroidField.RegisterModels(); foreach (var site in assets.Sites) ConcourseKit.Register(site);
                RenderSettings.ambientLight = Color.black;
                RenderSettings.skybox = null;
                Shader.SetGlobalVector("_HsAmbient", new Vector4(0.035f, 0.042f, 0.055f, 1));
                Shader.SetGlobalVector("_HsFillDir", new Vector3(-0.6f, 0.3f, 0.5f).normalized);
                Shader.SetGlobalVector("_HsFillColor", new Vector4(0.03f, 0.045f, 0.07f, 1));
                foreach (var m in f[1].Trim().Split(';'))
                {
                    var p = m.Split('@'); string id = p[0].Trim();
                    var t0 = DateTime.Now;
                    var model = ModelLibrary.Require(id);
                    Debug.Log($"[HS] {id}: {model.vertices} verts, {model.triangles} tris, {model.chunks.Count} chunks, {(DateTime.Now - t0).TotalMilliseconds:0} ms");
                    for (int l = 1; l < ModelLibrary.Get(id).lods; l++) ModelLibrary.Require(id, l);
                    var go = ModelLibrary.Spawn(id, null);
                    if (p.Length > 1) { var q = p[1].Split(','); go.transform.position = new Vector3(F(q[0]), F(q[1]), F(q[2])); if (q.Length > 3) go.transform.rotation = Quaternion.Euler(0, F(q[3]), 0); if (q.Length > 4) go.transform.localScale = Vector3.one * F(q[4]); }
                }
                var sun = new GameObject("Sun").AddComponent<Light>();
                sun.type = LightType.Directional; sun.color = new Color(1f, 0.80f, 0.62f); sun.intensity = 2.6f; sun.shadows = LightShadows.Soft;
                sun.transform.rotation = Quaternion.Euler(V(f[5]));
                var cam = new GameObject("Cam").AddComponent<Camera>();
                cam.transform.position = V(f[2]); cam.transform.LookAt(V(f[3]));
                cam.fieldOfView = F(f[4]); cam.nearClipPlane = 0.05f; cam.farClipPlane = 3000; cam.allowHDR = true;
                cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.012f, 0.014f, 0.02f);
                cam.gameObject.AddComponent<UniversalAdditionalCameraData>().renderPostProcessing = false;
                var rt = new RenderTexture(1600, 900, 32, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
                cam.targetTexture = rt; cam.Render(); cam.Render();
                RenderTexture.active = rt;
                var tex = new Texture2D(1600, 900, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0); tex.Apply();
                Directory.CreateDirectory("Logs/preview");
                File.WriteAllBytes("Logs/preview/" + f[0].Trim() + ".png", tex.EncodeToPNG());
            }
        }
    }
}
