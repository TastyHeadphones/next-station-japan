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
        const string Identity="nsj-steam.txt";

        static string ReadId(string variable)
        {
            string value=Environment.GetEnvironmentVariable(variable);
            if(!uint.TryParse(value,NumberStyles.None,CultureInfo.InvariantCulture,out uint id) ||
                id==0 || id==480 || id.ToString(CultureInfo.InvariantCulture)!=value)
                throw new BuildFailedException($"Set {variable} to the assigned Steam App ID. Spacewar (480) is for development.");
            return value;
        }

        public static string RequireAppId(bool demo)
        {
            var full=ReadId("NSJ_STEAM_APP_ID");
            if(!demo)return full;
            var trial=ReadId("NSJ_STEAM_DEMO_APP_ID");
            if(trial==full)throw new BuildFailedException("The Steam demo needs its own App ID.");
            return trial;
        }

        public override void PrepareForBuild(BuildPlayerContext context)
        {
            var options=context.BuildPlayerOptions;
            if(Array.IndexOf(options.extraScriptingDefines??Array.Empty<string>(),Symbol)<0)return;
            if((options.options & BuildOptions.Development)!=0)
                throw new BuildFailedException("A commercial Steam build cannot use Development Build.");
            var file=Path.GetFullPath(Path.Combine("Temp",Identity));
            bool demo=Array.IndexOf(options.extraScriptingDefines,DesktopBuild.DemoSymbol)>=0;
            File.WriteAllText(file,RequireAppId(demo),Encoding.ASCII);
            context.AddAdditionalPathToStreamingAssets(file,Identity);
        }

        [Serializable]
        sealed class Receipt
        {
            public string appId,platform,version,unity,assemblySha256;
        }

        // Keep the receipt outside the depots. Check the player output before
        // issuing it so a failed or skipped callback cannot pass staging.
        public static void WriteReceipt(string root,string platform,string id)
        {
            string data=Path.Combine(root,platform,platform=="Windows"?
                "Next Station Japan_Data":"Next Station Japan.app/Contents/Resources/Data");
            string path=Path.Combine(data,"StreamingAssets",Identity);
            if(!File.Exists(path)||File.ReadAllText(path)!=id)
                throw new BuildFailedException("Missing or incorrect commercial Steam identity in the built player.");
            using var file=File.OpenRead(Path.Combine(data,"Managed","Shiosai.dll"));
            using var digest=SHA256.Create();
            var receipt=new Receipt{
                appId=id,platform=platform,version=PlayerSettings.bundleVersion,unity=Application.unityVersion,
                assemblySha256=BitConverter.ToString(digest.ComputeHash(file)).Replace("-","").ToLowerInvariant()
            };
            string records=Path.Combine(root,"Verification");
            Directory.CreateDirectory(records);
            File.WriteAllText(Path.Combine(records,"Steam"+platform+".json"),JsonUtility.ToJson(receipt,true));
        }
    }
}
