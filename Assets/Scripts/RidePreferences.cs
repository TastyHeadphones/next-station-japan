using System.Collections.Generic;
using UnityEngine;

namespace Shiosai
{
    // A local KCP host, guests and a refused/retrying passenger can all
    // share one OS login. Their settings and progress last for this Journey
    // only, including a return to solo play. No per-process keys accumulate.
    public readonly struct RidePreferences
    {
        readonly Dictionary<string,object> values;
        public bool Temporary=>values!=null;

        public RidePreferences(bool localTest)
        {
#if NSJ_STEAM_RELEASE || NSJ_OTEMACHI_DEMO
            values=null;
#else
            values=localTest?new Dictionary<string,object>():null;
#endif
        }

        T Read<T>(string key,T fallback)=>values.TryGetValue(key,out object value) && value is T found?found:fallback;
        public int GetInt(string key,int fallback=0)=>Temporary?Read(key,fallback):PlayerPrefs.GetInt(key,fallback);
        public float GetFloat(string key,float fallback)=>Temporary?Read(key,fallback):PlayerPrefs.GetFloat(key,fallback);
        public string GetString(string key)=>Temporary?Read(key,""):PlayerPrefs.GetString(key);

        public void SetInt(string key,int value)
        {
            if(Temporary)values[key]=value;
            else PlayerPrefs.SetInt(key,value);
        }
        public void SetFloat(string key,float value)
        {
            if(Temporary)values[key]=value;
            else PlayerPrefs.SetFloat(key,value);
        }
        public void SetString(string key,string value)
        {
            if(Temporary)values[key]=value;
            else PlayerPrefs.SetString(key,value);
        }
        public void Save()
        {
            if(!Temporary)PlayerPrefs.Save();
        }
    }
}
