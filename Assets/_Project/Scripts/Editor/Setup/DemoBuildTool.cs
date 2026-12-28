using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace PixelSoul.Editor.Setup
{
    /// <summary>
    /// 配置正式试玩版 Build Settings 并一键构建 Windows x64 独立可执行版（Builds/Windows/PixelSoulDemo.exe）。
    /// </summary>
    public static class DemoBuildTool
    {
        public const string OutputDir = "Builds/Windows";
        public const string OutputExe = "Builds/Windows/PixelSoulDemo.exe";

        private static readonly string[] BuildScenePaths =
        {
            DemoRuinKeepSceneBuilder.ScenePath,
            SandboxDungeonSceneBuilder.ScenePath,
            PixelArtPipelineTool.CinderScene
        };

        [MenuItem("PixelSoul/Phase 1C/Configure Demo Build Settings", priority = 75)]
        public static void ConfigureBuildSettings()
        {
            var scenes = BuildScenePaths
                .Where(File.Exists)
                .Select(p => new EditorBuildSettingsScene(p, true))
                .ToArray();
            if (scenes.Length == 0 || scenes[0].path != DemoRuinKeepSceneBuilder.ScenePath)
                throw new FileNotFoundException("Demo_RuinKeep.scene must exist before configuring Build Settings.");

            EditorBuildSettings.scenes = scenes;
            PlayerSettings.productName = "PixelSoul Demo";
            PlayerSettings.companyName = "PixelSoul";
            PlayerSettings.defaultIsNativeResolution = false;
            PlayerSettings.defaultScreenWidth = 1280;
            PlayerSettings.defaultScreenHeight = 720;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.resizableWindow = true;
            AssetDatabase.SaveAssets();
            Debug.Log("[Phase 1C-6E] Configured Build Settings with " + scenes.Length + " scenes (Start: Demo_RuinKeep).");
        }

        [MenuItem("PixelSoul/Phase 1C/Build Windows Demo (x64)", priority = 76)]
        public static BuildSummary BuildWindowsDemo()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new System.InvalidOperationException("Exit Play Mode before building Windows Demo.");

            ConfigureBuildSettings();
            Directory.CreateDirectory(OutputDir);

            var options = new BuildPlayerOptions
            {
                scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
                locationPathName = OutputExe,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            BuildSummary summary = report.summary;
            if (summary.result != BuildResult.Succeeded)
                throw new System.InvalidOperationException(
                    $"Windows Demo build failed: {summary.result} (errors={summary.totalErrors})");

            Debug.Log($"[Phase 1C-6E] Windows Demo built cleanly: {OutputExe} ({summary.totalSize / (1024f * 1024f):0.0} MB, {summary.totalTime.TotalSeconds:0.0}s)");
            return summary;
        }
    }
}
