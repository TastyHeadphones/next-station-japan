using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Xml;
using System.Xml.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine.Localization.Platform.iOS;
using UnityEngine.Localization.Settings;

namespace Shiosai.Editor
{
    // Localization 2.0 checks AppInfo in its order-1 preprocessing callback.
    // Its postprocessor only supports Xcode projects. Our direct .app builds
    // use native bundle resources and must not enroll in that postprocessor.
    public sealed class MacBundle : IPreprocessBuildWithReport
    {
        sealed class DirectAppInfo : AppInfo {}
        public int callbackOrder=>2;
        public void OnPreprocessBuild(BuildReport report)
        {
            if(report.summary.platform==BuildTarget.StandaloneOSX &&
                LocalizationSettings.Metadata.GetMetadata<DirectAppInfo>() is DirectAppInfo info)
                LocalizationSettings.Metadata.RemoveMetadata(info);
        }

        internal static BuildReport Build(BuildPlayerOptions options,bool demo)
        {
            // Never remove a project's own AppInfo. The direct builder owns
            // only the transient metadata it supplied for this invocation.
            var metadata=LocalizationSettings.Metadata;
            var temporary=metadata.GetMetadata<AppInfo>()==null?new DirectAppInfo():null;
            if(temporary!=null)metadata.AddMetadata(temporary);
            BuildReport report;
            try {report=BuildPipeline.BuildPlayer(options);}
            finally {if(temporary!=null)metadata.RemoveMetadata(temporary);}
            if(report.summary.result==BuildResult.Succeeded)Localize(options.locationPathName,demo);
            return report;
        }

        static string Codesign(string app,string command)
        {
            using var process=Process.Start(new ProcessStartInfo {
                FileName="/usr/bin/codesign",WorkingDirectory=Path.GetDirectoryName(app),
                Arguments=command+" \"./Next Station Japan.app\"",
                UseShellExecute=false,RedirectStandardError=true
            });
            string result=process.StandardError.ReadToEnd();
            process.WaitForExit();
            if(process.ExitCode!=0)throw new BuildFailedException("Mac bundle signature check failed. "+result);
            return result;
        }

        static void Set(XElement dictionary,string key,XElement value)
        {
            var existing=dictionary.Elements("key").SingleOrDefault(e=>e.Value==key);
            if(existing!=null)
            {
                existing.ElementsAfterSelf().First().Remove();
                existing.Remove();
            }
            if(value!=null)dictionary.Add(new XElement("key",key),value);
        }

        internal static void Localize(string path,bool demo)
        {
            var app=Path.GetFullPath(path);
            var contents=Path.Combine(app,"Contents");
            var plist=Path.Combine(contents,"Info.plist");
            if(Path.GetFileName(app)!="Next Station Japan.app" || !File.Exists(plist))
                throw new BuildFailedException("Expected a direct Mac app build.");
            var rows=File.ReadAllLines("Assets/Editor/MacLanguages.txt").Select(row=>row.Split('|')).ToArray();
            var header=File.ReadLines("Assets/Resources/Passenger.txt").First().Split('|').Skip(1);
            if(rows.Length!=10 || rows.Any(r=>r.Length!=2 || r.Any(v=>string.IsNullOrWhiteSpace(v) ||
               v.Contains('"') || v.Contains('\\')) || r[0].Any(c=>!char.IsLetter(c) && c!='-')) ||
               !rows.Select(r=>r[0]).SequenceEqual(header) || rows[0][0]!="en" ||
               rows.Select(r=>r[0]).Distinct().Count()!=rows.Length)
                throw new BuildFailedException("Mac bundle languages must match the passenger language table.");

            bool mac=UnityEngine.Application.platform==UnityEngine.RuntimePlatform.OSXEditor;
            if(mac && !Codesign(app,"--display --verbose=2").Split('\n').Contains("Signature=adhoc"))
                throw new BuildFailedException("Only a new Unity ad hoc Mac player may be localized before signing.");
            XDocument document;
            using(var reader=XmlReader.Create(plist,new XmlReaderSettings {DtdProcessing=DtdProcessing.Ignore,XmlResolver=null}))
                document=XDocument.Load(reader);
            var dictionary=document.Root.Element("dict");
            Set(dictionary,"CFBundleDevelopmentRegion",new XElement("string","en"));
            string brand=Path.GetFileNameWithoutExtension(app);
            Set(dictionary,"CFBundleDisplayName",new XElement("string",brand));
            Set(dictionary,"LSHasLocalizedDisplayName",new XElement("true"));
            Set(dictionary,"CFBundleLocalizations",new XElement("array",rows.Select(r=>new XElement("string",r[0]))));
            Set(dictionary,"NSMicrophoneUsageDescription",demo?null:new XElement("string",rows[0][1]));
            foreach(var row in rows)
            {
                var folder=Path.Combine(contents,"Resources",row[0]+".lproj");
                Directory.CreateDirectory(folder);
                string strings=$"\"CFBundleDisplayName\" = \"{brand}\";\n\"CFBundleName\" = \"{brand}\";\n";
                if(!demo)strings+=$"\"NSMicrophoneUsageDescription\" = \"{row[1]}\";\n";
                File.WriteAllText(Path.Combine(folder,"InfoPlist.strings"),strings,Encoding.Unicode);
            }
            // Mono can write an empty internal DTD subset ([]) which Apple's
            // plist reader rejects. Keep the plist XML free of a DTD and BOM.
            using(var writer=XmlWriter.Create(plist,new XmlWriterSettings {Encoding=new UTF8Encoding(false),Indent=true}))
                document.Save(writer);
            if(mac)
            {
                // Unity signed this output before returning. Reseal only the
                // outer wrapper. Developer ID signing happens later, externally.
                Codesign(app,"--force --sign - --timestamp=none --preserve-metadata=identifier,entitlements,flags,runtime");
                Codesign(app,"--verify --deep --strict");
            }
        }
    }
}
