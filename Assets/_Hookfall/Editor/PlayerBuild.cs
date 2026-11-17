// Hookfall - builds the Windows player into Builds/Hookfall_Windows (menu Hookfall > Build Windows Player, or batch mode
// with -executeMethod Hookfall.EditorTools.PlayerBuild.BatchBuildWindows). The scenes are the ones in Build Settings.
// AI disclosure: written with Claude (Anthropic) on 2026-11-17. Prompts and changes are recorded in Docs/PromptLog.md.
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Hookfall.EditorTools
{
    public static class PlayerBuild
    {
        private const string Output = "Builds/Hookfall_Windows/Hookfall.exe";

        [MenuItem("Hookfall/Build Windows Player")]
        public static void BuildWindows() => Build();

        public static void BatchBuildWindows() => EditorApplication.Exit(Build() ? 0 : 1);

        private static bool Build()
        {
            var options = new BuildPlayerOptions
            {
                scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
                locationPathName = Output,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None,
            };
            BuildReport report = BuildPipeline.BuildPlayer(options);
            Debug.Log($"[Hookfall] Windows build: {report.summary.result}, {report.summary.totalSize / (1024 * 1024)} MB, {report.summary.totalErrors} errors, scenes: {string.Join(", ", options.scenes)}");
            return report.summary.result == BuildResult.Succeeded;
        }
    }
}
