using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Strait.Editor
{
    // Use the same validation, entry scene, compression and output layout from
    // the menu and in batch mode. Build scripts live in an Editor-only assembly.
    public static class DesktopBuild
    {
        const string Scene = "Assets/Scenes/ColdStrait.unity";
        const string Icon = "Assets/Art/Drydock/ColdStrait.png";
        const string MacPlatform = "OSXUniversal";
        const string Output = "Builds/Desktop/";
        const string Logs = "Logs/Desktop/";

        [MenuItem("Cold Strait/Build/macOS Universal")]
        public static void Mac() => Build(BuildTarget.StandaloneOSX, "universal", false);

        [MenuItem("Cold Strait/Build/macOS Apple Silicon")]
        public static void Apple() => Build(BuildTarget.StandaloneOSX, "arm64", false);

        [MenuItem("Cold Strait/Build/macOS Intel")]
        public static void Intel() => Build(BuildTarget.StandaloneOSX, "x64", false);

        [MenuItem("Cold Strait/Build/Windows 64-bit")]
        public static void Windows() => Build(BuildTarget.StandaloneWindows64, "x64", false);

        // -buildTarget must be supplied when the process starts, so that all
        // platform-specific assemblies are loaded before BuildPlayer is called.
        public static void Batch()
        {
            var args = Environment.GetCommandLineArgs();
            string Value(string flag)
            {
                int i = Array.IndexOf(args, flag);
                if (i < 0 || i + 1 >= args.Length)
                    throw new BuildFailedException("Missing argument " + flag);
                return args[i + 1];
            }
            var target = Value("-straitTarget") switch
            {
                "macos" => BuildTarget.StandaloneOSX,
                "windows" => BuildTarget.StandaloneWindows64,
                _ => throw new BuildFailedException("Expected macos or windows")
            };
            Build(target, Value("-straitArch"), args.Contains("-straitFast"));
        }

        static void Validate(BuildTarget target)
        {
            string version = File.ReadLines("ProjectSettings/ProjectVersion.txt").First().Split(' ').Last();
            if (Application.unityVersion != version)
                throw new BuildFailedException("This project expects Unity " + version);
            if (!Resources.Load<Font>("Fonts/ColdStraitUI") || !File.Exists("Assets/StreamingAssets/Notices/ColdStraitUI-OFL.txt"))
                throw new BuildFailedException("Restore the Chinese fallback font and its license.");
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new BuildFailedException("Exit Play mode before building.");
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone, target))
                throw new BuildFailedException($"Install the Mono build support module for {target} in Unity Hub.");
            if (EditorUserBuildSettings.activeBuildTarget != target)
                throw new BuildFailedException($"Select {target} in File > Build Profiles and click Switch Platform first.");
            if (PlayerSettings.GetScriptingBackend(NamedBuildTarget.Standalone) != ScriptingImplementation.Mono2x)
                throw new BuildFailedException("Select Mono in Player Settings > Other Settings > Scripting Backend.");
            if (!AssetDatabase.LoadAssetAtPath<SceneAsset>(Scene))
                throw new BuildFailedException("Missing entry scene " + Scene);
            var icons = PlayerSettings.GetIcons(NamedBuildTarget.Standalone, IconKind.Any);
            if (icons.Length == 0 || icons.Any(x => !x || AssetDatabase.GetAssetPath(x) != Icon))
                throw new BuildFailedException("Restore the Standalone player icons from " + Icon);
            var kit = Resources.Load<ConvoyKit>("Front/FieldColumn");
            if (!kit || !kit.contact || kit.rifle == null || kit.grenadier == null ||
                !ValidPoses(kit.rifle) || !ValidPoses(kit.grenadier))
                throw new BuildFailedException("Restore Assets/Resources/Front/FieldColumn.asset or run ConvoyBake.Portable.");
            foreach (var name in new[]{"Models/Rifle", "Models/Grenadier", "Forces/Barracks", "Forces/Shipyard"})
                if (!Resources.Load<GameObject>(name))
                    throw new BuildFailedException("Missing prefab Resources/" + name);
        }

        static bool ValidPoses(ConvoyKit.Infantry foot) =>
            foot.poses?.Length == ConvoyKit.Infantry.Frames && foot.poses.All(x => x)
            && foot.muzzle?.Length == ConvoyKit.Infantry.Frames && foot.stepLength > 0;

        [Serializable]
        sealed class Receipt
        {
            public string version, editor, platform, architecture, backend, compression, scene, output;
            public long bytes;
            public int errors, warnings;
            public double seconds;
        }

        static void Build(BuildTarget target, string arch, bool fast)
        {
            bool mac = target == BuildTarget.StandaloneOSX;
            string architecture = arch switch
            {
                "universal" when mac => "x64ARM64",
                "arm64" when mac => "ARM64",
                "x64" => "x64",
                _ => throw new BuildFailedException("Invalid architecture for " + target)
            };
            Validate(target);
            string folder = (mac ? "macOS-" : "Windows-") + arch;
            string output = Output + folder + "/ColdStrait" + (mac ? ".app" : ".exe");
            Directory.CreateDirectory(Output + folder);
            Directory.CreateDirectory(Logs);
            string prior = EditorUserBuildSettings.GetPlatformSettings("Standalone", MacPlatform, "Architecture");
            BuildReport report;
            try
            {
                if (mac) EditorUserBuildSettings.SetPlatformSettings("Standalone", MacPlatform, "Architecture", architecture);
                report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = new[]{Scene},
                    target = target,
                    targetGroup = BuildTargetGroup.Standalone,
                    subtarget = (int)StandaloneBuildSubtarget.Player,
                    locationPathName = output,
                    options = BuildOptions.StrictMode | (fast ? BuildOptions.CompressWithLz4 : BuildOptions.CompressWithLz4HC)
                });
            }
            finally
            {
                if (mac) EditorUserBuildSettings.SetPlatformSettings("Standalone", MacPlatform, "Architecture", prior);
            }
            var summary = report.summary;
            if (summary.result != BuildResult.Succeeded || summary.totalErrors > 0)
                throw new BuildFailedException($"Build result {summary.result}, {summary.totalErrors} errors. See the Editor log.");
            if (mac ? !Directory.Exists(output) : !File.Exists(output))
                throw new BuildFailedException("Missing player " + output);
#if UNITY_EDITOR_OSX
            if (mac) SignLocal(output);
#endif
            var receipt = new Receipt
            {
                version = PlayerSettings.bundleVersion, editor = Application.unityVersion,
                platform = target.ToString(), architecture = arch, backend = "Mono",
                compression = fast ? "LZ4" : "LZ4HC", scene = Scene, output = output,
                bytes = (long)summary.totalSize, seconds = Math.Round(summary.totalTime.TotalSeconds, 2),
                warnings = summary.totalWarnings, errors = summary.totalErrors
            };
            File.WriteAllText(Logs + folder + ".json", JsonUtility.ToJson(receipt, true));
            Debug.Log($"[Cold Strait] {output} built in {receipt.seconds}s ({receipt.compression}, {receipt.warnings} warnings)");
        }

#if UNITY_EDITOR_OSX
        // Development machines need a coherent local signature after Unity
        // assembles the embedded Mono libraries. Distribution is a separate step.
        static void SignLocal(string bundle)
        {
            void Codesign(string args)
            {
                var command = new System.Diagnostics.ProcessStartInfo("/usr/bin/codesign", args)
                {
                    UseShellExecute = false, RedirectStandardError = true, CreateNoWindow = true
                };
                using var child = System.Diagnostics.Process.Start(command);
                string message = child.StandardError.ReadToEnd();
                child.WaitForExit();
                if (child.ExitCode != 0) throw new BuildFailedException("codesign " + message);
            }
            foreach (var lib in Directory.GetFiles(bundle + "/Contents/Frameworks", "*.dylib"))
                Codesign("--force --sign - --timestamp=none \"" + lib + "\"");
            Codesign("--force --sign - --timestamp=none \"" + bundle + "\"");
            Codesign("--verify --deep --strict \"" + bundle + "\"");
        }
#endif
    }
}
