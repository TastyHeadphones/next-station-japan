using System.Collections;
using UnityEngine;

namespace Shiosai.NetworkLab
{
    public sealed partial class NetworkJourney
    {
        // Independent of CentralWalk.Track. The Tokyo site origin is at B1.
        static Vector3 CentralFrame(string line,int dir,Vector3 site)=>site+(line=="M"?
            new Vector3(6.72f*dir,4,0):new Vector3(60+16.02f*dir,18,19));

        IEnumerator CentralLeg(float x,float y,float z)
        {
            var walk=Trip.Central;
            Vector3 target=new(x,y,z);
            Vector3 delta=target-walk.Position;
            delta.y=0;
            int n=Mathf.CeilToInt(delta.magnitude/.14f);
            for(int i=0;i<n;i++)
            {
                Vector3 start=walk.Position;
                delta=target-start;
                delta.y=0;
                Trip.Yaw=Mathf.Atan2(delta.x,delta.z)*Mathf.Rad2Deg;
                Trip.Walk(Vector2.up,delta.magnitude/(n-i));
                float step=Vector3.Distance(start,walk.Position);
                Check(step>.09f && step<.2f && Trip.Central==walk && !Trip.Riding,
                    "Tokyo discontinuity or collision at "+start+" toward "+target);
                if(i%10==9)yield return null;
            }
            yield return null;
            Check(game.Online && Trip.Shared && !walk.OnEscalator && Vector3.Distance(walk.Position,target)<.02f &&
                TokyoPresence.Valid(game.Network1980,TokyoPresence.Describe(Trip),game.RailTime),
                "Tokyo walk "+walk.Position+" toward "+target);
        }

        uint centralSequence;
        bool CentralObserved(int id,string line,int dir,Vector3 station,float yaw,bool nearby,out string evidence)
        {
            evidence=null;
            var peers=(IDictionary)typeof(Journey).GetField("peers",PrivateField).GetValue(game);
            var peer=peers[id];
            if(peer==null || !game.Online || !Trip.Shared || game.PeerCount!=1)return false;
            var type=peer.GetType();
            var pose=(Pose)type.GetField("Pose").GetValue(peer);
            var model=(Commuter)type.GetField("Model").GetValue(peer);
            var n=game.Network1980;
            if(pose.id!=id || pose.riding || pose.seat!=-1 || pose.direction!=dir ||
                !RideSession.Newer(pose.sequence,centralSequence) ||
                Time.unscaledTime-(float)type.GetField("SeenAt").GetValue(peer)>1 ||
                !(bool)type.GetField("Visible").GetValue(peer) || !TokyoPresence.Central(n,pose) ||
                TokyoPresence.Line(n,pose).Code!=line || !TokyoPresence.Valid(n,pose,game.RailTime) ||
                TokyoPresence.Nearby(n,TokyoPresence.Describe(Trip),pose,game.RailTime)!=nearby ||
                Vector3.Distance(pose.feet,station)>.01f || Mathf.Abs(Mathf.DeltaAngle(pose.yaw,yaw))>.1f)return false;
            Vector3 expected=CentralFrame(Trip.Line.Code,Trip.Direction,station);
            if(model==null || !model.Body || !model.Body.gameObject.activeInHierarchy ||
                Vector3.Distance(game.World(pose),expected)>.01f || Vector3.Distance(model.Body.position,expected)>.01f ||
                Mathf.Abs(Mathf.DeltaAngle(model.Body.eulerAngles.y,yaw))>.1f)return false;
            centralSequence=pose.sequence;
            Vector3 body=model.Body.position;
            evidence=string.Format(Invariant,"{0} {1} seq={2} x={3:F3} y={4:F3} z={5:F3} yaw={6} near={7}",
                line,pose.direction,pose.sequence,body.x,body.y,body.z,
                Mathf.RoundToInt(Mathf.DeltaAngle(0,model.Body.eulerAngles.y)),nearby?1:0);
            return true;
        }

        IEnumerator CentralPair(int id,string phase,(string line,int dir,Vector3 pos) a,
            (string line,int dir,Vector3 pos) b,bool nearby,bool stairs=false)
        {
            bool host=role=="host";
            var local=host?a:b;
            var peer=host?b:a;
            Trip.Yaw=host?90:-90;
            Check(Trip.Line.Code==local.line && Trip.Direction==local.dir && Trip.Central.OnStairs==stairs &&
                Vector3.Distance(Trip.Feet,CentralFrame(local.line,local.dir,local.pos))<.01f,
                "Tokyo observer frame "+phase);
            string observed=null;
            yield return Until(()=>CentralObserved(id,peer.line,peer.dir,peer.pos,host?-90:90,nearby,out observed),
                "Tokyo remote body, frame and proximity "+phase,35);
            string suffix=".central."+phase;
            Mark(role+suffix,observed);
            yield return Await((host?"guest":"host")+suffix);
        }

        IEnumerator Central()
        {
            bool host=role=="host";
            string other=host?"guest":"host";
            yield return Until(()=>game.PeerCount==1,"Tokyo pair");
            yield return Await(other+".ready");
            int id=int.Parse(Value(other+".ready"),Invariant);
            game.Visit(host?"M":"JO","東京",1);
            Check(Trip.Shared && Trip.Central!=null && Trip.Central.OnPlatform,"Tokyo origin");
            Vector3 metro=new(-3.25f,-4,1.5f),rapid=new(-69,-18,-1.5f);
            Trip.Feet=Trip.Central.Track(host?metro:rapid);
            yield return CentralPair(id,"origin",("M",1,metro),("JO",1,rapid),false);

            // Walk from opposite platforms. No further repositioning or roster actions.
            float lane=host?-60.6f:-59.4f;
            if(host)
            {
                // The paired M columns at z=27 extend to z=27.66.
                // Cross the aisle before them, then take the central stair lane.
                yield return CentralLeg(-3.25f,-4,26);
                yield return CentralLeg(.59f,-4,26);
                yield return CentralLeg(.59f,0,52.59f);
                yield return CentralLeg(lane,0,52.59f);
            }
            else
            {
                yield return CentralLeg(-69,-14,13);
                yield return CentralLeg(lane,-14,13);
            }
            Check(Trip.Central.Hall,"Tokyo hall entrance");
            yield return CentralPair(id,"halls",("M",1,new(-60.6f,0,52.59f)),("JO",1,new(-59.4f,-14,13)),false);
            yield return CentralLeg(lane,-7,32);
            yield return CentralPair(id,"meeting",("M",1,new(-60.6f,-7,32)),("JO",1,new(-59.4f,-7,32)),true,true);
            yield return CentralLeg(lane,host?-8.5f:-5.5f,host?29:35);
            yield return CentralPair(id,"cross",("JO",1,new(-60.6f,-8.5f,29)),("M",1,new(-59.4f,-5.5f,35)),true,true);
            yield return CentralLeg(lane,-14,13);
            yield return CentralPair(id,"landing",("JO",1,new(-60.6f,-14,13)),("JO",1,new(-59.4f,-14,13)),true);

            float island=host?-69:-51;
            yield return CentralLeg(island,-14,13);
            yield return CentralLeg(island,-16,4);
            yield return CentralPair(id,"split",("JO",1,new(-69,-16,4)),("JO",-1,new(-51,-16,4)),false,true);
            yield return CentralLeg(island,-18,-1.5f);
            Check(Trip.Central.OnPlatform && Trip.Central.Level==5 && !Trip.InPassage,"Tokyo B5");
            yield return CentralPair(id,"platforms",("JO",1,rapid),("JO",-1,new(-51,-18,-1.5f)),false);
        }
    }
}
