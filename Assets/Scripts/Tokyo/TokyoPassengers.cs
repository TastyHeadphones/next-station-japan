using UnityEngine;

namespace Shiosai
{
    // A small fixed pool travels with the train and the two visible platforms.
    // The same seat calculation is used for rendering and the interaction prompt.
    sealed class TokyoPassengers
    {
        const int VisibleCars=4,PerCar=4,Regulars=VisibleCars*PerCar;
        readonly Commuter[] people=new Commuter[Regulars+18];

        const int RailPlaces=4;
        readonly Commuter[] standing=new Commuter[VisibleCars*RailPlaces];
        readonly Vector3[] hooks=new Vector3[VisibleCars*RailPlaces];
        readonly Transform parent;
        // The pool recycles slots as the player walks through the train.
        // Resolve sightlines on a change of car, line or crowd setting only.
        readonly (TokyoLine line,int car,int limit,int count)[] positions=new (TokyoLine,int,int,int)[VisibleCars];
        static readonly int[] colours={0x343948,0x875848,0x2b3036,0x62493b,0xb19972,0x2b3d43,0x3d3936,0x485151};
        // The pool recycles four cars. Key clothes and reading material to the
        // actual coach, including when viewed from the other Akasaka platform.
        internal static int Wardrobe(TokyoLine line,int car,int rider)
        {
            int office=line.Code switch {"M"=>1,"T"=>5,"C"=>13,"I"=>19,_=>line.Diagram*7};
            return (office+car*5+rider)%24;
        }

        internal static void Prepare(Commuter person,TokyoLine line,int car,int rider,int count)
        {
            int profile=Wardrobe(line,car,rider);
            person.Outfit(colours[profile%colours.Length],profile%PassengerTailor.Styles,(profile/6&1)!=0);
            int guide=(car+(line.Code=="I"?2:line.Code=="C"?1:0))%count;
            int newspaper=(guide+count-1)%count;
            person.ReadMap(rider==guide?line:null);
            person.ReadPaper(count>2 && rider==newspaper);
            // Turn each end of a bench towards the centre of the coach.
            // A reader or a passenger resting their eyes keeps that posture.
            int manner=profile+car+rider/2;
            if(manner%3!=0 && line.Code is "M" or "T" or "C" or "I")
            {
                var seat=Seat(line,car,rider);
                manner=(seat.z-line.Centre(car))*seat.x>0?1:2;
            }
            person.SeatManner(manner);
        }
        public TokyoPassengers(Transform root)
        {
            parent=root;
            for(int i=0;i<people.Length;i++)
            {
                int profile=i<Regulars?i+i/PerCar:i-Regulars+4;
                people[i]=new Commuter(root,colours[profile%colours.Length],profile);
                if(i<Regulars)people[i].InSaloon(true);
            }
        }

        internal static int Count(TokyoLine l,int car)
        {
            if(car==0 || car==l.Cars-1)return 2;
            return Mathf.Abs(2*car+1-l.Cars)<=1?PerCar:3;
        }

        // Bench, door interval and metres from its midpoint. The first three
        // places also form a complete arrangement for a quieter coach.
        static readonly (int side,int bay,float offset)[] subwaySeats={
            // Tōzai. Stagger the two readers across the aisle.
            (-1,2,-.61f),(1,1,1.02f),(-1,0,-1.02f),(1,0,.81f),
            // Chiyoda. A pair together near the window and two singles.
            (1,1,-1.02f),(-1,0,.19f),(-1,0,.99f),(1,2,-.45f),
            // Mita. One newspaper near the door, more passengers further in.
            (-1,1,1.02f),(1,2,-.48f),(-1,2,1.02f),(1,0,.89f),
            // Two facing each other in the middle.
            (1,0,.65f),(-1,1,-1.02f),(1,1,-1.02f),(-1,2,-.71f)
        };
        static readonly (int side,int bay,float offset)[] marunouchiSeats={
            (1,0,-.42f),(-1,1,.33f),(-1,0,.06f),(1,0,.44f),
            (-1,0,.37f),(1,1,-.24f),(-1,1,.17f)
        };

        // Work in train metres. This plan must be independent of camera, travel
        // direction and time, including when a seated player passes a terminus.
        internal static Vector3 Seat(TokyoLine l,int car,int i)
        {
            float centre=l.Centre(car);
            int side=i%2==0?-1:1;
            if(car==0 || car==l.Cars-1)
            {
                float offset=(l.Door(0)+l.Door(1))*.5f;
                return new(.986f*side,0,centre+(car==0?offset:-offset)+.43f*side);
            }

            // Mirror opposite halves and rotate the seating groups as we
            // move away from the central doors. Keep every 1.9 m boarding
            // walk clear, and the readers away from the partition rails.
            if(l.Code is "M" or "T" or "C" or "I")
            {
                int distance=l.Cars/2-1-Mathf.Min(car,l.Cars-1-car);
                int plan=(distance+(l.Code=="C"?1:l.Code=="I"?2:0))%4;
                var place=(l.Code=="M"?marunouchiSeats:subwaySeats)[plan*PerCar+i];
                float middle=(l.Door(place.bay)+l.Door(place.bay+1))*.5f;
                int mirror=centre<0?1:-1;
                return new(.986f*place.side*mirror,0,centre+mirror*(middle+place.offset));
            }

            int seed=l.Code[l.Code.Length-1]+car*3;
            if((seed&1)!=0)side=-side;
            int inward=centre<0?-1:1;
            float z;
            if(l.Doors==4)
            {
                int bay=i<2?0:i-1;
                float middle=(l.Door(bay)+l.Door(bay+1))*.5f;
                z=middle+((i==0 || i==3)?-1.02f:1.02f);
            }
            else if(l.Doors==3)
            {
                bool first=i<2 || i==2 && (seed&2)!=0;
                float middle=l.Door(first?0:2)*.5f;
                float spread=l.CarLength==16?1.18f:.33f+.055f*(seed%4);
                z=middle+(i==0 || i==3?-spread:spread);
            }
            else
            {
                // The two-door car has one long bench between vestibules.
                z=i switch {0=>-3.88f,1=>-2.71f,2=>.94f,_=>3.52f};
            }
            return new(.986f*side,0,centre+inward*z);
        }

        public static bool Occupied(TokyoLine line,float z,float side)
        {
            int car=line.Car(z);
            int count=Count(line,car);
            for(int i=0;i<count;i++)
            {
                var seat=Seat(line,car,i);
                if(seat.x*side>0 && Mathf.Abs(seat.z-z)<.54f)return true;
            }
            return false;
        }

        void KandaPlatforms(TokyoTrip t,float hour,int crowdLimit,Vector3 viewer)
        {
            KandaRail.Frame(t,out var origin,out var rotation);
            float bearing=rotation.eulerAngles.y;
            for(int i=0;i<18;i++)
            {
                int slot=i%9;
                var person=people[Regulars+i];
                bool visible=slot<crowdLimit/4;
                if(person.Body.gameObject.activeSelf!=visible)person.Body.gameObject.SetActive(visible);
                if(!visible)continue;
                var site=KandaWalk.PassengerSite(i<9?1:-1,slot,hour,out float yaw,out bool walking);
                var point=origin+rotation*site;
                person.Detail((point-viewer).sqrMagnitude);
                if(site.y>0 && site.y<4)
                {
                    const float span=KandaWalk.Landing-KandaWalk.Stairs;
                    bool up=Mathf.Cos(yaw*Mathf.Deg2Rad)*site.z>0;
                    float along=Mathf.Abs(site.z)-KandaWalk.Stairs;
                    person.PoseOnSteps(point,yaw+bearing,Time.timeAsDouble,i,up?along:span-along,
                        span/26,(up?4f:-4f)/26,span);
                }
                else person.Pose(point,yaw+bearing,false,walking);
            }
        }

        // No bookings or network seats. Each visitor stands beside a
        // vacant stretch of bench. Keep the 1.9 m boarding walk clear.
        internal static bool Strap(TokyoLine line,int car,int limit,out Vector3 pivot)
            =>FindHook(line,car,limit,null,0,0,out pivot);

        // Pick a stable prefix at each density. The first rider keeps
        // the same spot and dominant hand on all three rail settings.
        static bool FindHook(TokyoLine line,int car,int limit,Vector3[] booked,int startSlot,int index,out Vector3 pivot)
        {
            pivot=default;
            if(limit<=0 || car<=0 || car>=line.Cars-1 || line.Code is not ("M" or "T" or "C" or "I"))return false;
            int distance=Mathf.Abs(car*2+1-line.Cars)/2;
            if(distance%(limit>=36?1:limit>=24?2:3)!=0)return false;
            int riders=Count(line,car);
            // Look down each bay from its two vestibules. Standing near an
            // occupied bench can obscure a reader even with clear foot space.
            // Keep the spot fixed when the player turns or walks past.
            float best=float.NegativeInfinity;
            float centre=line.Centre(car);
            for(int n=0;n<line.Doors-1;n++)
            {
                int first=line.Code=="T"?1:car%2==0 || distance==0?0:line.Doors-2;
                int bay=(first+n)%(line.Doors-1);
                float start=line.Door(bay),end=line.Door(bay+1);
                float span=end-start-1.4f;
                int hooks=ShowaTrain.Straps(span);
                for(int j=0;j<2;j++)
                {
                    int side=(car+j+(line.Code=="I"?0:1))%2==0?-1:1;
                    for(int k=0;k<hooks;k++)
                    {
                        float z=centre+ShowaTrain.StrapZ((start+end)*.5f,span,hooks,k);
                        var place=new Vector3(side*.65f,2,z);
                        float feet=RailFeet(place,index).z-centre;
                        float space=Mathf.Min(feet-start,end-feet);
                        if(space<=1.48f)continue;
                        float margin=2.25f,shadow=0;
                        for(int i=0;i<riders;i++)
                        {
                            var seat=Seat(line,car,i);
                            if(seat.x*side<0)continue;
                            float along=seat.z-centre;
                            margin=Mathf.Min(margin,Mathf.Abs(along-feet));
                            if(along<=start || along>=end)continue;
                            float door=along>feet?start:end;
                            float ray=Mathf.Abs(seat.x)*(feet-door)/(along-door);
                            shadow+=Mathf.Max(0,.38f-Mathf.Abs(ray-.45f));
                        }
                        if(margin<1.1f)continue;
                        float score=margin+space*.18f-4*shadow;
                        if(index!=0)
                        {
                            // Protect both door views of seated readers,
                            // keep the aisle staggered and leave room for
                            // a swaying shoulder and the next hanging loop.
                            if(shadow>.001f)continue;
                            float clearance=5;
                            for(int h=0;h<index;h++)
                            {
                                var other=booked[startSlot+h];
                                float gap=Mathf.Abs(feet-(RailFeet(other,h).z-centre));
                                bool same=other.x*side>0;
                                if(gap<(same?1.03f:.83f) || same && Mathf.Abs(other.z-z)<.88f)
                                {clearance=0;break;}
                                clearance=Mathf.Min(clearance,gap);
                            }
                            if(clearance==0)continue;
                            score+=.35f*clearance;
                            if(booked[startSlot+index-1].x*side<0)score+=.46f;
                        }
                        if(score>best+.001f){best=score;pivot=place;}
                    }
                }
            }
            return pivot.y>0;
        }

        internal static Vector3 Stance(Vector3 pivot)
        {
            float side=Mathf.Sign(pivot.x);
            return new(side*.45f,0,pivot.z-side*.133f);
        }

        // The materials shader rotates the hanging loop in YZ, then XY.
        // Follow its lowest point and the X tangent of the 68 mm hoop.
        internal static Quaternion Tilt(Vector2 angles)=>
            Quaternion.AngleAxis(angles.y*Mathf.Rad2Deg,Vector3.forward)*
            Quaternion.AngleAxis(angles.x*Mathf.Rad2Deg,Vector3.right);

        // Pass down the centre without losing the people beside you.
        // A seated player needs the extra space in front of their knees.
        internal static bool NearRider(Vector3 position,Vector3 rider)=>
            Mathf.Abs(rider.z-position.z)<.74f && Mathf.Abs(rider.x-position.x)<(Mathf.Abs(rider.x)>.8f?.67f:.42f);

        internal static Vector3 RailFeet(Vector3 pivot,int index)
        {
            var feet=Stance(pivot);
            if((index&1)!=0)feet.z=2*pivot.z-feet.z;
            return feet;
        }

        internal static int RailPlan(TokyoLine line,int car,int limit,Vector3[] places,int start)
        {
            int wanted=limit>=36?RailPlaces:limit>=24?2:limit>0?1:0;
            for(int i=0;i<wanted;i++)
            {
                if(!FindHook(line,car,limit,places,start,i,out var at))return i;
                places[start+i]=at;
            }
            return wanted;
        }

        // The four seated people take adjacent face IDs in a twelve-face
        // cycle. The original standing passenger is ten places ahead.
        // Fill the remaining spaces without repeating a face in this car.
        internal static int RailLook(TokyoLine line,int car,int index)=>
            (Wardrobe(line,car,0)+(index switch {0=>10,1=>4,2=>7,_=>9}))%12;

        void Stand(TokyoTrip trip,int car,int slot,int limit,double clock,Quaternion q)
        {
            int start=slot*RailPlaces;
            ref var plan=ref positions[slot];
            if(plan.line!=trip.Line || plan.car!=car || plan.limit!=limit)
                plan=(trip.Line,car,limit,RailPlan(trip.Line,car,limit,hooks,start));
            for(int i=0;i<RailPlaces;i++)
            {
                var person=standing[start+i];
                var pivot=hooks[start+i];
                pivot.z+=trip.TrainZ;
                var feet=RailFeet(pivot,i);
                if(i>=plan.count || trip.Riding && NearRider(feet,trip.Feet))
                {
                    if(person!=null && person.Body.gameObject.activeSelf)person.Body.gameObject.SetActive(false);
                    continue;
                }
                int face=RailLook(trip.Line,car,i);
                int look=Wardrobe(trip.Line,car,4);
                int coat=colours[(look+2+i*3)%colours.Length];
                if(person==null)
                {
                    standing[start+i]=person=new Commuter(parent,coat,face%PassengerTailor.Styles);
                    person.InSaloon(true);
                }
                if(!person.Body.gameObject.activeSelf)person.Body.gameObject.SetActive(true);
                person.StrapOutfit(coat,face%PassengerTailor.Styles,face>=PassengerTailor.Styles,(i&1)!=0);
                person.Detail((feet-trip.Feet).sqrMagnitude);
                person.HoldStrap(feet,pivot.x>0?1:-1,pivot+q*Vector3.down*.351f,q*Vector3.right,
                    clock,car*4+look+17*i);
            }
        }

        internal void KeepClear(Vector3 point,bool camera)
        {
            foreach(var person in standing)
            {
                if(person==null || !person.Body.gameObject.activeSelf)continue;
                if(camera)person.ClearLens(point);
                else if(NearRider(person.Body.position,point))person.Body.gameObject.SetActive(false);
            }
        }

        public void Place(TokyoTrip t,float hour,int crowdLimit,double clock)
        {
            var line=t.Line;
            bool atTracks=t.West?.Hall!=true && t.Central?.Hall!=true && (!t.InPassage || Mathf.Abs(t.Feet.z)<t.Half+24);
            bool curved=atTracks && line.Code=="JB" && KandaScene.InRange(t);
            // On the curving Sōbu track a rider's feet are still in the
            // straight carriage frame. Project them just like the camera.
            var viewer=t.Feet;
            if(curved && t.Riding)KandaScene.CarPoint(t,ref viewer,t.Feet.z);
            // A rolling window reuses distant passengers. A visible car keeps
            // its models and clothes as the passenger walks through a gangway.
            float focus=(t.Feet.z-t.TrainZ)/line.CarLength+(line.Cars-1)*.5f;
            int first=Mathf.FloorToInt(focus)-1;
            var angles=t.StrapAngles;
            var strap=Tilt(angles);
            for(int car=first;car<first+VisibleCars;car++)
            {
                int count=atTracks && car>=0 && car<line.Cars?Count(line,car):0;
                int slot=(car&(VisibleCars-1))*PerCar;
                Stand(t,car,slot/PerCar,atTracks?crowdLimit:0,clock,strap);
                for(int i=0;i<PerCar;i++)
                {
                    var person=people[slot+i];
                    var body=person.Body.gameObject;
                    if(body.activeSelf!=(i<count))body.SetActive(i<count);
                    if(i>=count)continue;
                    var seat=Seat(line,car,i);
                    float side=Mathf.Sign(seat.x);
                    float yaw=-90*side;
                    if(curved)yaw+=KandaScene.CarPoint(t,ref seat,seat.z).eulerAngles.y;
                    else seat.z+=t.TrainZ;
                    Prepare(person,line,car,i,count);
                    person.Detail((seat-viewer).sqrMagnitude);
                    // Re-entering this car or joining a shared ride late
                    // should pick up this seat's motion at the same instant.
                    person.RideBench(seat,yaw,clock,car*37+Wardrobe(line,car,i),side,angles);
                }
            }
            // Neither neighbouring station is visible here. Keep the same
            // two groups through arrival, transfer and departure.
            if(atTracks && (KandaWalk.Available(line,t.Stop) || KandaWalk.Available(line,t.Next)) &&
                Mathf.Abs(KandaRail.StationZ(t))<t.Half+115)
            {
                KandaPlatforms(t,hour,crowdLimit,viewer);
                return;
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
                    bool visible=atTracks && stop.Name!="大手町" && !AkasakaWalk.Available(line,stop) && Mathf.Abs(z)<half+115 &&
                        k<crowdLimit/4 && (layout.Kiosk!=0 || k<5);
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
                    if(far)edge=3.24f+layout.Width-edge;
                    float yaw=walking?(outbound?0:180):(far?90:-90)*hand+Mathf.Cos(k+index)*17;
                    var point=new Vector3(hand*edge,0,z+d);
                    person.Detail((point-viewer).sqrMagnitude);
                    person.Pose(point,yaw,false,walking);
                }
            }
        }
    }
}
