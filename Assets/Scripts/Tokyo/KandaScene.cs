using UnityEngine;
using static Shiosai.Geometry;
using static Shiosai.KandaRail;

namespace Shiosai
{
    // One shared city, viewed from the rapid, local and subway frames. Scene
    // objects live outside the active line so the view survives a platform change.
    internal sealed class KandaScene
    {
        public readonly Transform Body;
        readonly KandaStation.Clocks clocks=new();
        readonly Material skin,windows,site;
        readonly TokyoNetwork network;
        readonly ShowaTrain[] traffic=new ShowaTrain[6];
        readonly TokyoTrip[] service=new TokyoTrip[6];
        public float Surface=>Body.localPosition.y+WaterY;
        public KandaScene(Transform root,Material skin,Material coach,Material trees,Material windows,TokyoNetwork network,RenderTexture reflection)
        {
            this.skin=coach; this.windows=windows;
            // Background trains require the national consist definitions even
            // in the subway demo. They are never part of its playable network.
            this.network=network.Line("JC")!=null?network:new TokyoNetwork(false);
            Body=Root("御茶ノ水 • 神田川",root);
            site=new Material(skin);
            site.SetFloat("_Riverside",1);
            site.SetTexture("_Reflected",reflection);
            KandaRail.Build(Body,site,trees);
            KandaTown.Build(Body,site,trees);
            KandaBridges.Build(Body,site);
            KandaStation.Build(Body,site,clocks);
            for(int i=0;i<6;i++)
            {
                var line=this.network.Line(i<2?"JC":i<4?"JB":"M");
                service[i]=new TokyoTrip(line,line.Index("御茶ノ水"),(i&1)==0?1:-1);
            }
        }

        public void Dispose()=>Object.Destroy(site);

        public static bool InRange(TokyoTrip t)
        {
            if(!Present(t))return false;
            if(Metro(t))return Mathf.Abs(StationZ(t)+126)<197;
            return Mathf.Abs(StationZ(t))<585;
        }

        public static bool OpenCut(TokyoTrip t)
        {
            if(!Metro(t))return false;
            float station=StationZ(t);
            float camera=(t.Riding?t.Feet.z:0)-station;
            return camera is >North and <South;
        }

        // Project passengers from car-local coordinates before the render pass.
        // The network tick runs before scene transforms are updated.
        internal static Quaternion CarPoint(TokyoTrip t,ref Vector3 point,float at)
        {
            if(t.Line.Code!="JB" || !InRange(t))return Quaternion.identity;
            Frame(t,out var origin,out var rotation);
            return LocalCar(t.Line,t.Direction,t.TrainZ-StationZ(t),origin,rotation,ref point,at);
        }

        internal static Quaternion LocalCar(TokyoLine line,int sign,float offset,Vector3 origin,
            Quaternion rotation,ref Vector3 point,float at)
        {
            float z=line.Centre(line.Car(at));
            float d=offset+z;
            float x=KandaWalk.Rail("JB",sign);
            var centre=origin+rotation*Local(d,x);
            var forward=rotation*(Local(d+1,x)-Local(d-1,x));
            var car=Quaternion.LookRotation(forward);
            point=centre+car*(point-Vector3.forward*z);
            return car;
        }

        // Shared with remote passengers. Decide which physical service is
        // present on the unoccupied tracks before projecting any of its cars.
        internal static float TrafficOffset(float phase,float interval,float dwell,int dir,out bool inbound)
        {
            float elapsed=phase-dwell;
            float part=Mathf.Max(0,Mathf.Min(elapsed,interval-dwell-elapsed));
            inbound=elapsed>(interval-dwell)*.5f;
            return (inbound?-1:1)*dir*.475f*part*part;
        }

        internal static bool TrafficVisible(string id,float offset,Vector3 centre)=>
            Mathf.Abs(offset)<495 && (id!="M" || offset is >45 and <209) && centre.sqrMagnitude<490*490;

        public void Place(TokyoTrip t,float hour,double clock,ShowaTrain train)
        {
            string code=t.Line.Code;
            int sign=t.Direction;
            float centre=-StationZ(t);
            Frame(t,out var origin,out var rotation);
            Body.SetLocalPositionAndRotation(origin,rotation);
            clocks.TimeAt(hour);
            if(code=="JB")train.AlignLocal(Body,centre+t.TrainZ,sign);
            for(int i=0;i<service.Length;i++)
            {
                var s=service[i];
                string id=s.Line.Code;
                int dir=s.Direction;
                bool occupied=id==code && dir==sign;
                float interval=t.Shared?(float)s.Line.Timetable.Interval:114;
                float phase;
                if(t.Shared)phase=s.Line.Timetable.Phase(s.Index,dir,t.SyncSeconds);
                else if(t.Kanda!=null && id!="M")phase=t.Kanda.TimeFor(id,dir);
                else phase=Mathf.Repeat((float)(clock%interval)+i*23+4,interval);
                float offset=TrafficOffset(phase,interval,s.Dwell,dir,out _);
                var p=Site(id,dir,offset);
                bool visible=!occupied && TrafficVisible(id,offset,Body.TransformPoint(p));
                if(traffic[i]!=null)traffic[i].Body.gameObject.SetActive(visible);
                if(!visible)continue;
                var display=traffic[i]??=new ShowaTrain(Body,skin,windows,s.Line);
                display.ShowService(s,phase,p,Yaw(id,offset));
                if(id=="JB")display.AlignLocal(Body,offset,dir);
            }
        }
    }
}
