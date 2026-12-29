using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Shiosai.Editor
{
    public static class DesktopBuild
    {
        enum Edition { Local, Demo, Steam, Lab, SteamDemo, SteamPlaytest }
        internal const string DemoSymbol="NSJ_OTEMACHI_DEMO";
        internal const string LabSymbol="NSJ_NETWORK_LAB";

        [MenuItem("Shiosai/Build/macOS")]
        public static void Mac() => Build(BuildTarget.StandaloneOSX,"macOS","Next Station Japan.app");

        [MenuItem("Shiosai/Build/Windows x64")]
        public static void Windows() => Build(BuildTarget.StandaloneWindows64,"Windows","Next Station Japan.exe");

        [MenuItem("Shiosai/Build/Offline demo/macOS")]
        public static void DemoMac() => Build(BuildTarget.StandaloneOSX,"macOS","Next Station Japan.app",Edition.Demo);

        [MenuItem("Shiosai/Build/Offline demo/Windows x64")]
        public static void DemoWindows() => Build(BuildTarget.StandaloneWindows64,"Windows","Next Station Japan.exe",Edition.Demo);

        public static void LabMac() => Build(BuildTarget.StandaloneOSX,"macOS","Next Station Japan.app",Edition.Lab);
        public static void LabWindows() => Build(BuildTarget.StandaloneWindows64,"Windows","Next Station Japan.exe",Edition.Lab);

        public static void SteamMac() => Build(BuildTarget.StandaloneOSX,"macOS","Next Station Japan.app",Edition.Steam);
        public static void SteamWindows() => Build(BuildTarget.StandaloneWindows64,"Windows","Next Station Japan.exe",Edition.Steam);
        public static void SteamDemoMac() => Build(BuildTarget.StandaloneOSX,"macOS","Next Station Japan.app",Edition.SteamDemo);
        public static void SteamDemoWindows() => Build(BuildTarget.StandaloneWindows64,"Windows","Next Station Japan.exe",Edition.SteamDemo);
        public static void SteamPlaytestMac() => Build(BuildTarget.StandaloneOSX,"macOS","Next Station Japan.app",Edition.SteamPlaytest);
        public static void SteamPlaytestWindows() => Build(BuildTarget.StandaloneWindows64,"Windows","Next Station Japan.exe",Edition.SteamPlaytest);

        static void Build(BuildTarget target,string platform,string filename,Edition edition=Edition.Local)
        {
            // Hidden post-processing variants must survive the URP build scan.
            var camera=AssetDatabase.LoadAssetAtPath<VolumeProfile>("Assets/Resources/PassengerCamera.asset");
            if(!camera || !camera.TryGet(out DepthOfField lens) || lens.mode.value!=DepthOfFieldMode.Bokeh ||
               !camera.TryGet(out FilmGrain grain) || !grain.IsActive() ||
               !camera.TryGet(out Vignette vignette) || !vignette.IsActive() ||
               !camera.TryGet(out ColorAdjustments _) || !camera.TryGet(out WhiteBalance _) ||
               !camera.TryGet(out Bloom bloom) || !bloom.IsActive() || bloom.highQualityFiltering.value)
                throw new BuildFailedException("Incomplete passenger camera profile. Check Assets/Resources/PassengerCamera.asset.");
            bool high=false;
            foreach(string id in AssetDatabase.FindAssets("t:VolumeProfile",new[]{"Assets"}))
            {
                var profile=AssetDatabase.LoadAssetAtPath<VolumeProfile>(AssetDatabase.GUIDToAssetPath(id));
                if(profile && profile.TryGet(out Bloom hq) && hq.IsActive() && hq.highQualityFiltering.value)
                {
                    high=true;
                    break;
                }
            }
            if(!high)
                throw new BuildFailedException("Missing high quality bloom variant.");
            bool commercial=edition is Edition.Steam or Edition.SteamDemo or Edition.SteamPlaytest;
            bool demo=edition is Edition.Demo or Edition.SteamDemo;
            bool playtest=edition==Edition.SteamPlaytest;
            string root=System.Environment.GetEnvironmentVariable("NSJ_BUILD_ROOT")??(edition switch {
                Edition.Lab=>"Builds/NetworkLab",
                Edition.SteamDemo=>"Builds/SteamDemo",
                Edition.SteamPlaytest=>"Builds/SteamPlaytest",
                Edition.Steam=>"Builds/Steam",
                Edition.Demo=>"Builds/Demo",
                _=>"Builds"
            });
            string output=Path.Combine(root,platform);
            string appId=commercial?ReleaseBuild.RequireAppId(demo,playtest):null;
            if((commercial || demo) && Directory.Exists(output) && Directory.GetFileSystemEntries(output).Length!=0)
                throw new BuildFailedException($"Choose a fresh NSJ_BUILD_ROOT. {output} already contains files.");
            if(!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone,target))
                throw new BuildFailedException("Install the "+platform+" Mono module in Unity Hub.");
            Directory.CreateDirectory(output);
            var options=new BuildPlayerOptions{
                scenes=new[]{"Assets/Scenes/Shiosai.unity"},
                extraScriptingDefines=edition switch {
                    Edition.SteamDemo=>new[]{ReleaseBuild.Symbol,DemoSymbol},
                    Edition.SteamPlaytest=>new[]{ReleaseBuild.Symbol,ReleaseBuild.PlaytestSymbol},
                    Edition.Steam=>new[]{ReleaseBuild.Symbol},
                    Edition.Lab=>new[]{LabSymbol},
                    Edition.Demo=>new[]{DemoSymbol},
                    _=>System.Array.Empty<string>()
                },
                target=target,locationPathName=Path.Combine(output,filename),options=BuildOptions.StrictMode
            };
            var report=target==BuildTarget.StandaloneOSX?MacBundle.Build(options,demo):BuildPipeline.BuildPlayer(options);
            if(report.summary.result!=BuildResult.Succeeded)
                throw new BuildFailedException("Build did not complete. See Unity's build report.");
            string notices=Path.Combine(output,"Licenses");
            Directory.CreateDirectory(notices);
            foreach(string path in Directory.GetFiles("Licenses"))
                if(!Path.GetFileName(path).StartsWith(".")) File.Copy(path, Path.Combine(notices,Path.GetFileName(path)),true);
            string guide=playtest?"Playtest-journey.txt":demo?"Demo-journey.txt":"First-journey.txt";
            File.Copy(Path.Combine("Docs",guide),Path.Combine(output,guide),true);
            if(commercial)ReleaseBuild.WriteReceipt(root,platform,appId,playtest);
            Debug.Log($"Shiosai {platform} build complete ({report.summary.totalErrors} errors, {report.summary.totalWarnings} warnings).");
        }
    }
}
