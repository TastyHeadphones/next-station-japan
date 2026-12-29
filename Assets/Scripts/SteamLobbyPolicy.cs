using System;
using System.Globalization;
using System.Text.RegularExpressions;
using UnityEngine;

namespace Shiosai
{
    // The room key excludes other games on the development App ID. The build
    // and wire version must match even when the lobby came from an invitation.
    public static class SteamLobbyPolicy
    {
        public const string Tag="next-station-japan";
        public const int Capacity=16;
        public static string Mode(bool tokyo)=>tokyo?"tokyo-1980":"shiosai";
        public static string Build(string version,ushort protocol)=>
            version+"-"+protocol.ToString(CultureInfo.InvariantCulture);

        public static bool Compatible(string game,string build,string expected,string mode,
                                      int limit,int count,out bool tokyo)
        {
            tokyo=mode==Mode(true);
            return game==Tag && !string.IsNullOrEmpty(expected) && build==expected &&
                   (tokyo || mode==Mode(false)) && limit==Capacity && count>=1 && count<=limit;
        }

        public static bool ReleaseAppMatches(byte[] configured,uint active)
        {
            if(active==0 || active==480 || configured==null || configured.Length>10)return false;
            string expected=active.ToString(CultureInfo.InvariantCulture);
            if(expected.Length!=configured.Length)return false;
            for(int i=0;i<configured.Length;i++)if(configured[i]!=expected[i])return false;
            return true;
        }

        public static string Redact(string value)=>
            string.IsNullOrEmpty(value)?value:Regex.Replace(value,@"[0-9]{15,}","[Steam]");

        public static bool ValidClock(double time,double epoch,int weather,int hour,int season) =>
            double.IsFinite(time) && time>=0 && time<=31536000 &&
            double.IsFinite(epoch) && Math.Abs(epoch)<=31536000 &&
            weather>=0 && weather<4 && hour>=0 && hour<4 && season>=0 && season<4;
    }

    // Steam's async calls can finish after cancellation. Each call captures its
    // generation so a stale result can release its membership without changing
    // the passenger's newer session.
    public sealed class SteamLobbyFlow
    {
        public enum Stage { Idle, Creating, Browsing, Joining, Connecting, Recovering, Online }
        public Stage State {get;private set;}
        public int Generation {get;private set;}
        public bool Pending => State!=Stage.Idle && State!=Stage.Online;
        public int Retries {get;private set;}
        public double Deadline {get;private set;}
        public bool Due(double now)=>Pending && now>=Deadline;
        public bool Current(Stage stage,int generation)=>State==stage && Generation==generation;

        public int Enter(Stage stage,double now)
        {
            Generation++;
            State=stage;
            if(stage==Stage.Idle || stage==Stage.Online)Retries=0;
            Deadline=now+(stage switch {
                Stage.Connecting=>28,
                Stage.Browsing=>22,
                Stage.Recovering=>Retries==1?2:5,
                _=>16
            });
            return Generation;
        }

        double ownerDeadline;
        public bool WaitForOwner(double now)
        {
            if(!Due(now) || State!=Stage.Recovering || now>=ownerDeadline)return false;
            Deadline=Math.Min(ownerDeadline,now+.25);
            return true;
        }

        public bool Recover(double now)
        {
            if(State==Stage.Recovering)return true;
            if((State!=Stage.Connecting && State!=Stage.Online) || Retries>=2)return false;
            Retries++;
            Enter(Stage.Recovering,now);
            ownerDeadline=Deadline+12;
            return true;
        }
    }

    // The transport includes raw Steam IDs in normal connection messages.
    // Scope filtering to the lifetime of Steam networking in this process.
    sealed class SteamLobbyLog : ILogHandler, IDisposable
    {
        readonly ILogHandler next;
        public SteamLobbyLog()
        {
            next=Debug.unityLogger.logHandler;
            Debug.unityLogger.logHandler=this;
        }
        public void Dispose()
        {
            if(Debug.unityLogger.logHandler==this)Debug.unityLogger.logHandler=next;
        }

        public void LogFormat(LogType type,UnityEngine.Object context,string format,params object[] args)
        {
            string message=format??"";
            if(args!=null && args.Length>0)
            {
                try {message=string.Format(CultureInfo.CurrentCulture,message,args);}
                catch(FormatException) { /* Forward the template if a plug-in supplies invalid format items. */ }
            }
            next.LogFormat(type,context,"{0}",SteamLobbyPolicy.Redact(message));
        }

        public void LogException(Exception error,UnityEngine.Object context)
        {
            string report=error.ToString();
            string filtered=SteamLobbyPolicy.Redact(report);
            if(filtered==report)next.LogException(error,context);
            else next.LogFormat(LogType.Exception,context,"{0}",filtered);
        }
    }
}
