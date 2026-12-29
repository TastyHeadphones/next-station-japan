using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using UnityEngine;

namespace Shiosai.NetworkLab
{
    // Standalone lab build only. Files synchronize test steps, never gameplay.
    // Every pose, filter, seat and message still uses the normal Mirror transport.
    public sealed class NetworkJourney : MonoBehaviour
    {
        string root,role;
        Journey game;
        RideSession session;
        TokyoTrip Trip=>game.Trip;
        static readonly CultureInfo Invariant=CultureInfo.InvariantCulture;
        static string Arg(string key)
        {
            var args=Environment.GetCommandLineArgs();
            int i=Array.IndexOf(args,key);
            return i>=0 && i+1<args.Length?args[i+1]:null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Launch()
        {
            string root=Arg("-nsj-lab"),role=Arg("-nsj-role");
            var args=Environment.GetCommandLineArgs();
            if(!Application.isBatchMode || !Directory.Exists(root) || !Array.TrueForAll(
               new[]{"-noaudio","-nsj-tokyo","-nsj-offline","-nographics"},s=>Array.IndexOf(args,s)>=0))return;
            if(role=="host"?Array.IndexOf(args,"-nsj-host")<0:
               (role!="late" && role!="guest") || Arg("-nsj-client")!="127.0.0.1")return;
            var lab=new GameObject("Local journey rehearsal").AddComponent<NetworkJourney>();
            lab.root=root;
            lab.role=role;
        }

        string Filename(string name)=>Path.Combine(root,name);
        bool Marked(string name)=>File.Exists(Filename(name));
        string Value(string name)=>File.ReadAllText(Filename(name));
        void Mark(string name,string value="ok")
        {
            File.WriteAllText(Filename(name+".tmp"),value);
            File.Move(Filename(name+".tmp"),Filename(name));
            Debug.Log("Journey lab • "+name+" "+value);
        }
        static void Check(bool ok,string step)
        {
            if(!ok)throw new InvalidOperationException("Journey lab failed • "+step);
        }
        static IEnumerator Until(Func<bool> condition,string step,float limit=14)
        {
            float end=Time.realtimeSinceStartup+limit;
            while(!condition())
            {
                Check(Time.realtimeSinceStartup<end,step);
                yield return null;
            }
        }
        IEnumerator Await(string name)=>Until(()=>Marked(name),"waiting for "+name);
        bool Saw(string message)
        {
            var lines=(Queue<string>)typeof(Journey).GetField("lines",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(game);
            foreach(string line in lines)if(line.EndsWith("   "+message,StringComparison.Ordinal))return true;
            return false;
        }
        IEnumerator Start()
        {
            yield return Until(()=>game=FindAnyObjectByType<Journey>(),"scene");
            yield return Until(()=>game.Online && game.InTokyo && game.Trip.Shared,"group");
            session=FindAnyObjectByType<RideSession>();
            Check(session!=null && !NetworkVoice(),"silent startup");
            // Change the language only in memory. Never write or reset the user's preferences.
            typeof(Words).GetProperty("Current").SetValue(game.Text,role=="guest"?7:0);
            Mark(role+".ready",session.LocalId.ToString(Invariant));
            if(Array.IndexOf(Environment.GetCommandLineArgs(),"-nsj-tickets")>=0)yield return Tickets();
            else if(role=="late")yield return Late();
            else
            {
                yield return Until(()=>game.PeerCount==1,"pair");
                if(role=="host")yield return Lead();
                else yield return Follow();
                yield return Arrival();
            }
            Mark(role+".passed");
            yield return Until(()=>Marked("all.passed"),"all passengers finished",130);
            Application.Quit();
        }

        IEnumerator Tickets()
        {
            yield return Until(()=>game.PeerCount==1,"ticket partners");
            if(role=="host")
            {
                Check(game.StartTicket(1) && Trip.Shared,"host starts on shared clock");
                Mark("offered",Trip.Stop.Name);
                yield return Until(()=>game.TicketRiders(1)==2,"guest opts into first ticket");
                Mark("paired");
                yield return Await("together");
                game.ClearTicket();
                Mark("withdrawn");
                yield return Await("independent");
            }
            else
            {
                yield return Await("offered");
                yield return Until(()=>game.HostTicket==1,"receive host ticket");
                var original=Trip;
                Check(!game.TicketActive && game.TicketRiders(1)==1,"no automatic start");
                game.Show(Page.Together);
                game.Show(Page.Tickets);
                yield return null;
                Check(!game.TicketActive && Trip==original,"preview leaves guest in place");
                Mark("preview",Trip.Stop.Name);
                Check(game.StartTicket(game.HostTicket) && Trip.Shared && Trip.Stop.Name==Value("offered"),"opt in");
                yield return Await("paired");
                Check(game.TicketRiders(1)==2 && game.Page==Page.Ride,"two on same ticket");
                Mark("together",Trip.Stop.Name);
                yield return Until(()=>game.HostTicket==0 && game.TicketRiders(1)==1,"withdrawal");
                Check(game.TicketActive && Trip.Shared,"guest remains on active journey");
                Mark("independent");
            }
        }

        bool NetworkVoice()=>(bool)typeof(Journey).GetField("voiceEnabled",
            BindingFlags.NonPublic|BindingFlags.Instance).GetValue(game);

        void Walk(float x,float z)
        {
            Vector3 goal=new(x,0,z),delta=goal-Trip.Hub.Position;
            delta.y=0;
            Trip.Yaw=Mathf.Atan2(delta.x,delta.z)*Mathf.Rad2Deg-Trip.Hub.Bearing;
            int n=Mathf.CeilToInt(delta.magnitude/.15f);
            for(int i=0;i<n;i++)Trip.Walk(Vector2.up,delta.magnitude/n);
            var p=Trip.Hub.Position;
            Check(Mathf.Abs(p.x-x)<.04f && Mathf.Abs(p.z-z)<.04f,"walk "+p+" toward "+goal);
        }

        void BoardAndSit()
        {
            game.Visit("M","大手町",1);
            Check(Trip.Boarding && Trip.Use()==Action.Board,"board");
            for(int i=0;i<19;i++)Trip.Walk(Vector2.up,.1f);
            Check(Trip.Use()==Action.Sit,"seat request "+Trip.Feet);
        }

        IEnumerator Lead()
        {
            yield return Await("guest.ready");
            yield return new WaitForSecondsRealtime(.65f);
            Check(game.SendSignal(1) && !game.SendSignal(2),"send and rate limit");
            yield return Until(()=>Saw("Hello!"),"English echo");
            yield return Await("muted");
            yield return new WaitForSecondsRealtime(1);
            Check(game.SendText("muted sample"),"muted sample");
            yield return Until(()=>Saw("muted sample"),"muted sample echo");
            Mark("sent");
            yield return Await("blocked");
            yield return new WaitForSecondsRealtime(.75f);
            Check(!Saw("blocked sample"),"bidirectional block");
            Mark("filtered");
            yield return Await("restored");
            yield return new WaitForSecondsRealtime(.5f);
            Check(game.SendText(" <Platform>\n 1 "),"restored chat");
            Walk(219.34f,Trip.Hub.Position.z);
            Walk(219.34f,183);
            Walk(172,183);
            Walk(172,122);
            Check(Trip.InPassage,"host in passage");
            Mark("passage");
            yield return Await("met");
            BoardAndSit();
            yield return new WaitForSecondsRealtime(.65f);
            Mark("seated");
            yield return Await("denied");
            Check(Trip.Seated,"host kept seat");
            yield return Until(()=>Trip.Moving && Trip.Travel>15,"departure",52);
            Mark("moving",Trip.RunStart.ToString("R",Invariant));
            yield return Await("caught");
            Check(game.PeerCount==2 && Trip.Seated,"late guest joined");
            session.Remove(int.Parse(Value("late.ready"),Invariant));
            yield return Await("removed");
            yield return Until(()=>game.PeerCount==1,"roster cleanup");
            Mark("pair");
        }

        IEnumerator Follow()
        {
            yield return Until(()=>Saw("こんにちは！"),"Japanese chat");
            Check(game.SetMuted(0,true),"mute");
            Mark("muted");
            yield return Await("sent");
            yield return new WaitForSecondsRealtime(.5f);
            Check(!Saw("muted sample"),"mute suppressed text");
            Check(game.SetMuted(0,false) && game.SetBlocked(0,true) && !game.MeetPeer(0),"block");
            Check(game.SendText("blocked sample"),"send while blocked");
            yield return Until(()=>Saw("blocked sample"),"filtered echo");
            Mark("blocked");
            yield return Await("filtered");
            Check(game.SetBlocked(0,false),"unblock");
            Mark("restored");
            yield return Until(()=>Saw("Platform 1"),"sanitized chat");
            yield return Await("passage");
            yield return Until(()=>game.MeetPeer(0) && Trip.InPassage,"meet in hall");
            var p=Trip.Hub.Position;
            float distance=Vector2.Distance(new Vector2(p.x,p.z),new Vector2(172,122));
            Check(distance>.5f && distance<1.1f,"placement "+p);
            Mark("met",distance.ToString("F2",Invariant)+" m");
            yield return Await("seated");
            BoardAndSit();
            yield return Until(()=>!Trip.Seated,"seat contention");
            Check(Trip.Riding && game.Online,"guest still onboard");
            Mark("denied");
            yield return Until(()=>Marked("pair") && game.PeerCount==1,"still paired",70);
        }

        IEnumerator Late()
        {
            yield return Until(()=>game.PeerCount==2 && Trip.Riding && Trip.Moving,"join in motion");
            double offset=Trip.RunStart-double.Parse(Value("moving"),Invariant);
            Check(Math.Abs(offset)<.05 && Trip.Travel>0 && !Trip.Seated && Trip.Next.Name=="東京","same service");
            Mark("caught",Trip.Travel.ToString("F1",Invariant)+" m");
            yield return Until(()=>!game.Online && game.PeerCount==0 && !Trip.Shared,"removed");
            float t=Trip.Time;
            yield return new WaitForSecondsRealtime(.3f);
            Check(game.Playing && Trip.Riding && Trip.Time>t,"continue offline");
            Mark("removed");
        }

        IEnumerator Arrival()
        {
            yield return Until(()=>Trip.Journeys==1 && Trip.Boarding,"arrival",90);
            Check(game.Online && Trip.Stop.Name=="東京" && Trip.Seated==(role=="host"),"same destination");
            if(Trip.Seated)Check(Trip.Use()==Action.Stand,"stand");
            Trip.Yaw=0;
            Trip.Walk(Vector2.up,Trip.Line.DoorNear(Trip.Feet.z)-Trip.Feet.z);
            Check(Trip.Use()==Action.Leave && !Trip.Riding,"exit");
            Mark(role+".arrived",Trip.Stop.Name);
        }
    }
}
