using System;
using System.Collections;
using System.Globalization;
using System.IO;
using System.Reflection;
using UnityEngine;

namespace Shiosai.NetworkLab
{
    // Local KCP exercises the same directory boundary that Steam fills in a real
    // room. Test files model only membership, owner election and coordination.
    public sealed class HandoffJourney : MonoBehaviour
    {
        const BindingFlags Private=BindingFlags.NonPublic|BindingFlags.Instance;
        string root,role;
        Journey game;
        RideSession net;
        bool crash,swap;
        static string Arg(string key)
        {
            var args=Environment.GetCommandLineArgs();
            int i=Array.IndexOf(args,key);
            return i>=0 && i+1<args.Length?args[i+1]:null;
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Launch()
        {
            var args=Environment.GetCommandLineArgs();
            string folder=Arg("-nsj-handoff"),passenger=Arg("-nsj-role");
            if(!Application.isBatchMode || !Directory.Exists(folder) || !Array.TrueForAll(
                new[]{"-noaudio","-nsj-offline","-nographics"},key=>Array.IndexOf(args,key)>=0))return;
            if(passenger=="first"?Array.IndexOf(args,"-nsj-host")<0:
                (passenger!="next" && passenger!="rider" && passenger!="removed") || Arg("-nsj-client")!="127.0.0.1")return;
            var lab=new GameObject("Local host handoff").AddComponent<HandoffJourney>();
            lab.root=folder;lab.role=passenger;
            lab.swap=Array.IndexOf(args,"-nsj-swap")>=0;
            lab.crash=Array.IndexOf(args,"-nsj-abrupt")>=0;
        }

        string FileAt(string name)=>Path.Combine(root,name);
        bool Seen(string name)=>File.Exists(FileAt(name));
        int Id(string user)=>int.Parse(File.ReadAllText(FileAt(user+".id")),CultureInfo.InvariantCulture);
        ulong User(string user)=>(ulong)(uint)Id(user)+1;
        void Mark(string name,string value="ok")
        {
            File.WriteAllText(FileAt(name+".tmp"),value);
            File.Move(FileAt(name+".tmp"),FileAt(name));
            Debug.Log($"Handoff • {name} {value}");
        }
        static void Expect(bool ok,string test)
        {
            if(!ok)throw new InvalidOperationException("Handoff assertion • "+test);
        }
        static IEnumerator Until(Func<bool> ok,string test,double limit=16)
        {
            double until=Time.realtimeSinceStartupAsDouble+limit;
            while(!ok())
            {
                Expect(Time.realtimeSinceStartupAsDouble<until,test);
                yield return null;
            }
        }

        sealed class LocalRoom : IRideDirectory
        {
            readonly HandoffJourney lab;
            readonly ulong successor,guest;
            public ulong Self {get;}
            public LocalRoom(HandoffJourney test)
            {
                lab=test;
                Self=lab.User(lab.role);
                successor=lab.User("next");
                guest=lab.swap?1:lab.User("rider");
            }
            public ulong Owner=>lab.Seen("vacant")?0:lab.Seen("elected")?successor:1;
            public bool Contains(ulong user)=>user==1 || user==successor || user==guest;
            // The second host has one invited guest. Original host connections
            // already had their synthetic identity assigned before the handoff.
            public ulong Identify(string address)=>lab.swap && Self==1?successor:guest;
            public string Address(ulong user)=>"127.0.0.1";
            public bool Ready(ulong user)=>user==1 || lab.Seen("listening");
            public void SetReady(bool ready)
            {
                if(ready && Self==successor)lab.Mark("listening");
            }
            public bool Transfer(ulong user)
            {
                if(Self!=1 || user!=successor)return false;
                lab.Mark("elected");
                return true;
            }
        }

        IEnumerator Start()
        {
            yield return Until(()=>game=FindAnyObjectByType<Journey>(),"game");
            yield return Until(()=>game.Online,"initial welcome");
            net=FindAnyObjectByType<RideSession>();
            Mark(role+".id",net.LocalId.ToString(CultureInfo.InvariantCulture));
            if(swap)
            {
                yield return Until(()=>Seen("next.id") && game.PeerCount==1,"pair");
                InstallDirectory();
                bool wasHost=role=="first";
                bool tokyo=game.InTokyo;
                if(wasHost)Board();
                else if(tokyo)game.Visit("T","大手町");
                var before=game.Trip;
                double run=tokyo?before.RunStart:0;
                Vector3 seat=tokyo?before.Feet:Vector3.zero;
                if(tokyo)
                {
                    Expect(before.Line.Code==(wasHost?"M":"T") && before.Shared,"different Tokyo services");
                    if(wasHost)
                    {
                        yield return Until(()=>game.Clock>49 && before.Moving && before.Seated,"moving host",65);
                        Mark("first.moving");
                        yield return Until(()=>Seen("next.ready"),"successor on Tozai");
                    }
                    else
                    {
                        Mark("next.ready");
                        yield return Until(()=>Seen("first.moving"),"Marunouchi departure",70);
                    }
                }
                double epoch=game.RailTime-game.Clock;
                float distance=tokyo?before.Travel:0;
                if(wasHost)
                {
                    yield return new WaitForSecondsRealtime(.7f);
                    int id=Id("next");
                    Expect(!game.GiveHost(id,User("next")+1),"reject stale identity");
                    Expect(game.GiveHost(id,User("next")),"transfer host");
                }
                yield return Until(()=>game.Recovering,"transfer started");
                yield return Until(()=>game.Online && game.PeerCount==1,"transfer finished",22);
                Expect(game.Hosting!=wasHost && game.SharedClock,"swapped roles");
                if(tokyo)
                {
                    Expect(game.InTokyo && game.Trip==before && before.Shared,"retain each Tokyo trip");
                    Expect(Math.Abs(game.RailTime-game.Clock-epoch)<.0001,"retain Tokyo timetable epoch");
                    if(wasHost)
                    {
                        Expect(before.Riding && before.Seated && (before.Feet-seat).sqrMagnitude<.0001f,
                            "former Tokyo host retained the same seat");
                        Expect(Math.Abs(before.RunStart-run)<.01 && before.Travel>distance,"same train advanced");
                    }
                    else Expect(before.Line.Code=="T","successor retained Tozai service");
                    Mark(role+".retained");
                }
                else if(wasHost)Expect(game.Rider.Riding && game.Rider.Seat==2,"former host retained seat");
                yield return new WaitForSecondsRealtime(.6f);
                Expect(game.SendText(role+" switched"),"chat with new host");
                var lines=(System.Collections.Generic.Queue<string>)typeof(Journey).GetField("lines",Private).GetValue(game);
                yield return Until(()=>string.Join(" ",lines).Contains(wasHost?"next switched":"first switched"),"restored chat");
                Mark(role+".switched");
            }
            else if(role=="removed")
            {
                yield return Until(()=>!game.Online && !game.Recovering,"removal");
                Mark("removed.passed");
            }
            else
            {
                if(role=="first")
                {
                    yield return Until(()=>game.PeerCount==3 && Seen("removed.id"),"three guests");
                    net.Remove(Id("removed"));
                }
                yield return Until(()=>Seen("removed.passed") && game.PeerCount==2,"roster");
                var exclusions=(RideExclusions)typeof(Journey).GetField("Excluded",Private).GetValue(game);
                Expect(exclusions.Contains(0,User("removed")),"removal propagated before handoff");
                InstallDirectory();
                if(role=="first")yield return Host();
                else yield return Survive(exclusions);
            }
            Mark(role+".finished");
            yield return Until(()=>Seen("finished"),"complete",140);
            Application.Quit();
        }

        void InstallDirectory()
        {
            typeof(Journey).GetField("roomOwner",Private).SetValue(game,1UL);
            typeof(Journey).GetField("directory",Private).SetValue(game,new LocalRoom(this));
        }

        IEnumerator Host()
        {
            yield return Until(()=>Seen("rider.waiting") && Seen("next.waiting"),"passengers",75);
            yield return new WaitForSecondsRealtime(.75f);
            if(crash)
            {
                Mark("kill");
                yield return Until(()=>false,"host should be terminated",5);
            }
            else
            {
                game.LeaveGroup();
                Expect(Seen("elected") && !game.Online && !game.SharedClock,"explicit transfer");
                Mark("left");
            }
        }

        void Board()
        {
            if(game.InTokyo)
            {
                game.Visit("M","大手町");
                var t=game.Trip;
                Expect(t.Use()==Action.Board,"Marunouchi boarding");
                for(int i=0;i<19;i++)t.Walk(Vector2.up,.1f);
                Expect(t.Use()==Action.Sit,"Marunouchi seat");
            }
            else
            {
                var r=game.Rider;
                r.Feet=Passenger.Machine;
                Expect(r.Use(game.Train)==Action.Buy,"ticket");
                r.Feet=new Vector3(Passenger.Gate,0,0);
                Expect(r.Use(game.Train)==Action.Enter,"gate");
                r.Feet=new Vector3(-3,0,0);
                Expect(r.Use(game.Train)==Action.Board,"Shiosai boarding");
                r.Feet=Line.Seat(2);
                Expect(r.Use(game.Train)==Action.Sit,"Shiosai seat");
            }
        }

        IEnumerator Survive(RideExclusions exclusions)
        {
            bool rider=role=="rider";
            if(rider)
            {
                Board();
                Expect(game.SetMuted(Id("next"),true),"mute successor");
            }
            else if(game.InTokyo)game.Visit("T","大手町");
            if(game.InTokyo)yield return Until(()=>game.Clock>49,"moving service",65);
            double epoch=game.RailTime-game.Clock,clock=game.Clock;
            var trip=game.Trip;
            double service=game.InTokyo?trip.RunStart:0;
            int seat=game.Rider.Seat;
            if(rider)game.Show(Page.Pause);
            Mark(role+".waiting");
            yield return Until(()=>game.Recovering,"detect loss");
            Expect(game.SharedClock && (!game.InTokyo || trip.Shared),"retain schedule");
            Expect(game.PeerCount==0,"clear stale avatars");
            game.SkipWait();
            yield return Until(()=>game.Online && game.PeerCount==1,"reconnected",24);
            Expect(game.Hosting!=rider && !game.Recovering,"correct authority");
            Expect(game.Clock>clock+1.5 && game.Clock-clock<20,"continuous group clock in menus");
            Expect(Math.Abs(game.RailTime-game.Clock-epoch)<.0001,"unchanged network epoch");
            Expect(exclusions.Contains(0,User("removed")),"exclusions transferred");
            if(rider)
            {
                Expect(game.Page==Page.Pause,"resume current menu");
                Expect(game.IsMuted(0),"muted identity retained under new connection ID");
                if(game.InTokyo)Expect(game.Trip==trip && trip.Seated && trip.Riding && trip.Travel>0 &&
                    Math.Abs(trip.RunStart-service)<.01,"same train and seat across lines");
                else Expect(game.Rider.Riding && game.Rider.Ticket && game.Rider.Seat==seat &&
                    game.Rider.Credits==2000-Passenger.Fare,"retain paid ticket and seat");
                game.Show(Page.Ride);
                Expect(game.SetMuted(0,false),"unmute successor");
                Mark("restored");
                yield return Until(()=>game.MeetPeer(0) || !game.InTokyo,"new host poses");
                if(game.InTokyo)Expect(game.Trip.Line.Code=="T","successor on other line");
                Mark("reunited");
            }
            else
            {
                if(game.InTokyo)Expect(game.Trip.Line.Code=="T","host did not teleport");
                yield return Until(()=>Seen("reunited"),"guest restored");
                yield return new WaitForSecondsRealtime(.4f);
                game.LeaveGroup();
                Mark("vacant");
                yield break;
            }
            yield return Until(()=>game.Recovering,"second handoff");
            if(!crash)
            {
                game.LeaveGroup();
                yield return new WaitForSecondsRealtime(2.6f);
            }
            else yield return Until(()=>!game.Recovering,"bounded owner wait",19);
            Expect(!game.Online && !game.SharedClock && game.Playing && game.PeerCount==0,"offline continuation");
            Expect(!game.InTokyo || !game.Trip.Shared,"leave shared timetable");
            double solo=game.Clock;
            yield return new WaitForSecondsRealtime(.4f);
            Expect(game.Clock>solo,"solo progress");
            Mark(crash?"timed-out":"cancelled");
        }
    }
}
