using System;
using System.Collections;
using UnityEngine;

namespace Shiosai.NetworkLab
{
    public sealed partial class NetworkJourney
    {
        uint riverSequence;

        // The host stays on the JB edge, the guest on the JC edge after
        // the crossing. Watch a local board and step back out, then watch
        // a rapid leave and the next service appear without that passenger.
        IEnumerator RiverDoors(int id,string code,bool local)
        {
            bool host=role=="host",actor=host==local;
            string other=host?"guest":"host",key=".river."+code+".";
            var peer=((IDictionary)typeof(Journey).GetField("peers",PrivateField).GetValue(game))[id];
            var type=peer.GetType();
            T Read<T>(string name)=>(T)type.GetField(name).GetValue(peer);
            var model=Read<Commuter>("Model");
            var city=typeof(Journey).GetField("city",PrivateField).GetValue(game);
            var station=SceneBody(city,"river");
            var river=city.GetType().GetField("river",PrivateField).GetValue(city);
            var traffic=(Array)river.GetType().GetField("traffic",PrivateField).GetValue(river);
            var line=game.Network1980.Line(code);
            int sign=local?1:-1;
            var clock=line.Timetable;
            int stop=line.Index("御茶ノ水");
            var inbound=new TokyoTrip(line,line.Neighbour(stop,-sign),sign);
            double arrival=0;
            if(local)yield return RiverLeg(new(Trip.Kanda.Position.x,0,3),0);
            Trip.Yaw=-90;
            Trip.Pitch=4;
            Mark(role+key+"ready");
            yield return Await(other+key+"ready");
            if(actor)
            {
                yield return Until(()=>Trip.Prompt==Action.Board && Trip.Time<12,"river open "+code,140);
                arrival=Trip.RunStart;
                Mark("service"+key+"open",arrival.ToString("R",Invariant));
            }
            else
            {
                yield return Until(()=>Marked("service"+key+"open"),"river service "+code,145);
                arrival=double.Parse(Value("service"+key+"open"),Invariant);
            }
            Check(Math.Abs(clock.Arrival(stop,sign,arrival+.01)-arrival)<.01,"river timetable "+code);
            foreach(string phase in local?new[]{"open","inside","outside"}:new[]{"open","inside","moving","next"})
            {
                bool inside=phase=="inside",moving=phase=="moving",next=phase=="next";
                bool board=inside || moving || next,change=inside || phase=="outside";
                if(change && actor)
                {
                    Check(game.UseTokyoAction()==(inside?Action.Board:Action.Leave),"river action "+phase);
                    Trip.Yaw=-90;
                    Trip.Pitch=4;
                }
                if(moving || next)
                    yield return Until(()=>game.RailTime>=arrival+(next?101:36),"river departure "+phase,82);
                string evidence=null;
                float middle=0;
                bool Observe()
                {
                    var p=Read<Pose>("Pose");
                    double elapsed=game.RailTime-arrival;
                    if(!game.Online || !Trip.Shared || NetworkVoice() || !game.Silent || game.PeerCount!=1 ||
                        Trip.Riding!=(actor && board) || p.riding!=(!actor && board) || p.id!=id ||
                        p.style!=(host?4:3) || p.coat!=(host?1:3) ||
                        !RideSession.Newer(p.sequence,riverSequence) || Read<Commuter>("Model")!=model ||
                        Time.unscaledTime-Read<float>("SeenAt")>1 ||
                        TokyoPresence.Line(game.Network1980,p)?.Code!=(host?"JC":"JB") ||
                        p.direction!=(host?-1:1) || !TokyoPresence.River(game.Network1980,p) ||
                        !TokyoPresence.Valid(game.Network1980,p,game.RailTime) ||
                        Math.Abs((actor?Trip.RunStart:p.arrival)-arrival)>.01 ||
                        board && TokyoPresence.Nearby(game.Network1980,TokyoPresence.Describe(Trip),p,game.RailTime))
                        return false;
                    var service=traffic.GetValue(local?2:1);
                    var train=actor?SceneBody(city,"train"):service==null?null:(Transform)service.GetType().GetField("Body").GetValue(service);
                    bool visible=Read<bool>("Visible"),active=model.Body.gameObject.activeInHierarchy;
                    if(next)
                    {
                        if(elapsed>111 || visible || active || !float.IsPositiveInfinity(game.World(p).x))return false;
                        float gap=0;
                        if(!actor)
                        {
                            // A real replacement is already approaching on the
                            // same track. The old rider is still sending KCP.
                            if(!train || !train.gameObject.activeInHierarchy)return false;
                            gap=station.InverseTransformPoint(train.position).z;
                            if(Mathf.Abs(gap+inbound.Path((float)(clock.Interval-elapsed)))>.04f)return false;
                        }
                        evidence=string.Format(Invariant,"hidden {0} {1:F3} {2:F3}",p.sequence,elapsed,gap);
                        return true;
                    }
                    if(!train || !train.gameObject.activeInHierarchy || !station.gameObject.activeInHierarchy ||
                        !visible || !active || (moving?elapsed>39:elapsed>28))return false;
                    var car=train.Find("Car "+(local?6:5));
                    if(!car)return false;
                    Vector3 wire=p.riding?new(-.28f,0,3*sign):new(host?-11.5f:
                        local && phase=="open"?-5f:-4.61f,0,3);
                    if(Vector3.Distance(p.feet,wire)>.01f)return false;
                    var target=p.riding?car.TransformPoint(wire-Vector3.forward*(10*sign)):station.TransformPoint(wire);
                    var site=station.InverseTransformPoint(model.Body.position);
                    if(change && !actor)
                    {
                        float across=local?-1.84f-site.x:site.x+14.68f;
                        if(across is >.65f and <2.56f && Mathf.Abs(site.z-3)<.02f &&
                            Mathf.Abs(across-1.42f)<Mathf.Abs(middle-1.42f))middle=across;
                        if(middle==0)return false;
                    }
                    if(game.CrossingDoor || Vector3.Distance(model.Body.position,target)>.015f ||
                        Vector3.Distance(game.World(p),target)>.015f)return false;
                    var eye=game.View.WorldToViewportPoint(model.Body.position+Vector3.up*1.4f);
                    if(riverViews && (Vector3.Distance(game.View.transform.position,Trip.Feet+Vector3.up*1.609f)>.04f ||
                        Mathf.Abs(Mathf.DeltaAngle(game.View.transform.eulerAngles.y,Trip.Yaw))>.4f))return false;
                    if(eye.z<=0 || Mathf.Abs(eye.x-.5f)>(moving?.37f:.1f) || Mathf.Abs(eye.y-.5f)>.17f)return false;
                    platformPassenger=model;
                    evidence=string.Format(Invariant,"{0} {1} {2:F3} {3:F3} {4:F3} {5:F3} {6:F3} {7:F3}",
                        p.riding?"rider":"walker",p.sequence,elapsed,site.x,site.z,middle,eye.x,eye.y);
                    // Both clients must see the rapid clear the same length
                    // of platform even though only one is aboard.
                    if(moving)evidence+=" "+station.InverseTransformPoint(train.position).z.ToString("F3",Invariant);
                    return true;
                }
                yield return Until(Observe,"river "+role+" "+code+" "+phase+" body, door and screen",10);
                riverSequence=Read<Pose>("Pose").sequence;
                if(riverViews && !next)CaptureView(code+"-"+phase);
                Mark(role+key+phase,evidence);
                yield return Await(other+key+phase);
            }
        }
    }
}
