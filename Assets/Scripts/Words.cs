using System;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Tables;

namespace Shiosai
{
    // Construct Unity StringTables directly from a translator-editable UTF-8 sheet.
    // No catalog download or account is needed at startup.
    public sealed class Words : IDisposable
    {
        public static readonly string[] Codes = {"en","zh-Hans","ru","es-ES","pt-BR","de","fr","ja","pl","ko"};
        public static readonly string[] Names = {"English","简体中文","Русский","Español","Português (BR)","Deutsch","Français","日本語","Polski","한국어"};
        static readonly string[] Steam = {"english","schinese","russian","spanish","brazilian","german","french","japanese","polish","koreana"};
        readonly SharedTableData keys;
        public readonly StringTable[] Tables = new StringTable[10];
        public int Current { get; private set; }
        public string this[string key] => Tables[Current].GetEntry(key)?.LocalizedValue ?? key;
        public string Station(int id) => this["s"+id];
        public static int Detect(string steam, string system)
        {
            int i=Array.IndexOf(Steam,steam);
            if (i>=0) return i;
            return Mathf.Max(0,Array.FindIndex(Codes,c=>c.StartsWith(system,StringComparison.OrdinalIgnoreCase)));
        }

        readonly RidePreferences prefs;
        public Words(string steam):this(steam,default){}
        internal Words(string steam,RidePreferences prefs)
        {
            this.prefs=prefs;
            keys=ScriptableObject.CreateInstance<SharedTableData>();
            keys.TableCollectionName="Passenger";
            for(int i=0;i<Codes.Length;i++)
            {
                Tables[i]=ScriptableObject.CreateInstance<StringTable>();
                Tables[i].SharedData=keys;
                Tables[i].LocaleIdentifier=new LocaleIdentifier(Codes[i]);
            }
            string[] rows=Resources.Load<TextAsset>("Passenger").text.Trim().Split('\n');
            for(int r=1;r<rows.Length;r++)
            {
                string[] fields=rows[r].Trim().Split('|');
                if (fields.Length!=11 || Array.Exists(fields,string.IsNullOrWhiteSpace))
                    throw new FormatException("Missing translation in row "+r);
                for(int i=0;i<Codes.Length;i++) Tables[i].AddEntry(fields[0],fields[i+1]);
            }
            Current=Mathf.Clamp(prefs.GetInt("Language",Detect(steam,
                System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName)),0,Codes.Length-1);
        }

        public void Choose(int index)
        {
            Current=index;
            prefs.SetInt("Language",index);
        }

        public void Dispose()
        {
            foreach(var table in Tables) UnityEngine.Object.DestroyImmediate(table);
            UnityEngine.Object.DestroyImmediate(keys);
        }
    }
}
