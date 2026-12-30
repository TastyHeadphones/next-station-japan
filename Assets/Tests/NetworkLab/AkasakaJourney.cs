using System.Collections;
using UnityEngine;

namespace Shiosai.NetworkLab
{
    public sealed partial class NetworkJourney
    {
        // Fixed survey points in station metres. Keep this independent from
        // AkasakaWalk.Origin and Track so a wrong rebase fails on both peers.
        readonly struct AkasakaPoint
        {
            public readonly string Line;
            public readonly int Sign;
            public readonly Vector3 Site;
            public readonly bool Riding;
            public Vector3 Frame=>new(Line=="G"?-5.45f:5.45f,Sign>0?0:-4.8f,0);
            public Vector3 Wire=>Riding?Site-Frame:Site;
            public AkasakaPoint(string line,int sign,float x,float y,float z,bool riding=false)
            {
                Line=line;Sign=sign;Site=new(x,y,z);Riding=riding;
            }
        }

        IEnumerator AkasakaLeg(float x,float y,float z)
        {
            var walk=Trip.Akasaka;
            Vector3 target=new(x,y,z);
            Vector3 delta=target-walk.Position;
            delta.y=0;
            int steps=Mathf.CeilToInt(delta.magnitude/.14f);
            for(int i=0;i<steps;i++)
            {
                Vector3 start=walk.Position;
                delta=target-start;
                delta.y=0;
                Trip.Yaw=Mathf.Atan2(delta.x,delta.z)*Mathf.Rad2Deg;
                Trip.Walk(Vector2.up,delta.magnitude/(steps-i));
                float distance=Vector3.Distance(start,walk.Position);
                Check(distance>.09f && distance<.20f && Trip.Akasaka==walk && !Trip.Riding,
                    "Akasaka collision or jump at "+start+" toward "+target);
                if(i%10==9)yield return null;
            }
            yield return null;
            Check(game.Online && Trip.Shared && Vector3.Distance(walk.Position,target)<.01f &&
                TokyoPresence.Valid(game.Network1980,TokyoPresence.Describe(Trip),game.RailTime),
                "Akasaka walk "+walk.Position+" toward "+target);
        }

        uint akasakaSequence;
        bool AkasakaObserved(int id,AkasakaPoint here,AkasakaPoint other,float yaw,bool near,out string evidence)
        {
            evidence=null;
            var peers=(IDictionary)typeof(Journey).GetField("peers",PrivateField).GetValue(game);
            var peer=peers[id];
            if(peer==null || !game.Online || !Trip.Shared || game.PeerCount!=1)return false;
            var type=peer.GetType();
            var pose=(Pose)type.GetField("Pose").GetValue(peer);
            var model=(Commuter)type.GetField("Model").GetValue(peer);
            var n=game.Network1980;
            var local=TokyoPresence.Describe(Trip);
            if(pose.id!=id || pose.riding!=other.Riding || pose.seat!=-1 || pose.direction!=other.Sign ||
                !RideSession.Newer(pose.sequence,akasakaSequence) ||
                Time.unscaledTime-(float)type.GetField("SeenAt").GetValue(peer)>1 ||
                !(bool)type.GetField("Visible").GetValue(peer) || !TokyoPresence.Akasaka(n,pose) ||
                TokyoPresence.Line(n,pose).Code!=other.Line || !TokyoPresence.Valid(n,pose,game.RailTime) ||
                TokyoPresence.Nearby(n,local,pose,game.RailTime)!=near ||
                TokyoPresence.Nearby(n,pose,local,game.RailTime)!=near ||
                (other.Riding && here.Riding && !TokyoPresence.SameTrain(local,pose)) ||
                Vector3.Distance(pose.feet,other.Wire)>.01f || Mathf.Abs(Mathf.DeltaAngle(pose.yaw,yaw))>.1f)return false;
            Vector3 expected=other.Site-here.Frame;
            if(model==null || !model.Body || !model.Body.gameObject.activeInHierarchy ||
                Vector3.Distance(game.World(pose),expected)>.01f || Vector3.Distance(model.Body.position,expected)>.01f ||
                Mathf.Abs(Mathf.DeltaAngle(model.Body.eulerAngles.y,yaw))>.1f)return false;
            akasakaSequence=pose.sequence;
            Vector3 body=model.Body.position;
            evidence=string.Format(Invariant,
                "{0} {1} seq={2} x={3:F3} y={4:F3} z={5:F3} yaw={6} near={7} rider={8} arrival={9:F3}",
                other.Line,pose.direction,pose.sequence,body.x,body.y,body.z,
                Mathf.RoundToInt(Mathf.DeltaAngle(0,model.Body.eulerAngles.y)),near?1:0,pose.riding?1:0,pose.arrival);
            return true;
        }

        IEnumerator AkasakaPair(int id,string phase,AkasakaPoint a,AkasakaPoint b,bool near=true)
        {
            bool host=role=="host";
            var here=host?a:b;
            var other=host?b:a;
            Trip.Yaw=host?90:-90;
            Check(Trip.Line.Code==here.Line && Trip.Direction==here.Sign && Trip.Riding==here.Riding &&
                Trip.Akasaka.Level==(here.Sign>0?1:2) && Trip.InPassage==(phase=="stairs") &&
                Vector3.Distance(Trip.Feet,here.Site-here.Frame)<.01f,"Akasaka observer frame "+phase);
            string observed=null;
            yield return Until(()=>AkasakaObserved(id,here,other,host?-90:90,near,out observed),
                "Akasaka peer frame and proximity "+phase,25);
            string suffix=".akasaka."+phase;
            Mark(role+suffix,observed);
            yield return Await((host?"guest":"host")+suffix);
        }

        IEnumerator Akasaka()
        {
            bool host=role=="host";
            string other=host?"guest":"host";
            yield return Until(()=>game.PeerCount==1,"Akasaka pair");
            yield return Await(other+".ready");
            int id=int.Parse(Value(other+".ready"),Invariant);
            game.Visit(host?"G":"M",AkasakaWalk.Station,1);
            Check(Trip.Shared && Trip.Akasaka!=null && Trip.Akasaka.OnPlatform,"Akasaka B1");
            float edge=host?2.68f:-2.68f,lane=host?.55f:-.55f,door=host?3:-3;
            Trip.Feet=Trip.Akasaka.Track(new(-edge,0,door));
            yield return AkasakaPair(id,"origin",new("G",1,-2.68f,0,3),new("M",1,2.68f,0,-3));

            // From here on only normal walking and the door action change location.
            yield return AkasakaLeg(edge,0,door);
            yield return AkasakaPair(id,"cross",new("M",1,2.68f,0,3),new("G",1,-2.68f,0,-3));
            yield return AkasakaLeg(edge,0,26);
            yield return AkasakaLeg(lane,0,26);
            yield return AkasakaLeg(lane,host?-2.8f:-2,host?20:21.6f);
            yield return AkasakaPair(id,"stairs",new("M",-1,.55f,-2.8f,20),new("G",1,-.55f,-2,21.6f));

            // Stand directly across the slab within twelve metres. The bodies
            // still project into the scene but proximity voice must be barred.
            if(host)
            {
                yield return AkasakaLeg(lane,-4.8f,15);
                yield return AkasakaLeg(edge,-4.8f,15);
            }
            else
            {
                yield return AkasakaLeg(lane,0,26);
                yield return AkasakaLeg(edge,0,26);
                yield return AkasakaLeg(edge,0,15);
            }
            yield return AkasakaPair(id,"slab",new("M",-1,2.68f,-4.8f,15),new("G",1,-2.68f,0,15),false);
            if(!host)
            {
                yield return AkasakaLeg(edge,0,26);
                yield return AkasakaLeg(lane,0,26);
                yield return AkasakaLeg(lane,-4.8f,15);
                yield return AkasakaLeg(edge,-4.8f,15);
            }
            yield return AkasakaLeg(edge,-4.8f,door);
            AkasakaPoint guest=new("G",-1,-2.68f,-4.8f,-3);
            yield return AkasakaPair(id,"lower",new("M",-1,2.68f,-4.8f,3),guest);

            // Only the host chooses the service. If the dwell is too short
            // wait for the next train without modifying the shared rail clock.
            if(host)
            {
                yield return Until(()=>Trip.Boarding && Trip.Time<12,"Akasaka M arrival",135);
                Check(Trip.Use()==Action.Board,"Akasaka host boards M");
                Mark("akasaka.service",Trip.RunStart.ToString("F3",Invariant));
            }
            else yield return Until(()=>Marked("akasaka.service"),"Akasaka host aboard",140);
            AkasakaPoint aboard=new("M",-1,5.17f,-4.8f,3,true);
            yield return AkasakaPair(id,"across",aboard,guest);
            if(!host)
            {
                yield return AkasakaLeg(2.68f,-4.8f,door);
                Check(Trip.Boarding && Trip.Use()==Action.Board,"Akasaka guest boards M");
            }
            yield return AkasakaPair(id,"aboard",aboard,new("M",-1,5.17f,-4.8f,-3,true));
            if(!host)
            {
                Check(game.UseTokyoAction()==Action.Leave,"Akasaka guest steps back");
                yield return Until(()=>!game.CrossingDoor,"clear M doorway");
                yield return AkasakaLeg(-2.68f,-4.8f,-3);
                yield return AkasakaLeg(-2.68f,-4.8f,3);
            }
            Trip.Yaw=host?-90:90;
            Trip.Pitch=4;
            Mark(role+".akasaka.ready");
            yield return Await(other+".akasaka.ready");
            yield return AkasakaDeparture(id,double.Parse(Value("akasaka.service"),Invariant));
        }

        // The guest waves from the Ginza edge of B2. Measure the actual
        // Marunouchi train in each scene, relative to the same station sign.
        IEnumerator AkasakaDeparture(int id,double arrival)
        {
            bool host=role=="host";
            var line=game.Network1980.Line("M");
            int stop=line.Index(AkasakaWalk.Station);
            var peer=((IDictionary)typeof(Journey).GetField("peers",PrivateField).GetValue(game))[id];
            T Read<T>(string name)=>(T)peer.GetType().GetField(name).GetValue(peer);
            var model=Read<Commuter>("Model");
            var city=typeof(Journey).GetField("city",PrivateField).GetValue(game);
            var station=SceneBody(city,"akasaka");
            var island=city.GetType().GetField("akasaka",PrivateField).GetValue(city);
            var units=(System.Array)island.GetType().GetField("units",PrivateField).GetValue(island);
            var inbound=new TokyoTrip(line,stop+1,-1);
            foreach(string phase in new[]{"wave","moving","next"})
            {
                bool next=phase=="next";
                double moment=next?line.Timetable.Interval-17:phase=="wave"?24:36;
                if(!next)
                {
                    yield return Until(()=>game.RailTime>=arrival+moment-.85,"Akasaka greeting",30);
                    typeof(Journey).GetField("waveUntil",PrivateField).SetValue(game,Time.time+2.5f);
                }
                yield return Until(()=>game.RailTime>=arrival+moment,"Akasaka "+phase,85);
                string observed=null;
                bool Observe()
                {
                    var p=Read<Pose>("Pose");
                    var n=game.Network1980;
                    double time=game.RailTime-arrival;
                    if(!game.Online || game.PeerCount!=1 || !Trip.Shared || NetworkVoice() || !game.Silent ||
                       Trip.Riding!=host || p.riding==host || p.id!=id || p.direction!=-1 || p.seat!=-1 ||
                       !RideSession.Newer(p.sequence,akasakaSequence) || Read<Commuter>("Model")!=model ||
                       Time.unscaledTime-Read<float>("SeenAt")>1 || !TokyoPresence.Valid(n,p,game.RailTime) ||
                       !TokyoPresence.Akasaka(n,p) || TokyoPresence.Line(n,p)?.Code!=(host?"G":"M") ||
                       System.Math.Abs((host?Trip.RunStart:p.arrival)-arrival)>.01 ||
                       TokyoPresence.Nearby(n,TokyoPresence.Describe(Trip),p,game.RailTime)!=(phase=="wave") ||
                       time>moment+1.4)return false;
                    var unit=units.GetValue(3);
                    var train=host?SceneBody(city,"train"):unit==null?null:(Transform)unit.GetType().GetField("Body").GetValue(unit);
                    bool active=model.Body.gameObject.activeInHierarchy;
                    if(!train || !train.gameObject.activeInHierarchy)return false;
                    float z=station.InverseTransformPoint(train.position).z;
                    if(next)
                    {
                        if(active || Read<bool>("Visible") || !float.IsPositiveInfinity(game.World(p).x) ||
                           !host && Mathf.Abs(z-inbound.Path((float)(line.Timetable.Interval-time)))>.04f)return false;
                        observed=string.Format(Invariant,"hidden {0} {1:F3} {2:F3}",p.sequence,time,host?0:z);
                        return true;
                    }
                    if(!active || !Read<bool>("Visible") || !p.wave || !station.gameObject.activeInHierarchy ||
                        (float)typeof(Commuter).GetField("waving",PrivateField).GetValue(model)<.8f)return false;
                    var pose=host?new Vector3(-2.68f,-4.8f,3):new Vector3(-.28f,0,3);
                    var target=(host?station:train).TransformPoint(pose);
                    if(Vector3.Distance(p.feet,pose)>.01f || Vector3.Distance(target,model.Body.position)>.015f ||
                        Vector3.Distance(target,game.World(p))>.015f)return false;
                    var eye=game.View.WorldToViewportPoint(model.Body.position+Vector3.up*1.4f);
                    if(eye.z<=0 || Mathf.Abs(eye.x-.5f)>.42f || Mathf.Abs(eye.y-.5f)>.17f)return false;
                    platformPassenger=model;
                    observed=string.Format(Invariant,"wave {0} {1:F3} {2:F3} {3:F3} {4:F3} {5:F3}",
                        p.sequence,time,z,model.Body.position.z,eye.x,eye.y);
                    return true;
                }
                yield return Until(Observe,"Akasaka "+role+" "+phase+" model and service",5);
                akasakaSequence=Read<Pose>("Pose").sequence;
                if(akasakaViews && !next)CaptureView("M-"+phase);
                Mark(role+".akasaka."+phase,observed);
                yield return Await((host?"guest":"host")+".akasaka."+phase);
            }
        }
    }
}
