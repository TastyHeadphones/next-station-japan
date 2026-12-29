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
            if(companionViews && (Time.realtimeSinceStartupAsDouble>140 || Marked("stop")))Application.Quit(4);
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
            Check(companionViews && game.Silent && !NetworkVoice() && game.Online &&
                game.Page==page && !game.ThirdPerson && companionRepaint==Time.frameCount &&
                typeof(Journey).GetField("type",PrivateField).GetValue(game)!=null,
                "companion IMGUI did not render "+phase);
            var frame=ScreenCapture.CaptureScreenshotAsTexture();
            Check(frame && frame.width==Screen.width && frame.height==Screen.height,"companion backbuffer "+phase);
            try
            {
                string folder=Filename("views");
                Directory.CreateDirectory(folder);
                using var stream=new FileStream(Path.Combine(folder,phase+"-"+role+".png"),
                    FileMode.CreateNew,FileAccess.Write);
                byte[] bytes=frame.EncodeToPNG();
                stream.Write(bytes,0,bytes.Length);
            }
            finally {Destroy(frame);}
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
        bool CompanionGone(int id)
        {
            var peers=(IDictionary)typeof(Journey).GetField("peers",PrivateField).GetValue(game);
            var peer=peers[id];
            if(peer==null || game.TicketRiders(2)!=1)return false;
            var type=peer.GetType();
            var model=(Commuter)type.GetField("Model").GetValue(peer);
            return (bool)type.GetField("Seen").GetValue(peer) &&
                Time.unscaledTime-(float)type.GetField("SeenAt").GetValue(peer)>=4 &&
                !(bool)type.GetField("Visible").GetValue(peer) && model!=null &&
                model.Body && !model.Body.gameObject.activeInHierarchy;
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

            if(host)Check(game.SetMuted(id,true),"mute revokes pairing");
            yield return State("muted",None);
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
        }
    }
}
