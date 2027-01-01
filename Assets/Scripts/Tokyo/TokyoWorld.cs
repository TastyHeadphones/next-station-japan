using UnityEngine;
using UnityEngine.Rendering.Universal;
using static Shiosai.Geometry;

namespace Shiosai
{
    sealed class TokyoWorld
    {
        readonly Transform root;
        readonly Material skin,coach,windows,trees;
        readonly Camera view,mirror;
        readonly RenderTexture reflection;
        readonly SaloonReflection panes;
        static readonly int RiderSpace=Shader.PropertyToID("_RiderSpace");
        static readonly int RiderTubes=Shader.PropertyToID("_RiderTubes");

        // The source positions are measured from a coach centre. Rebase on
        // the car closest to the eye so light follows it around the Kanda bend.
        void CabinLights(TokyoTrip trip)
        {
            float z=trip.Feet.z-trip.TrainZ;
            var car=train.CarAt(z);
            float origin=line.Centre(line.Car(z)),half=line.Cars*line.CarLength*.5f;
            Shader.SetGlobalMatrix(RiderSpace,car.worldToLocalMatrix);
            Shader.SetGlobalVector(RiderTubes,new Vector4(line.CarLength/8,-half-origin,half-origin,BelowGround?0:1));
        }
        public bool ReflectPassenger(TokyoTrip trip)=>trip.Riding?panes.Enabled:
            panes.PlatformEnabled && trip.Hub!=null && trip.Hub.OnPlatform &&
            Mathf.Abs(trip.TrainZ)<trip.Half+trip.Line.Cars*trip.Line.CarLength*.5f;
        public Vector3 UnderSigns(Vector3 eye)=>complex!=null && complex.Body.gameObject.activeInHierarchy
            ?complex.UnderSigns(eye):eye;
        public void ReflectWindows(TokyoTrip trip,Transform passenger)
        {
            panes.Draw(train?.CarAt(trip.Feet.z-trip.TrainZ),passenger,trip.Riding?0:trip.Side);
        }
        bool reflectionsEnabled;
        public void ReflectionQuality(int level)
        {
            panes.Quality(level);
            reflectionsEnabled=level>0 && SystemInfo.graphicsDeviceType!=UnityEngine.Rendering.GraphicsDeviceType.Null;
            int target=level switch {1=>480,2=>960,_=>1440};
            if(reflectionsEnabled && reflection.width==target)return;
            Shader.SetGlobalFloat("_ReflectOn",0);
            mirror.targetTexture=null;
            // Reuse the object referenced by each station material.
            if(reflection.IsCreated())reflection.Release();
            if(!reflectionsEnabled)return;
            reflection.width=target;
            reflection.height=target*9/16;
        }
        TokyoPlatform platform,next;
        ShowaTrain train,opposite;
        OtemachiStructure complex;
        OtemachiCrowd crowd;
        KandaScene river;
        public bool WaterVisible {get;private set;}
        public float WaterLevel=>river?.Surface??0;
        ShinjukuHall west;
        CentralHall central;
        AkasakaStation akasaka;
        ShinjukuPlaza plaza;
        TokyoScenery scenery;
        readonly TokyoPassengers passengers;
        Transform lineRoot,tunnels;
        TokyoLine line;
        int station=-1,dir,platformDirection,approachDirection;
        public Transform Body => train.Body;
        public bool BelowGround {get;private set;}

        public TokyoWorld(Transform parent,Camera view)
        {
            this.view=view;
            root=Root("東京 • 昭和55年",parent);
            panes=new SaloonReflection(root,view);
            skin=new Material(Resources.Load<Shader>("Showa/Materials"));
            trees=new Material(Resources.Load<Shader>("Showa/Foliage"));
            trees.SetTexture("_Trees",Resources.Load<Texture2D>("Showa/Trees"));
            windows=new Material(Resources.Load<Shader>("Showa/Glazing"));
            void Set(string key,string file)=>skin.SetTexture("_"+key,Resources.Load<Texture2D>("Showa/"+file));
            void Maps(string key,string file,bool arm)
            {
                Set(key,file+"_Diffuse");
                Set(key+"N",file+"_nor_gl");
                if(arm)Set(key+"A",file+"_arm");
            }
            Maps("Floor","terrazzo_tiles",true);
            Maps("Paving","concrete_floor",true);
            Maps("Tile","long_white_tiles",true);
            Maps("Concrete","concrete_wall_004",false);
            Maps("Steel","metal_plate",true);
            Maps("Cloth","denim_fabric",false);
            Maps("Brick","brick_wall_001",false);
            Set("Posters","Posters");Set("Street","Street");
            coach=new Material(skin);
            coach.SetFloat("_CarBody",1);
            coach.SetTexture("_CarriagePrint",Resources.Load<Texture2D>("Showa/CarriagePrint"));
            coach.SetTexture("_CarriageMaps",Resources.Load<Texture2D>("Showa/CarriageMaps"));
            passengers=new TokyoPassengers(root);
            reflection=new RenderTexture(640,360,24,RenderTextureFormat.DefaultHDR)
            {
                useMipMap=true,autoGenerateMips=true,filterMode=FilterMode.Trilinear,
                name="Platform reflection"
            };
            mirror=Root("Polished stone",root).gameObject.AddComponent<Camera>();
            mirror.enabled=false;
            mirror.GetUniversalAdditionalCameraData().renderShadows=false;
            mirror.GetUniversalAdditionalCameraData().requiresColorOption=CameraOverrideOption.Off;
            mirror.GetUniversalAdditionalCameraData().requiresDepthOption=CameraOverrideOption.Off;
            skin.SetTexture("_Reflected",reflection);
        }

        public void SetVisible(bool value)
        {
            root.gameObject.SetActive(value);
            if(!value)Shader.SetGlobalVector(RiderTubes,Vector4.zero);
            if(!value)panes.Hide();
            if(!value)Shader.SetGlobalFloat("_ReflectOn",0);
        }

        public void Dispose()
        {
            Shader.SetGlobalVector(RiderTubes,Vector4.zero);
            panes.Release();
            river?.Dispose();
            complex?.Dispose();
            west?.Dispose();
            central?.Dispose();
            plaza?.Dispose();
            if(mirror)mirror.targetTexture=null;
            reflection.Release(); Object.Destroy(reflection);
            Object.Destroy(coach); Object.Destroy(skin); Object.Destroy(windows); Object.Destroy(trees);
        }

        public void KeepClear(Vector3 point,bool camera)=>passengers.KeepClear(point,camera);

        public float WindowTime=-1;
        public void Update(TokyoTrip trip,float hour,double clock,int crowdLimit)
        {
            var angles=trip.StrapAngles;
            coach.SetVector("_StrapAngles",new Vector4(angles.x,angles.y,0,0));
            bool hereAkasaka=trip.Akasaka!=null;
            float offset=hereAkasaka?trip.FromZ:trip.ToZ;
            bool viewAkasaka=(hereAkasaka || AkasakaWalk.Available(trip.Line,trip.Next)) && Mathf.Abs(offset)<385;
            if(viewAkasaka)
            {
                akasaka??=new AkasakaStation(root,trip.Line.Network,skin,coach,windows);
                akasaka.Place(trip,offset,hereAkasaka?trip.Direction:trip.ApproachDirection,hereAkasaka,hour,crowdLimit);
            }
            akasaka?.Visible(viewAkasaka);
            bool onIsland=hereAkasaka && !trip.Riding;
            if(lineRoot)lineRoot.gameObject.SetActive(!onIsland);
            if(onIsland)
            {
                Shader.SetGlobalVector(RiderTubes,Vector4.zero);
                OtemachiStructure.ClearPassengerLights();
                // The whole two-level station is independent of the active
                // timetable. Keep the last line cached until boarding.
                if(complex!=null)complex.Body.gameObject.SetActive(false);
                if(west!=null)west.Body.gameObject.SetActive(false);
                if(central!=null)central.Body.gameObject.SetActive(false);
                if(river!=null)river.Body.gameObject.SetActive(false);
                crowd?.Place(trip,clock,0,null,false);
                passengers.Place(trip,hour,crowdLimit,clock);
                BelowGround=true;WaterVisible=false;
                Shader.SetGlobalFloat("_KandaTunnel",0);
                Shader.SetGlobalVector("_StationDetail",new Vector4(0,-10,0,-10));
                Shader.SetGlobalVector("_Station0",new Vector4(0,AkasakaWalk.Half,trip.Side*AkasakaWalk.Rail,1));
                Shader.SetGlobalVector("_Station1",new Vector4(1000,0,0,1));
                Shader.SetGlobalVector("_Showa",new Vector4(trip.TrainZ,trip.Line.Cars*trip.Line.CarLength*.5f,1,trip.Line.CarLength));
                return;
            }
            if(line!=trip.Line)
            {
                if(lineRoot){lineRoot.gameObject.SetActive(false);Object.Destroy(lineRoot.gameObject);}
                line=trip.Line;
                lineRoot=Root(line.Name,root);
                train=new ShowaTrain(lineRoot,coach,windows,line,true);
                opposite=null;
                tunnels=Root("Alignment",lineRoot);
                scenery=new TokyoScenery(tunnels,skin,trees,line);
                station=-1;
                platform=next=null;
            }
            if(station!=trip.Index || dir!=trip.Direction || platformDirection!=trip.PlatformDirection)
            {
                bool adjacent=station>=0 && approachDirection==trip.PlatformDirection && line.Neighbour(station,dir)==trip.Index;
                if(platform!=null)Retire(platform);
                if(next!=null&&!adjacent)Retire(next);
                station=trip.Index;dir=trip.Direction;platformDirection=trip.PlatformDirection;
                platform=adjacent?next:new TokyoPlatform(lineRoot,skin,line,station,platformDirection);
                approachDirection=trip.ApproachDirection;
                next=new TokyoPlatform(lineRoot,skin,line,trip.Target,approachDirection);
            }
            platform.Body.localPosition=new(platform.Shift,0,trip.FromZ);
            next.Body.localPosition=new(next.Shift,0,trip.ToZ);
            platform.Body.gameObject.SetActive(Mathf.Abs(trip.FromZ)<400);
            next.Body.gameObject.SetActive(Mathf.Abs(trip.ToZ)<400);
            platform.TimeAt(hour);
            next.TimeAt(hour);
            train.Move(trip);
            bool inCentral=trip.Central!=null && !trip.Riding;
            if(inCentral)
            {
                central??=new CentralHall(root,skin);
                central.Body.localPosition=trip.Central.Track(Vector3.zero);
                central.Tick(clock,crowdLimit,trip.Central.Position);
            }
            if(central!=null)central.Body.gameObject.SetActive(inCentral);
            bool inWest=trip.West!=null && !trip.Riding;
            if(inWest)
            {
                if(west==null)
                {
                    west=new ShinjukuHall(root,skin);
                    plaza=new ShinjukuPlaza(west.Body,skin);
                }
                var walk=trip.West;
                west.Body.SetLocalPositionAndRotation(walk.Track(Vector3.zero),Quaternion.Euler(0,-walk.Bearing,0));
                plaza.Tick(walk.Position,hour,crowdLimit);
            }
            if(west!=null)west.Body.gameObject.SetActive(inWest);
            bool atTracks=trip.West?.Hall!=true && trip.Central?.Hall!=true && (!trip.InPassage || Mathf.Abs(trip.Feet.z)<trip.Half+24);
            train.Body.gameObject.SetActive(atTracks);
            bool here=trip.Hub!=null;
            float distance=here?trip.FromZ:trip.ToZ;
            // The distant B2 interchange crosses the simplified straight
            // running bore. Retire it once the rider has cleared the platform
            // end, using the actual car position in a long formation.
            bool visible=(here || trip.Next.Name=="大手町") && Mathf.Abs(distance)<395 &&
                (!trip.Riding || Mathf.Abs(distance-trip.Feet.z)<OtemachiPlan.Find(line.Code,dir).Half+70);
            if(visible)
            {
                complex??=new OtemachiStructure(root,skin,line.Network);
                complex.Place(line.Code,here?platformDirection:dir,distance,hour,clock);
                complex.Serve(here && !trip.Riding?trip.Hub.Position:null,clock,WindowTime);
                crowd??=new OtemachiCrowd(root,skin);
            }
            else OtemachiStructure.ClearPassengerLights();
            if(complex!=null)complex.Body.gameObject.SetActive(visible);
            bool showOpposite=trip.OtemachiInView || here && Mathf.Abs(distance)<150 && !trip.Moving;
            if(inCentral || here && !trip.Riding || inWest && line.Code=="M")showOpposite=true;
            if(showOpposite)
            {
                opposite??=new ShowaTrain(lineRoot,coach,windows,line);
                opposite.Move(trip,true);
            }
            if(opposite!=null)opposite.Body.gameObject.SetActive(showOpposite && atTracks);
            crowd?.Place(trip,clock,crowdLimit,visible?complex.Body:null,showOpposite && atTracks && visible);
            passengers.Place(trip,hour,crowdLimit,clock);
            // Beyond the platform, an adjacent line's concourse can cross
            // the infinite straight bore used between the active pair of stops.
            tunnels.gameObject.SetActive(!trip.InPassage);
            if(!trip.InPassage)scenery.Move(trip,clock);
            bool water=KandaScene.InRange(trip);
            if(water)
            {
                river??=new KandaScene(root,skin,coach,trees,windows,line.Network,reflection);
                river.Place(trip,hour,clock,train);
            }
            if(river!=null)river.Body.gameObject.SetActive(water);
            BelowGround=KandaRail.Metro(trip)?!KandaScene.OpenCut(trip):TokyoScenery.Underground(trip,trip.Travel);
            CabinLights(trip);
            WaterVisible=water && !BelowGround && (trip.Riding || trip.Kanda!=null && trip.Feet.y<.1f);
            Shader.SetGlobalFloat("_KandaTunnel",water && KandaRail.Metro(trip)?1:0);
            Shader.SetGlobalFloat("_KandaOrigin",water?KandaRail.StationZ(trip):0);
            Shader.SetGlobalVector("_StationDetail",new Vector4(platform.Detail.x,platform.Detail.y,next.Detail.x,next.Detail.y));
            Shader.SetGlobalVector("_Station0",platform.Light);
            Shader.SetGlobalVector("_Station1",next.Light);
            Shader.SetGlobalVector("_Showa",new Vector4(trip.TrainZ,line.Cars*line.CarLength*.5f,BelowGround?1:0,line.CarLength));
        }

        // Rain and snow follow the rider even when the train itself stays
        // at the origin and the city scrolls past the windows.
        public void Shelter(TokyoTrip trip)
        {
            if(BelowGround)return;
            float z=trip.Feet.z-trip.TrainZ;
            var car=train.CarAt(z);
            Shader.SetGlobalMatrix("_RainCar",car.worldToLocalMatrix);
            Shader.SetGlobalVector("_RainConsist",new Vector4(line.Centre(line.Car(z)),line.Cars*line.CarLength*.5f,0,0));
            Shader.SetGlobalVector("_CanopyA",platform.Canopy);
            Shader.SetGlobalVector("_CanopyB",next.Canopy);
        }

        static void Retire(TokyoPlatform old)
        {
            old.Body.gameObject.SetActive(false);Object.Destroy(old.Body.gameObject);
        }

        // A reflected view clips all geometry below the platform plane. It is
        // enabled only near a boarding area, and has no audio listener.
        public void Reflect(bool active,float floor)
        {
            panes.Hide();
            Shader.SetGlobalFloat("_ReflectOn",0);
            if(!reflectionsEnabled || !active || !root.gameObject.activeSelf || view.transform.position.y<floor+.1f)return;
            mirror.CopyFrom(view);
            mirror.enabled=false;mirror.targetTexture=reflection;
            mirror.allowMSAA=false;
            mirror.farClipPlane=WaterVisible?200:105;
            mirror.aspect=view.aspect;
            Vector3 pos=view.transform.position;
            pos.y=2*floor-pos.y;
            Shader.SetGlobalFloat("_ReflectY",floor);
            // Keep winding intact on Metal. The floor and river shaders
            // undo the vertical flip in this right-handed camera.
            var look=Quaternion.LookRotation(Vector3.Reflect(view.transform.forward,Vector3.up),
                -Vector3.Reflect(view.transform.up,Vector3.up));
            mirror.transform.SetPositionAndRotation(pos,look);
            mirror.ResetWorldToCameraMatrix();
            mirror.ResetProjectionMatrix();
            Matrix4x4 matrix=mirror.worldToCameraMatrix;
            Vector3 n=matrix.MultiplyVector(Vector3.up).normalized;
            Vector3 p=matrix.MultiplyPoint(new(0,floor+.045f,0));
            mirror.projectionMatrix=mirror.CalculateObliqueMatrix(new(n.x,n.y,n.z,-Vector3.Dot(p,n)));
            mirror.Render();
            Shader.SetGlobalFloat("_ReflectOn",1);
        }
    }
}
