using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace HumanityScattered.EditorTools
{
    /// <summary>Command-line Windows build: -executeMethod ...PlayerBuilder.BuildBatch -hsOutput folder</summary>
    public static class PlayerBuilder
    {
        public static void BuildBatch()
        {
            int code = 1;
            try
            {
                var args = Environment.GetCommandLineArgs(); int k = Array.IndexOf(args, "-hsOutput"); if (k < 0) throw new ArgumentException("-hsOutput is missing"); string dir = args[k + 1]; ProjectSetup.Run(); Directory.CreateDirectory(dir);
                // Unity reports success even when a running game keeps the old Burst library locked. That build would then
                // silently run every voxel and asteroid job as slow managed code, so remove the library first and demand a new one.
                string burst = Path.Combine(dir, "HumanityScattered_Data/Plugins/x86_64/lib_burst_generated.dll"); if (File.Exists(burst)) File.Delete(burst);
                var r = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { ProjectSetup.Root + "Scenes/Main.unity" }, locationPathName = Path.Combine(dir, "HumanityScattered.exe"), target = BuildTarget.StandaloneWindows64, options = BuildOptions.StrictMode | BuildOptions.CompressWithLz4HC });
                Debug.Log($"[HS] Build {r.summary.result}: {r.summary.totalSize >> 20} MB, {r.summary.totalErrors} errors, {r.summary.totalWarnings} warnings, {r.summary.totalTime.TotalSeconds:0} s"); code = r.summary.result == BuildResult.Succeeded ? 0 : 1;
                if (code == 0 && !File.Exists(burst)) { Debug.LogError("[HS] Build failed: no Burst library was written"); code = 1; }
            }
            catch (Exception e) { Debug.LogError("[HS] Build failed: " + e); }
            EditorApplication.Exit(code);
        }
    }
}
