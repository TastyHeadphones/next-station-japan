using System;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace Shiosai.Editor
{
    // Add the expected identity at build time, without making Assets dirty or
    // overriding the ID that Steam supplies at launch.
    public sealed class ReleaseBuild : BuildPlayerProcessor
    {
        public const string Symbol="NSJ_STEAM_RELEASE";
        public const string PlaytestSymbol="NSJ_STEAM_PLAYTEST";
        const string Identity="nsj-steam.txt";
        const string DemoId="NSJ_STEAM_DEMO_APP_ID";

        static string ReadId(string variable)
        {
            string value=Environment.GetEnvironmentVariable(variable);
            if(!uint.TryParse(value,NumberStyles.None,CultureInfo.InvariantCulture,out uint id) ||
                id==0 || id==480 || id.ToString(CultureInfo.InvariantCulture)!=value)
                throw new BuildFailedException($"Set {variable} to the assigned Steam App ID. Spacewar (480) is for development.");
            return value;
        }

        public static string RequireAppId(bool demo,bool playtest=false)
        {
            var full=ReadId("NSJ_STEAM_APP_ID");
            if(demo && playtest)throw new BuildFailedException("Steam Playtest cannot use the demo build.");
            if(!demo && !playtest)return full;
            var trial=demo || Environment.GetEnvironmentVariable(DemoId)!=null?ReadId(DemoId):null;
            if(trial==full)throw new BuildFailedException("The Steam demo needs its own App ID.");
            if(demo)return trial;
            var test=ReadId("NSJ_STEAM_PLAYTEST_APP_ID");
            if(test==full || test==trial)
                throw new BuildFailedException("Steam Playtest needs an App ID distinct from both the full game and the demo.");
            return test;
        }

        public override void PrepareForBuild(BuildPlayerContext context)
        {
            var options=context.BuildPlayerOptions;
            var defines=options.extraScriptingDefines??Array.Empty<string>();
            bool release=Array.IndexOf(defines,Symbol)>=0;
            bool playtest=Array.IndexOf(defines,PlaytestSymbol)>=0;
            if(playtest && !release)
                throw new BuildFailedException("Steam Playtest requires the Steam release build target.");
            if(!release)return;
            if(Array.IndexOf(defines,DesktopBuild.LabSymbol)>=0)
                throw new BuildFailedException("A Steam release cannot include the network lab.");
            if((options.options & BuildOptions.Development)!=0)
                throw new BuildFailedException("A commercial Steam build cannot use Development Build.");
            var file=Path.GetFullPath(Path.Combine("Temp",Identity));
            bool demo=Array.IndexOf(defines,DesktopBuild.DemoSymbol)>=0;
            File.WriteAllText(file,RequireAppId(demo,playtest),Encoding.ASCII);
            context.AddAdditionalPathToStreamingAssets(file,Identity);
        }

        [Serializable]
        class Receipt
        {
            public string appId,platform,version,unity,assemblySha256;
        }

        [Serializable]
        sealed class PlaytestReceipt : Receipt
        {
            public bool playtest=true;
        }

        // Keep the receipt outside the depots. Check the player output before
        // issuing it so a failed or skipped callback cannot pass staging.
        public static void WriteReceipt(string root,string platform,string id,bool playtest=false)
        {
            string data=Path.Combine(root,platform,platform=="Windows"?
                "Next Station Japan_Data":"Next Station Japan.app/Contents/Resources/Data");
            string path=Path.Combine(data,"StreamingAssets",Identity);
            if(!File.Exists(path)||new FileInfo(path).Length!=id.Length||File.ReadAllText(path)!=id)
                throw new BuildFailedException("Missing or incorrect commercial Steam identity in the built player.");
            using var file=File.OpenRead(Path.Combine(data,"Managed","Shiosai.dll"));
            using var digest=SHA256.Create();
            Receipt receipt=playtest?new PlaytestReceipt():new Receipt();
            receipt.appId=id;
            receipt.platform=platform;
            receipt.version=PlayerSettings.bundleVersion;
            receipt.unity=Application.unityVersion;
            receipt.assemblySha256=BitConverter.ToString(digest.ComputeHash(file)).Replace("-","").ToLowerInvariant();
            string records=Path.Combine(root,"Verification");
            Directory.CreateDirectory(records);
            string prefix=playtest?"SteamPlaytest":"Steam";
            File.WriteAllText(Path.Combine(records,prefix+platform+".json"),JsonUtility.ToJson(receipt,true));
        }
    }
}
