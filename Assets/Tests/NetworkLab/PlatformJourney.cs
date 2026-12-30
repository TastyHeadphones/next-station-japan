using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;

namespace Shiosai.NetworkLab
{
    public sealed partial class NetworkJourney
    {
        const BindingFlags PrivateField=BindingFlags.Instance|BindingFlags.NonPublic;
        uint platformSequence;
        Commuter platformPassenger;

        // Only the optional rendered run changes where the two players look.
        // These are real transmitted headings, never an independent spectator.
        static float ViewHeading(bool rider,string phase)=>phase switch {
            "waiting"=>rider?96:-84, "boarded"=>rider?98:-82,
            "along"=>rider?102:-78, "moving"=>rider?144:-36,
            _=>rider?6:-14
        };

        // Reserve the same filename on the observed frame. The ticket-expiry
        // relay uses that instant, not completion of PNG compression, to cut
        // the connection. The runner reads images only after both roles pass.
        sealed class Exposure
        {
            public string Phase;
            public int Frame,Width,Height;
            public bool Screen,Flip;
            public FileStream Output;
            public byte[] Pixels;
            public Exception Error;
            public Task Write;
            public double Started;
            public int Size=>checked(Width*Height*4);

            // Only owned arrays, an exclusive stream and Unity's thread-safe
            // array encoder leave the main thread. No camera or texture access.
            public void Save()
            {
                using(Output)
                {
                    if(Flip)
                    {
                        int stride=Width*4;
                        byte[] row=new byte[stride];
                        for(int y=0;y<Height/2;y++)
                        {
                            int a=y*stride,b=(Height-1-y)*stride;
                            Buffer.BlockCopy(Pixels,a,row,0,stride);
                            Buffer.BlockCopy(Pixels,b,Pixels,a,stride);
                            Buffer.BlockCopy(row,0,Pixels,b,stride);
                        }
                    }
                    // The platform verifier requires the original RGB24 PNG.
                    byte[] data=Pixels;
                    if(!Screen)
                    {
                        data=new byte[Width*Height*3];
                        for(int i=0,j=0;i<Pixels.Length;i+=4)
                        {
                            data[j++]=Pixels[i];
                            data[j++]=Pixels[i+1];
                            data[j++]=Pixels[i+2];
                        }
                    }
                    var format=Screen?GraphicsFormat.R8G8B8A8_UNorm:GraphicsFormat.R8G8B8_UNorm;
                    var png=ImageConversion.EncodeArrayToPNG(data,format,(uint)Width,(uint)Height);
                    if(png==null || png.Length==0)throw new IOException("Empty lab PNG");
                    Output.Write(png,0,png.Length);
                }
            }
        }

        // A single encoder per player, with room for one translated burst.
        // Overload must fail the run, never substitute a later frame.
        readonly Queue<Exposure> exposures=new();
        int exposureBytes,exposurePeak,exposureCount;
        double exposureMax;
        bool exposureFailed;
        void QueueExposure(string phase,ref RenderTexture target,bool screen)
        {
            var shot=new Exposure {Phase=phase,Frame=Time.frameCount,Width=target.width,Height=target.height,
                Screen=screen,Started=Time.realtimeSinceStartupAsDouble};
            Check(exposures.Count<12 && shot.Size<=96*1024*1024-exposureBytes,"capture backlog "+phase);
            string folder=Filename("views");
            Directory.CreateDirectory(folder);
            shot.Output=new FileStream(Path.Combine(folder,phase+"-"+role+".png"),FileMode.CreateNew,FileAccess.Write);
            try
            {
                if(SystemInfo.supportsAsyncGPUReadback)
                {
                    // Screen copies use the display origin. The camera already
                    // renders into a texture with Unity's texture projection.
                    shot.Flip=screen && SystemInfo.graphicsUVStartsAtTop;
                    var source=target;
                    AsyncGPUReadback.Request(source,0,TextureFormat.RGBA32,request=>{
                        try
                        {
                            if(request.hasError)throw new IOException("GPU readback failed");
                            shot.Pixels=request.GetData<byte>().ToArray();
                        }
                        catch(Exception e){shot.Error=e;}
                        finally{RenderTexture.ReleaseTemporary(source);}
                    });
                    target=null; // callback owns the source until the copy completes
                }
                else
                {
                    var previous=RenderTexture.active;
                    var copy=new Texture2D(shot.Width,shot.Height,TextureFormat.RGBA32,false);
                    try
                    {
                        RenderTexture.active=target;
                        copy.ReadPixels(new Rect(0,0,shot.Width,shot.Height),0,0,false);
                        shot.Pixels=copy.GetRawTextureData();
                    }
                    finally{RenderTexture.active=previous;Destroy(copy);}
                }
            }
            catch{shot.Output.Dispose();throw;}
            exposures.Enqueue(shot);
            exposureBytes+=shot.Size;
            exposurePeak=Math.Max(exposurePeak,exposures.Count);
        }

        void PollExposures()
        {
            if(exposureFailed)return;
            while(exposures.Count>0)
            {
                var shot=exposures.Peek();
                try
                {
                    if(shot.Error!=null)throw shot.Error;
                    if(shot.Pixels==null)return;
                    if(shot.Pixels.Length!=shot.Size)throw new IOException("Unexpected RGBA readback size");
                    shot.Write??=Task.Run(shot.Save);
                    if(!shot.Write.IsCompleted)return;
                    shot.Write.GetAwaiter().GetResult();
                }
                catch(Exception e)
                {
                    exposureFailed=true;
                    shot.Output.Dispose();
                    Application.Quit(5);
                    throw new IOException($"Journey lab {role} capture {shot.Phase} frame={shot.Frame} failed: {e.Message}",e);
                }
                exposures.Dequeue();
                exposureBytes-=shot.Size;
                exposureCount++;
                exposureMax=Math.Max(exposureMax,Time.realtimeSinceStartupAsDouble-shot.Started);
            }
        }

        void OnDestroy()
        {
            // A failed assertion can terminate the player before the final
            // drain. Only the running writer may close its own stream.
            foreach(var shot in exposures)
                if(shot.Write==null)shot.Output.Dispose();
        }

        void CaptureView(string phase)
        {
            const int width=1280,height=720;
            var camera=game.View;
            Check((platformViews || riverViews || akasakaViews) && game.Silent && !NetworkVoice() && game.Online && Trip.Shared &&
                camera && camera.enabled && !game.ThirdPerson && game.Page==Page.Ride &&
                Vector3.Distance(camera.transform.position,Trip.Feet+Vector3.up*1.609f)<.05f &&
                Mathf.Abs(Mathf.DeltaAngle(camera.transform.eulerAngles.y,Trip.Yaw))<.5f,
                "settled first-person camera "+phase);
            var target=RenderTexture.GetTemporary(width,height,24,RenderTextureFormat.ARGB32);
            var previous=camera.targetTexture;
            var active=RenderTexture.active;
            try
            {
                camera.targetTexture=target;
                if(phase!="clear")
                {
                    var point=camera.WorldToViewportPoint(platformPassenger.Body.position+Vector3.up*1.4f);
                    Check(point.z>0 && point.x is >.04f and <.96f && point.y is >.04f and <.96f,
                        "peer in player camera "+phase+" "+point);
                }
                camera.Render();
                QueueExposure(phase,ref target,false);
            }
            finally
            {
                camera.targetTexture=previous;
                RenderTexture.active=active;
                if(target)RenderTexture.ReleaseTemporary(target);
            }
        }

        // Inspect the transforms used by the scene. Repeating the projection
        // calculation here would miss a disagreement with the visible train.
        static Transform SceneBody(object city,string name)
        {
            var component=city.GetType().GetField(name,PrivateField).GetValue(city);
            return component==null?null:(Transform)component.GetType().GetField("Body").GetValue(component);
        }

        bool PlatformObserved(int id,string phase,double arrival,out string evidence)
        {
            evidence=null;
            bool host=role=="host",before=phase=="waiting",moving=phase=="moving",clear=phase=="clear";
            bool advanced=phase=="along" || moving || clear;
            var peers=(IDictionary)typeof(Journey).GetField("peers",PrivateField).GetValue(game);
            var peer=peers[id];
            if(peer==null || !game.Online || game.PeerCount!=1 || !Trip.Shared ||
                Trip.Hub==null || Trip.Line.Code!="M" || Trip.Direction!=(host?1:-1) ||
                Trip.Riding!=(host && !before) || Trip.Seated || NetworkVoice())return false;
            var type=peer.GetType();
            var p=(Pose)type.GetField("Pose").GetValue(peer);
            var model=(Commuter)type.GetField("Model").GetValue(peer);
            var network=game.Network1980;
            if(model==null || !model.Body || platformPassenger!=null && platformPassenger!=model ||
                Time.unscaledTime-(float)type.GetField("SeenAt").GetValue(peer)>1 ||
                p.id!=id || !RideSession.Newer(p.sequence,platformSequence) ||
                p.direction!=(host?-1:1) || p.riding!=(!host && !before) || p.seat!=-1 ||
                !TokyoPresence.Hub(network,p) || TokyoPresence.Line(network,p).Code!="M" ||
                !TokyoPresence.Valid(network,p,game.RailTime))return false;

            // The host's +1 run is the deterministic initial Ōtemachi service.
            // The guest never switches to it, even when the host boards.
            double service=host?Trip.RunStart:p.arrival;
            double time=game.RailTime-service;
            if(Math.Abs(service-arrival)>.01 || time<3 || time>70 ||
                !before && TokyoPresence.Nearby(network,TokyoPresence.Describe(Trip),p,game.RailTime))return false;
            var position=game.World(p);
            bool visible=(bool)type.GetField("Visible").GetValue(peer);
            if(clear)
            {
                // Keep receiving the same passenger over KCP after the train
                // has cleared the station. Losing the peer cannot count as a pass.
                if(time<66 || visible || model.Body.gameObject.activeInHierarchy ||
                    !float.IsPositiveInfinity(position.x))return false;
                evidence=string.Format(Invariant,"hidden seq={0} t={1:F3}",p.sequence,time);
                return true;
            }
            if(!visible || !model.Body.gameObject.activeInHierarchy)return false;
            if(moving?time<50 || time>53:time>40)return false;
            var city=typeof(Journey).GetField("city",PrivateField).GetValue(game);
            Transform train=SceneBody(city,host?"train":"opposite"),station=SceneBody(city,"complex");
            if(!train || !station || !train.gameObject.activeInHierarchy || !station.gameObject.activeInHierarchy)
                return false;
            // The negative-X door leaves of car 3 are the actual boarding side.
            var car=train.Find("Car 3");
            float opening=moving?0:.665f;
            if(!car || Mathf.Abs(car.GetChild(0).localPosition.z+opening)>.01f ||
                Mathf.Abs(car.GetChild(1).localPosition.z-opening)>.01f)return false;

            // The waiting positions are 2.50 m from each track's centre.
            // Riders use car coordinates, walkers use a single station compass.
            Vector3 wire=host?new(207.54f,0,advanced?245:platformViews?242:241):
                before?new(216.46f,0,241):new(-.28f,0,advanced?(platformViews?-5.62f:-5):-3);
            float yaw=host?(advanced?-70:-90):(advanced?60:90);
            if(platformViews)yaw=ViewHeading(!host,phase);
            Transform frame=p.riding?train:station;
            Vector3 expected=frame.TransformPoint(wire);
            if(Vector3.Distance(p.feet,wire)>.01f ||
                Mathf.Abs(Mathf.DeltaAngle(p.yaw,yaw+(p.riding?0:180)))>.1f ||
                Vector3.Distance(position,expected)>.01f || Vector3.Distance(model.Body.position,expected)>.01f ||
                Mathf.Abs(Mathf.DeltaAngle(model.Body.eulerAngles.y,yaw))>.1f)return false;
            platformPassenger=model;
            platformSequence=p.sequence;
            var body=model.Body.position;
            var centre=station.TransformPoint(new Vector3(212,0,238));
            evidence=string.Format(Invariant,
                "{0} seq={1} t={2:F3} service={3:F3} x={4:F3} z={5:F3} yaw={6} trainX={7:F3} trainZ={8:F3} stationZ={9:F3}",
                p.riding?"rider":"walker",p.sequence,time,service,body.x,body.z,
                Mathf.RoundToInt(Mathf.DeltaAngle(0,model.Body.eulerAngles.y)),train.position.x,train.position.z,centre.z);
            return true;
        }

        IEnumerator Platform()
        {
            bool host=role=="host";
            string other=host?"guest":"host";
            yield return Until(()=>game.PeerCount==1,"platform pair");
            yield return Await(other+".ready");
            int id=int.Parse(Value(other+".ready"),Invariant);
            game.Visit("M","大手町",host?1:-1);
            double arrival=Trip.Line.Timetable.Offset(Trip.Index,1);
            Check(Trip.Shared && Trip.Hub!=null && Trip.Hub.OnPlatform && !Trip.Riding &&
                Trip.Direction==(host?1:-1) && game.RailTime-arrival is >2 and <35,"M shared starting service");
            // Move out of the line of pillars first, then along the platform.
            float x=host?216.46f:207.54f;
            Walk(x,Trip.Hub.Position.z);
            // In the rendered rehearsal look through a door light instead
            // of lining both faces up with the metal seam of the closed door.
            Walk(x,platformViews && !host?242:241);
            Trip.Yaw=host?90:-90;
            foreach(string phase in new[]{"waiting","boarded","along","moving","clear"})
            {
                if(phase=="boarded" && host)
                {
                    Check(Trip.Boarding && Trip.Prompt==Action.Board,"M open door");
                    Trip.Walk(Vector2.up,.65f);
                    Check(Trip.Riding && !Trip.Seated && Trip.Prompt==Action.Leave,"M threshold crossed");
                    Trip.Yaw=90;
                }
                if(phase=="along")
                {
                    if(host)
                    {
                        Trip.Yaw=180;
                        Trip.Walk(Vector2.up,platformViews?2.62f:2);
                        Trip.Yaw=60;
                    }
                    else {Walk(x,245);Trip.Yaw=-70;}
                }
                if(phase=="moving" || phase=="clear")
                {
                    double target=arrival+(phase=="moving"?50:66);
                    yield return Until(()=>game.RailTime>=target,"platform schedule "+phase,65);
                }
                if(platformViews)
                {
                    Trip.Yaw=ViewHeading(host,phase);
                    Trip.Pitch=phase=="clear"?2:4;
                }
                string observed=null;
                yield return Until(()=>PlatformObserved(id,phase,arrival,out observed),
                    "actual station, train, peer and projection "+phase,movingLimit(phase));
                string suffix=".platform."+phase;
                if(platformViews)
                {
                    // Wait for both ends to verify the same phase, then give
                    // Cinemachine LateUpdate a full frame and recheck live KCP.
                    Mark(role+suffix+".framed");
                    yield return Await(other+suffix+".framed");
                    yield return null;
                    yield return null;
                    yield return Until(()=>PlatformObserved(id,phase,arrival,out observed),
                        "fresh pose for photo "+phase,movingLimit(phase));
                    CaptureView(phase);
                }
                Mark(role+suffix,observed);
                yield return Await(other+suffix);
            }
            static float movingLimit(string phase)=>phase=="moving" || phase=="clear"?4:10;
        }
    }
}
