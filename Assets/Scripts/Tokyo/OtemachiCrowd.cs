using UnityEngine;
using static Shiosai.Geometry;
using static Shiosai.ShowaMesh;

namespace Shiosai
{
    // Only nearby walkers need skeletons. Selection reuses the same arrays
    // through turns, changes of line and live graphics previews.
    sealed class OtemachiCrowd
    {
        const int Max=36;
        static readonly int[] Coats={0x312e32,0x724b3c,0x283344,0xbfa886,0x715e51,0x4c5b5d,
            0x323235,0x77383d,0x798695,0x414840,0xa98060,0x484353,0x2e4950};
        readonly OtemachiTraffic traffic=new();
        readonly OtemachiTraffic.Exchange[] doors=new OtemachiTraffic.Exchange[8];
        TokyoLine line;
        int doorDye;
        int station,carried=-1;
        readonly bool[] present=new bool[DoorWalkers];
        const int DoorWalkers=16;
        readonly Transform frame;
        readonly Commuter[] pool=new Commuter[Max];
        readonly Transform[] cases=new Transform[Max];
        readonly Transform leather,black;
        readonly int[] identity=new int[Max],selected=new int[Max],owners;
        readonly float[] scores=new float[Max];
        readonly OtemachiTraffic.Walker[] snapshots;
        readonly bool[] visible;

        public OtemachiCrowd(Transform site,Material material)
        {
            frame=Root("乗換客",site);
            snapshots=new OtemachiTraffic.Walker[traffic.Count+DoorWalkers];
            visible=new bool[traffic.Count+DoorWalkers];
            owners=new int[traffic.Count+DoorWalkers];
            for(int i=0;i<Max;i++)identity[i]=-1;
            for(int i=0;i<owners.Length;i++)owners[i]=-1;
            leather=Case(frame,material,0x57392b);
            black=Case(frame,material,0x26282a);
        }

        // Separate prototypes share their meshes with each visible office worker.
        internal static Transform Case(Transform frame,Material material,int colour)
        {
            var g=new ShowaMesh(material);
            int seam=colour==0x26282a?0x131417:0x321e15;
            g.Panel(0,-.222f,0,.407f,.292f,.086f,.023f,colour,Grip);
            foreach(int hand in new[]{-1,1})
            {
                g.Panel(0,-.222f,.042f*hand,.421f,.304f,.012f,.026f,seam,Grip);
                g.Panel(0,-.222f,.049f*hand,.411f,.294f,.008f,.021f,colour,Grip);
                g.Panel(0,-.133f,.055f*hand,.402f,.106f,.01f,.011f,colour,Grip);
                g.Box(0,-.18f,.06f*hand,.385f,.003f,.002f,0xb99e7a,Timber);
                g.Box(hand*.136f,-.091f,.056f,.034f,.042f,.012f,0xc19c6f,Bright);
                g.Box(hand*.136f,-.088f,.064f,.021f,.016f,.007f,0x4f4237,Bright);
                g.Box(hand*.063f,-.068f,0,.033f,.012f,.023f,0xc09d69,Steel);
                g.Rod(new(hand*.064f,-.065f,0),new(hand*.051f,0,0),.007f,seam,Grip,8);
            }
            g.Rod(new(-.056f,0,0),new(.056f,0,0),.011f,seam,Grip,10);
            var prototype=g.Bake("鞄",frame);
            prototype.gameObject.SetActive(false);
            return prototype;
        }

        void SampleDoors(TokyoTrip trip,double clock,bool near,bool opposite,int limit)
        {
            bool here=trip.Hub!=null;
            for(int k=0;k<doors.Length;k++)
            {
                var exchange=doors[k];
                int direction=exchange.Direction;
                bool across=direction!=trip.Direction;
                if(across && !opposite || k%4>=limit/12+1)continue;
                double interval=trip.Shared?line.Timetable.Interval:126;
                float phase;
                int serial;
                float offset;
                if(!near)
                {
                    // Keep standing passengers attached to the car throughout
                    // the run, beyond the station geometry's draw distance.
                    phase=0;offset=trip.TrainZ;serial=carried;
                    if(serial<0)continue;
                }
                else if(trip.Shared)
                {
                    var train=trip.OtemachiTrain(direction,out double call,out _);
                    phase=(float)(trip.SyncSeconds-call);
                    offset=train.z-trip.OtemachiZ;
                    serial=(int)System.Math.Round((call-line.Timetable.Offset(station,direction))/interval)&1;
                }
                else
                {
                    phase=across?trip.OppositeTime:here?trip.Time:-trip.Remaining;
                    offset=across?trip.OffsetAt(phase,direction):trip.TrainZ-trip.OtemachiZ;
                    if((across || !trip.Riding) && phase>84.5f)phase-=(float)interval;
                    serial=(int)System.Math.Floor((clock-phase)/interval+.25)&1;
                }
                if(!across && near)carried=phase>exchange.InsideAt?1-serial:serial;
                int first=traffic.Count+2*k;
                present[2*k+serial]=true;
                present[2*k+1-serial]=near;
                snapshots[first+serial]=exchange.At(phase,interval,offset);
                if(near)snapshots[first+1-serial]=exchange.At(phase+interval,interval,offset);
            }
        }

        void Select(Vector3 eye,double clock,int limit,TokyoTrip trip,bool near,bool opposite)
        {
            System.Array.Clear(visible,0,visible.Length);
            int n=0;
            System.Array.Clear(present,0,present.Length);
            if(limit>0)SampleDoors(trip,clock,near,opposite,limit);
            for(int i=near?0:traffic.Count;i<snapshots.Length && limit>0;i++)
            {
                if(i<traffic.Count && i%3>=limit/12)continue;
                var state=i<traffic.Count?traffic.Sample(i,clock):snapshots[i];
                if(i>=traffic.Count && !present[i-traffic.Count])continue;
                var offset=state.Site-eye;
                // Penalize a different floor. The two decks can share X and Z.
                float score=offset.sqrMagnitude+offset.y*offset.y*62;
                if(score>74*74 || offset.sqrMagnitude<.175f || n==limit && score>=scores[n-1])continue;
                snapshots[i]=state;
                int place=Mathf.Min(n,limit-1);
                while(place>0 && scores[place-1]>score)
                {
                    scores[place]=scores[place-1];selected[place]=selected[place-1];place--;
                }
                scores[place]=score;selected[place]=i;
                if(n<limit)n++;
            }
            for(int k=0;k<n;k++)visible[selected[k]]=true;
            for(int k=0;k<Max;k++)
            {
                int id=identity[k];
                if(id<0 || visible[id])continue;
                owners[id]=-1;
                identity[k]=-1;
                pool[k].Body.gameObject.SetActive(false);
            }
            int free=0;
            for(int k=0;k<n;k++)
            {
                int id=selected[k];
                if(owners[id]>=0)continue;
                while(identity[free]>=0)free++;
                owners[id]=free;
                identity[free]=id;
                // A transfer walker keeps the same clothes across decks.
                // Doors reuse local slot numbers on four different lines.
                int key=137*id+71*(id/5)+(id>=traffic.Count?doorDye:0);
                int shade=Coats[key%Coats.Length],profile=(key/7)%PassengerTailor.Styles;
                var body=pool[free]??=new Commuter(frame,shade,profile);
                body.Outfit(shade,profile,(key/42&1)!=0);
                body.Body.gameObject.SetActive(true);
                bool bag=key%4==1 || key%5==2;
                body.Carrying=bag;
                if(bag)
                {
                    var source=key%2==0?leather:black;
                    var item=cases[free];
                    if(!item)
                    {
                        item=cases[free]=Root("通勤鞄",body.Body);
                        item.gameObject.AddComponent<MeshFilter>();
                        var renderer=item.gameObject.AddComponent<MeshRenderer>();
                        renderer.sharedMaterial=source.GetComponent<MeshRenderer>().sharedMaterial;
                        renderer.lightProbeUsage=UnityEngine.Rendering.LightProbeUsage.Off;
                    }
                    item.GetComponent<MeshFilter>().sharedMesh=source.GetComponent<MeshFilter>().sharedMesh;
                }
                if(cases[free])cases[free].gameObject.SetActive(bag);
            }
        }

        public void Place(TokyoTrip trip,double clock,int limit,Transform stationFrame,bool opposite)
        {
            if(line!=trip.Line)
            {
                // Return only the door slots. Otherwise the previous
                // platform's coat can survive a direct switch of lines.
                for(int k=0;k<Max;k++)
                    if(identity[k]>=traffic.Count)
                    {
                        owners[identity[k]]=-1;
                        identity[k]=-1;
                        pool[k].Body.gameObject.SetActive(false);
                    }
                line=trip.Line;
                doorDye=line.Code switch {"T"=>7,"C"=>21,"I"=>35,_=>0};
                station=line.Index("大手町");
                carried=-1;
                if(station>=0)
                    for(int k=0;k<doors.Length;k++)
                        doors[k]=new OtemachiTraffic.Exchange(line,k<4?1:-1,k%4);
            }
            bool near=stationFrame!=null;
            bool show=limit>0 && station>=0 && (near || carried>=0 && !trip.InPassage);
            if(frame.gameObject.activeSelf!=show)frame.gameObject.SetActive(show);
            if(!show)return;
            var deck=OtemachiPlan.Find(line.Code,trip.Direction);
            float bearing=deck.Yaw;
            if(near)frame.SetPositionAndRotation(stationFrame.position,stationFrame.rotation);
            else
            {
                var rotation=Quaternion.Euler(0,-bearing,0);
                frame.SetLocalPositionAndRotation(Vector3.right*(deck.Mid*trip.Direction*(deck.Pair?-1:1))-rotation*deck.Origin,rotation);
            }
            Select(frame.InverseTransformPoint(trip.Feet),clock,Mathf.Clamp(limit,0,Max),trip,near,opposite);
            for(int k=0;k<Max;k++)
            {
                int id=identity[k];
                if(id<0)continue;
                var state=snapshots[id];
                var person=pool[k];
                var point=frame.TransformPoint(state.Site);
                var door=id<traffic.Count?null:doors[(id-traffic.Count)/2];
                if(door!=null && state.Ground==OtemachiTraffic.Surface.Floor)
                    point.y+=Commuter.CarFloor*door.Vinyl(state.Site);
                person.Detail((point-trip.Feet).sqrMagnitude);
                float yaw=state.Yaw-bearing;
                if(state.Ground==OtemachiTraffic.Surface.Steps)
                    person.PoseOnSteps(point,yaw,clock,id,state.Along,OtemachiPlan.StepLength,state.Riser);
                else if(state.Pivot!=0)
                    person.PoseTurn(point,yaw,clock,id,state.Pivot,state.Look);
                else if(door!=null && state.CadenceSpeed>0)
                    person.PoseBoarding(point,yaw,clock,id,door,state);
                else if(state.CadenceSpeed>0)
                    person.PoseAlong(point,yaw,clock,id,state.Along,state.CadenceSpeed,
                        state.Speed/state.CadenceSpeed,state.Look);
                else
                    person.PoseAt(point,yaw,false,state.Speed>0 && state.Ground!=OtemachiTraffic.Surface.Belt,clock,id,state.Speed);
                if(cases[k] && cases[k].gameObject.activeSelf)
                {
                    float swing=state.Speed==0 || state.Ground==OtemachiTraffic.Surface.Belt?0:
                        state.CadenceSpeed>0?Mathf.Sin(state.BoardStep*Mathf.PI)*3*(state.Speed/state.CadenceSpeed):
                        Mathf.Sin((float)(clock*6.5%6.283185)+id)*4;
                    var orientation=Quaternion.Euler(0,yaw+90,0)*Quaternion.Euler(0,0,swing);
                    cases[k].SetPositionAndRotation(person.RightGrip,orientation);
                }
            }
        }
    }
}
