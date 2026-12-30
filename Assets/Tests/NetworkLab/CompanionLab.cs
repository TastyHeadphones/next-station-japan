using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using static Shiosai.CompanionState;

namespace Shiosai.NetworkLab
{
    [DefaultExecutionOrder(-1000)]
    public sealed partial class NetworkJourney
    {
        static bool NativeCompanion=>!Application.isBatchMode && Application.platform==RuntimePlatform.OSXPlayer &&
            Application.identifier=="jp.shiosai.companiontrial";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void GuardCompanionWindow()
        {
            if(!NativeCompanion)return;
            var args=System.Environment.GetCommandLineArgs();
            bool Has(string key)=>System.Array.IndexOf(args,key)>=0;
            string who=Arg("-nsj-role");
            if(!Has("-noaudio") || !Has("-nsj-offline") || !Has("-nsj-tokyo") ||
                !Has("-nsj-companion") || !Has("-nsj-companion-views") || Has("-nographics") ||
                Has("-nsj-platform") || Has("-nsj-platform-views") || Has("-nsj-river") || Has("-nsj-tickets") ||
                Has("-nsj-west") || !Directory.Exists(Arg("-nsj-lab")) ||
                !(who=="host" && Has("-nsj-host") && !Has("-nsj-client") ||
                  who=="guest" && Arg("-nsj-client")=="127.0.0.1" && !Has("-nsj-host")))
            {
                Application.Quit(2);
                return;
            }
            Application.logMessageReceived+=(message,stack,type)=>{
                if(type is LogType.Exception or LogType.Assert or LogType.Error)Application.Quit(3);
            };
            // Do not poll or inject input in either hidden test process.
            InputSystem.settings.updateMode=InputSettings.UpdateMode.ProcessEventsManually;
        }

        void Update()
        {
            if(exposures.Count>0)PollExposures();
            if(companionViews && (Time.realtimeSinceStartupAsDouble>225 || Marked("stop")))Application.Quit(4);
        }

        int companionRepaint=-1;
        void OnGUI()
        {
            if(!companionViews)return;
            if(Event.current.isMouse || Event.current.isKey || Event.current.type==EventType.ScrollWheel)Event.current.Use();
            if(Event.current.type==EventType.Repaint)companionRepaint=Time.frameCount;
        }

        // A camera render alone omits IMGUI. Only accept the real player's
        // composited backbuffer, after a repaint in this specific frame.
        IEnumerator CompanionFrame(string phase,Page page)
        {
            yield return new WaitForEndOfFrame();
            CaptureCompanionFrame(phase,page);
        }

        void CaptureCompanionFrame(string phase,Page page)
        {
            Check(companionViews && game.Silent && !NetworkVoice() && game.Online &&
                game.Page==page && game.ThirdPerson==(phase is "bench-seated" or "bench-thanks") && companionRepaint==Time.frameCount &&
                typeof(Journey).GetField("type",PrivateField).GetValue(game)!=null,
                "companion IMGUI did not render "+phase);
            var frame=RenderTexture.GetTemporary(Screen.width,Screen.height,0,RenderTextureFormat.ARGB32,
                RenderTextureReadWrite.sRGB);
            try
            {
                ScreenCapture.CaptureScreenshotIntoRenderTexture(frame);
                Check(frame && frame.width==Screen.width && frame.height==Screen.height,"companion backbuffer "+phase);
                QueueExposure(phase,ref frame,true);
            }
            finally {if(frame)RenderTexture.ReleaseTemporary(frame);}
        }

        IEnumerator CompanionView(string phase,Page page)
        {
            for(int i=0;i<5;i++)yield return null;
            bool completed=false;
            IEnumerator Capture()
            {
                yield return CompanionFrame(phase,page);
                completed=true;
            }
            StartCoroutine(Capture());
            yield return Until(()=>completed,"no end-of-frame IMGUI capture "+phase,12);
        }

        // Read the actual remote model and network pose. These checks keep the
        // two processes independent of the files that merely synchronize actions.
        bool CompanionPose(int id,float z)
        {
            var peers=(IDictionary)typeof(Journey).GetField("peers",PrivateField).GetValue(game);
            var peer=peers[id];
            if(peer==null || game.TicketRiders(2)!=2)return false;
            var type=peer.GetType();
            var pose=(Pose)type.GetField("Pose").GetValue(peer);
            var model=(Commuter)type.GetField("Model").GetValue(peer);
            Vector3 expected=new(-3.98f,0,z);
            return pose.id==id && !pose.riding && pose.ticket==2 && pose.direction==-1 && pose.stop==Trip.Index &&
                TokyoPresence.Line(game.Network1980,pose)==Trip.Line &&
                Time.unscaledTime-(float)type.GetField("SeenAt").GetValue(peer)<1.5f &&
                (bool)type.GetField("Visible").GetValue(peer) && model!=null &&
                model.Body && model.Body.gameObject.activeInHierarchy &&
                Vector3.Distance(game.World(pose),expected)<.015f && Vector3.Distance(model.Body.position,expected)<.015f;
        }

        // A locally hidden avatar alone would pass even if the server kept
        // sending both players each other's route and precise coordinates.
        bool CompanionGone(int id,int ticket=2)
        {
            var peers=(IDictionary)typeof(Journey).GetField("peers",PrivateField).GetValue(game);
            var peer=peers[id];
            if(peer==null || game.TicketRiders(ticket)!=1)return false;
            var type=peer.GetType();
            var model=(Commuter)type.GetField("Model").GetValue(peer);
            return (bool)type.GetField("Seen").GetValue(peer) &&
                Time.unscaledTime-(float)type.GetField("SeenAt").GetValue(peer)>=4 &&
                !(bool)type.GetField("Visible").GetValue(peer) && model!=null &&
                model.Body && !model.Body.gameObject.activeInHierarchy;
        }

        IEnumerator QuickExchange(int id,string key,byte signal)
        {
            bool seated=key=="bench-thanks";
            string other=role=="host"?"guest":"host";
            var roster=(IDictionary)typeof(Journey).GetField("peers",PrivateField).GetValue(game);
            var peer=roster[id];
            var model=(Commuter)peer.GetType().GetField("Model").GetValue(peer);
            var jacket=model.Body.Find("Hips/Jacket");
            var hand=jacket.GetChild(2).Find("RightHand");
            Check(game.Video.Motion>0 && game.CompanionVisible && Trip.Seated==seated,"available quick gesture");
            var poseField=peer.GetType().GetField("Pose");
            var seenField=peer.GetType().GetField("SeenAt");
            Pose Current()=>(Pose)poseField.GetValue(peer);
            float Age()=>Time.unscaledTime-(float)seenField.GetValue(peer);
            bool Resting()=>!game.MySignalWave && !game.SignalWaveFor(id) &&
                game.MyThankYou==0 && game.ThankYouFor(id)==0;
            var lines=(System.Collections.Generic.Queue<string>)typeof(Journey).GetField("lines",PrivateField).GetValue(game);
            var mine=(string)typeof(Journey).GetField("localLabel",PrivateField).GetValue(game);
            var theirs=((Introduction)peer.GetType().GetField("Info").GetValue(peer)).name;
            string message=game.Text[QuickChat.Key(signal)];
            Check(mine!=null && theirs!=null && mine!=theirs,"distinct greeting labels");

            IEnumerator Turn(bool send,bool receive,string barrier)
            {
                // An old stationary packet and the first one after a pause
                // do not demonstrate a continuous stream. Finish pending
                // captures before signaling readiness to the other end.
                uint last=Current().sequence;
                float previousSeen=float.NegativeInfinity;
                int fresh=0;
                bool Ready()
                {
                    var p=Current();
                    if(!RideSession.Newer(p.sequence,last))return false;
                    last=p.sequence;
                    float seen=(float)seenField.GetValue(peer);
                    if(seen-previousSeen>=.35f)fresh=0;
                    previousSeen=seen;
                    fresh=exposures.Count==0 && Resting() && Age()>=0 && Age()<.2f && game.CompanionVisible &&
                        !p.wave && !p.walking && !p.reading && p.seat==(seated?1:-1)?fresh+1:0;
                    return fresh>=2;
                }
                yield return Until(Ready,"resting partner before "+barrier+key,5);
                // The second thanks has the same words as the first. Only a
                // newly enqueued localized line from the expected sender counts.
                var prior=lines.ToArray();
                bool Received(string text)
                {
                    foreach(var line in lines)
                        if(line==text && !System.Array.Exists(prior,old=>ReferenceEquals(line,old)))return true;
                    return false;
                }
                string ownLine=mine+"   "+message,peerLine=theirs+"   "+message;
                float before=jacket.localEulerAngles.x;
                string flag=".quick."+barrier+"."+key;
                Mark(role+flag,barrier=="reply"?"rest "+Time.frameCount.ToString(Invariant):"ready");
                yield return Until(()=>Marked(other+flag),"partner "+barrier+" for "+key,15);
                if(send)Check(game.SendSignal(signal),"send "+key);

                bool echo=false,seen=false;
                float peakOwn=0,peakPeer=0,peakMotion=0,maxAge=0;
                double start=Time.realtimeSinceStartupAsDouble;
                while(true)
                {
                    var pose=Current();
                    float own=signal==7?game.MyThankYou:(game.MySignalWave?1:0);
                    float remote=signal==7?game.ThankYouFor(id):(game.SignalWaveFor(id)?1:0);
                    float movement=signal==7?Mathf.DeltaAngle(before,jacket.localEulerAngles.x):hand.position.y-jacket.position.y;
                    float age=Age();
                    peakOwn=Mathf.Max(peakOwn,own);
                    peakPeer=Mathf.Max(peakPeer,remote);
                    peakMotion=Mathf.Max(peakMotion,movement);
                    maxAge=Mathf.Max(maxAge,age);
                    // A quick greeting stays local to recipients of the chat.
                    // A manual wave in the network pose cannot pass this check.
                    if(pose.wave || Trip.Seated!=seated || pose.seat!=(seated?1:-1) ||
                        !game.CompanionVisible || !model.Body.gameObject.activeInHierarchy)
                        Check(false,$"gesture context {key} frame={Time.frameCount} dt={Time.unscaledDeltaTime:F3} "+
                            $"age={age:F3} maxAge={maxAge:F3} seq={pose.sequence} seats={Trip.Seated}/{pose.seat} "+
                            $"wave={pose.wave} visible={game.CompanionVisible} active={model.Body.gameObject.activeInHierarchy}");
                    bool mineArrived=Received(ownLine),theirsArrived=Received(peerLine);
                    Check((send || !mineArrived && own==0) && (receive || !theirsArrived && remote==0),
                        "unsolicited gesture "+key);
                    if(!echo && mineArrived && own>.81f)
                    {
                        echo=true;
                        Mark(role+".quick.echo."+key,string.Format(Invariant,"{0} {1:R}",Time.frameCount,own));
                    }
                    if(!seen && theirsArrived && remote>.81f && movement>(signal==7?(seated?3:8):.24f))
                    {
                        seen=true;
                        Mark(role+".quick.peer."+key,string.Format(Invariant,"{0} {1:R} {2:R} {3:R} {4}",
                            Time.frameCount,remote,movement,age,pose.sequence));
                        if(companionViews)yield return CompanionFrame(key,Page.Ride);
                    }
                    if(echo==send && seen==receive)break;
                    if(Time.realtimeSinceStartupAsDouble-start>=4)
                        Check(false,$"{key} {barrier} echo={echo} peer={seen} text={mineArrived}/{theirsArrived} "+
                            $"peaks={peakOwn:F3}/{peakPeer:F3} motion={peakMotion:F3} maxAge={maxAge:F3} seq={pose.sequence}");
                    yield return null;
                }
                Check(Saw(message),"translated "+key);
                yield return Until(Resting,"gesture returns to rest "+key,6);
            }

            // Standing exchanges overlap freely. On the bench the guest
            // waits for the host's bow to finish before returning it. The
            // two clients must each observe the other actor's actual motion.
            yield return Turn(!seated || role=="host",!seated || role=="guest","ready");
            if(seated)yield return Turn(role=="guest",role=="host","reply");
            Mark(role+".quick."+key,"echo peer local-only");
            yield return Until(()=>Marked(other+".quick."+key),"partner finished "+key,6);
            yield return new WaitForSecondsRealtime(.34f);
        }

        IEnumerator QuickGreetings(int id)
        {
            if(companionViews)
            {
                game.Show(Page.Signals);
                var language=typeof(Words).GetProperty("Current");
                int original=game.Text.Current;
                try
                {
                    yield return CompanionView("quick",Page.Signals);
                    if(role=="host")
                        for(int i=1;i<Words.Codes.Length;i++)
                        {
                            language.SetValue(game.Text,i);
                            yield return CompanionView("quick-"+Words.Codes[i],Page.Signals);
                        }
                }
                finally{language.SetValue(game.Text,original);}
                game.Show(Page.Ride);
                yield return new WaitForSecondsRealtime(.4f);
            }
            yield return QuickExchange(id,"hello",1);
            yield return QuickExchange(id,"thanks",7);
        }

        IEnumerator Companions()
        {
            bool host=role=="host";
            string other=host?"guest":"host";
            yield return Until(()=>game.PeerCount==1 && Marked(other+".ready"),"companion pair",45);
            int id=int.Parse(Value(other+".ready"),Invariant);
            if(companionViews)
            {
                game.Coat=host?1:2;
                game.Style=host?0:5;
                var peers=(IDictionary)typeof(Journey).GetField("peers",PrivateField).GetValue(game);
                object peer=peers[id];
                var field=peer.GetType().GetField("Info");
                var info=(Introduction)field.GetValue(peer);
                info.name=host?"Ren":"Aki";
                field.SetValue(peer,info);
            }
            Check(id!=session.LocalId && game.StartTicket(2),"start two independent Tōkyō–Hibiya tickets");
            var trip=Trip;
            var ticket=game.CurrentTicket;
            float z=host?-1:7;
            Trip.Yaw=host?180:0;
            Trip.Walk(Vector2.up,Mathf.Abs(Trip.Feet.z-z));
            Trip.Yaw=host?0:180;
            Trip.Pitch=6;

            void Unchanged()
            {
                Check(game.Silent && !NetworkVoice() && game.Online && game.PeerCount==1 && Trip.Shared &&
                    Trip==trip && game.CurrentTicket==ticket && game.TicketActive && ticket.Ticket.Ordinal==2 &&
                    ticket.Phase==TransferPhase.BoardFirst && Trip.Line.Code=="M" && Trip.Stop.Name=="東京" &&
                    Trip.Direction==-1 && !Trip.Riding && Vector3.Distance(Trip.Feet,new(-3.98f,0,z))<.015f,
                    "companion interaction moved a passenger or lost ticket 2 at "+Trip.Feet);
            }

            IEnumerator State(string phase,CompanionState expected)
            {
                bool paired=expected==Paired;
                bool panel=phase is "roster" or "invitation" or "paired";
                bool capture=companionViews && (panel || phase is "hud" or "walking");
                bool Matches()=>game.CompanionStatus==expected && game.CompanionId==(expected==None?-1:id) &&
                    game.CompanionVisible==paired && (phase=="blocked"?CompanionGone(id):CompanionPose(id,6-z));
                yield return Until(Matches,"companion "+phase+" expected "+expected,20);
                Unchanged();
                if(panel)Check(game.OpenCompanions() && game.Page==Page.Together,"open companion panel "+phase);
                if(capture)yield return CompanionView(phase,panel?Page.Together:Page.Ride);
                if(panel)game.Show(Page.Ride);
                yield return Until(Matches,"companion panel preserved "+phase,10);
                Unchanged();
                if(phase=="blocked")
                {
                    Check(!game.MeetPeer(id),"blocked location cannot be joined");
                    Mark(role+".privacy.hidden","hidden meet=0 tickets=1");
                }
                if(phase=="unblocked")Mark(role+".privacy.restored","visible tickets=2");
                string key=".companion."+phase;
                Mark(role+key,string.Format(Invariant,"{0} peer={1} visible={2} ticket={3} z={4:F2}",
                    game.CompanionStatus,game.CompanionId,game.CompanionVisible?1:0,ticket.Ticket.Ordinal,Trip.Feet.z));
                yield return Until(()=>Marked(other+key),"companion partner "+phase,30);
            }

            IEnumerator Invite(bool fromHost,string phase)
            {
                if(host==fromHost)Check(game.RequestCompanion(id),"send invitation "+phase);
                yield return State(phase,host==fromHost?Sent:Received);
            }

            yield return State("roster",None);
            yield return Invite(true,"invitation");
            if(!host)Check(game.EndCompanion(),"decline invitation");
            yield return State("declined",None);
            // The declined sender is on cooldown. The recipient can opt in
            // immediately by sending an independent invitation in reverse.
            yield return Invite(false,"reverse");
            if(host)Check(game.AcceptCompanion(),"accept reverse invitation");
            yield return State("paired",Paired);
            yield return State("hud",Paired);
            for(int i=0;i<20;i++)
            {
                Trip.Walk(Vector2.up,.1f);
                z+=host?.1f:-.1f;
                Unchanged();
                Check(game.CompanionStatus==Paired && game.CompanionId==id,"paired during walk");
                yield return new WaitForSecondsRealtime(.04f);
            }
            yield return State("walking",Paired);
            bool gestures=System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-nsj-bench")>=0;
            if(gestures)yield return QuickGreetings(id);

            if(host)Check(game.SetMuted(id,true),"mute revokes pairing");
            yield return State("muted",None);
            if(gestures)
            {
                if(!host)
                {
                    Check(game.SendSignal(8),"send farewell to muted room");
                    yield return Until(()=>game.MySignalWave,"farewell echoed");
                    Mark("guest.quick.goodbye","echo");
                }
                else
                {
                    yield return Until(()=>Marked("guest.quick.goodbye"),"farewell sent");
                    double end=Time.unscaledTimeAsDouble+1.9;
                    while(Time.unscaledTimeAsDouble<end)
                    {
                        Check(!game.SignalWaveFor(id) && !Saw(game.Text["goodbye"]),"muted gesture remains hidden");
                        yield return null;
                    }
                    Mark("host.quick.goodbye","muted");
                }
                yield return Until(()=>Marked("host.quick.goodbye"),"no gesture through mute");
            }
            if(host)Check(game.SetMuted(id,false),"unmute");
            yield return State("unmuted",None);
            // The revoker can initiate again after restoring consent. Leave
            // room for the independent sender rate limit on a busy machine.
            yield return new WaitForSecondsRealtime(3);
            yield return Invite(true,"renew");
            if(!host)Check(game.AcceptCompanion(),"accept after unmute");
            yield return State("renewed",Paired);
            if(!host)Check(game.SetBlocked(id,true),"block revokes pairing");
            yield return State("blocked",None);
            if(!host)Check(game.SetBlocked(id,false),"unblock");
            yield return State("unblocked",None);
            yield return new WaitForSecondsRealtime(3);
            yield return Invite(false,"again");
            if(host)Check(game.AcceptCompanion(),"accept after unblock");
            yield return State("accepted",Paired);
            if(!host)Check(game.EndCompanion(),"end pairing voluntarily");
            yield return State("ended",None);
            yield return PairTrip(id);
        }

        // A stalled player can be missing an update while the other player
        // encodes a PNG. Only wait on raw packet age or the previous service.
        // Never poll until the public UI happens to give the desired answer.
        IEnumerator Opening(int id,IDictionary passengers)
        {
            var ticket=game.CurrentTicket;
            var peer=passengers[id];
            Check(peer!=null && ticket.Ticket.Ordinal==11,"ticket 11 boarding peer");
            var seenAt=peer.GetType().GetField("SeenAt");
            var pose=peer.GetType().GetField("Pose");
            double start=Trip.RunStart,deadline=Time.realtimeSinceStartupAsDouble+12;
            int held=0;
            while(true)
            {
                if(companionViews)yield return new WaitForEndOfFrame();
                var p=(Pose)pose.GetValue(peer);
                float age=Time.unscaledTime-(float)seenAt.GetValue(peer);
                var me=TokyoPresence.Describe(Trip);
                string detail=$"door frame={Time.frameCount} repaint={companionRepaint} seq={p.sequence} age={age:F4} "+
                    $"ticket={game.CompanionTicket}/{p.ticket} lost={game.CompanionSignalLost} cue={game.Connection} "+
                    $"track={game.ConnectionTrack} run={me.arrival:F4}/{p.arrival:F4} remaining={Trip.Remaining:F2}";
                Check(Time.realtimeSinceStartupAsDouble<deadline && game.Silent && !NetworkVoice() &&
                    game.Online && game.Page==Page.Ride && game.PeerCount==1 && game.CompanionStatus==Paired &&
                    game.CompanionId==id && passengers[id]==peer && p.id==id && p.ticket==11 &&
                    game.CurrentTicket==ticket && ticket.Phase==TransferPhase.BoardFirst &&
                    Trip.Shared && Trip.Boarding && Trip.Prompt==Action.Board && Trip.Remaining>5 &&
                    System.Math.Abs(me.arrival-start)<.05 && Journey.AtTicketStart(ticket.Ticket,me) &&
                    Journey.AtTicketStart(ticket.Ticket,p) && float.IsFinite(age) && age>=0,detail);
                bool live=age<1.5f;
                bool same=TokyoPresence.SameTrain(me,p) && System.Math.Abs(start-p.arrival)<.05;
                Check(same || System.Math.Abs(start-p.arrival-Trip.Line.Timetable.Interval)<.05,detail);
                if(!live)
                    Check(game.CompanionSignalLost && !game.CompanionVisible && game.CompanionTicket==0 &&
                        game.TicketRiders(11)==1 && game.Connection==DepartureCue.None && game.ConnectionTrack==0 &&
                        game.CompanionStatusKey==null && game.TicketPlatform==PlatformCue.Hold &&
                        game.SuppressDoorPrompt && game.CanBoardSeparately,"unsafe stale "+detail);
                else if(same)
                {
                    Check(!game.CompanionSignalLost && game.CompanionVisible && game.CompanionTicket==11 &&
                        game.TicketRiders(11)==2 && game.Connection==DepartureCue.Board && game.ConnectionTrack==4 &&
                        game.CompanionStatusKey=="pairReady" && game.TicketPlatform==PlatformCue.Board &&
                        !game.SuppressDoorPrompt && !game.CanBoardSeparately,"unconfirmed "+detail);
                    if(companionViews)CaptureCompanionFrame("doors",Page.Ride);
                    Mark(role+".pair.opening",string.Format(Invariant,"{0} {1} {2} {3:R} {4:R} {5:R} {6} {7} {8} {9}",
                        p.ticket,game.ConnectionTrack,game.Connection,start,p.arrival,age,p.sequence,Time.frameCount,
                        companionViews?companionRepaint:-1,held));
                    yield break;
                }
                if(held++==0)Debug.Log("Journey lab • awaiting live "+detail);
                yield return null;
            }
        }

        // Native frame stalls can span a signal timeout. Observe the real
        // preview every frame, including the frame after capture. Never use
        // the expired panel as a translated confirmation or revive its consent.
        IEnumerator BenchTicketReview(int id,IDictionary passengers)
        {
            var original=game.CurrentTicket;
            var place=Trip;
            var feet=Trip.Feet;
            var peer=passengers[id];
            var seenField=peer.GetType().GetField("SeenAt");
            var poseField=peer.GetType().GetField("Pose");
            var previewField=typeof(Journey).GetField("pairPreview",PrivateField);
            var shownField=typeof(Journey).GetField("shownStart",PrivateField);
            var pair=(CompanionLink)typeof(Journey).GetField("companion",PrivateField).GetValue(game);
            uint token=pair.Token;
            var card=previewField.GetValue(game);
            var ticket=(TransferTicket)card.GetType().GetField("Ticket").GetValue(card);
            bool Flag(string key)=>(bool)card.GetType().GetField(key).GetValue(card);
            bool Unmoved()=>game.Page==Page.Together && game.CurrentTicket==original && game.TicketActive &&
                original.Ticket.Ordinal==2 && Trip==place && Trip.Feet==feet;
            float previous=(float)seenField.GetValue(peer);
            int reviews=0;
            uint rejected=0;
            bool restoring=false;
            double deadline=Time.realtimeSinceStartupAsDouble+29; // guest's existing 30 s barrier
            var language=typeof(Words).GetProperty("Current");
            for(int i=1;i<=Words.Codes.Length;i++)
            {
                bool last=i==Words.Codes.Length;
                string phase=last?"confirm":"ticket-"+Words.Codes[i];
                language.SetValue(game.Text,last?0:i);
                int painted=0;
                bool captured=false;
                uint pictured=0;
                while(true)
                {
                    yield return null;
                    yield return new WaitForEndOfFrame();
                    var p=(Pose)poseField.GetValue(peer);
                    float seen=(float)seenField.GetValue(peer),age=Time.unscaledTime-seen;
                    // See() checks the previous timestamp before assigning a
                    // new one. The first frame after a gap can already be fresh.
                    bool gap=!CompanionLink.Fresh(previous,Time.unscaledTime,true);
                    bool ready=game.CanStartTogether,expired=Flag("Expired"),left=Flag("Left");
                    bool shown=(bool)shownField.GetValue(game);
                    string detail=$"{phase} frame={Time.frameCount} seq={p.sequence} age={age:F3} "+
                        $"priorAge={Time.unscaledTime-previous:F3} offered={game.CompanionTicket}/{p.ticket} "+
                        $"expired={expired} left={left} ready={ready} shown={shown} reviews={reviews}";
                    previous=seen;
                    Check(Time.realtimeSinceStartupAsDouble<deadline && Unmoved() && game.Online &&
                        game.Silent && !NetworkVoice() && passengers[id]==peer && game.CompanionId==id &&
                        pair.State==Paired && token!=0 && pair.Token==token && previewField.GetValue(game)==card &&
                        ticket.Ordinal==11 && p.id==id && p.ticket==11 && Journey.AtTicketStart(ticket,p) &&
                        !left && age>=0 && float.IsFinite(age) && companionRepaint==Time.frameCount,
                        "unchanged shared ticket "+detail);
                    if(restoring || gap)
                    {
                        Check(expired && !ready && !shown,"expired confirmation still enabled "+detail);
                        if(!restoring)
                        {
                            Check(!game.StartTogether() && Unmoved(),"expired ticket accepted "+detail);
                            Check(++reviews<=2,"repeated signal gaps "+detail);
                            rejected=p.sequence;
                            restoring=true;
                            Mark("host.review.rejected"+reviews,detail);
                            continue;
                        }
                        if(!RideSession.Newer(p.sequence,rejected) || age>=.35f)continue;
                        Check(game.CompanionTicket==11 && !game.CompanionSignalLost && !game.StartTogether() &&
                            Unmoved(),"old consent revived on signal return "+detail);
                        typeof(Journey).GetMethod("Back",PrivateField).Invoke(game,null);
                        Check(Unmoved() && game.ViewCompanionTicket(11) && game.CanStartTogether &&
                            previewField.GetValue(game)!=card,"explicit ticket review "+detail);
                        card=previewField.GetValue(game);
                        restoring=false;
                        painted=0;
                        continue;
                    }
                    Check(!expired && ready && shown && game.CompanionTicket==11 && !game.CompanionSignalLost,
                        "invalid live confirmation "+detail);
                    if(++painted<5 || last && !Marked("guest.pair.confirm"))continue;
                    if(!captured)
                    {
                        Debug.Log("Journey lab • ticket review "+detail);
                        CaptureCompanionFrame(phase,Page.Together);
                        pictured=p.sequence;
                        captured=true;
                        if(!last)break;
                        continue; // check again after the final frame
                    }
                    if(!RideSession.Newer(p.sequence,pictured) || age>=.35f)continue;
                    Mark("host.pair.confirm",$"ticket={original.Ticket.Ordinal} partner={game.CompanionTicket} page={game.Page}");
                    bool accepted=game.StartTogether();
                    bool repeated=game.StartTogether();
                    Check(accepted && !repeated,"explicit single opt-in "+detail+
                        $" first={accepted} second={repeated}");
                    Mark("host.review.accepted","first=True second=False "+detail);
                    yield break;
                }
            }
        }

        // Invite in reverse after the prior link ended. The guest leads a
        // new trip. The host must positively choose a second, independent
        // ticket. Files only order actions, never tell a player where to go.
        IEnumerator PairTrip(int id)
        {
            bool host=role=="host";
            string other=host?"guest":"host";
            var args=System.Environment.GetCommandLineArgs();
            bool gap=System.Array.IndexOf(args,"-nsj-signal-gap")>=0;
            bool boardGap=System.Array.IndexOf(args,"-nsj-board-gap")>=0;
            bool bench=System.Array.IndexOf(args,"-nsj-bench")>=0;
            Check(!bench || !gap,"bench uses an uninterrupted boarding");
            Check(!boardGap || gap,"independent boarding requires the relay interruption");
            var original=game.CurrentTicket;
            var place=Trip;
            var passengers=(IDictionary)typeof(Journey).GetField("peers",PrivateField).GetValue(game);
            Pose Partner()
            {
                var p=passengers[id];
                return (Pose)p.GetType().GetField("Pose").GetValue(p);
            }
            IEnumerator Barrier(string step,bool capture=false)
            {
                Check(game.Silent && !NetworkVoice() && game.CompanionStatus==Paired &&
                    game.Online && game.TicketActive && game.CompanionId==id,"paired during "+step);
                if(step=="doors")
                {
                    // Publish the existing barrier in the exact frame we checked and captured.
                    var check=Opening(id,passengers);
                    while(check.MoveNext())yield return check.Current;
                }
                else if(capture && companionViews)yield return CompanionView(step,game.Page);
                string key=".pair."+step;
                Mark(role+key,$"ticket={game.CurrentTicket.Ticket.Ordinal} partner={game.CompanionTicket} page={game.Page}");
                yield return Until(()=>Marked(other+key),"pair partner "+step,30);
            }
            yield return new WaitForSecondsRealtime(3);
            if(!host)Check(game.RequestCompanion(id),"request ticket pair");
            else
            {
                yield return Until(()=>game.CompanionStatus==Received,"receive ticket pair");
                Check(game.AcceptCompanion(),"consent to ticket pair");
            }
            yield return Until(()=>game.CompanionStatus==Paired && game.CompanionTicket==2,"pair ready");
            yield return Barrier("ready");

            if(bench)
            {
                if(host)
                {
                    // Hold a real roster confirmation open while the guest
                    // starts another trip. No test packet supplies a location.
                    game.Show(Page.Together);
                    typeof(Journey).GetMethod("ChooseMeeting",PrivateField).Invoke(game,new[]{passengers[id]});
                    Check(typeof(Journey).GetField("meetingTarget",PrivateField).GetValue(game)!=null &&
                        game.CurrentTicket==original && Trip==place,"preview ticket 2 without moving");
                    if(companionViews)yield return CompanionView("meet",Page.Together);
                }
                yield return Barrier("meeting");
            }
            if(!host)Check(game.StartTicket(13),"guest chooses Otemachi");
            if(host)
            {
                yield return Until(()=>game.CompanionTicket==13,"see Otemachi ticket");
                if(bench)
                {
                    Check(typeof(Journey).GetField("meetingTarget",PrivateField).GetValue(game)==null &&
                        !(bool)typeof(Journey).GetMethod("ConfirmMeeting",PrivateField).Invoke(game,null) &&
                        game.Page==Page.Together && game.CurrentTicket==original && Trip==place &&
                        game.TicketActive && Trip.Stop.Name=="東京","changed meeting preserves ticket 2 in Tokyo");
                    if(companionViews)
                    {
                        for(int i=0;i<Words.Codes.Length;i++)
                        {
                            typeof(Words).GetProperty("Current").SetValue(game.Text,i);
                            yield return CompanionView(i==0?"moved":"moved-"+Words.Codes[i],Page.Together);
                        }
                        typeof(Words).GetProperty("Current").SetValue(game.Text,0);
                    }
                    Mark("host.meeting.held","ticket=2 partner=13 stayed=Tokyo");
                }
                Check(game.OpenCompanions() && game.ViewCompanionTicket(13) && game.CanStartTogether,
                    "inspect first offer at Otemachi");
            }
            yield return Barrier("review");
            if(!host)Check(game.StartTicket(11),"guest changes to Suidobashi");
            if(host)
            {
                yield return Until(()=>game.CompanionTicket==11,"see guest ticket change");
                Check(!game.StartTogether() && game.CurrentTicket==original && Trip==place,
                    "stale preview must preserve the host's ticket and location");
            }
            yield return Barrier("expired",true);
            if(host)Check(game.OpenCompanions(),"return to card");
            else Check(game.OpenCompanions(),"guest can still see the host's original ticket");
            yield return Barrier("offer",true);
            if(host)
            {
                Check(game.ViewCompanionTicket(11) && game.CanStartTogether && game.CurrentTicket==original,
                    "inspect guest's ticket");
                typeof(Journey).GetMethod("Back",PrivateField).Invoke(game,null);
                Check(!game.StartTogether() && Trip==place && game.CurrentTicket==original &&
                    game.Page==Page.Together,"cancel keeps ticket");
                Check(game.ViewCompanionTicket(11) && game.CanStartTogether,"reopen shared route");
                if(companionViews && !bench)
                {
                    for(int i=1;i<Words.Codes.Length;i++)
                    {
                        typeof(Words).GetProperty("Current").SetValue(game.Text,i);
                        yield return CompanionView("ticket-"+Words.Codes[i],Page.Together);
                    }
                    typeof(Words).GetProperty("Current").SetValue(game.Text,0);
                }
            }
            else
            {
                game.Show(Page.Ride);
                Trip.Yaw=Trip.Side>0?-29:29;
            }
            var before=Trip;
            if(host && bench && companionViews)yield return BenchTicketReview(id,passengers);
            else
            {
                yield return Barrier("confirm",true);
                if(host)Check(game.StartTogether() && !game.StartTogether(),"explicit single opt-in");
            }
            yield return Until(()=>game.CompanionTicket==11 && game.CompanionVisible &&
                game.TicketRiders(11)==2 && game.TicketRiders(2)==0,"meeting on the first platform");
            var t=game.CurrentTicket.Ticket;
            var local=TokyoPresence.Describe(Trip);
            Check(game.Page==Page.Ride && (Trip!=before)==host && t.Ordinal==11 &&
                Trip.Shared && Trip.Stop.Name=="水道橋" && Journey.AtTicketStart(t,local) &&
                Journey.AtTicketStart(t,Partner()) && Vector3.Distance(local.feet,Partner().feet)>.85f &&
                Trip.DoorGap<1.38f && game.CurrentTicket.Phase==TransferPhase.BoardFirst,"separate places by the same door");
            if(companionViews)
            {
                var delta=Partner().feet-Trip.Feet;
                Trip.Yaw=Mathf.Atan2(delta.x,delta.z)*Mathf.Rad2Deg;
                Trip.Pitch=5;
            }
            yield return Barrier("platform",true);
            if(companionViews){Trip.Yaw=Trip.Side>0?-51:51;Trip.Pitch=1;}
            // Wait for an actual scheduled opening, including the next
            // departure if too little time remains to board both people.
            if(host)
            {
                yield return Until(()=>Trip.Boarding && Trip.Time<Trip.Dwell-(gap?16:11),"shared departure",146);
                Mark("host.doors");
            }
            else yield return Until(()=>Marked("host.doors") && Trip.Boarding,"joint departure",150);
            Check(Trip.Prompt==Action.Board,"door in reach");
            yield return Barrier("doors",true);
            if(gap)
            {
                var ticket=game.CurrentTicket;
                var start=Trip.RunStart;
                var edge=Trip.Feet;
                var remote=Partner();
                bool inside=false;
                // Test a real interruption of the local network. Do not write
                // to the peer, passenger clock, timetable or motion buffer.
                bool SameRoom()=>game.Online && game.CompanionStatus==Paired && game.CompanionId==id &&
                    game.PeerCount==1 && game.CurrentTicket==ticket && ticket.Ticket.Ordinal==11 &&
                    Trip.Shared && Trip.Boarding && Trip.Index==t.Origin && Trip.Line==t.First &&
                    System.Math.Abs(Trip.RunStart-start)<.05 && game.Silent && !NetworkVoice();
                bool Held()=>SameRoom() && game.CompanionSignalLost && !game.CompanionVisible &&
                    game.CompanionStatusKey==null && game.CompanionArrival<0 && !game.LetTrainPass &&
                    game.Connection==DepartureCue.None && game.ConnectionTrack==0 && game.CompanionTicket==0 &&
                    game.SuppressDoorPrompt && game.TicketRiders(11)==1 && Trip.Riding==inside &&
                    (inside ? Trip.Prompt==Action.Leave && ticket.Phase==TransferPhase.RideFirst &&
                        game.TicketPlatform==PlatformCue.None && !game.CanBoardSeparately :
                        Trip.Prompt==Action.Board && ticket.Phase==TransferPhase.BoardFirst &&
                        game.TicketPlatform==PlatformCue.Hold && game.CanBoardSeparately && Trip.Feet==edge);
                bool Ready()=>SameRoom() && Trip.Prompt==Action.Board && game.CompanionVisible && !game.CompanionSignalLost &&
                    game.TicketRiders(11)==2 && game.CompanionTicket==11 && game.TicketPlatform==PlatformCue.Board &&
                    game.Connection==DepartureCue.Board && !game.CanBoardSeparately && !game.SuppressDoorPrompt;
                yield return Until(Held,"wait for a new companion position",5);
                if(companionViews)yield return CompanionView("signal",Page.Ride);
                Check(Held() && !game.MeetPeer(id),"old marker cannot be used");
                Mark(role+".gap.signal","held");
                if(boardGap)
                {
                    yield return Until(()=>Marked(other+".gap.signal"),"both riders lost updates",3);
                    Check(Held(),"choice remains available while disconnected");
                    if(host)
                    {
                        Check(game.CanBoardSeparately && Trip.Use()==Action.Board,"board separately at open door");
                        inside=true;
                        Trip.Yaw=Trip.Side*90;
                    }
                    else
                    {
                        // Face our own open door. No missing position is used
                        // to steer either camera or place a passenger.
                        Trip.Yaw=-Trip.Side*90;
                        yield return Until(()=>Marked("host.gap.choice"),"host made an independent choice",3);
                    }
                    yield return Until(Held,"signal still missing after independent choice",2);
                    Check(!game.MeetPeer(id),"boarding cannot restore stale meeting shortcut");
                    Mark(role+".gap.choice",host?"boarded alone":"waited outside");
                }
                yield return Until(()=>Held() && CompanionGone(id,11),"discard old passenger body",4);
                if(companionViews)yield return CompanionView("absent",Page.Ride);
                Check(Held() && CompanionGone(id,11),"no stale body");
                Mark(role+".gap.absent","hidden");
                if(boardGap)
                {
                    yield return RejoinAtDoor(id,remote,edge,Partner,SameRoom);
                    yield return Barrier("aboard",true);
                    yield break;
                }
                yield return Until(Ready,"fresh pose on the original service",6);
                if(companionViews)yield return CompanionView("resumed",Page.Ride);
                Check(Ready(),"both confirmed at the door");
                Mark(role+".gap.resumed","ready");
                yield return Until(()=>Marked(other+".gap.resumed"),"both boarding prompts restored",5);
            }
            if(host)
            {
                Check(Trip.Use()==Action.Board,"host boards");
                if(bench)Trip.Yaw=0;
                Trip.Walk(Vector2.up,2.1f);
                Trip.Yaw+=180;
            }
            else
            {
                yield return Until(()=>Partner().riding && Trip.Boarding,"observe host boarding",10);
                Check(Trip.Use()==Action.Board,"guest boards");
            }
            yield return Until(()=>game.CompanionVisible && Partner().riding && Trip.Riding &&
                TokyoPresence.SameTrain(TokyoPresence.Describe(Trip),Partner()) &&
                game.CurrentTicket.Phase==TransferPhase.RideFirst,"same service");
            Check(TokyoPresence.Valid(game.Network1980,Partner(),game.RailTime),"valid partner service");
            yield return Barrier("aboard",true);
            if(bench)yield return ShareBench(id,Partner,System.Array.IndexOf(args,"-nsj-bench-stalls")>=0,
                System.Array.IndexOf(args,"-nsj-bench-first-draw")>=0);
        }

        IEnumerator ShareBench(int id,System.Func<Pose> partner,bool stalls,bool firstDraw)
        {
            bool host=role=="host";
            Check(!firstDraw || host && NativeCompanion && companionViews && !stalls,
                "first-draw stall requires the native bench host");
            string other=host?"guest":"host";
            var ticket=game.CurrentTicket;
            var run=Trip.RunStart;
            var peers=(IDictionary)typeof(Journey).GetField("peers",PrivateField).GetValue(game);
            // JB's regular passenger blocks the nearer side of this seat.
            // The guest must see and approach the vacant side past the host.
            var first=new Vector3(.988f,0,Trip.Line.DoorNear(Trip.Feet.z)+2.1f);
            var second=first+Vector3.forward*.64f;
            // Observe a partial bend in the other client's actual model.
            // The committed seat must already be correct during the motion.
            IEnumerator ObserveBend(bool down)
            {
                var peer=peers[id];
                var model=(Commuter)peer.GetType().GetField("Model").GetValue(peer);
                var hips=model.Body.Find("Hips");
                var seenAt=peer.GetType().GetField("SeenAt");
                float height=0,distance=0,previous=(float)seenAt.GetValue(peer);
                float maxFrame=0,maxGap=0,maxAge=0;
                int watched=0,inTransit=0;
                bool Moving()
                {
                    var current=partner();
                    float seen=(float)seenAt.GetValue(peer);
                    maxFrame=Mathf.Max(maxFrame,Time.unscaledDeltaTime);
                    maxGap=Mathf.Max(maxGap,seen-previous);
                    previous=seen;
                    maxAge=Mathf.Max(maxAge,Time.unscaledTime-seen);
                    if(current.seat!=(down?1:-1) || !current.riding || !game.CompanionVisible ||
                        !model.Body.gameObject.activeInHierarchy)return false;
                    watched++;
                    height=hips.position.y-model.Body.position.y;
                    distance=Vector3.Distance(model.Body.position,game.World(current));
                    if(distance>.015f && distance<1.04f)inTransit++;
                    return height>.56f && height<.74f && distance>.015f && distance<1.04f;
                }
                if(firstDraw)
                {
                    // The host's Mirror client consumes locally forwarded
                    // packets AFTER the game has drawn its remote models.
                    // Catch that frame without injecting or reordering poses.
                    var history=(PassengerMotion)peer.GetType().GetField("Motion").GetValue(peer);
                    var type=typeof(PassengerMotion);
                    TokyoBenchMotion Bend()=>(TokyoBenchMotion)type.GetField("bench",PrivateField).GetValue(history);
                    double Hold()=>(double)type.GetField("holdUntil",PrivateField).GetValue(history);
                    string suffix=down?".lower":".rise";
                    float limit=Time.realtimeSinceStartup+4;
                    int seat=down?1:-1;
                    do
                    {
                        yield return new WaitForEndOfFrame();
                        Check(Time.realtimeSinceStartup<limit,"waiting for late host packet"+suffix);
                    }while(partner().seat!=seat);
                    var claim=partner();
                    var origin=(Pose)type.GetField("benchOrigin",PrivateField).GetValue(history);
                    float Error()=>Vector3.Distance(model.Body.position,game.World(origin));
                    bool Visible()=>game.Silent && !NetworkVoice() && game.Online && game.CompanionId==id &&
                        game.CompanionStatus==Paired && model.Body.gameObject.activeInHierarchy &&
                        Trip.Shared && Trip.Riding && TokyoPresence.SameTrain(TokyoPresence.Describe(Trip),claim);
                    int frame=Time.frameCount;
                    Check(Visible() && companionRepaint==frame && origin.id==id && origin.seat==-seat &&
                        claim.id==id && RideSession.Newer(claim.sequence,origin.sequence) &&
                        TokyoPresence.SameTrain(origin,claim) && Bend().Active && Bend().Elapsed==0 &&
                        (bool)type.GetField("confirmedBend",PrivateField).GetValue(history) &&
                        (bool)type.GetField("awaitingFirstDraw",PrivateField).GetValue(history) &&
                        Hold()==0 && Error()<.02f,"late seat claim before first draw"+suffix);
                    Mark("host.bench.pending"+suffix,string.Format(Invariant,"{0} {1} {2} {3} {4} {5:F5}",
                        frame,origin.sequence,claim.sequence,claim.seat,Bend().Elapsed,Error()));
                    double startSleep=Time.realtimeSinceStartupAsDouble;
                    System.Threading.Thread.Sleep(1341);
                    yield return null;
                    double slept=Time.realtimeSinceStartupAsDouble-startSleep;
                    double remaining=Hold()-Time.unscaledTimeAsDouble;
                    float age=Time.unscaledTime-(float)seenAt.GetValue(peer);
                    Check(Visible() && Time.frameCount==frame+1 && partner().sequence==claim.sequence &&
                        age>=1.331f && age<2 && Bend().Active && Bend().Elapsed==0 &&
                        remaining>0 && remaining<=.10001 && Error()<.02f,
                        $"stationary first draw{suffix} frame={Time.frameCount-frame} age={age:F4} "+
                        $"grace={remaining:F4} elapsed={Bend().Elapsed:F4} delta={Error():F4}");
                    Mark("host.bench.hold"+suffix,string.Format(Invariant,"{0} {1} {2:F5} {3:F5} {4:F5} {5:F5} {6} {7:F5}",
                        Time.frameCount,partner().sequence,slept,Time.unscaledDeltaTime,age,remaining,Bend().Elapsed,Error()));
                    do
                    {
                        yield return null;
                        Check(Bend().Active && Time.realtimeSinceStartup<limit,"lost first-draw hold"+suffix);
                    }while(!RideSession.Newer(partner().sequence,claim.sequence));
                    var live=partner();
                    age=Time.unscaledTime-(float)seenAt.GetValue(peer);
                    Check(Visible() && live.id==id && live.seat==seat && live.feet==claim.feet &&
                        !live.walking && !live.reading && TokyoPresence.SameTrain(live,claim) &&
                        Hold()==0 && age>=0 && age<.35f && Bend().Elapsed>0,"fresh confirmation"+suffix);
                    Mark("host.bench.resumed"+suffix,string.Format(Invariant,"{0} {1} {2:F5} {3:F5}",
                        Time.frameCount,live.sequence,age,Bend().Elapsed));
                }
                // Replay the three long frames seen in the 0.10.12 lab.
                // Only the observing process pauses. The partner keeps
                // sending ordinary packets. On the guest, miss the initial
                // change. On the host, interrupt a movement already visible.
                if(stalls)
                {
                    float start=Time.realtimeSinceStartup;
                    if(host)
                    {
                        while(inTransit<2)
                        {
                            Check(!Moving() && Time.realtimeSinceStartup-start<4,"observe start before bench stall");
                            if(inTransit<2)yield return null;
                        }
                    }
                    int hold=host?(down?1464:692):(down?692:1661);
                    int prior=inTransit;
                    double before=Time.realtimeSinceStartupAsDouble;
                    System.Threading.Thread.Sleep(hold);
                    yield return null;
                    float elapsed=(float)(Time.realtimeSinceStartupAsDouble-before);
                    Mark(role+".bench.stall."+(down?"lower":"rise"),
                        string.Format(Invariant,"{0} {1:F4} {2:F4} {3}",hold,elapsed,Time.unscaledDeltaTime,prior));
                }
                float end=Time.realtimeSinceStartup+4;
                while(!Moving())
                {
                    if(Time.realtimeSinceStartup>=end)
                    {
                        var current=partner();
                        Check(false,(down?"friend lowering onto seat":"friend rising from seat")+
                            $" frame={Time.frameCount} maxDt={maxFrame:F3} maxGap={maxGap:F3} maxAge={maxAge:F3} "+
                            $"seq={current.sequence} seat={current.seat} visible={game.CompanionVisible} "+
                            $"observed={watched} inTransit={inTransit} hips={height:F3} distance={distance:F3}");
                    }
                    yield return null;
                }
                Mark(role+".bench."+(down?"lower":"rise"),
                    string.Format(Invariant,"{0:F4} {1:F4}",height,distance));
            }
            bool Live(bool seated,Vector3 expected)
            {
                if(!game.Silent || NetworkVoice() || !game.Online || game.Page!=Page.Ride ||
                    game.PeerCount!=1 || game.CompanionStatus!=Paired || game.CompanionId!=id ||
                    !game.CompanionVisible || game.CompanionSignalLost || game.CurrentTicket!=ticket ||
                    ticket.Ticket.Ordinal!=11 || ticket.Phase!=TransferPhase.RideFirst || game.TicketRiders(11)!=2 ||
                    !Trip.Shared || !Trip.Riding || System.Math.Abs(Trip.RunStart-run)>.05)return false;
                var p=partner();
                var peer=peers[id];
                var model=(Commuter)peer.GetType().GetField("Model").GetValue(peer);
                if(model==null || !model.Body || !model.Body.gameObject.activeInHierarchy)return false;
                var hips=model.Body.Find("Hips");
                float height=hips.position.y-model.Body.position.y;
                return p.id==id && p.riding && p.ticket==11 && p.seat==(seated?1:-1) &&
                    TokyoPresence.Valid(game.Network1980,p,game.RailTime) &&
                    TokyoPresence.SameTrain(TokyoPresence.Describe(Trip),p) &&
                    Vector3.Distance(p.feet,expected)<.02f && Vector3.Distance(model.Body.position,game.World(p))<.02f &&
                    (seated?Mathf.Abs(height-.535f)<.015f:height>.7f);
            }
            IEnumerator Stage(string key,System.Func<bool> ready,string result,bool capture=true)
            {
                yield return Until(ready,"live bench "+key,8);
                if(companionViews && capture)yield return CompanionView("bench-"+key,Page.Ride);
                Check(ready(),"stable bench "+key);
                Mark(role+".bench."+key,result);
                yield return Until(()=>Marked(other+".bench."+key),"partner bench "+key,12);
            }
            // Do not start while the other player is still saving a view.
            // First the actor reports a live connection, then the observer
            // must see two consecutive new stationary poses from that actor.
            IEnumerator Listen(string key,bool observer,bool seated)
            {
                string flag="bench.ready."+key,armed=".bench.armed."+key;
                var peer=peers[id];
                var seenAt=peer.GetType().GetField("SeenAt");
                bool Available(float seen)=>exposures.Count==0 && game.CompanionVisible &&
                    Time.unscaledTime>=seen && Time.unscaledTime-seen<.2f;
                if(!observer)
                {
                    bool sent=false;
                    bool Prepared()
                    {
                        if(!Available((float)seenAt.GetValue(peer)))return false;
                        if(!sent){Mark(role+armed);sent=true;}
                        return Marked(other+"."+flag);
                    }
                    yield return Until(Prepared,"peer ready for "+key,6);
                    yield break;
                }
                var previous=partner();
                float previousSeen=float.NegativeInfinity;
                int count=0;
                bool Fresh()
                {
                    var p=partner();
                    if(!RideSession.Newer(p.sequence,previous.sequence))return false;
                    float seen=(float)seenAt.GetValue(peer);
                    if(seen-previousSeen>=.35f)count=0;
                    previousSeen=seen;
                    count=Marked(other+armed) && Available(seen) && !p.walking && !p.reading && Live(seated,p.feet) ?
                        (p.feet==previous.feet?count+1:1):0;
                    previous=p;
                    return count>=2;
                }
                yield return Until(Fresh,"two fresh poses before "+key,5);
                Mark(role+"."+flag,"ready");
            }
            Check(!Trip.Seated && !game.SittingTogether && !game.CanSitBeside,"standing after boarding");
            yield return Listen("first",!host,false);
            if(host)
            {
                Trip.Yaw=90;
                Check(game.UseTokyoAction()==Action.Sit && Trip.Seated && Vector3.Distance(Trip.Feet,first)<.01f,
                    "ordinary first seat");
            }
            else
            {
                yield return ObserveBend(true);
                yield return Until(()=>Live(true,first) && game.NearbySeat(out _),"guest sees vacant seat");
            }
            IEnumerator Approach(bool near)
            {
                if(!host)
                {
                    Check(game.NearbySeat(out var seat) && Vector3.Distance(seat,second)<.01f,"free side of bench");
                    // Deliberately finish 18 cm off centre to exercise the sit adjustment.
                    var goal=new Vector3(-.02f,0,seat.z+(near?.18f:-1.50f));
                    Trip.Yaw=0;
                    while(Vector3.Distance(goal,Trip.Feet)>.005f)
                    {
                        var d=goal-Trip.Feet;
                        float step=Mathf.Min(.14f,d.magnitude);
                        Trip.Walk(new Vector2(d.x,d.z).normalized,step);
                        Check(Vector3.Distance(Trip.Feet,goal)<d.magnitude,"walk to seat without obstruction");
                        yield return null;
                    }
                    var delta=seat-Trip.Feet;
                    Trip.Yaw=Mathf.Atan2(delta.x,delta.z)*Mathf.Rad2Deg;
                    Trip.Pitch=near?36:20;
                }
                else {Trip.Yaw=near?-55:-133;Trip.Pitch=2;}
                bool Ready()=>!game.SittingTogether && (host?
                    Trip.Seated && Trip.Prompt==Action.Stand && Live(false,new(-.02f,0,second.z+(near?.18f:-1.50f))) :
                    Live(true,first) && !Trip.Seated && game.NearbySeat(out var seat) &&
                    Vector3.Distance(seat,second)<.01f && game.CanSitBeside==near &&
                    (!near || Trip.Prompt==Action.Sit));
                yield return Stage(near?"near":"walk",Ready,host?"seated":near?"sit beside":"approaching");
            }
            yield return Approach(false);
            yield return Approach(true);
            yield return Listen("second",host,false);
            if(!host)Check(game.CanSitBeside && game.UseTokyoAction()==Action.Sit &&
                Vector3.Distance(Trip.Feet,second)<.01f,"guest aligned on sitting");
            if(host)yield return ObserveBend(true);
            bool Together()=>Trip.Seated && Trip.Prompt==Action.Stand && game.SittingTogether &&
                !game.CanSitBeside && !game.NearbySeat(out _) && Live(true,host?second:first);
            yield return Until(Together,"both seated");
            var motion=typeof(Journey).GetField("benchMotion",PrivateField);
            yield return Until(()=>!((TokyoBenchMotion)motion.GetValue(game)).Active &&
                Marked(other+".bench.lower") && Together(),"both seated views settled",5);
            Trip.Yaw=host?-100:-136;
            Trip.Pitch=6;
            if(companionViews)
            {
                Check(!game.ThirdPerson && !game.Caption().Together,"start with the camera shortcut");
                yield return CompanionView("bench-joined",Page.Ride);
                Mark(role+".bench.joined","first person");
                yield return Until(()=>Marked(other+".bench.joined"),"other viewfinder");
            }
            game.ThirdPerson=companionViews;
            yield return new WaitForSecondsRealtime(.65f);
            var rider=partner();
            yield return Stage("seated",Together,string.Format(Invariant,"together {0:F3} {1:F3} {2:F3} {3:F3} {4:F3}",
                run,Trip.Feet.x,Trip.Feet.z,rider.feet.x,rider.feet.z));
            yield return QuickExchange(id,"bench-thanks",7);
            Check(Together(),"both seated throughout the bow");
            if(companionViews)
            {
                if(host)typeof(Journey).GetField("waveUntil",PrivateField).SetValue(game,Time.time+2.5f);
                else yield return Until(()=>partner().wave,"companion waving for the photograph",5);
                yield return new WaitForSecondsRealtime(.48f);
                yield return PairPrint();
                Check(Together(),"both seated throughout the photograph");
                Mark(role+".bench.print","two seals");
                yield return Until(()=>Marked(other+".bench.print"),"other postcard",12);
            }
            game.ThirdPerson=false;
            Check(!game.Caption().Together,"ordinary seated view keeps station stamp only");
            yield return Listen("leave",!host,true);
            first.x=second.x=0;
            if(!host)
            {
                yield return ObserveBend(false);
                yield return Until(()=>Trip.Seated && !game.SittingTogether && Live(false,first),"host stood first");
            }
            if(!host)yield return Listen("return",false,true);
            Check(game.UseTokyoAction()==Action.Stand && !Trip.Seated,"ordinary stand");
            if(host)yield return Listen("return",true,true);
            if(host)yield return ObserveBend(false);
            yield return Stage("stood",()=>Live(false,host?second:first) && !game.SittingTogether &&
                !game.CanSitBeside && !game.NearbySeat(out _),"standing clear",false);
        }

        IEnumerator PairPrint(bool arrival=false)
        {
            // The two disposable players share a preferences domain. Give
            // each process a temporary roll without flushing preferences.
            bool Framed()=>arrival?game.ArrivalPortrait:game.BenchPortrait;
            Check(NativeCompanion && Framed() && game.Caption().Together && !game.Printing,
                "paired portrait at the shutter");
            var key=System.Guid.NewGuid().ToString("N");
            var roll=new PostcardRoll(Application.persistentDataPath,key);
            var prefix=typeof(Journey).GetField("profilePrefix",PrivateField);
            string previous=(string)prefix.GetValue(game);
            // macOS can propagate a preference between processes even
            // without an explicit Save. Separate the keys as well as rolls.
            prefix.SetValue(game,"Portrait."+key+".");
            var pref=(string)typeof(Journey).GetMethod("Profile",PrivateField)
                .Invoke(game,new object[]{"PostcardFolder"});
            PlayerPrefs.SetString(pref,key);
            try
            {
                typeof(Journey).GetMethod("Shutter",PrivateField).Invoke(game,null);
                Check(game.Printing,"shutter opened");
                yield return Until(()=>!game.Printing,"postcard developed",10);
                var names=roll.Index();
                Check(names.Length==1 && Framed() && game.Page==Page.Ride,"one local postcard");
                var file=Path.Combine(Filename("views"),(arrival?"arrival-":"portrait-")+role+".png");
                var png=roll.Read(names[0]);
                var print=new Texture2D(2,2);
                try
                {
                    Check(print.LoadImage(png) && print.width==1920 && print.height==1280,"print size");
                    int green=0,red=0;
                    for(int x=1539;x<1876;x+=2)
                    for(int y=14;y<190;y+=2)
                    {
                        Color32 c=print.GetPixel(x,y);
                        if(x<1689 && c.g>c.r+35 && c.g>c.b)green++;
                        if(x>=1700 && c.r>c.g+50 && c.r>c.b+50)red++;
                    }
                    Check(green>800 && red>800,"two ink impressions");
                }
                finally{Destroy(print);}
                using(var stream=new FileStream(file,FileMode.CreateNew,FileAccess.Write))
                    stream.Write(png,0,png.Length);
                File.Delete(Path.Combine(roll.Folder,names[0]));
                Directory.Delete(roll.Folder);
            }
            finally
            {
                prefix.SetValue(game,previous);
                PlayerPrefs.DeleteKey(pref);
            }
        }

        // Both observations come from the received pose and rendered body.
        // Synchronization files only prevent a rider leaving before the other
        // has observed the split. At Suidobashi the open train sits at Z=0.
        IEnumerator RejoinAtDoor(int id,Pose previous,Vector3 edge,System.Func<Pose> partner,System.Func<bool> sameRoom)
        {
            bool host=role=="host";
            string other=host?"guest":"host";
            var door=new Vector3(.28f*Trip.Side,0,Trip.Line.DoorNear(edge.z));
            var aisle=door+Vector3.forward*2.1f;
            var ticket=game.CurrentTicket;
            var peers=(IDictionary)typeof(Journey).GetField("peers",PrivateField).GetValue(game);
            Check(!previous.riding && previous.ticket==11 &&
                Mathf.Abs(Trip.Line.DoorNear(previous.feet.z)-door.z)<.01f,"partners began at the same door");
            bool Live(bool aboard,Vector3 expected)
            {
                if(!sameRoom() || !game.CompanionVisible || game.CompanionSignalLost ||
                    game.TicketRiders(11)!=2 || game.CompanionTicket!=11 || game.CanBoardSeparately)return false;
                var p=partner();
                var peer=peers[id];
                var model=(Commuter)peer.GetType().GetField("Model").GetValue(peer);
                return p.id==id && RideSession.Newer(p.sequence,previous.sequence) && p.ticket==11 &&
                    p.riding==aboard && p.seat<0 && TokyoPresence.Valid(game.Network1980,p,game.RailTime) &&
                    TokyoPresence.SameTrain(TokyoPresence.Describe(Trip),p) &&
                    Vector3.Distance(p.feet,expected)<.02f && Vector3.Distance(game.World(p),expected)<.02f &&
                    model!=null && model.Body && model.Body.gameObject.activeInHierarchy &&
                    Vector3.Distance(model.Body.position,expected)<.02f;
            }
            bool Split()=>Live(!host,host?previous.feet:door) && Trip.Riding==host &&
                (host ? Trip.Feet==door && game.CompanionStatusKey=="pairOutside" &&
                    game.Connection==DepartureCue.OnboardWait && ticket.MayStepBack(game.Connection) &&
                    game.SuppressDoorPrompt && game.TicketPlatform==PlatformCue.None :
                    Trip.Feet==edge && game.CompanionStatusKey=="pairOnTrain" &&
                    game.Connection==DepartureCue.JoinTrain && Trip.Prompt==Action.Board &&
                    !game.SuppressDoorPrompt && game.TicketPlatform==PlatformCue.Board);
            yield return Until(Split,"fresh opposite-side model and door guidance",6);
            if(companionViews)yield return CompanionView("resumed",Page.Ride);
            Check(Split(),"still opposite sides at the same open door");
            Mark(role+".gap.resumed",game.CompanionStatusKey+" "+game.Connection);
            yield return Until(()=>Marked(other+".gap.resumed"),"both saw the correct side of the door",5);
            if(host)
            {
                Trip.Yaw=0;
                Trip.Walk(Vector2.up,2.1f);
                Trip.Yaw=180;
            }
            else
            {
                // Wait for a second real network update, rather than stepping
                // into the same physical space as the first passenger.
                yield return Until(()=>Live(true,aisle) && game.Connection==DepartureCue.JoinTrain,
                    "host made room in the aisle",5);
                Check(Trip.Feet==edge && !game.SuppressDoorPrompt && Trip.Use()==Action.Board,"guest joins host");
            }
            yield return Until(()=>Live(true,host?door:aisle) && Trip.Riding &&
                Trip.Feet==(host?aisle:door) && ticket.Phase==TransferPhase.RideFirst &&
                game.CompanionStatusKey=="pairAboard" && game.Connection==DepartureCue.Together,
                "both on the original service with distinct live positions",5);
            var rider=partner();
            Mark(role+".gap.joined",string.Format(Invariant,"pairAboard {0:F3} {1:F3} {2:F3} {3:F3} {4:F3}",
                Trip.RunStart,Trip.Feet.x,Trip.Feet.z,rider.feet.x,rider.feet.z));
        }
    }
}
