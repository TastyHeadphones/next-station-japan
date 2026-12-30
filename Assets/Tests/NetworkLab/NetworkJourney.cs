using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace Shiosai.NetworkLab
{
    // Standalone lab build only. Files synchronize test steps, never gameplay.
    // Every pose, filter, seat and message still uses the normal Mirror transport.
    public sealed partial class NetworkJourney : MonoBehaviour
    {
        string root,role;
        bool platformViews,companionViews,riverViews,akasakaViews,leadLanding;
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
            bool Has(string key)=>Array.IndexOf(args,key)>=0;
            if((!Application.isBatchMode && !NativeCompanion) || !Directory.Exists(root) || !Array.TrueForAll(
               new[]{"-noaudio","-nsj-tokyo","-nsj-offline"},Has))return;
            bool views=Has("-nsj-platform-views"),companions=Has("-nsj-companion-views");
            if(companions!=NativeCompanion)return;
            bool sample=Has("-nsj-sample");
            if(role=="second" && (sample || Has("-nsj-tickets") || Has("-nsj-river") || Has("-nsj-akasaka") ||
                Has("-nsj-west") || Has("-nsj-platform") || Has("-nsj-central") || Has("-nsj-companion")))return;
            if(sample && (views || companions || Has("-nsj-otemachi-solo") ||
                Has("-nsj-otemachi-pair")!=(role!="standard") ||
                role is not ("host" or "guest" or "standard" or "overflow")))return;
            if(Has("-nsj-central") && Has("-nsj-akasaka"))return;
            if((Has("-nsj-central") || Has("-nsj-akasaka")) && (views || companions || role=="late" || Has("-nsj-companion") ||
                Has("-nsj-platform") || Has("-nsj-tickets") || Has("-nsj-west") || Has("-nsj-river")))return;
            if(Has("-nsj-companion") && (Has("-nsj-platform") || Has("-nsj-tickets") ||
                Has("-nsj-west") || Has("-nsj-river") || role=="late"))return;
            bool river=Has("-nsj-river-views");
            bool akasaka=Has("-nsj-akasaka-views");
            if(akasaka)
            {
                if(!Has("-nsj-akasaka") || views || companions || river || sample || Has("-nographics"))return;
            }
            else if(river)
            {
                if(!Has("-nsj-river") || views || companions || sample || Has("-nographics") || role=="late" ||
                    Has("-nsj-tickets") || Has("-nsj-platform") || Has("-nsj-west"))return;
            }
            else if(views || companions)
            {
                if(views==companions || !Has(views?"-nsj-platform":"-nsj-companion") || Has("-nographics") || role=="late" ||
                    Has("-nsj-tickets") || Has("-nsj-river") || Has("-nsj-west"))return;
            }
            else if(!Has("-nographics"))return;
            if(role=="host"?Array.IndexOf(args,"-nsj-host")<0:
               (!sample && role is not ("late" or "second" or "guest")) || Arg("-nsj-client")!="127.0.0.1")return;
            var lab=new GameObject("Local journey rehearsal").AddComponent<NetworkJourney>();
            lab.root=root;
            lab.role=role;
            lab.platformViews=views;
            lab.riverViews=river;
            lab.akasakaViews=akasaka;
            lab.companionViews=companions;
            lab.leadLanding=role=="host" && !sample && !Has("-nsj-tickets") && !Has("-nsj-river") &&
                !Has("-nsj-akasaka") && !Has("-nsj-central") && !Has("-nsj-platform") &&
                !Has("-nsj-companion") && !Has("-nsj-west");
            if(companions)lab.Mark(role+".pid",System.Diagnostics.Process.GetCurrentProcess().Id.ToString(Invariant));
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
            bool sample=Array.IndexOf(Environment.GetCommandLineArgs(),"-nsj-sample")>=0;
            if(sample && role is ("standard" or "overflow"))
            {
                yield return SampleRefusal();
                Application.Quit();
                yield break;
            }
            yield return Until(()=>game.Online && game.InTokyo && game.Trip.Shared,"group");
            session=FindAnyObjectByType<RideSession>();
            Check(session!=null && game.Silent && !NetworkVoice(),"silent startup");
            if(platformViews || companionViews || riverViews || akasakaViews)Check(SystemInfo.graphicsDeviceType!=UnityEngine.Rendering.GraphicsDeviceType.Null,
                "lab views require a rendering device");
            // Change the language only in memory. Never write or reset the user's preferences.
            typeof(Words).GetProperty("Current").SetValue(game.Text,role=="guest"?7:0);
            if(leadLanding)ReachLanding(); // The guest launches only after host.ready.
            Mark(role+".ready",session.LocalId.ToString(Invariant));
            if(sample)yield return SamplePair();
            else if(Array.IndexOf(Environment.GetCommandLineArgs(),"-nsj-tickets")>=0)yield return Tickets();
            else if(Array.IndexOf(Environment.GetCommandLineArgs(),"-nsj-river")>=0 ||
                Array.IndexOf(Environment.GetCommandLineArgs(),"-nsj-akasaka")>=0)
            {
                int originalStyle=game.Style,originalCoat=game.Coat;
                try
                {
                    // Distinguish the two commuters in the reciprocal views.
                    // Keep the test wardrobe in memory only.
                    game.Style=role=="host"?3:4;
                    game.Coat=role=="host"?3:1;
                    yield return Array.IndexOf(Environment.GetCommandLineArgs(),"-nsj-river")>=0?River():Akasaka();
                }
                finally {game.Style=originalStyle;game.Coat=originalCoat;}
            }
            else if(Array.IndexOf(Environment.GetCommandLineArgs(),"-nsj-central")>=0)yield return Central();
            else if(Array.IndexOf(Environment.GetCommandLineArgs(),"-nsj-platform")>=0)yield return Platform();
            else if(Array.IndexOf(Environment.GetCommandLineArgs(),"-nsj-companion")>=0)yield return Companions();
            else if(Array.IndexOf(Environment.GetCommandLineArgs(),"-nsj-west")>=0)
            {
                int originalStyle=game.Style,originalCoat=game.Coat;
                try {yield return West();}
                finally {game.Style=originalStyle;game.Coat=originalCoat;}
            }
            else if(role is "late" or "second")yield return Late();
            else
            {
                yield return Until(()=>game.PeerCount==1,"pair");
                if(role=="host")yield return Lead();
                else yield return Follow();
                yield return Arrival();
            }
            // Never publish a pass while any exact-frame readback or file
            // write is pending. Update keeps polling without blocking KCP.
            if(exposures.Count>0)yield return Until(()=>exposures.Count==0,"finishing lab captures",12);
            if(exposureCount>0)Debug.Log($"Journey lab • {role} captures={exposureCount} peak={exposurePeak} "+
                $"maxCompletionMs={exposureMax*1000:F1} asyncGPU={SystemInfo.supportsAsyncGPUReadback}");
            Mark(role+".passed");
            yield return Until(()=>Marked("all.passed"),"all passengers finished",130);
            if(companionViews)Debug.Log("Companion trial complete "+role);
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

        // The two views of the north island disagree on both X and Z. Derive
        // the expected coordinates independently of KandaWalk.Local/Track.
        static Vector3 RiverFrame(bool rapid,float stationX)=>
            rapid?new(-14.68f-stationX,0,-2):new(stationX+1.84f,0,2);

        IEnumerator RiverLeg(Vector3 target,float heading)
        {
            var walk=Trip.Kanda;
            Trip.Yaw=heading-walk.Bearing;
            Vector3 origin=walk.Position;
            float distance=Vector3.Distance(origin,target);
            int steps=Mathf.Max(1,Mathf.CeilToInt(distance/.14f));
            var pace=new WaitForSecondsRealtime(.03f);
            for(int i=1;i<=steps;i++)
            {
                // Leave the yaw untouched during a change of reference frame.
                // The game itself must turn the local axes under both walkers.
                Trip.Walk(Vector2.up,distance/steps);
                Check(game.Online && Trip.Shared && !Trip.Riding && Trip.Kanda==walk &&
                    Vector3.Distance(walk.Position,Vector3.Lerp(origin,target,(float)i/steps))<.01f &&
                    Mathf.Abs(Mathf.DeltaAngle(Trip.Yaw+walk.Bearing,heading))<.1f,
                    "river step or bearing at "+walk.Position+" toward "+target);
                yield return pace;
            }
        }

        bool RiverObserved(int id,bool rapid,float otherX,float heading,out string evidence)
        {
            evidence=null;
            var peers=(IDictionary)typeof(Journey).GetField("peers",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(game);
            var peer=peers[id];
            if(peer==null || !game.Online || !Trip.Shared || game.PeerCount!=1)return false;
            var type=peer.GetType();
            if(!(bool)type.GetField("Visible").GetValue(peer) ||
               Time.unscaledTime-(float)type.GetField("SeenAt").GetValue(peer)>1)return false;
            var received=(Pose)type.GetField("Pose").GetValue(peer);
            var model=(Commuter)type.GetField("Model").GetValue(peer);
            var network=game.Network1980;
            var line=TokyoPresence.Line(network,received);
            if(received.id!=id || received.riding || received.direction!=(rapid?1:-1) ||
               line?.Code!=(rapid?"JB":"JC") || !TokyoPresence.River(network,received) ||
               !TokyoPresence.Valid(network,received,game.RailTime) ||
               !TokyoPresence.Nearby(network,TokyoPresence.Describe(Trip),received,game.RailTime) ||
               Vector3.Distance(received.feet,new(otherX,0,2))>.003f ||
               Mathf.Abs(Mathf.DeltaAngle(received.yaw,heading))>.1f)return false;

            // Check the interpolated body after it catches up as well as the
            // authoritative projection. Never infer visibility from a marker.
            Vector3 expected=RiverFrame(rapid,otherX);
            if(model==null || !model.Body || !model.Body.gameObject.activeInHierarchy ||
               Vector3.Distance(game.World(received),expected)>.003f ||
               Vector3.Distance(model.Body.position,expected)>.003f ||
               Mathf.Abs(Mathf.DeltaAngle(model.Body.eulerAngles.y,heading-(rapid?180:0)))>.1f)return false;
            evidence=string.Format(Invariant,"{0} {1} x={2:F2} z={3:F2} yaw={4} viewZ={5:F2} viewYaw={6}",
                line.Code,KandaWalk.Number(line.Code,received.direction),received.feet.x,received.feet.z,
                Mathf.RoundToInt(Mathf.DeltaAngle(0,received.yaw)),model.Body.position.z,
                Mathf.RoundToInt(Mathf.DeltaAngle(0,model.Body.eulerAngles.y)));
            return true;
        }

        IEnumerator River()
        {
            yield return Until(()=>game.PeerCount==1,"river pair");
            bool host=role=="host";
            string other=host?"guest":"host";
            yield return Await(other+".ready");
            int id=int.Parse(Value(other+".ready"),Invariant);
            game.Visit(host?"JC":"JB","御茶ノ水",host?-1:1);
            Check(Trip.Kanda!=null && Trip.Shared && Trip.Kanda.OnPlatform,"river starting platform");
            // Start at different edges and leave the row of pillars at Z=0
            // clear. Both walk across before waiting for the first train.
            yield return RiverLeg(new(Trip.Kanda.Position.x,0,2),0);
            float[] rapidPath={-11.5f,-8.80f,-6.20f,-5f};
            float[] localPath={-5f,-7.72f,-10.32f,-11.5f};
            string[] phases={"banks","meeting","cross","across"};
            for(int i=0;i<phases.Length;i++)
            {
                bool rapid=host==(i<2);
                float x=(host?rapidPath:localPath)[i],otherX=(host?localPath:rapidPath)[i];
                float heading=host?90:-90;
                yield return RiverLeg(new(x,0,2),i==0?-heading:heading);
                if(i==0)Trip.Yaw=heading-Trip.Kanda.Bearing;
                Check(Trip.Line.Code==(rapid?"JC":"JB") && Trip.Direction==(rapid?-1:1) &&
                    Trip.Kanda.Bearing==(rapid?180:0) && Vector3.Distance(Trip.Feet,RiverFrame(rapid,x))<.01f &&
                    TokyoPresence.Valid(game.Network1980,TokyoPresence.Describe(Trip),game.RailTime),
                    "river local frame "+phases[i]);
                string observed=null;
                yield return Until(()=>RiverObserved(id,rapid,otherX,-heading,out observed),
                    "remote island pose and projected avatar "+phases[i]);
                string suffix=".river."+phases[i];
                Mark(role+suffix,observed);
                yield return Await(other+suffix);
            }
            yield return RiverDoors(id,"JB",true);
            yield return RiverDoors(id,"JC",false);
        }

        // Read the actual pose accepted by the receiving client. Markers only
        // coordinate steps. A stale avatar or an offline placement cannot pass.
        bool WestPeer(int id,string line,out Pose pose)=>WestPeer(id,line,out pose,out _);
        bool WestPeer(int id,string line,out Pose pose,out Commuter model)
        {
            pose=default;
            model=null;
            var peers=(IDictionary)typeof(Journey).GetField("peers",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(game);
            var peer=peers[id];
            if(peer==null || !game.Online || !Trip.Shared || game.PeerCount!=1)return false;
            var type=peer.GetType();
            if(!(bool)type.GetField("Visible").GetValue(peer) ||
                Time.unscaledTime-(float)type.GetField("SeenAt").GetValue(peer)>1.5f)return false;
            pose=(Pose)type.GetField("Pose").GetValue(peer);
            model=(Commuter)type.GetField("Model").GetValue(peer);
            return pose.id==id && TokyoPresence.Line(game.Network1980,pose)?.Code==line &&
                TokyoPresence.West(game.Network1980,pose) && TokyoPresence.Valid(game.Network1980,pose,game.RailTime);
        }

        // Inspect the remote scene object itself. The change must reach the
        // existing passenger, including the mesh and per-renderer fabric dye.
        Commuter passenger;
        Mesh head;
        Color dye;
        IEnumerator WestAppearance(int peer,string line,bool changed,bool gate=false)
        {
            bool host=role=="host";
            string other=host?"guest":"host";
            int style=changed?(host?5:4):(host?2:0);
            int coat=changed?(host?4:5):(host?3:1);
            yield return Until(()=>WestPeer(peer,line,out Pose p) && p.style==style && p.coat==coat,
                "receive "+other+" style "+style+" coat "+coat);
            Check(WestPeer(peer,line,out _,out Commuter model) && model!=null &&
                model.Body && model.Body.gameObject.activeInHierarchy,"visible "+other+" model");
            var jacket=model.Body.Find("Hips/Jacket");
            var renderer=jacket.GetComponent<MeshRenderer>();
            var mesh=jacket.Find("Head").GetComponent<MeshFilter>().sharedMesh;
            Check(renderer.enabled && mesh && mesh.name=="Head • "+style,"remote "+other+" head mesh");
            var props=new MaterialPropertyBlock();
            renderer.GetPropertyBlock(props);
            Color actual=props.GetColor("_Jacket");
            var palette=(int[])typeof(Journey).GetField("Palette",BindingFlags.Static|BindingFlags.NonPublic).GetValue(null);
            Color expected=Geometry.Paint(palette[coat]);
            Check(actual==expected,"remote "+other+" jacket "+actual+" expected "+expected);
            if(changed)
            {
                Check(passenger==model && passenger.Body==model.Body,"preserve passenger while changing appearance");
                Check(gate?mesh==head && actual==dye:mesh!=head && actual!=dye,
                    gate?"appearance survived line change":"new head and coat on existing passenger");
            }
            passenger=model;head=mesh;dye=actual;
            // Do not move on or replace the initial outfit until both clients
            // have independently inspected the peer's model for this step.
            string phase=gate?".gateLook":changed?".changedLook":".firstLook";
            Mark(role+phase,other+" style "+style+" coat "+coat);
            yield return Await(other+phase);
        }

        IEnumerator ChangeAtPlaza(int peer)
        {
            yield return WestAppearance(peer,"M",false);
            game.Style=role=="host"?4:5;
            game.Coat=role=="host"?5:4;
            yield return WestAppearance(peer,"M",true);
        }

        // Walk every step in the active camera frame, including the change of
        // line in the long arcade. Yield regularly for Mirror and scene updates.
        IEnumerator WestLeg(float x,float y,float z)
        {
            Vector3 target=new(x,y,z);
            Vector3 delta=target-Trip.West.Position;
            delta.y=0;
            int steps=Mathf.CeilToInt(delta.magnitude/.15f);
            for(int i=0;i<steps;i++)
            {
                Vector3 from=Trip.West.Position;
                delta=target-from;
                delta.y=0;
                float step=delta.magnitude/(steps-i);
                Trip.Yaw=Mathf.Atan2(delta.x,delta.z)*Mathf.Rad2Deg-Trip.West.Bearing;
                Check(step>=.12f && step<=.17f,"step length toward "+target+" from "+from);
                Trip.Walk(Vector2.up,step);
                float distance=Vector3.Distance(from,Trip.West.Position);
                Check(distance>.11f && distance<.2f,"blocked or discontinuous step at "+from);
                if(i%12==11)yield return null;
            }
            yield return null;
            var p=Trip.West.Position;
            Check(game.Online && Trip.Shared && !Trip.Riding && Vector3.Distance(p,target)<.04f,
                "west leg "+p+" toward "+target);
            Check(TokyoPresence.Valid(game.Network1980,TokyoPresence.Describe(Trip),game.RailTime),"west pose "+p);
        }

        bool NearWestPeer(int id,string line)
        {
            if(!WestPeer(id,line,out Pose peer) || !Trip.West.Hall || Trip.West.Level!=1 ||
                Trip.Line.Code!=line || !Trip.InPassage || Mathf.Abs(peer.feet.y)>.02f)return false;
            float distance=Vector3.Distance(Trip.West.Position,peer.feet);
            float projected=Vector3.Distance(Trip.Feet,game.World(peer));
            return distance>.45f && distance<2 && Mathf.Abs(distance-projected)<.03f &&
                TokyoPresence.Nearby(game.Network1980,TokyoPresence.Describe(Trip),peer,game.RailTime);
        }

        IEnumerator WestMeet(string name,string line,Vector3 place)
        {
            yield return Until(()=>Marked(name+".waiting"),name+" walk",65);
            Check(Trip.Line.Code!=line,"guest starts from other line at "+name);
            // Wait for the last packet before asking the roster to move us.
            yield return Until(()=>WestPeer(0,line,out Pose peer) && Vector3.Distance(peer.feet,place)<.05f,
                name+" host received");
            Check(game.MeetPeer(0),"roster meet "+name);
            yield return Until(()=>NearWestPeer(0,line),name+" guest projection");
            float gap=Vector3.Distance(Trip.West.Position,place);
            Check(gap>.45f && gap<2 && game.Page==Page.Ride,name+" hall placement");
            Mark(name+".met",gap.ToString("F2",Invariant)+" m");
            yield return Await(name+".pair");
        }

        IEnumerator West()
        {
            yield return Until(()=>game.PeerCount==1,"west pair");
            bool host=role=="host";
            game.Style=host?0:2;
            game.Coat=host?1:3;
            // The only route selection. Both participants stay on this trip
            // thereafter, except for the guest's two public roster actions.
            game.Visit(host?"M":"S","新宿",1);
            Check(Trip.Shared && Trip.West!=null && Trip.West.OnPlatform,"west starting island");
            Vector3 plaza=new(-119,0,-200), gate=new(-88.41f,0,-387);
            if(!host)
            {
                yield return WestMeet("plaza","M",plaza);
                yield return ChangeAtPlaza(0);
                yield return WestMeet("gate","S",gate);
                yield return WestAppearance(0,"S",true,true);
                yield return Until(()=>Marked("west.platform"),"host descent",65);
                yield return Until(()=>WestPeer(0,"S",out Pose peer) && Vector3.Distance(peer.feet,new(-148.5f,-22,-443.59f))<.05f,
                    "B5 arrival received");
                Check(Trip.West.Hall && Trip.West.Level==1,"guest stayed at gate");
                Mark("west.arrived","S B5");
                yield break;
            }

            yield return Await("guest.ready");
            int guest=int.Parse(Value("guest.ready"),Invariant);
            yield return Until(()=>WestPeer(guest,"S",out Pose peer) && Mathf.Abs(peer.feet.y+22)<.01f,"guest on S");
            var walk=Trip.West;
            yield return WestLeg(-34.5f,-4,walk.Position.z);
            yield return WestLeg(-34.5f,-4,.59f);
            yield return WestLeg(-40,-2,.59f);
            Check(walk.OnStairs,"M stair");
            yield return WestLeg(-50,0,.59f);
            yield return WestLeg(-59,0,.59f);
            Check(walk.Hall && walk.Level==1,"M exit through gates");
            yield return WestLeg(-119,0,.59f);
            yield return WestLeg(plaza.x,plaza.y,plaza.z);
            Mark("plaza.waiting");
            yield return Await("plaza.met");
            yield return Until(()=>NearWestPeer(guest,"M"),"plaza host projection");
            Mark("plaza.pair","M B1");
            yield return ChangeAtPlaza(guest);

            yield return WestLeg(-119,0,-269);
            Check(Trip.Line.Code=="M","before west rebase");
            yield return WestLeg(-119,0,-273);
            Check(Trip.Line.Code=="S" && Trip.West.Hall && Trip.West.Level==1,"after west rebase");
            Mark("west.rebased","M to S");
            yield return WestLeg(-119,0,-378);
            yield return WestLeg(gate.x,0,-378);
            yield return WestLeg(gate.x,gate.y,gate.z);
            Mark("gate.waiting");
            yield return Await("gate.met");
            yield return Until(()=>NearWestPeer(guest,"S"),"gate host projection");
            Mark("gate.pair","S B1");
            yield return WestAppearance(guest,"S",true,true);

            yield return WestLeg(gate.x,0,-393);
            yield return WestLeg(gate.x,-9,-413);
            Check(Trip.West.OnStairs && !Trip.West.OnEscalator,"S stair lane");
            yield return WestLeg(gate.x,-18,-434);
            yield return WestLeg(gate.x,-18,-443.59f);
            yield return WestLeg(-112,-18,-443.59f);
            Check(!Trip.West.Hall && Trip.West.Level==4,"S B4 landing");
            yield return WestLeg(-143,-20,-443.59f);
            yield return WestLeg(-148.5f,-22,-443.59f);
            Check(Trip.Line.Code=="S" && Trip.West.OnPlatform && !Trip.InPassage,"S island");
            Mark("west.platform","S B5");
            yield return Await("west.arrived");
        }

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

        void ReachLanding()
        {
            game.Visit("M","淡路町",1);
            void Leg(float x,float z)
            {
                var delta=new Vector3(x-Trip.Feet.x,0,z-Trip.Feet.z);
                Trip.Yaw=Mathf.Atan2(delta.x,delta.z)*Mathf.Rad2Deg;
                int count=Mathf.CeilToInt(delta.magnitude/.15f);
                for(int i=0;i<count;i++)Trip.Walk(Vector2.up,delta.magnitude/count);
                Check(Mathf.Abs(Trip.Feet.x-x)<.01f && Mathf.Abs(Trip.Feet.z-z)<.01f,"ordinary station walk");
            }
            float stair=Trip.Layout.South;
            Leg(Trip.Feet.x,stair-2);
            Leg(-Trip.Mid,stair-2);
            Leg(-Trip.Mid,stair+10);
            Check(Trip.AtStairs && Trip.Transfer==null && !Trip.Riding,"host at Awajicho upper landing");
        }

        void CheckLanding(string phase)
        {
            var host=new Vector3(-Trip.Mid,4,Trip.Layout.South+10);
            float apart=Vector3.Distance(Trip.Feet,host);
            Check(game.Online && Trip.Shared && Trip.Line.Code=="M" && Trip.Stop.Name=="淡路町" &&
                Trip.Direction==1 && Trip.Side==-1 && Trip.AtStairs && !Trip.Riding && !Trip.Seated &&
                Mathf.Abs(Mathf.DeltaAngle(Trip.Yaw,0))<.01f && apart>.6f && apart<1.1f,
                "met on ordinary upper landing via "+phase+" at "+Trip.Feet);
            Mark("guest.landing."+phase,string.Format(Invariant,"M y={0:F2} gap={1:F2}",Trip.Feet.y,apart));
        }

        IEnumerator Lead()
        {
            yield return Await("guest.ready");
            yield return Await("guest.landing.roster");
            game.Visit("M","大手町",1);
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
            var keys=InputSystem.AddDevice<Keyboard>();
            try
            {
                keys.MakeCurrent();
                InputState.Change(keys,new KeyboardState(Key.B));
                yield return Until(()=>game.ReadingMap,"raised route guide");
                yield return Await("guest.reading");
                InputState.Change(keys,new KeyboardState());
                yield return Await("guest.folded");
                Check(!game.ReadingMap && Trip.Seated,"map released without leaving seat");
            }
            finally{InputSystem.RemoveDevice(keys);}
            yield return Until(()=>Trip.Moving && Trip.Travel>15,"departure",52);
            Mark("moving",Trip.RunStart.ToString("R",Invariant));
            yield return Await("caught");
            yield return Await("second.caught");
            yield return Await("guest.vestibule");
            Check(game.PeerCount==3 && Trip.Seated,"both late guests joined");
            session.Remove(int.Parse(Value("late.ready"),Invariant));
            session.Remove(int.Parse(Value("second.ready"),Invariant));
            yield return Await("removed");
            yield return Await("second.removed");
            yield return Until(()=>game.PeerCount==1,"roster cleanup");
            Mark("pair");
        }

        IEnumerator Follow()
        {
            CheckLanding("welcome");
            game.Visit("M","大手町",1);
            yield return Until(()=>game.MeetPeer(0),"join friend at Awajicho via roster");
            CheckLanding("roster");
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
            // The host keeps B down until guest.reading. Check the same
            // replicated reader before, during and after a local block.
            yield return Until(()=>ReaderState(true,true),"host and paper on carriage layer");
            Mark("guest.reader.aboard","body 28 guide 28");
            Check(game.SetBlocked(0,true),"block seated reader");
            yield return Until(()=>ReaderState(true,true,true),"blocked reader and paper both hidden");
            Mark("guest.reader.blocked","hidden");
            Check(game.SetBlocked(0,false),"unblock seated reader");
            yield return Until(()=>ReaderState(true,true),"same reader restored on carriage layer");
            Mark("guest.reading","M 0 3 4 8");
            yield return Until(()=>ReaderState(true,false),"host folded the map");
            Mark("guest.folded","seated");
            yield return Until(()=>Marked("caught") && Marked("second.caught"),"late passengers arrived",70);
            int late=int.Parse(Value("late.ready"),Invariant);
            int second=int.Parse(Value("second.ready"),Invariant);
            Pose visitor=default,other=default;
            yield return Until(()=>OnThisTrain(late,out visitor) && visitor.seat<0 &&
                OnThisTrain(second,out other) && other.seat<0 &&
                OnThisTrain(0,out var host) && host.seat==1,"all four in the same car");
            Check(game.MeetPeer(0),"roster meeting on moving train");
            yield return CheckVestibule("guest",visitor,other);
            yield return Until(()=>Marked("pair") && game.PeerCount==1,"still paired",70);
        }

        Commuter reader;
        bool ReaderState(bool aboard,bool reading,bool blocked=false)
        {
            var peers=(IDictionary)typeof(Journey).GetField("peers",PrivateField).GetValue(game);
            var peer=peers[0];
            if(peer==null || !game.Online || !Trip.Shared || Trip.Riding!=aboard || Trip.Line.Code!="M")return false;
            var type=peer.GetType();
            var pose=(Pose)type.GetField("Pose").GetValue(peer);
            var model=(Commuter)type.GetField("Model").GetValue(peer);
            float seenAt=(float)type.GetField("SeenAt").GetValue(peer);
            if(model==null || !model.Body || reader!=null && reader!=model ||
                (bool)type.GetField("Blocked").GetValue(peer)!=blocked ||
                (bool)type.GetField("Visible").GetValue(peer)==blocked ||
                (blocked?!float.IsNegativeInfinity(seenAt):!float.IsFinite(seenAt) || Time.unscaledTime-seenAt>1.5f) ||
                pose.id!=0 || pose.riding!=aboard || pose.seat!=(aboard?1:-1) || pose.reading!=reading ||
                TokyoPresence.Line(game.Network1980,pose)!=Trip.Line || pose.stop!=Trip.Index ||
                (aboard?!TokyoPresence.SameTrain(TokyoPresence.Describe(Trip),pose):Trip.Stop.Name!="東京") ||
                model.Body.gameObject.activeInHierarchy==blocked)return false;

            // Inspect all ten articulated meshes under Hips, including both
            // hands, sleeves and legs. The separate floor shadow is excluded.
            var hips=model.Body.Find("Hips");
            var paper=model.Body.Find("Pocket guide");
            if(!hips || !hips.Find("Jacket/Head") || !paper)return false;
            int layer=aboard?28:0;
            var body=hips.GetComponentsInChildren<MeshRenderer>(true);
            if(body.Length<10)return false;
            foreach(var part in body)
                if(part.gameObject.activeInHierarchy==blocked || !blocked && (!part.enabled ||
                    part.gameObject.layer!=layer || !part.GetComponent<MeshFilter>().sharedMesh))return false;
            var page=paper.GetComponent<MeshRenderer>();
            if(!page || paper.gameObject.activeInHierarchy!=(reading && !blocked))return false;
            if(blocked)return true;
            if(!page.enabled || paper.gameObject.layer!=layer || !paper.GetComponent<MeshFilter>().sharedMesh)return false;
            var props=new MaterialPropertyBlock();
            page.GetPropertyBlock(props);
            if(props.GetVector("_Rows")!=new Vector4(0,3,4,8))return false;
            reader=model;
            return true;
        }

        bool OnThisTrain(int id,out Pose pose)
        {
            pose=default;
            var peers=(IDictionary)typeof(Journey).GetField("peers",PrivateField).GetValue(game);
            var peer=peers[id];
            if(peer==null || !game.Online || !Trip.Shared || !Trip.Riding || !Trip.Moving)return false;
            var type=peer.GetType();
            pose=(Pose)type.GetField("Pose").GetValue(peer);
            var model=(Commuter)type.GetField("Model").GetValue(peer);
            return pose.id==id && pose.riding && TokyoPresence.SameTrain(TokyoPresence.Describe(Trip),pose) &&
                Trip.Line.Car(pose.feet.z)==Trip.Line.Car(Trip.Feet.z) &&
                Time.unscaledTime-(float)type.GetField("SeenAt").GetValue(peer)<1.5f &&
                (bool)type.GetField("Visible").GetValue(peer) && model!=null && model.Body &&
                model.Body.gameObject.activeInHierarchy && Vector3.Distance(model.Body.position,pose.feet)<.02f;
        }

        IEnumerator CheckVestibule(string who,Pose? visitor=null,Pose? second=null)
        {
            Check(Trip.TrainZ==0,who+" riding with platform offset "+Trip.TrainZ+" m");
            Vector3 screen=default;
            float gap=0;
            bool FacingHost()
            {
                if(!OnThisTrain(0,out var host) || host.seat!=1 || Trip.Seated || Trip.DoorGap>.64f)return false;
                gap=Vector3.Distance(host.feet,Trip.Feet);
                screen=game.View.WorldToViewportPoint(host.feet+Vector3.up*1.15f);
                return gap is >.79f and <3 && screen.z>0 &&
                    Mathf.Abs(screen.x-.5f)<.08f && Mathf.Abs(screen.y-.5f)<.08f;
            }
            yield return Until(FacingHost,"seated host in view on moving train",5);
            string evidence=string.Format(Invariant,"gap={0:F2} screen={1:F2},{2:F2}",gap,screen.x,screen.y);
            if(visitor.HasValue)
            {
                float apart=Vector3.Distance(Trip.Feet,visitor.Value.feet);
                if(second.HasValue)apart=Mathf.Min(apart,Vector3.Distance(Trip.Feet,second.Value.feet));
                Check(apart>.58f,"same friend without overlapping the late rider");
                evidence+=" visitor="+apart.ToString("F2",Invariant);
            }
            Mark(who+".vestibule",evidence);
        }

        IEnumerator Late()
        {
            Vector3 initial=Trip.Feet;
            yield return Until(()=>game.PeerCount==3 && Trip.Riding && Trip.Moving,"join in motion");
            double offset=Trip.RunStart-double.Parse(Value("moving"),Invariant);
            Check(Math.Abs(offset)<.05 && Trip.Travel>0 && !Trip.Seated && Trip.Next.Name=="東京","same service");
            yield return CheckVestibule(role);
            bool second=role=="second";
            string other=second?"late":"second";
            yield return Await(other+".ready");
            int joiner=int.Parse(Value(other+".ready"),Invariant);
            int first=int.Parse(Value("guest.ready"),Invariant);
            Pose visitor=default,original=default;
            yield return Until(()=>OnThisTrain(joiner,out visitor) && OnThisTrain(first,out original) &&
                visitor.seat<0 && original.seat<0,"two standing peers after Welcome");
            float gap=Vector3.Distance(Trip.Feet,original.feet);
            Check(Trip.Feet==initial && gap>.58f && Vector3.Distance(initial,visitor.feet)>.58f,
                "distinct stable Welcome positions");
            Mark(role+".spacing",string.Format(Invariant,"x={0:F2} z={1:F2} otherX={2:F2} otherZ={3:F2} guest={4:F2}",
                initial.x,initial.z,visitor.feet.x,visitor.feet.z,gap));
            Mark(second?"second.caught":"caught",Trip.Travel.ToString("F1",Invariant)+" m");
            yield return Until(()=>!game.Online && game.PeerCount==0 && !Trip.Shared,"removed");
            float t=Trip.Time;
            yield return new WaitForSecondsRealtime(.3f);
            Check(game.Playing && Trip.Riding && Trip.Time>t,"continue offline");
            Mark(second?"second.removed":"removed");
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
            if(role=="guest")
            {
                yield return Until(()=>ReaderState(false,false),"same host and folded guide off carriage layer");
                Mark("guest.reader.platform","body 0 guide 0");
            }
        }
    }
}
