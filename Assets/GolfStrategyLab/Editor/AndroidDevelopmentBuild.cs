using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace GolfStrategyLab.Editor
{
    public static class AndroidDevelopmentBuild
    {
        public static void Run()
        {
            string output = Environment.GetEnvironmentVariable("GSL_APK_OUT");
            var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            if (string.IsNullOrWhiteSpace(output) || !System.IO.Path.IsPathRooted(output) ||
                !output.EndsWith(".apk", StringComparison.OrdinalIgnoreCase))
                throw new BuildFailedException("Set GSL_APK_OUT to an absolute APK path outside the repository.");
            var target = NamedBuildTarget.Android;
            if (scenes.FirstOrDefault() != "Assets/GolfStrategyLab/Scenes/ShortGameTest.unity" ||
                PlayerSettings.productName != "Golf Strategy Lab" ||
                PlayerSettings.GetApplicationIdentifier(target) != "com.golfstrategylab.dev" ||
                PlayerSettings.GetScriptingBackend(target) != ScriptingImplementation.IL2CPP ||
                PlayerSettings.Android.targetArchitectures != AndroidArchitecture.ARM64)
                throw new BuildFailedException("Unexpected Android development configuration.");

            bool bundle = EditorUserBuildSettings.buildAppBundle;
            bool export = EditorUserBuildSettings.exportAsGoogleAndroidProject;
            try
            {
                EditorUserBuildSettings.buildAppBundle = false;
                EditorUserBuildSettings.exportAsGoogleAndroidProject = false;
                var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions {
                    target = BuildTarget.Android, scenes = scenes, locationPathName = output,
                    options = BuildOptions.Development
                });
                var s = report.summary;
                Debug.Log($"GSL_BUILD {s.result} seconds={s.totalTime.TotalSeconds:F1} warnings={s.totalWarnings} errors={s.totalErrors}");
                foreach (var step in report.steps)
                    foreach (var msg in step.messages)
                        if (msg.type == LogType.Warning || msg.type == LogType.Error)
                            Debug.Log($"GSL_BUILD_DIAGNOSTIC {step.name}: {msg.content}");
                if (s.result != BuildResult.Succeeded) throw new BuildFailedException("APK build failed.");
            }
            finally
            {
                EditorUserBuildSettings.buildAppBundle = bundle;
                EditorUserBuildSettings.exportAsGoogleAndroidProject = export;
            }
        }
    }
}
