using UnityEngine;

namespace Shiosai
{
    // A small fixed pool travels with the train and the two visible platforms.
    // The same seat calculation is used for rendering and the interaction prompt.
    sealed class TokyoPassengers
    {
        readonly Commuter[] people=new Commuter[22];
        const int Regulars=4;

        public TokyoPassengers(Transform root)
        {
            int[] colours={0x343948,0x875848,0x2b3036,0x62493b,0xb19972,0x2b3d43,0x3d3936,0x485151};
            for(int i=0;i<people.Length;i++)
                people[i]=new Commuter(root,colours[i%colours.Length],i<Regulars?i*2+1:i);
        }

        static Vector3 Seat(TokyoLine l,int i)
        {
            int car=i<2?0:l.Cars-1;
            int side=(i&1)==0?-1:1;
            float offset=(l.Door(0)+l.Door(1))*.5f;
            return new(.986f*side,0,l.Centre(car)+(i<2?offset:-offset)+.43f*side);
        }

        public static bool Occupied(TokyoLine line,float z,float side)
        {
            for(int i=0;i<Regulars;i++)
            {
                var seat=Seat(line,i);
                if(seat.x*side>0&&Mathf.Abs(seat.z-z)<.52f)return true;
            }
            return false;
        }

        public void Place(TokyoTrip t,float hour)
        {
            for(int i=0;i<Regulars;i++)
            {
                people[i].Body.gameObject.SetActive(t.West?.Hall!=true && (!t.InPassage || Mathf.Abs(t.Feet.z)<t.Half+24));
                var seat=Seat(t.Line,i);
                float yaw=seat.x>0?-90:90;
                if(t.Line.Code=="JB" && KandaScene.InRange(t))yaw+=KandaScene.CarPoint(t,ref seat,seat.z).eulerAngles.y;
                else seat.z+=t.TrainZ;
                people[i].Pose(seat,yaw,true,false);
            }
            for(int j=0;j<2;j++)
            {
                int index=j==0?t.Index:t.Target;
                float z=j==0?t.FromZ:t.ToZ;
                var stop=t.Line.Stops[index];
                int hand=j==0?t.Side:t.SideAt(stop,t.ApproachDirection);
                var layout=TokyoLayout.At(t.Line,stop);
                for(int k=0;k<9;k++)
                {
                    var person=people[Regulars+j*9+k];
                    float half=t.LengthAt(stop);
                    bool visible=Mathf.Abs(z)<half+115 && (layout.Kiosk!=0 || k<5);
                    person.Body.gameObject.SetActive(visible);
                    if(!visible)continue;
                    bool walking=k%3==0;
                    float span=half-6;
                    float phase=hour*360*(1+.042f*k)+17.2f*k+index*3.76f;
                    float d=walking?Mathf.PingPong(phase,2*span)-span:
                        Mathf.Clamp(t.Line.DoorNear((k/9f-.49f)*2*span)+(k%2==0?1.31f:-1.41f),-span,span);
                    bool outbound=Mathf.Repeat(phase,4*span)<2*span;
                    bool far=k>=5 && !stop.SidePlatforms;
                    float edge=walking?3.82f:2.716f+.23f*Mathf.Cos(index+k);
                    if(stop.Name=="大手町" && walking)edge=stop.SidePlatforms?2.53f:3.19f;
                    if(far)edge=3.24f+layout.Width-edge;
                    float yaw=walking?(outbound?0:180):(far?90:-90)*hand+Mathf.Cos(k+index)*17;
                    person.Pose(new(hand*edge,0,z+d),yaw,false,walking);
                }
            }
        }
    }
}
