using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Localization.Platform.iOS;
using UnityEngine.Localization.Settings;

namespace Shiosai.Editor
{
    public static class DesktopBuild
    {
        [MenuItem("Shiosai/Build/macOS")]
        public static void Mac() => Build(BuildTarget.StandaloneOSX,"macOS","Next Station Japan.app");

        [MenuItem("Shiosai/Build/Windows x64")]
        public static void Windows() => Build(BuildTarget.StandaloneWindows64,"Windows","Next Station Japan.exe");

        static void Build(BuildTarget target,string platform,string filename)
        {
            if(!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone,target))
                throw new BuildFailedException("Install the "+platform+" Mono module in Unity Hub.");
            if(target==BuildTarget.StandaloneOSX && LocalizationSettings.Metadata.GetMetadata<AppInfo>()==null)
            {
                // Keep the player settings for the product name and microphone consent.
                var info=new AppInfo();
                LocalizationSettings.Metadata.AddMetadata(info);
            }
            string output=Path.Combine(System.Environment.GetEnvironmentVariable("NSJ_BUILD_ROOT")??"Builds",platform);
            Directory.CreateDirectory(output);
            var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{
                scenes=new[]{"Assets/Scenes/Shiosai.unity"},
                target=target,locationPathName=Path.Combine(output,filename),options=BuildOptions.StrictMode
            });
            if(report.summary.result!=BuildResult.Succeeded)
                throw new BuildFailedException("Build did not complete. See Unity's build report.");
            string notices=Path.Combine(output,"Licenses");
            Directory.CreateDirectory(notices);
            foreach(string path in Directory.GetFiles("Licenses"))
                if(!Path.GetFileName(path).StartsWith(".")) File.Copy(path, Path.Combine(notices,Path.GetFileName(path)),true);
            File.Copy("Docs/First-journey.txt",Path.Combine(output,"First-journey.txt"),true);
            Debug.Log($"Shiosai {platform} build complete ({report.summary.totalErrors} errors, {report.summary.totalWarnings} warnings).");
        }
    }
}
