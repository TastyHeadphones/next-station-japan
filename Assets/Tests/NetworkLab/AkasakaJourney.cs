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
                yield return Until(()=>Trip.Boarding && Trip.Time<21,"Akasaka M arrival",135);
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
        }
    }
}
