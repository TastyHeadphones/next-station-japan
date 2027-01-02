Shader "Showa/Station and rolling stock"
{
 Properties
 {
    _Floor("Terrazzo",2D)="white"{}
    _Tile("Ceramic",2D)="white"{}
    _Paving("Platform concrete",2D)="white"{}
    _PavingN("Platform normal",2D)="bump"{}
    _PavingA("Platform AO roughness metal",2D)="white"{}
    _Concrete("Concrete",2D)="white"{}
    _Steel("Steel",2D)="white"{}
    _Cloth("Moquette",2D)="white"{}
    _Brick("Brick",2D)="white"{}
    _FloorN("Aggregate",2D)="bump"{}
    _TileN("Grout",2D)="bump"{}
    _ConcreteN("Cast",2D)="bump"{}
    _SteelN("Brush",2D)="bump"{}
    _ClothN("Weave",2D)="bump"{}
    _BrickN("Mortar",2D)="bump"{}
    _FloorA("Floor ARM",2D)="white"{}
    _TileA("Tile ARM",2D)="white"{}
    _SteelA("Steel ARM",2D)="white"{}
    _CarriagePrint("Carriage plates",2D)="white"{}
    [HideInInspector] _StationPlan("Station plan",2D)="white"{}
    _Posters("Advertising",2D)="white"{}
    [HideInInspector] _CarriageMaps("Line guides",2D)="white"{}
    [HideInInspector] _CarBody("Rolling stock",Float)=0
    _Street("Facade",2D)="white"{}
    [HideInInspector] _TubeMap("Room illumination",2D)="black"{}
    [HideInInspector] _TubeRect("Light bounds",Vector)=(0,0,0,0)
    [HideInInspector] _PlatformSection("Platform dimensions and track side",Vector)=(0,0,0,0)
    [HideInInspector] _Reflected("Reflection",2D)="black"{}
    [HideInInspector] _ContactMap("Local occlusion",2D)="white"{}
    [HideInInspector] _ContactRect("Local bounds",Vector)=(0,0,0,0)
    [HideInInspector] _Riverside("Kanda daylight",Float)=0
    [HideInInspector] _Interchange("Station interiors",Float)=0
    [HideInInspector] _Cull("Cull",Float)=2
    [HideInInspector] _BaseMap("Base",2D)="white"{}
    [HideInInspector] _BaseColor("Colour",Color)=(1,1,1,1)
    [HideInInspector] _Cutoff("Cut off",Float)=0.5
 }
 SubShader
 {
    Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
    HLSLINCLUDE
    #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
    float _CarBody;
    float4 _StrapAngles;
    // Rotate the complete ring, buckle and loop as one rigid pendulum.
    // Forward shading, the depth prepass and the shadow caster agree.
    void AnimateCoach(inout float3 p,inout float3 n,float finish,float2 uv)
    {
        if(_CarBody>.5 && uv.y< -1)
        {
            float3 pivot=float3(sign(p.x)*.65,2,uv.x);
            float3 d=p-pivot;
            float2 sn,cs;
            sincos(_StrapAngles.xy,sn,cs);
            float2x2 pitch=float2x2(cs.x,-sn.x,sn.x,cs.x);
            float2x2 roll=float2x2(cs.y,-sn.y,sn.y,cs.y);
            d.yz=mul(pitch,d.yz);
            d.xy=mul(roll,d.xy);
            p=pivot+d;
            n.yz=mul(pitch,n.yz);
            n.xy=mul(roll,n.xy);
        }
        // Each fan stores its own centre on the car axis in the first UV.
        if(_CarBody>.5 && abs(finish*255-36)<.25)
        {
            float sn,cs;
            sincos(_Time.y*5.3+uv.x*2.52,sn,cs);
            float2x2 rotor=float2x2(cs,-sn,sn,cs);
            float2 pivot=float2(0,uv.x);
            p.xz=mul(rotor,p.xz-pivot)+pivot;
            n.xz=mul(rotor,n.xz);
        }
    }
    ENDHLSL
    Pass
    {
        Tags { "LightMode"="UniversalForwardOnly" }
        HLSLPROGRAM
        #pragma target 4.5
        #pragma vertex Vert
        #pragma fragment Frag
        #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
        #pragma multi_compile_fragment _ _SHADOWS_SOFT
        #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        TEXTURE2D(_Floor); TEXTURE2D(_Tile); TEXTURE2D(_Concrete); TEXTURE2D(_Steel); TEXTURE2D(_Cloth); TEXTURE2D(_Brick);
        TEXTURE2D(_FloorN); TEXTURE2D(_TileN); TEXTURE2D(_ConcreteN); TEXTURE2D(_SteelN); TEXTURE2D(_ClothN); TEXTURE2D(_BrickN);
        TEXTURE2D(_Paving); TEXTURE2D(_PavingN); TEXTURE2D(_PavingA);
        TEXTURE2D(_FloorA); TEXTURE2D(_TileA); TEXTURE2D(_SteelA);
        TEXTURE2D(_CarriagePrint); TEXTURE2D(_Posters); TEXTURE2D(_Street); TEXTURE2D(_CarriageMaps); TEXTURE2D(_StationPlan);
        SAMPLER(sampler_Floor);
        TEXTURE2D(_ContactMap); SAMPLER(sampler_ContactMap); float4 _ContactRect;
        TEXTURE2D(_TubeMap); float4 _TubeRect,_PlatformSection;
        TEXTURE2D(_Reflected); SAMPLER(sampler_Reflected);
        TEXTURE2D(_SaloonImage); SAMPLER(sampler_SaloonImage);
        float4 _PlatformPane;
        float _PlatformAmount;
        #define MAP(tex,u) SAMPLE_TEXTURE2D(tex,sampler_Floor,u).rgb
        float4 _Solar,_Station0,_Station1,_StationDetail,_Showa,_Haze,_Zenith,_Foliage;
        float _KandaTunnel,_KandaOrigin,_Riverside;
        float4 _CanopyA,_CanopyB;
        float4x4 _RoadFrame;
        float4 _RoadLampFronts[6];
        float _Day,_Wet,_Snow,_ReflectOn,_Interchange,_ReflectY,_ShowaDetail;
        struct V
        {
            float4 clip:SV_POSITION;
            float3 p:TEXCOORD0;
            float3 relative:TEXCOORD1;
            float2 uv:TEXCOORD2;
            half3 n:TEXCOORD3;
            half3 localN:TEXCOORD4;
            half4 c:COLOR;
        };
        V Vert(float4 p:POSITION,float3 n:NORMAL,float4 c:COLOR,float2 uv:TEXCOORD0)
        {
            V o;
            AnimateCoach(p.xyz,n,c.a,uv);
            o.p=TransformObjectToWorld(p.xyz);
            o.relative=p.xyz*float3(length(GetObjectToWorldMatrix()._m00_m10_m20),1,1);
            o.clip=TransformWorldToHClip(o.p);
            o.n=TransformObjectToWorldNormal(n);
            o.localN=n;
            o.c=half4(SRGBToLinear(c.rgb),c.a*255);
            o.uv=float2(GetOddNegativeScale()<0?1-uv.x:uv.x,uv.y);
            return o;
        }
        float hash(float2 p){float3 q=frac(p.xyx*.1031);q+=dot(q,q.yzx+33.33);return frac((q.x+q.y)*q.z);}
        float bands(float d,float r){return exp2(-abs(d)*r);}
        // Integrate the joint over the pixel footprint. At a grazing angle one
        // axis can be sub-pixel while the perpendicular line is still sharp.
        float joints(float2 cell,float2 halfWidth)
        {
            float2 fw=max(fwidth(cell),.0001);
            float2 d=abs(frac(cell+.5)-.5);
            float2 coverage=min(saturate((halfWidth-d)/fw+.5),2*halfWidth/fw);
            coverage=lerp(coverage,2*halfWidth,smoothstep(.25,.9,fw));
            return max(coverage.x,coverage.y);
        }
        float softBand(float x,float width)
        {
            float footprint=min(1.5,fwidth(x));
            float filtered=width+footprint*.36;
            return exp2(-abs(x)/filtered)*width/filtered;
        }
        // Match the rows, frame spacing and projecting shop boards of
        // each printed facade. Seed by bay, never by a scrolling world axis.
        float3 OccupiedRooms(int block,float2 uv,float3 paint)
        {
            float2 t=float2(.014,.986)+uv*float2(.972,-.972);
            float row=0,column=0,span=0,glass=0,board=0;
            if(block==0)
            {
                row=(t.y-.116)*6.06;
                column=(t.x-.026)*17;
                span=.307;
                glass=step(.025,t.x)*step(t.x,.972);
            }
            else if(block==1)
            {
                row=(t.y-.177)*4.08;
                column=(t.x-.115)*10.45;
                span=.287;
                glass=step(.112,t.x)*step(t.x,.884);
                board=step(t.x,.086)*step(.17,t.y)*step(t.y,.463)
                    +step(.913,t.x)*step(.2,t.y)*step(t.y,.46)
                    +step(.903,t.x)*step(.66,t.y)*step(t.y,.914);
            }
            else if(block==2)
            {
                row=(t.y-.184)*4.85;
                column=(t.x+.03)*6;
                span=.261;
                glass=step(.062,t.x)*step(t.x,.96)*step(row,3.31);
                // Laundry and balcony rails remain silhouettes.
                glass*=1-smoothstep(.086,.236,max(paint.r,paint.b));
            }
            else
            {
                row=(t.y-.363)*2.02;
                column=t.x*9;
                span=.134;
                glass=step(.04,t.x)*step(t.x,.983)*step(.265,t.y);
                board=step(.519,t.y)*step(t.y,.624);
            }
            float2 cell=float2(column,row+.5);
            float2 delta=abs(frac(cell)-.5);
            float2 pixel=max(fwidth(cell),.009);
            float2 aperture=saturate((float2(.441,span)-delta)/pixel+.5);
            float seed=hash(float2(floor(cell.x*.5),floor(cell.y))+float2(block*17,23.47));
            float lit=step(block==0?.52:.31,seed)*glass*aperture.x*aperture.y;
            float lamp=saturate((.021-abs(frac(cell.y)-.542+span))/pixel.y+.5);
            float3 tint=lerp(float3(.89,.44,.176),float3(.634,.856,1),step(.688,seed));
            float3 interior=paint*2.3+.055+.12*frac(seed*41)+.19*(1-frac(cell.y))+.94*lamp;
            return .8*paint*float3(1,.835,.634)*board+lit*tint*interior;
        }
        // UV0 holds the distance to the outer door and the door pitch.
        // Clamp at the last door so the end bench never gets a false gap.
        float nearestDoor(float z,float2 layout)
        {
            float fromEnd=layout.x-abs(z);
            float bay=max(0,floor(fromEnd/max(layout.y,.1)+.5));
            return abs(fromEnd-bay*layout.y);
        }
        // Match the precipitation masks used by Weather.shader. The soft
        // boundary allows for wind under the edge of a platform awning.
        float shelter(float2 p,float4 roof)
        {
            float2 edge=abs(p-roof.xy)-roof.zw;
            return step(.1,roof.z)*(1-smoothstep(-1.35,.18,max(edge.x,edge.y)));
        }
        // Trace the cab in metres from the plane of all three windscreens.
        // The end cap is solid, so no passenger geometry leaks through it.
        float cabMask(float2 p,float2 halfSize)
        {
            float2 edge=abs(p)-halfSize;
            float width=clamp(max(fwidth(p.x),fwidth(p.y)),.003,.09);
            return 1-smoothstep(-width,width,max(edge.x,edge.y));
        }
        float3 cabInterior(float2 pane,float3 eye,float daylight,float station)
        {
            float2 slope=-eye.xy/max(.12,abs(eye.z));
            float side=sign(slope.x);
            float depth=(1.32-side*pane.x)/max(.01,abs(slope.x));
            float2 wall=pane+min(depth,1.48)*slope;
            float2 q=float2(depth<1.48?depth-.78:wall.x,wall.y-1.48);
            float3 interior=float3(.042,.059,.052)*(.5+.5*daylight);
            float hatch=cabMask(q,float2(.27,.38));
            float opening=cabMask(q,float2(.236,.346));
            float3 saloon=float3(.141,.135,.099)*(.65+.35*daylight);
            saloon+=float3(.32,.32,.27)*softBand(q.y-.26,.024);
            float3 outside=lerp(float3(.015,.021,.028),float3(.21,.31,.38),daylight);
            outside+=station*float3(.13,.116,.093);
            float3 light=depth<1.48?outside:saloon;
            interior=lerp(interior,.008,hatch);
            interior=lerp(interior,light,opening);
            // The seat and the instrument hood intercept nearer sight lines.
            float2 seat=pane+slope*.99-float2(.84,1.02);
            interior=lerp(interior,float3(.009,.013,.014),cabMask(seat,float2(.245,.31)));
            float2 desk=pane+slope*.29-float2(.85,.992);
            float hood=cabMask(desk,float2(.402,.19));
            float lip=cabMask(desk-float2(0,.163),float2(.405,.016));
            interior=lerp(interior,float3(.013,.017,.017),hood);
            interior+=float3(.073,.084,.071)*lip;
            float2 shade=pane+slope*.072;
            float blind=cabMask(shade-float2(.864,1.934),float2(.409,.118));
            return lerp(interior,float3(.017,.022,.019),blind);
        }
        float roadLights()
        {
            return max(1-smoothstep(.18,.66,_Day),.64*saturate(_Wet));
        }
        float roadBeam(float across,float ahead)
        {
            // Paired low beams merge with distance. The 19 m cutoff is
            // shorter than the minimum clear distance to the next vehicle.
            float width=.29+.112*ahead;
            float2 offset=(across+float2(-.57,.57))/width;
            float2 cones=exp2(-1.9*offset*offset);
            float fade=smoothstep(.22,2.15,ahead)*(1-smoothstep(6,19,ahead));
            return (cones.x+cones.y)*fade/(1+.015*ahead*ahead);
        }
        float roadIllumination(float3 world)
        {
            float3 q=mul(_RoadFrame,float4(world,1)).xyz;
            float2 z=float2(q.z,-q.z);
            float2 nearest=20;
            // Only the closest upstream car per lane can reach this pixel.
            [unroll] for(int slot=0;slot<6;slot++)
            {
                float4 fronts=_RoadLampFronts[slot];
                float2 d=z-(q.x<0?fronts.xy:fronts.zw);
                nearest=min(nearest,d+step(d,0)*20000);
            }
            float x=q.x-sign(q.x)*18.6;
            return roadBeam(x+1.6,nearest.x)+roadBeam(x-1.6,nearest.y);
        }
        half4 Frag(V i):SV_Target
        {
            float3 n=normalize(i.n),v=GetWorldSpaceNormalizeViewDir(i.p),p=i.p;
            float3 c=i.c.rgb;
            float dist=distance(p,_WorldSpaceCameraPos);
            int f=(int)round(i.c.a);
            bool roadSurface=f==56 || (f>=60 && f<=62);
            if(f==60)f=28; // Lane paint
            if(f==61)f=12; // Concrete and utility cuts
            if(f==62)f=13; // Drain grates and covers
            bool windshield=f==57;
            if(windshield)f=33;
            int shellFinish=f;
            bool shell=shellFinish>=45 && shellFinish<=47;
            if(shell)f=14;
            bool veneer=f==49;
            if(veneer)f=18;
            bool bond=f==54;
            if(bond)f=31;
            float3 axis=_Interchange+_Riverside+_CarBody>0?i.localN:n;
            float3 u=abs(axis.x)>.65?float3(0,0,1):float3(1,0,0);
            float3 w=abs(axis.y)>.65?float3(0,0,1):float3(0,1,0);
            float2 uv=float2(dot(i.relative,u),dot(i.relative,w));
            // The ballast shoulder is close to 45 degrees. Choosing
            // both axes independently there can select Z twice.
            if(f==55 && abs(axis.y)>.1)
            {
                u=normalize(float3(abs(axis.y),-axis.x*sign(axis.y),0));
                w=float3(0,0,1);
                uv=float2(dot(i.relative,u),i.relative.z);
            }
            bool paintFace=shell && axis.x*i.relative.x>1.39;
            bool coachSide=_CarBody>.5 && axis.x*i.relative.x>1.36;
            bool upholstery=f==15 && _CarBody>.5 && i.uv.y>1.5;
            if(upholstery)
            {
                // The pile follows the roll of the pad, even at the nose
                // where planar projection would switch texture axes.
                float side=sign(i.relative.x);
                u=float3(0,0,side);
                w=float3(axis.y*side,-axis.x*side,0);
                uv=float2(side*i.relative.z,i.uv.y-3);
            }
            float2 pixel=fwidth(uv);
            float resolved=1-smoothstep(.004,.065,max(pixel.x,pixel.y));
            // Low retains period colours and filtered joints. Balanced adds
            // mapped normal, roughness and occlusion data for nearby surfaces.
            bool mapped=_ShowaDetail>=1;
            float3 tangent=float3(0,0,1);
            float gloss=.06,roughness=.55;
            float polishMask=1;
            float glaze=0;
            float film=0;
            float3 stains=MAP(_Concrete,uv*.274);
            float grit=dot(stains,float3(.31,.55,.14));
            c*=.916+.23*grit;
            if(f==56)
            {
                // TokyoRoad.Frontage, in metres. Texture periods divide the
                // 48 m tile so wear continues as scenery is recycled.
                float2 t=uv*float2(1.65,1.25);
                float aggregate=dot(MAP(_Paving,t),float3(.28,.59,.13));
                float streak=MAP(_Concrete,uv*float2(.84,.125)).r;
                float lane=abs(abs(i.relative.x)-18.6)-1.6;
                float blur=min(.42,.5*pixel.x);
                float wheel=abs(abs(lane)-.69+.09*(streak-.35));
                float wear=(1-smoothstep(.065-blur,.29+blur,wheel))*saturate(.61+streak);
                float oil=(1-smoothstep(.02,.43+blur,abs(lane)))*smoothstep(.25,.53,streak);
                float rain=saturate(_Wet*(.53+.41*wear+.32*streak))*(1-_Snow);
                c*=clamp(.73+aggregate+.29*(streak-.35),.64,1.47);
                c*=1-.16*wear-.23*oil-.34*rain;
                if(mapped)tangent.xy=(MAP(_PavingN,t).xy-.5)*(.83-.29*wear-.38*rain);
                roughness=lerp(.92-.19*wear,.32,rain);
                gloss=.018+.032*wear+.19*rain;
            }
            else if(f==55)
            {
                // Coordinate space follows the track mesh as the world passes
                // the carriage. Filter out individual stones before they alias.
                float2 bed=uv*float2(23,25);
                float footprint=max(pixel.x,pixel.y);
                float detail=1-smoothstep(.014,.086,footprint);
                float3 aggregate=MAP(_Paving,uv*1.25);
                float tone=dot(aggregate,float3(.28,.59,.13));
                float2 cell=bed+float2(.38*sin(bed.y*1.57),.26*sin(bed.x*2.21))
                    +.85*(aggregate.rg-.28);
                float2 stone=frac(cell)-.5;
                float seed=hash(floor(cell));
                float rim=smoothstep(.27,.51,max(abs(stone.x),abs(stone.y))+.15*abs(stone.x+stone.y));
                c*=(.54+1.9*tone)*lerp(1,.75+.86*seed-.39*rim,detail);
                c*=lerp(float3(.96,1,1.04),float3(1.12,.99,.88),detail*seed);
                float dirt=smoothstep(.2,.56,grit);
                c*=lerp(float3(.71,.75,.79),float3(1.14,1.12,1.06),dirt);
                if(mapped)tangent.xy+=stone*(.8+.45*seed)*detail;
                roughness=.91;gloss=.015;
                if(abs(axis.y)>.9 && i.relative.y>-1.2)
                {
                    float sleeper=abs(frac(i.relative.z/.6)-.5)*.6;
                    float under=1-smoothstep(.1,.24,sleeper);
                    c*=1-.43*under*(1-smoothstep(1.13,1.33,abs(i.relative.x)));
                }
            }
            else if(f==10)
            {
                float2 t=uv/2.85;
                c*=.32+MAP(_Floor,t)*1.42;
                float3 arm=float3(1,.61,0);
                if(mapped)
                {
                    tangent=MAP(_FloorN,t)*2-1;
                    arm=MAP(_FloorA,t);
                }
                roughness=clamp(.12+.57*arm.g,.18,.67);
                gloss=.34;
                float seam=joints(uv/.6,float2(.0034,.0034));
                c*=(1-.41*seam)*(.84+.16*arm.r);
                gloss*=1-.73*seam;
                tangent.xy*=.42;
                // Different batches of terrazzo respond differently to polishing.
                // The joints stay matte even where the reflected ceiling is bright.
                if(_ShowaDetail>=2)
                {
                    float tile=(hash(floor(uv/.6))-.5)*(1-smoothstep(.04,.28,max(pixel.x,pixel.y)));
                    float wear=MAP(_Concrete,uv*.41+float2(.27,.14)).r;
                    c*=.96+.091*wear+.085*tile;
                    roughness=clamp(roughness+.14*tile+.19*(wear-.41),.16,.76);
                    polishMask=(1-.74*seam)*saturate(.98-.22*tile);
                    // Broad patches of abraded wax break up the reflected
                    // tubes. Anchor the wear to the laid floor, even on stairs.
                    if(_Interchange>.5)
                    {
                        float scuff=MAP(_Concrete,uv*float2(.21,.071)+.83).g;
                        float matte=smoothstep(.22,.56,scuff*.72+wear*.28);
                        // Older wax is finely abraded even where shoes have
                        // burnished it. Vary the footprint along the laid slabs,
                        // never in screen space. Suppress it before it aliases.
                        float resolved=1-smoothstep(.008,.059,max(pixel.x,pixel.y));
                        float2 grain=uv*float2(2.68,.73)+float2(.12,.38);
                        float worn=MAP(_Concrete,grain).r;
                        float abrasion=lerp(.48,smoothstep(.29,.65,worn),resolved);
                        roughness=saturate(roughness+.12+.15*matte+.085*abrasion);
                        polishMask*=(.74-.28*matte)*(1-.28*abrasion);
                    }
                }
            }
            else if(bond)
            {
                // Tōzai track wall. Filter each joint with the continuous
                // footprint, before staggering every other course by 1/2.
                float2 cell=uv/float2(.158,.081);
                float2 fw=max(fwidth(cell),.0001);
                cell.x+=frac(floor(cell.y)*.5);
                float2 halfJoint=float2(.013,.025);
                float2 edge=frac(cell+.5)-.5;
                float2 coverage=min(saturate((halfJoint-abs(edge))/fw+.5),2*halfJoint/fw);
                coverage=lerp(coverage,2*halfJoint,smoothstep(.28,.88,fw));
                float face=(1-coverage.x)*(1-coverage.y);
                float clear=1-smoothstep(.16,.76,max(fw.x,fw.y));
                float batch=(hash(floor(cell))-.5)*clear;
                float warm=hash(floor(cell)+11.4)-.5;
                c*=lerp(float3(.42,.4,.36),float3(.98,.986,.953),face)
                    +batch*.32+warm*clear*float3(.064,.012,-.038);
                float wear=saturate(1.1-.36*grit+.28*batch);
                glaze=face*wear;
                gloss=lerp(.035,.395,glaze);
                roughness=lerp(.68,.16,glaze);
                if(_ShowaDetail>=2)
                {
                    float2 bevel=exp2(-abs(edge)*float2(37,19));
                    tangent.xy=face*clear*((frac(cell)-.5)*.031+float2(batch,warm)*.028
                        -sign(edge)*bevel*.22);
                }
            }
            else if(f==11||f==31)
            {
                float2 t=uv*float2(.45,.28);
                c*=.32+MAP(_Tile,t)*1.05;
                float3 arm=float3(1,.56,0);
                if(mapped)
                {
                    tangent=MAP(_TileN,t)*2-1;
                    arm=MAP(_TileA,t);
                }
                c*=.8+.2*arm.r;
                roughness=.21+.55*arm.g;
                gloss=.22;
                tangent.xy*=.33;
                if(f==31 && _ShowaDetail>=2 && _TubeRect.z>0)
                {
                    // The source scan has 33 upright tiles across and 10 courses.
                    // Its roughness channel follows the actual, slightly crooked
                    // edges. Do not lay a second horizontal grid over them.
                    float2 cell=t*float2(33,10)+float2(.53,.106);
                    float face=(1-smoothstep(.235,.4,arm.g))*arm.r;
                    float2 footprint=pixel*float2(14.85,2.8);
                    float distinct=1-smoothstep(.2,.78,max(footprint.x,footprint.y));
                    float batch=(hash(floor(cell))-.5)*distinct;
                    float2 curve=frac(cell)-.5;
                    // A slight bow and tilt to each fired face. Let the long
                    // vertical edges disappear into the joint at grazing angles.
                    tangent.xy+=face*(curve*float2(.044,.026)+batch*float2(.021,-.014))*distinct;
                    float worn=MAP(_Concrete,uv*float2(.094,.65)+.31).r;
                    glaze=face*saturate(1.08-.42*worn+batch*.28);
                    c*=lerp(1.085,1.012,face)+batch*.142;
                    roughness=lerp(.74,.19+.26*worn,glaze);
                    gloss=lerp(.065,.34,glaze);
                }
                else if(f==31 && _TubeRect.z<=0){
                    float2 cell=uv*float2(5,10);
                    float grout=joints(cell,float2(.009,.018));
                    c*=1-.34*grout;
                    gloss*=1-.84*grout;
                    if(_ShowaDetail>=2)
                    {
                        // Bevel the glazed edges into the grout. Suppress subpixel
                        // bevels before they can shimmer in a moving carriage.
                        float2 edge=frac(cell+.5)-.5;
                        float2 roll=exp2(-abs(edge)*float2(49,25));
                        tangent.xy-=sign(edge)*roll*.23*resolved;
                        c*=1+(hash(floor(cell))-.5)*.105*resolved;
                    }
                }
            }
            else if(f==44)
            {
                // Metres from the rail-side lip, independent of which side
                // of the island this is. One face replaces hundreds of seams.
                float x=i.uv.x,z=i.relative.z;
                float footprint=max(.00005,fwidth(x));
                float2 slab=float2(x,z)/float2(.492,.6);
                float joint=joints(slab,float2(.005,.004));
                float block=hash(float2(7,floor(slab.y)))-.5;
                float trim=1-smoothstep(.048-footprint,.048+footprint,x);
                float2 t=i.relative.xz*.86;
                float3 stone=MAP(_Paving,t);
                float grain=dot(stone,float3(.28,.59,.13));
                float wear=MAP(_Concrete,t*2.49+.2).g;
                float paint=saturate((.054-abs(x-.43)+.006*(wear-.42))/footprint+.5);
                float dust=1-.26*bands(x-.053,33)-.14*bands(x-.37,18);
                c*=lerp(.27+grain*2.59,.83+.51*grit,trim)*dust;
                c*=1+.14*block*(1-smoothstep(.08,.52,pixel.y));
                gloss=.043;
                roughness=.73;
                if(mapped)
                {
                    tangent.xy=(MAP(_PavingN,t).xy-.5)*.81;
                    float chips=smoothstep(.48,.72,1.3*wear-.43*grain);
                    paint*=1-chips*(.12+.62*smoothstep(.033,.054,abs(x-.43)));
                    // Recessed strips run along the platform. Average their
                    // coverage when the spacing becomes smaller than a pixel.
                    float ribs=smoothstep(.067,.073,x)*(1-smoothstep(.328,.334,x));
                    float phase=(x-.073)/.024;
                    float groove=joints(float2(phase,.5),float2(.112,0));
                    c*=1-ribs*.54*groove;
                    if(_ShowaDetail>=2)
                    {
                        float bevel=frac(phase+.5)-.5;
                        float profile=sign(bevel)*exp2(-abs(abs(bevel)-.115)*22);
                        profile*=1-smoothstep(.002,.016,footprint);
                        c*=1+ribs*(.26*profile+.09*(wear-.5));
                        tangent.x-=ribs*profile*.59*sign(i.relative.x);
                        float seat=length(float2(x-.024,(frac(z/.3+.25)-.5)*.3));
                        float screw=1-smoothstep(.006,.010,seat);
                        float slot=1-smoothstep(.0006,.002,abs(x-.024));
                        float close=1-smoothstep(.003,.017,max(pixel.x,pixel.y));
                        c*=1+close*(screw*(.32-.8*slot)-.78*bands(seat-.009,670));
                    }
                }
                c=lerp(c,float3(.91,.858,.682)*(.71+.48*wear),paint);
                c*=lerp(float3(1,1,1),float3(.94,1,.966)*(.64+grit)*(.68+.64*wear),trim);
                c*=1-joint*(.71-.42*paint);
                gloss+=.055*paint+.34*trim;
                roughness-=.27*trim;
                tangent.xy*=1-.76*trim;
            }
            else if(f==39)
            {
                // Cast slabs. Use the physical deck coordinates, independent
                // of train motion, including the mirrored island mesh.
                float2 slab=uv/float2(1.2,1.8);
                float seam=joints(slab,float2(.0035,.0024));
                float variation=(hash(floor(slab)+.37)-.5)*(1-smoothstep(.05,.42,max(pixel.x,pixel.y)));
                // The scan covers 2.08 metres. Desaturate the brown sand
                // while keeping the colour variation in the aggregate.
                float2 t=uv/2.08;
                float3 stone=MAP(_Paving,t);
                float aggregate=dot(stone,float3(.28,.59,.13));
                float2 arm=float2(1,.78);
                if(mapped)
                {
                    arm=MAP(_PavingA,t).rg;
                    tangent=MAP(_PavingN,t)*2-1;
                    tangent.xy*=.77;
                }
                float wear=.5;
                if(_ShowaDetail>=2)
                {
                    // Cross the aggregate with a second scale of wear without
                    // stretching the 1.2 x 1.8 metre expansion joints.
                    float2 fine=float2(uv.x+uv.y,uv.y-uv.x)*.57+.34;
                    wear=MAP(_Paving,fine).g;
                    c*=.80+wear;
                    float2 edge=frac(slab+.5)-.5;
                    tangent.xy-=sign(edge)*exp2(-abs(edge)*float2(122,176))*.19*resolved;
                    if(_ShowaDetail>=3)
                    {
                        float2 chip=MAP(_PavingN,fine).rg-.5;
                        tangent.xy+=float2(chip.x-chip.y,chip.x+chip.y)*.54*resolved;
                    }
                }
                c*=(.19+lerp(aggregate.xxx,stone,.19)*2.63)*(.99+.15*variation)*(1-.47*seam);
                c*=lerp(.70,1,arm.x);
                // Wind-blown spray and low spots break up the film before
                // it reaches the protected middle of the island.
                if(_Wet>.01 && axis.y>.65)
                {
                    float roof=max(shelter(p.xz,_CanopyA),shelter(p.xz,_CanopyB));
                    if(_Riverside>.5)
                    {
                        float2 q=abs(i.relative.xz);
                        roof=shelter(q,float4(8.26,0,4.86,64));
                    }
                    float damp=saturate(_Wet*(1.18-1.05*roof));
                    float low=MAP(_Paving,uv*float2(.197,.111)+.38).g;
                    float pool=smoothstep(.49,.84,damp+(.20-low)*1.75+(.20-aggregate)*.64);
                    film=pool*(1-_Snow)*(1-.83*seam);
                    c*=1-.28*damp-.18*film;
                    float frost=smoothstep(.59,.98,damp+(.19-low)*1.6)*_Snow;
                    c=lerp(c,float3(.72,.77,.81),frost*.75);
                    tangent.xy*=1-.78*film;
                }
                roughness=saturate(lerp(.51+.45*arm.y,.22+.16*arm.y,film)+(.21-wear)*.17);
                gloss=.035+.21*film;
                polishMask=film;
            }
            else if(f==12||f==30||f==29)
            {
                c*=f==12?.2+stains*1.74:.72+stains*.61;
                if(mapped)tangent=MAP(_ConcreteN,uv*.274)*2-1;
                tangent.xy*=f==12?.84:.17;
                if(f==29){
                    c*=1-.32*joints(uv*float2(4,.55),float2(.007,.0013));
                }
            }
            else if(f==13||f==17||f==14||f==18)
            {
                float2 t=uv*.56;
                float amt=f==13?.32:f==17?0:.014;
                float3 plate=MAP(_Steel,t);
                c*=lerp(1,.42+1.65*plate,amt);
                float brushed=.58;
                if(mapped)
                {
                    tangent=MAP(_SteelN,t)*2-1;
                    tangent.xy*=amt*.14;
                    brushed=MAP(_SteelA,t).g;
                }
                gloss=f==17?.82:f==13?.48:f==14?.35:.14;
                roughness=(f==17?.18:f==13?.38:f==14?.255:.49)+brushed*.18;
                if(veneer)
                {
                    // A vertical printed grain under a smooth resin topcoat.
                    // Keep the pattern in car metres, including at the ends
                    // where U runs across the car rather than along it.
                    float2 board=uv*float2(1.7,.29);
                    float curl=MAP(_ConcreteN,board*.73).g-.5;
                    float cut=board.x+curl*.042+.008*sin(board.y*12+board.x*4);
                    float sap=MAP(_Concrete,float2(cut*2.42,board.y*.53)).g;
                    float grain=sin(cut*79+sap*16);
                    float fibre=sin(cut*394+sap*31+grain*3);
                    float rings=.093*grain*(1-smoothstep(.004,.022,pixel.x));
                    float lines=.061*fibre*(1-smoothstep(.0008,.004,pixel.x));
                    c*=1+(.68*(sap-.32)+rings+lines)*float3(.68,.94,1);
                    gloss=.19;
                    roughness=.38+.12*grit;
                }
                if(_CarBody>.5 && f==17 && mapped)
                {
                    // Draw the grain down the tube and along the horizontal
                    // reveals. The tread plate normal belongs on the sill.
                    float2 grain=MAP(_ConcreteN,uv*float2(6.4,.42)).xy-.5;
                    tangent.xy=grain*float2(.052,.013);
                    roughness=.31+.17*grain.x;
                }
                if(paintFace && mapped)
                {
                    // The rail, jamb and folded bottom edge catch dust. Project
                    // in metres on each carriage so the marks travel with it.
                    float jamb=nearestDoor(uv.x,i.uv)-.72;
                    float skirt=1-smoothstep(.03,.65,uv.y);
                    float sill=bands(uv.y-.884,23)*smoothstep(.01,.18,jamb);
                    float reveal=bands(jamb,15);
                    float2 runoff=MAP(_ConcreteN,uv*float2(2.17,.13)).rg-.5;
                    float dirt=saturate((skirt*.48+sill*.49+reveal*.44+.09)
                        *(.51+grit+runoff.x*.61));
                    c*=1-dirt*float3(.24,.28,.31);
                    c*=1-.20*bands(uv.y-.875,120)*step(0,jamb);
                    float alloy=shellFinish==46?1:0;
                    gloss=.45+alloy*.32-.14*dirt;
                    roughness=.265+.17*dirt+.1*runoff.x;
                    if(_ShowaDetail>=2)
                    {
                        float2 wrinkle=MAP(_SteelN,uv*float2(.46,.23)).rg-.5;
                        tangent.xy+=wrinkle*float2(.047,.074);
                        tangent.x+=runoff.x*.031;
                        // Pressed flutes below the line band stop at the doors.
                        // Fade before their period is smaller than four pixels.
                        float relief=alloy*smoothstep(.02,.14,jamb)*(1-smoothstep(.008,.02,pixel.y))
                            *smoothstep(.11,.15,uv.y)*(1-smoothstep(.44,.48,uv.y));
                        float wave=sin((uv.y-.127)*87.26646);
                        tangent.y+=.19*relief*wave;
                        c*=1+relief*(.086*wave-.10*saturate(-wave));
                        float brush=MAP(_ConcreteN,uv*float2(.19,8.3)).g-.5;
                        tangent.y+=brush*alloy*.14*resolved;
                        c*=1+alloy*resolved*brush*.44;
                        roughness+=.17*brush*alloy*resolved;
                        // Slight raised edge on the enamel stripe.
                        if(shellFinish==47)tangent.y+=.052*resolved*(bands(uv.y-.599,102)-bands(uv.y-.775,102));
                    }
                }
                else if(_CarBody>.5 && _ShowaDetail>=2 && f==14 && abs(axis.x)>.9 && abs(i.relative.x)>1.39)
                {
                    // Small waves in the pressed skin bend strip reflections.
                    // Lower panels take more road dust than the window band.
                    float2 ripple=MAP(_SteelN,uv*float2(.39,.2)).rg-.5;
                    float dirt=(1-smoothstep(.05,.91,uv.y))*(.37+grit);
                    c*=1-.22*dirt;
                    roughness=saturate(roughness+.23*dirt+.068*ripple.x);
                    tangent.xy+=ripple*float2(.029,.053);
                }
            }
            else if(f==15)
            {
                // Use the weave between the seams of the cloth swatch.
                // Seat spacing and the piping come from the actual saloon.
                float2 t=uv*float2(1.17,1.73);
                float2 fold=frac(t)*2-1;
                t=float2(.49,.16)+abs(fold)*float2(.37,.65);
                c*=lerp(.99,.50+dot(MAP(_Cloth,t),float3(2,3,1)),resolved);
                if(mapped)tangent=MAP(_ClothN,t)*2-1;
                tangent.xy*=sign(fold)*.47;
                if(upholstery)
                {
                    // Each channel falls halfway between a pair of straps.
                    // Soften the crease and the rolled cord independently as
                    // each approaches the pixel size at an oblique angle.
                    float across=(frac(i.uv.x+.5)-.5)*.45;
                    float groove=softBand(across,.0035);
                    float cord=softBand(uv.y,.003);
                    float foldShadow=softBand(abs(uv.y)-.004,.002);
                    c*=1-.47*groove+.35*cord-.24*foldShadow;
                    gloss=.019;
                    roughness=.89;
                    if(mapped)
                    {
                        tangent.x-=sign(across)*.28*softBand(abs(across)-.006,.006);
                        tangent.y+=sign(uv.y)*.34*foldShadow;
                    }
                    if(_ShowaDetail>=2)
                    {
                        // Narrow lockstitch beside the seam, a little pile
                        // compression at the tuck and soft grazing light.
                        float seam=softBand(across-.006,.0012);
                        float stitch=cos(uv.y*1047.2)*(1-smoothstep(.0008,.003,pixel.y));
                        float wear=bands(across,10)*resolved;
                        float roll=bands(uv.y,11);
                        float sheen=pow(1-saturate(dot(n,v)),3);
                        c*=1.02-.18*wear+.11*roll+seam*(.30+.22*stitch);
                        c+=(.12*c+float3(.012,.011,.009))*sheen*(.64+grit);
                    }
                }
                else if(_CarBody>.5 && _ShowaDetail>=2)
                {
                    // Light catches the nap on the rolled cushion edge.
                    float edge=bands(abs(i.relative.x)-.692,10)*bands(i.relative.y-.47,9);
                    float sheen=pow(1-saturate(dot(n,v)),3);
                    c*=.92+edge*.22;
                    c+=float3(.023,.029,.036)*sheen*(.6+grit);
                    gloss=.025;
                    roughness=.86;
                }
            }
            else if(f==37)
            {
                float2 t=uv*float2(6.2,8.3);
                float grain=MAP(_Concrete,t).r;
                c*=.78+grain*.92;
                if(mapped)tangent=MAP(_ConcreteN,t)*2-1;
                tangent.xy*=.42;
                gloss=.23;
                roughness=.39;
            }
            else if(f==38)
            {
                // Glazed station guide. Retain a soft paper tint under the tubes.
                c=MAP(_StationPlan,i.uv)*float3(1,.996,.963);
                gloss=.09;
                roughness=.29;
            }
            else if((f>=40 && f<44) || (f>=50 && f<54))
            {
                // The signs occupy the first four cells. Finish numbers 44–49
                // are reserved for the coping and train body.
                uint cell=(uint)(f>=50?f-46:f-40);
                float2 t=(.009+.982*i.uv+float2(cell&1u,3u-(cell>>1u)))*float2(.5,.25);
                c*=MAP(_CarriagePrint,t);
                gloss=f==43?.3:.055;
                roughness=.42;
            }
            else if(f==16)
            {
                c*=MAP(_Brick,uv*.42)*1.8;
                if(mapped)tangent=MAP(_BrickN,uv*.42)*2-1;
            }
            else if(f==19)
            {
                float wear=1-smoothstep(.15,.61,abs(i.relative.x));
                c*=.77+MAP(_Floor,uv*.61)*.65;
                c*=1-.18*joints((uv+float2(.454,.6))/float2(.908,1.2),float2(.0013,.001));
                gloss=.17+.08*wear;
                roughness=.39+.16*grit-.085*wear;
                if(_CarBody>.5)
                {
                    // The worn path joins the doorways across the linoleum.
                    // Retain a satin reflection even on the low preset.
                    float crosswalk=1-smoothstep(.29,.82,nearestDoor(i.relative.z,i.uv));
                    float traffic=max(wear,crosswalk);
                    float scuff=.5;
                    if(_ShowaDetail>=2)
                    {
                        // Fine scratches follow shoes down the aisle and
                        // across the threshold, without a raised metal tread.
                        float2 rub=MAP(_ConcreteN,uv*float2(1.83,.63)).xy-.5;
                        float2 marks=MAP(_ConcreteN,uv.yx*float2(3.8,.53)+.37).xy-.5;
                        scuff=saturate(.5+1.6*rub.y+1.2*marks.x);
                        tangent.xy+=(rub*.12+marks.yx*(.028+.07*crosswalk))*(.55+.45*traffic);
                    }
                    c*=.93+.067*traffic+.063*scuff;
                    gloss=.078+traffic*(.078-.034*scuff);
                    roughness=.68-.121*traffic+.093*scuff;
                }
            }
            else if(f>=64 && f<96)
            {
                // The image is baked in full network order, two cards per row.
                int slot=f-64;
                float2 origin=float2(slot&1,15-(slot>>1));
                float2 t=(origin+.012+.976*i.uv)*float2(.5,.0625);
                float3 printColour=MAP(_CarriageMaps,t);
                c=lerp(printColour,float3(.65,.60,.47),smoothstep(7,19,dist));
                gloss=.035;
            }
            else if(f>=20 && f<28)
            {
                uint k=(uint)(f-20)&3u;
                float2 t=(.014+i.uv*.972+float2(k&1u,1u-(k>>1u)))*.5;
                c*=f<24?MAP(_Posters,t):MAP(_Street,t);
                gloss=.11;
            }
            else if(f==28) c*=.64+.31*sin(uv.y*570)*saturate(1-pixel.y*174);
            else if(f==35) c*=.68+.36*stains.r+.15*sin(uv.y*330+9*stains.g)*saturate(1-pixel.y*110);
            if(f==7)c*=.64+dot(MAP(_Cloth,uv*2.8),float3(1.4,1.9,.74));
            if(f==4)c*=_Foliage.rgb;
            // Ultra resolves small variations in polish beneath the larger
            // floor and glaze patterns. Fade them below pixel resolution.
            if(_ShowaDetail>=3 && (f==10||f==11||f==31||f==14||f==17))
            {
                float2 micro=MAP(_ConcreteN,uv.yx*1.63+.43).rg*2-1;
                tangent.xy+=micro.yx*(f==10?.069:.026)*resolved;
                roughness=saturate(roughness+micro.x*.14*resolved);
            }
            tangent.xy*=.12+.88*resolved;
            float3 perturb=u*tangent.x+w*tangent.y;
            n=normalize(n+(_Interchange+_Riverside+_CarBody>0?TransformObjectToWorldDir(perturb,false):perturb));
            float3 r=reflect(-v,n);
            // The clear coat spans the fine grain below it. Project ceiling
            // lights with the panel normal or every scratch splits the tube.
            float3 coatRay=reflect(-v,normalize(i.n));
            float3 lampRay=coachSide?coatRay:r;
            float rim=pow(1-saturate(dot(n,v)),3);
            float4 st=abs(p.z-_Station0.x)<abs(p.z-_Station1.x)?_Station0:_Station1;
            float localZ=p.z-st.x;
            float atStop=1-smoothstep(st.y-2,st.y+3,abs(localZ));
            float inside=(1-smoothstep(1.27,1.51,abs(p.x)))*step(-.05,p.y)*step(p.y,2.52)*step(abs(p.z-_Showa.x),_Showa.y);
            float3 cabin=_CarBody>.5?i.relative:p;
            if(_CarBody>.5)
                inside=(1-smoothstep(1.3,1.47,abs(cabin.x)))*step(-.05,cabin.y)*step(cabin.y,2.52);
            float under=lerp(_Showa.z,st.w,atStop);
            if(_KandaTunnel>.5)
            {
                float portal=p.z-_KandaOrigin;
                float open=smoothstep(102,108,portal)*(1-smoothstep(143,149,portal));
                under=(1-open)*step(p.y,3.79)*step(abs(p.x-1.96*sign(p.x)),5.9);
            }
            float deck=abs(p.x-st.z);
            float2 detail=abs(p.z-_Station0.x)<abs(p.z-_Station1.x)?_StationDetail.xy:_StationDetail.zw;
            // The stacked platforms at Akasaka-mitsuke have a common
            // footprint. Light the fixtures relative to their own slab.
            float stationY=p.y;
            bool stacked=detail.y==-10 && atStop>0;
            if(stacked) p.y=p.y<-1.25?p.y+4.8:(p.y>3.55?p.y-4.8:p.y);
            // A negative marker encodes the centre spacing of Tokyo's paired
            // underground islands. Shade the nearer one from the same service.
            float centreX=st.z;
            if(detail.y< -16)
            {
                float other=st.z-sign(st.z)*detail.y;
                if(abs(p.x-other)<deck)centreX=other;
                deck=abs(p.x-centreX);
                detail.y=1000;
            }
            float nearLamp=abs(deck-max(1.1,abs(st.z)-3.39));
            float station=atStop*(.14+.81*bands(nearLamp, .48)+.23*bands(deck,.65));
            float tube=.90+.1*cos(localZ*2.327);
            float l=station*tube*saturate((p.y+1.38)*.86);
            l*=.94+.11*n.y-.086*cos(localZ*1.16)*bands(deck,1.4);
            float car=.63+.078*cos(i.relative.z*1.62);
            float3 coachLight=float3(1.1,1.01,.84);
            if(_CarBody>.5 && _ShowaDetail>=2)
            {
                // Two runs of eight tubes per carriage. A finite line subtends
                // a smaller angle near the end walls. Model the dark sockets
                // close to the fittings without printing stripes on the floor.
                float pitch=max(.1,(_Showa.w-.27)/8);
                float gap=abs(frac(cabin.z/pitch+.5)-.5)*pitch;
                float h=2.291-cabin.y;
                float height=max(.035,h);
                float2 distances=float2(cabin.x-.766,cabin.x+.766);
                float2 diffusion=rsqrt(.109+h*h+distances*distances);
                float2 facing=saturate((h*axis.y-distances*axis.x)*diffusion);
                float endLight=saturate((pitch*4-abs(cabin.z))/(.34+height));
                float2 proximity=diffusion*diffusion;
                float2 socket=1-.56*saturate(.14*proximity)*bands(gap,9);
                float direct=dot(diffusion*socket,.097+.306*facing);
                car=.349+direct*(.65+.35*endLight);
                // The curved lining above the rack receives reflected light
                // from both the tubes and their cream housings.
                float roof=saturate(-axis.y)*smoothstep(2.08,2.36,cabin.y);
                car+=roof*(.18+.55*bands(abs(cabin.x)-.766,5.2)*(.63+.37*smoothstep(.02,.16,gap)));
                float wall=smoothstep(1.08,1.34,abs(cabin.x));
                float rack=wall*bands(cabin.y-1.835,5.7);
                car*=1-.39*rack;
                float cool=saturate(.32+.37*cabin.y-.27*wall+.08*cos(cabin.z*.77));
                coachLight=lerp(float3(1.117,.982,.813),float3(.99,1.054,1.026),cool);
            }
            car*=.86+.20*n.y+.19*saturate(p.y*.65);
            car+=.16*bands(abs(p.x)-.76,1.75)*smoothstep(.12,1.95,p.y);
            car*=1-.31*bands(abs(i.relative.z)-_Showa.w*.5,2.8);
            float ambientOcclusion=1;
            #if defined(_SCREEN_SPACE_OCCLUSION)
                ambientOcclusion=GetScreenSpaceAmbientOcclusion(GetNormalizedScreenSpaceUV(i.clip)).indirectAmbientOcclusion;
            #endif
            if(_CarBody>.5 && (f==18 || f==17 || f==13))
            {
                // Most of the light on the pale laminate and window frames
                // arrives directly from the tubes. Occlude the fill alone.
                float indirect=_ShowaDetail>=2?.64:f==18?.24:f==17?.38:.62;
                ambientOcclusion=lerp(ambientOcclusion,1,inside*(1-indirect));
            }
            float3 colourTemp=lerp(float3(.935,1.06,1.025),coachLight,inside);
            float tunnel=.015+.025*bands(fmod(abs(i.relative.z),12)-6,1.4);
            float3 fill=colourTemp*lerp(tunnel+l,car,inside);
            Light sun=GetMainLight(TransformWorldToShadowCoord(i.p));
            float key=saturate(dot(sun.direction,n))*sun.shadowAttenuation;
            float3 outside=(.34+.12*n.y)*lerp(float3(.11,.17,.29),float3(.91,1.07,1.26),_Day)+key*sun.color;
            float3 response=fill*lerp(.74,1,under)+(1-under)*outside*(1-inside*.75);
            float ao=ambientOcclusion*(.68+.32*saturate(cabin.y*2.4+.35+max(n.y,0)));
            // Contact shadows under the plinths, sales counter, platform edge
            // and seats are present even when screen space occlusion is off.
            if((f==10 || f==39) && p.y<.03)
            {
                float2 post=float2(abs(deck-detail.x),abs(frac(localZ/5.4+.5)-.5)*5.4);
                if(stacked)
                {
                    float axis=p.x-centreX;
                    post.x=min(abs(axis+1.02),abs(axis-.26));
                    if(post.y<1.5 && abs(localZ)>14 && abs(localZ)<29)post.x=10;
                }
                float foot=length(max(post-.37,0));
                float stall=length(max(float2(deck,abs(localZ-detail.y))-float2(.76,1.76),0));
                ao*=1-.67*bands(min(foot,stall),2.7);
                ao*=1-.48*bands(abs(p.x)-1.6,1.07);
            }
            if(f==19)
            {
                if(_CarBody>.5)
                {
                    // Actual bench plinth, divider post and sill positions.
                    float door=nearestDoor(cabin.z,i.uv);
                    float x=abs(cabin.x);
                    float baseDist=length(max(float2(.70-x,.74-door),0));
                    float postDist=length(float2(x-.651,door-.803));
                    ao*=1-.81*bands(baseDist,5.8);
                    ao*=1-.70*bands(max(0,postDist-.037),16);
                    ao*=1-.36*bands(x-1.23,12);
                }
                else ao*=1-.56*bands(abs(cabin.x)-.77,3.55);
            }
            if(f==15)ao*=1-.42*bands(cabin.y-.48,10)*bands(abs(cabin.x)-1.17,5.5);
            if(f==11||f==31||f==29)ao*=.66+.34*saturate(min(abs(p.y)*1.65,abs(p.y-3.46)*2.3));
            if(_ShowaDetail>=2 && (f==11||f==31||f==30||f==29))
            {
                // Split direct fluorescent light and warm bounce off the floor.
                // The old isotropic fill lit the back of a pier as strongly as
                // the face immediately under a tube.
                float3 toStrip=normalize(float3(sign(p.x-centreX)*max(1.1,abs(st.z)-3.39)-(p.x-centreX),max(.23,3.13-p.y),.035));
                float diffuse=saturate(dot(n,toStrip));
                float foot=bands(p.y,2.25)*(1-abs(n.y));
                float3 bounce=float3(.079,.049,.022)*bands(p.y, .91);
                response=lerp(response,response*(.79+.48*diffuse-.24*foot)+bounce,under*atStop*(1-inside));
            }
            if(f==18)ao*=.8+.2*saturate(abs(abs(cabin.x)-1.21)*3);
            float3 colour=c*response*ao;
            float3 env=lerp(_Haze.rgb,_Zenith.rgb,saturate(r.y*1.8));
            float bright=(gloss+.09*rim)*(1.12-.54*roughness);
            if(f==39)bright*=.29+.71*film;
            float top=lerp(3.13,2.31,inside);
            float3 hit=p+lampRay*max(0,top-p.y)/max(.04,lampRay.y);
            float strip=lerp(abs(abs(hit.x-centreX)-max(1.1,abs(st.z)-3.39)),abs(abs(hit.x)-.74),inside);
            float fluorescent=softBand(strip,coachSide?.23:.055+.146*roughness)*(1-.49*smoothstep(.42,.5,abs(frac((hit.z-st.x)/2.7)-.5)));
            float specular=saturate(lampRay.y*6)*(fluorescent*(coachSide?.24:1.38)+.09)*max(atStop,inside);
            if(_CarBody>.5 && inside>0)
            {
                // Reflected lights must stay attached to the coach even as the
                // platform coordinate system changes or the track curves.
                float3 ray=TransformWorldToObjectDir(r,false);
                float3 lamp=cabin+ray*max(0,2.291-cabin.y)/max(.04,ray.y);
                float pitch=max(.1,(_Showa.w-.27)/8);
                float gap=abs(frac(lamp.z/pitch+.5)-.5)*pitch;
                float span=1-.58*(1-smoothstep(.031,.139,gap))*(1-saturate(fwidth(lamp.z)*2));
                float tubeLight=softBand(abs(lamp.x)-.766,.041+.122*roughness);
                float bounce=saturate(ray.y*6)*(tubeLight*span*1.6+.085);
                if(f==19)
                {
                    // Spread the tube's energy into a broad shoulder on
                    // the sheet floor. Fade the reflection at the car end.
                    float along=saturate((pitch*4+.5-abs(lamp.z))*.85);
                    float halo=softBand(abs(lamp.x)-.766,.31);
                    bounce=lerp(.04,bounce*.47+.53*halo*saturate(ray.y*6),along);
                }
                specular=lerp(specular,bounce,inside);
            }
            if(f==39)specular*=.12+.35*film;
            specular+=pow(saturate(dot(r,sun.direction)),lerp(148,22,roughness))*(1-under)*sun.shadowAttenuation*1.6;
            colour+=bright*(colourTemp*specular+env*(.12+rim*.31)*(1-under))*ao;
            if(_Riverside>.5)
            {
                // Kanda site coordinates stay fixed when the observer changes
                // trains. Roof shade, lamp pools and the tide mark follow them.
                float3 q=i.relative;
                float bay=abs(abs(q.x)-8.26);
                float canopy=(1-smoothstep(62,65,abs(q.z)))*(1-smoothstep(3.55,5.05,bay))*step(q.y,3.5);
                float row=bands(bay-2.87,.94)*(.85+.15*cos(q.z*2.0944+3.142));
                float3 tubes=float3(.68,.79,.71)*canopy*(.14+.53*row)*(.67+.33*n.y);
                float3 sunlight=outside*lerp(1,.41,canopy);
                float3 skyBounce=lerp(float3(.023,.031,.047),float3(.061,.058,.047),_Day);
                float contact=1;
                if(q.y<.25 && abs(q.z)<64 && bay<4.79)
                {
                    float2 delta=float2(bay,abs(frac(q.z/6+.5)-.5)*6);
                    contact=1-.76*bands(length(max(delta-.29,0)),2.49);
                    contact*=1-.41*bands(bay-4.76,1.84);
                    if(f==12 && _ShowaDetail>0)
                    {
                        float stain=MAP(_Concrete,q.xz*.077).r;
                        float seam=joints(q.xz*float2(.83,.5),float2(.003,.002));
                        c*=(.75+.66*stain)*(1-.39*seam);
                    }
                }
                float3 albedo=c;
                if(f==12 && q.x<-17.7 && q.y<7.5 && abs(n.y)<.47)
                {
                    float2 masonry=q.zy*float2(.81,1.57);
                    masonry.x+=.5*fmod(floor(masonry.y),2);
                    float chip=hash(floor(masonry));
                    float mortar=joints(masonry,float2(.013,.021));
                    albedo*=lerp(.62+chip*.49,.37,mortar);
                    if(_ShowaDetail>=1 && q.x < -53 && q.x > -55.2)
                    {
                        // Dirt follows the joints and capillary marks stay
                        // anchored to the quay across the JB / JC frame swap.
                        float2 wash=MAP(_Concrete,q.zy*float2(.079,.013)).rg;
                        float streak=smoothstep(.39,.63,wash.r*.74+grit*.26);
                        float pipe=abs(frac(q.z/32.4+.5)-.5)*32.4;
                        float runoff=bands(pipe,1.23)*(1-smoothstep(-5.0,-3.1,q.y));
                        float lime=smoothstep(.32,.61,wash.g)*(1-smoothstep(3.8,7.5,q.y));
                        float growth=saturate(streak*.49+lime*.31+runoff*.74);
                        albedo*=lerp(float3(1.17,1.13,1.04),float3(.32,.48,.34),growth);
                        albedo*=1-.6*bands(q.y-7.06,2.8)-.3*bands(pipe,3.8);
                        if(_ShowaDetail>=2)
                        {
                            float2 flow=MAP(_Concrete,q.zy*float2(.31,.059)).rg;
                            albedo*=.74+flow.r*.48;
                            albedo*=1-.51*bands(q.y-6.04,2.2)*flow.g;
                        }
                    }
                    float wetEdge=1-smoothstep(-10.2,-8.4,q.y+grit*.72);
                    albedo*=lerp(float3(1,1,1),float3(.18,.29,.19),wetEdge);
                }
                float3 illum=(sunlight+skyBounce+tubes)*contact*ambientOcclusion;
                colour=albedo*illum+bright*(env*(.086+.27*rim)+specular*.44)*contact;
            }
            // Every wing rotates when the passenger changes train axes. Keep the
            // ceramic UVs, lamp pools and ambient fill fixed to each local room.
            if(_Interchange>0)
            {
                float3 q=i.relative;
                float3 d=TransformWorldToObjectDir(r,false);
                // Each platform has its own long axis, width and twin rows of
                // lamps. Use the real deck, independent of mask resolution.
                float platform=step(.03,_PlatformSection.x);
                float promenade=step(.025,_ContactRect.w);
                float halfDeck=_PlatformSection.x;
                float sidePlatform=abs(_PlatformSection.w);
                float lampX=halfDeck-lerp(1.31,.94,sidePlatform);
                float low=promenade*(1-smoothstep(5.6,7.52,abs(q.x-254)));
                float height=q.y+.96*low;
                float topY=lerp(3.01-1.28*low,lerp(_PlatformSection.y-.239,3.671,sidePlatform),platform);
                float crossLamp=lerp(abs(abs(q.z)-2.12),abs(abs(q.x)-lampX),platform);
                float alongLamp=lerp(q.x,q.z,platform);
                float pools=lerp(.62+.13*cos(q.z*1.51+q.x*.31)+.15*cos(q.x*1.4-q.z*.22),
                    bands(crossLamp,.66)*(.94+.06*cos(alongLamp*2.327)),max(platform,promenade));
                float age=.5+.29*sin(q.z*.197+q.x*.256)+.21*cos(q.z*.52-q.x*.092);
                float variation=1;
                if(_ShowaDetail>=2)
                    variation=.945+.19*MAP(_Concrete,uv.yx*.064+float2(.21,.64)).g;
                float intensity=(.402+.46*pools)*variation;
                float vLight=lerp(.52,1.16,smoothstep(-1.1,1.25,height));
                float3 white=lerp(float3(.897,1.028,1.053),float3(1.09,1.009,.89),age);
                float occlusion=ambientOcclusion*(.62+.38*saturate(height*1.85+max(n.y,0)));
                float ceilingY=lerp(3.12-1.28*low,_PlatformSection.y,platform);
                occlusion*=1-.25*bands(q.y-ceilingY,4.9)*(1-abs(n.y));
                if(_ContactRect.z>0 && (f==10 || f==11 || f==12 || f==13 || f==31 || f==29))
                {
                    float2 contactUV=(q.xz-_ContactRect.xy)*_ContactRect.zw;
                    float shade=SAMPLE_TEXTURE2D(_ContactMap,sampler_ContactMap,contactUV).r;
                    float grounded=1-smoothstep(.02,.86,abs(height));
                    float corners=1-smoothstep(.08,.47,abs(q.y-ceilingY));
                    occlusion*=1-(1-shade)*(.79*grounded+.43*corners);
                }
                float3 localNormal=normalize(i.localN);
                float3 towardLamp=normalize(float3(sign(q.x)*lampX-q.x,max(.4,topY-q.y),.12));
                float direct=lerp(saturate(.52+.48*n.y),saturate(dot(localNormal,towardLamp)),platform);
                float3 light=white*intensity*(.81+.41*direct)*vLight;
                light+=float3(.084,.069,.054)*(1-saturate(n.y))*saturate(height+.18);
                if(_ShowaDetail>=2)
                {
                    float wall=1-abs(n.y);
                    float collar=bands(height,2.7)+bands(q.y-ceilingY,2.9);
                    occlusion*=1-.29*wall*collar;
                    light*=.87+.29*saturate(pools);
                    light+=float3(.079,.048,.026)*bands(height,1.02)*wall;
                }
                float3 intercept=q+d*max(0,topY-q.y)/max(.05,d.y);
                float delta=lerp(abs(abs(intercept.z)-2.12),abs(abs(intercept.x)-lampX),platform);
                float stripe=softBand(delta,.07+.25*roughness);
                float2 grid=abs(frac(intercept.xz*.25+.5)-.5)*4;
                stripe=lerp(.57*softBand(min(grid.x,grid.y),.12),stripe,max(platform,promenade));
                float polish=(.054+stripe*.84)*saturate(d.y*4)+.087*rim;
                if(f==10)polish*=lerp(.68,.27,_ReflectOn);
                // Local light maps are generated from the tube pairs as the station
                // is built. Avoid analytic strips running through empty ceiling bays.
                if(_TubeRect.z>0 && _ShowaDetail>=1)
                {
                    float2 coord=(q.xz-_TubeRect.xy)*_TubeRect.zw;
                    float4 field=SAMPLE_TEXTURE2D(_TubeMap,sampler_ContactMap,coord);
                    float energy=min(field.r, .69);
                    float2 tilt=clamp((field.gb*2-field.rr)/max(.045,field.r),-.85,.85);
                    float3 source=normalize(float3(tilt.x,.79,tilt.y));
                    float diffuse=saturate(dot(source,localNormal));
                    float side=1-abs(localNormal.y);
                    float down=saturate(-localNormal.y);
                    float wall=1+side*saturate(height*.74)*.52;
                    float high=1-smoothstep(.04,.45,abs(q.y-ceilingY));
                    float wash=high*(.029+.96*field.a);
                    float fill=.16+.142*down+side*.129;
                    float incident=energy*(.52+1.21*diffuse)*wall;
                    float3 warm=float3(1.13,.91,.66)*(.058+.057*side);
                    float3 tubeWhite=lerp(white,float3(.902,1.038,.99),.49);
                    light=(tubeWhite*(incident+fill+wash)+warm)*variation;
                    if(_ShowaDetail>=2)
                    {
                        // Bright reflector, darker soffit between fittings and
                        // a low warm return from the floor. Use the room map,
                        // including the lowered lamps in the B2 underpass.
                        float apron=smoothstep(.028,.74,field.a);
                        float upper=smoothstep(.54,2.28,height);
                        float reflected=side*(1-upper)*exp2(-.75*height*height);
                        float recess=down*high*(1-apron);
                        light*=.846+.31*saturate(energy*2.36)+.087*apron-.134*recess;
                        light+=tubeWhite*apron*down*.32;
                        light+=float3(.058,.04,.022)*reflected;
                        // An island's open track well absorbs most of the
                        // spill below the platform lip, especially under cars.
                        float track=platform*smoothstep(halfDeck-.04,halfDeck+.38,abs(q.x));
                        light*=1-.55*track*(1-smoothstep(-.5,.34,height));
                        if(bond)
                        {
                            // The wall across the Tōzai tracks sees a strip of
                            // light beyond the deck edge. Its base faces the
                            // dark well. Avoid a uniform wash at that distance.
                            light+=tubeWhite*(.041+.107*upper);
                        }
                        if(f==29 && localNormal.y<-.7)
                        {
                            // Pressed metal panels. Filter fine perforations and panel
                            // edges separately so the grid falls away with distance.
                            float2 grid=q.xz*float2(4,.55);
                            float2 inset=abs(frac(grid+.5)-.5);
                            float seam=joints(grid,float2(.008,.0016));
                            float panel=hash(floor(grid));
                            float2 holes=q.xz*float2(64,66);
                            // A 15 mm perforation grid aliases much earlier
                            // than the panel joints, especially down the hall.
                            float2 spacing=fwidth(holes);
                            float visible=1-smoothstep(.17,.68,max(spacing.x,spacing.y));
                            float dotted=1-smoothstep(.09,.21,length(frac(holes)-.5));
                            float edge=1-saturate(min(inset.x*11,inset.y*34));
                            float perforation=lerp(.072,dotted,visible);
                            float soiling=(1-grit)*(.162+edge*.16);
                            c*=(.965+.15*panel-.53*perforation-soiling)*(1-.42*seam);
                            light+=tubeWhite*.081*field.a;
                        }
                        if(platform>.5 && (f==29 || f==30) && localNormal.y<-.7)
                        {
                            // Give the twin conduits, vent box and channel
                            // shadows anchored to their real mounting points.
                            float along=abs(frac((q.z+_PlatformSection.z)/2.7)-.5)*2.7;
                            float across=abs(q.x)-halfDeck;
                            float2 delta=max(0,float2(abs(across-.343)-.218,along-.302));
                            float ducts=.52*bands(length(delta),13);
                            float clamps=.19*bands(across+.192,5)*bands(along,15);
                            float pipes=.25*bands(across+.25,14)+.24*bands(across+.134,14);
                            float channel=.21*bands(max(0,crossLamp-.158),14);
                            float top=1-smoothstep(.01,.27,abs(q.y-ceilingY));
                            float trackSide=step(0,q.x*_PlatformSection.w);
                            occlusion*=1-min(.68,(ducts+clamps+pipes)*trackSide+channel)*top;
                        }
                        if(f==10 && localNormal.y>.85)
                        {
                            // Dirt gathers against plinths and between paving slabs.
                            // The traffic lanes are burnished, with a broken sheen.
                            float dry=MAP(_Concrete,uv*.19+float2(.17,.61)).r;
                            float deposit=clamp(.56+dry,.69,1.18);
                            polishMask*=saturate(1.28-.94*dry)*saturate(occlusion*1.22);
                            c*=deposit*lerp(float3(.75,.6,.53),float3(1,1,1),occlusion);
                            roughness=clamp(roughness+.24*dry,.24,.79);
                        }
                        if(f==31)
                        {
                            float footing=bands(height-.23,2.4);
                            float rainmark=MAP(_Concrete,uv*float2(.66,.133)+.83).g;
                            c*=1-footing*saturate(.68-.91*rainmark)*(.75+.43*(1-glaze));
                            c*=.88+.27*rainmark;
                            // Lose some of the warm bounce where the mortar is
                            // exposed. The ceramic faces catch the cooler tubes.
                            light*=.92+.067*glaze;
                        }
                    }
                    // Retain readable steps even below the recessed landing.
                    if(_ContactRect.z==0)light=light*.75+float3(.23,.226,.202);
                    if(height<-.08)light*=lerp(.18,1,saturate(height+1.08));
                    if(_ShowaDetail>=2)
                    {
                        float2 uvHit=(intercept.xz-_TubeRect.xy)*_TubeRect.zw;
                        float4 projected=SAMPLE_TEXTURE2D_LOD(_TubeMap,sampler_ContactMap,saturate(uvHit),roughness*1.55);
                        float2 fade=saturate(min(uvHit,1-uvHit)/_TubeRect.zw);
                        float glow=projected.a*fade.x*fade.y*saturate(d.y*5);
                        // The reflected tube stretches at grazing angles on honed stone.
                        float sheen=lerp(.11,.78,rim);
                        polish=.025+.029*energy+.103*rim+glow*lerp(1.95,.58,roughness);
                        if(f==10)polish=(.024+glow*sheen)*polishMask;
                        if(f==31)
                        {
                            // The ceiling light map is in the room's frame, so
                            // reflections stay attached as the interchange turns.
                            // At eye height the ray runs nearly parallel to the
                            // ceiling. Widen the lobe, then retire it smoothly.
                            float grazing=1-smoothstep(.035,.34,d.y);
                            float4 blur=SAMPLE_TEXTURE2D_LOD(_TubeMap,sampler_ContactMap,
                                saturate(uvHit),1.1+grazing*1.9+roughness);
                            float image=lerp(projected.a,blur.a,.24+.69*grazing);
                            float spec=image*fade.x*fade.y*smoothstep(.036,.18,d.y);
                            polish=.023+.11*rim+glaze*(.06*energy+spec*(1.9+3.6*rim));
                            if(bond)
                            {
                                // Distance from the reflected ray to the long
                                // axis of the nearer fluorescent fitting. Keep
                                // the thin core and a rough, broader shoulder.
                                float across=max(.001,-sign(q.x)*d.x);
                                float miss=((topY-q.y)*across-(abs(q.x)-lampX)*d.y)
                                    /max(.125,length(d.xy));
                                float streak=softBand(miss,.056+.12*roughness)+.21*softBand(miss,.36);
                                float reach=saturate((_PlatformSection.z-abs(intercept.z))*.67);
                                polish+=streak*reach*saturate(d.y*12)*glaze*(.64+.93*rim);
                            }
                        }
                        if(f==31 || f==14)polish+=.18*pow(saturate(dot(localNormal,source)),12);
                    }
                }
                // The B1 cashier's shelf sits under a separate pair of tubes.
                // Limit their spill to the recess. Shade the cast base, placard
                // and tray where they touch the timber, even without SSAO.
                float3 desk=q-float3(212,1.053,197.7);
                if(_ShowaDetail>=2 && _ContactRect.x< -33 && abs(desk.x)<3.5 &&
                   desk.z>-.39 && desk.z<1.65 && abs(desk.y)<1.14)
                {
                    float2 edge=abs(desk.xz-float2(0,.69))-float2(.45,.55);
                    float spill=saturate(1-length(max(0,edge))*2.7);
                    float3 lamp=normalize(float3(-desk.x*.55,max(.015,.95-desk.y),.87-desk.z));
                    light+=float3(.87,.94,.79)*spill*(.084+.49*saturate(dot(localNormal,lamp)));
                    float2 table=desk.xz;
                    table.x-=1.306*round(table.x/1.306);
                    float rimDistance=length(max(0,abs(table+float2(0,.236))-float2(.192,.126)));
                    float press=length(max(0,abs(desk.xz-float2(.391,.026))-float2(.116,.129)));
                    float price=length(max(0,abs(desk.xz+float2(.404,.218))-float2(.172,.093)));
                    float core=min(min(press,price),rimDistance);
                    float below=smoothstep(.015,.14,-desk.y)*(1-smoothstep(.18,.48,-desk.y));
                    float base=saturate(1-abs(desk.y)*90)*saturate(localNormal.y);
                    occlusion*=1-base*(.39*exp2(-69*core)+.28*exp2(-16*core));
                    occlusion*=1-.39*below*(1-smoothstep(.05,.26,abs(desk.z)));
                }
                colour=(c*light+white*polish*bright)*occlusion;
            }
            // Daylight well at Shinjuku. The public passage is shaded by the
            // overhead slab while the helical ramp receives the open sky.
            if(_Interchange>1.5)
            {
                float radial=length(i.relative.xz);
                float opening=1-smoothstep(23,29,radial);
                float skyMask=max(opening,smoothstep(3.4,4.5,i.relative.y));
                float shade=.46+.54*saturate(i.relative.y*1.2+.7);
                float sunward=saturate(dot(normalize(i.localN),normalize(float3(.56,.86,.32))));
                float3 daylight=lerp(float3(.07,.1,.16),float3(1.08,1.19,1.37),_Day);
                float3 skylight=c*(daylight*(.45+.32*n.y)+float3(1.03,.86,.64)*sunward*_Day*.98);
                float3 bounce=colour*.78+c*daylight*.32*bands(radial-24,.38);
                colour=lerp(bounce,skylight,skyMask)*shade;
                colour+=bright*daylight*(.041+rim*.32)*saturate(r.y+.33);
                if(f==2)colour=lerp(colour+float3(.21,.14,.06)*(1-_Day),daylight*.42,rim);
                if(i.relative.y<.07 && n.y>.7)
                {
                    float ramp=smoothstep(12,15,radial)*(1-smoothstep(20,23.7,radial));
                    float2 taxiDist=float2(abs(i.relative.x-24.61),8);
                    for(int taxi=0;taxi<3;taxi++)
                        taxiDist.y=min(taxiDist.y,abs(i.relative.z+11-taxi*6.32));
                    float penumbra=length(max(taxiDist-float2(.74,1.98),0));
                    colour+=float3(.22,.27,.33)*opening*_Day*(1-ramp)*.31;
                    colour*=1-.53*ramp;
                    colour*=1-.91*bands(penumbra,3);
                }
                if(f==12 || f==30)
                    colour*=1+_Day*.35*opening;
                if(f==2 && radial<27)
                    colour=colour*.32+daylight*float3(.068,.081,.093)*smoothstep(-.02,.19,r.y);
            }
            if((f==10 || (f==39 && film>.01)) && n.y>.65 && _ReflectOn>0 && abs(stationY-_ReflectY)<.04)
            {
                float2 rc=GetNormalizedScreenSpaceUV(i.clip);
                rc=saturate(rc+tangent.xy*.009+(grit-.36)*.0021);
                rc.y=1-rc.y;
                float lod=.56+roughness*2.86;
                if(_TubeRect.z>0)lod+=.35;
                // Keep the ceiling glow but diffuse lettering and hard edges.
                if(f==10 && _Interchange>.5)lod+=.48;
                if(f==39)lod+=.85;
                float3 refl=SAMPLE_TEXTURE2D_LOD(_Reflected,sampler_Reflected,rc,lod).rgb;
                if(_ShowaDetail>=2)
                {
                    float2 blur=float2(0,.002+.007*roughness);
                    refl=.5*refl+.25*(SAMPLE_TEXTURE2D_LOD(_Reflected,sampler_Reflected,saturate(rc+blur),lod).rgb
                        +SAMPLE_TEXTURE2D_LOD(_Reflected,sampler_Reflected,saturate(rc-blur),lod).rgb);
                    if(_ShowaDetail>=3)
                    {
                        float2 diagonal=float2(blur.y*.39,blur.y*.65);
                        float2 opposite=float2(-diagonal.x,diagonal.y);
                        refl=.6*refl+.1*(SAMPLE_TEXTURE2D_LOD(_Reflected,sampler_Reflected,saturate(rc+diagonal),lod).rgb
                            +SAMPLE_TEXTURE2D_LOD(_Reflected,sampler_Reflected,saturate(rc-diagonal),lod).rgb
                            +SAMPLE_TEXTURE2D_LOD(_Reflected,sampler_Reflected,saturate(rc+opposite),lod).rgb
                            +SAMPLE_TEXTURE2D_LOD(_Reflected,sampler_Reflected,saturate(rc-opposite),lod).rgb);
                    }
                }
                float fresnel=(.112+rim*.41);
                if(_TubeRect.z>0 && _ShowaDetail>=2)fresnel=.084+rim*.29;
                if(f==10 && _Interchange>.5 && _ShowaDetail<2)fresnel*=.66;
                if(f==39)fresnel=.065+.39*rim;
                colour=lerp(colour,refl,fresnel*polishMask*saturate(1.2-roughness*.67)*saturate(gloss*3.5));
            }
            // Carbon rubber is diffuse apart from a soft grazing lobe.
            if(f==48)colour+=float3(.031,.037,.041)*(.06+rim*.85+.19*saturate(n.y))*ambientOcclusion;
            if(f==2)colour+=.08*env*(1-under)+(.018+.11*rim)*tube;
            if(f==33)
            {
                float3 direction=normalize(r+float3(grit*.007,0,0));
                float3 over=p+direction*max(0,3.17-p.y)/max(.012,direction.y);
                float rail=softBand(abs(over.x-st.z)-(abs(st.z)-3.39),.17);
                float falloff=1-smoothstep(.41,.5,abs(frac(over.z/2.7)-.5));
                float glassLight=rail*falloff*step(.02,direction.y);
                float skyline=smoothstep(.06,.18,direction.y);
                colour=.004+float3(.03,.061,.075)*(.14+.74*skyline+rim);
                colour+=float3(.92,.947,.87)*glassLight*.42+env*(.08+.23*skyline)*(1-under);
                colour+=.043*bands(p.y-1.25,24)*(.39+grit);
                if(_Interchange<.5 && abs(n.z)>.85 && p.y<2.15)
                {
                    // End windows reflect the platform behind the observer.
                    // Fade the distant wall smoothly when looking along the rails.
                    float side=max(.06,abs(direction.x));
                    float travel=(abs(st.z)+1.8-sign(direction.x)*p.x)/side;
                    float3 wall=p+direction*min(34,travel);
                    float wallLight=smoothstep(.0,.87,wall.y)*(1-smoothstep(2.46,3.5,wall.y));
                    float posts=abs(frac((wall.z-st.x)/5.4+.5)-.5)*5.4;
                    wallLight*=1-.65*softBand(posts,.28);
                    wallLight*=atStop*(1-smoothstep(18,34,travel));
                    float fresnel=.038+.28*rim;
                    colour+=float3(.29,.36,.38)*(.043+.056*skyline)*(.83+grit);
                    colour+=float3(.76,.70,.59)*wallLight*(fresnel+.046);
                    colour+=colourTemp*softBand(abs(hit.x)-.766,.091)*saturate(r.y*5)*inside*.24;
                }
            }
            if(windshield && abs(i.localN.z)>.95)
            {
                float3 eye=TransformWorldToObjectDir(v);
                float facing=sign(i.localN.z);
                float2 pane=float2(i.relative.x*facing,i.relative.y);
                eye.x*=facing;
                float daylight=(1-under)*_Day;
                float3 cab=cabInterior(pane,eye,daylight,atStop);
                float reflection=.26+.73*rim;
                float horizon=smoothstep(-.11,.11,coatRay.y);
                colour=colour*reflection+cab*(1-.72*rim);
                colour+=float3(.039,.063,.082)*horizon*daylight;
            }
            if(f==13||f==17||f==14||f==18)
            {
                // Broad reflected walls, window surrounds and overhead strips.
                // Preserve the base pigment on enamel, give bare metal contrast.
                float metalWeight=f==17?.86:f==13?.57:.16;
                float skyward=smoothstep(-.15,.49,r.y);
                float band=softBand(lampRay.y-.21,coachSide?.14:.038+roughness*.13);
                if(coachSide)band*=.37;
                float3 probe=lerp(float3(.052,.041,.032),float3(.19,.213,.223),skyward);
                probe+=float3(.36,.354,.315)*band;
                float source=_Interchange>0?1:saturate(atStop+inside+(1-under)*_Day);
                float pigment=1-metalWeight*.34;
                if(paintFace && _ShowaDetail>=2)
                {
                    // Project the platform tubes and warm tile onto the pressed
                    // skin. As the view turns toward the vanishing point the
                    // reflections follow the viewer down the length of the car.
                    float3 ray=TransformWorldToObjectDir(coatRay,false);
                    float reach=max(.18,abs(ray.x));
                    float strip=softBand((3.27-uv.y)*reach-1.61*ray.y,.22);
                    float pavement=smoothstep(.03,.58,-ray.y);
                    float brushed=shellFinish==46?1:0;
                    float3 bent=TransformWorldToObjectDir(r,false);
                    // A moving band of warm floor light breaks over each
                    // stamped flute. Keep the narrow tubes on the smooth
                    // normal so the grain never shatters their silhouette.
                    float roll=smoothstep(-.72,-.19,bent.y);
                    float edgeLight=softBand(bent.y+.51,.09);
                    float3 deckLight=lerp(float3(.069,.059,.051),float3(.37,.295,.202),roll)
                        +float3(.26,.25,.21)*edgeLight;
                    probe+=atStop*(float3(.57,.56,.51)*strip+
                        lerp(float3(.21,.164,.117),deckLight,brushed)*pavement);
                    if(_PlatformAmount>0 && abs(dot(float4(i.p,1),_PlatformPane))<.09 &&
                        dot(i.n,_PlatformPane.xyz)>.98)
                    {
                        // Reuse the glass image at a coarser mip for brushed
                        // aluminium and lacquer. Back off in the dirtier skirt.
                        float2 rc=GetNormalizedScreenSpaceUV(i.clip);
                        rc.x=1-rc.x;
                        float sheen=lerp(.43,.73,brushed);
                        float blur=lerp(2.84,3.32,brushed)+1.65*roughness;
                        float2 spread=TransformWorldToViewDir(float3(0,1,0)).xy;
                        rc+=spread*brushed*(bent.y-ray.y)*.15;
                        float3 scene=SAMPLE_TEXTURE2D_LOD(_SaloonImage,sampler_SaloonImage,rc,blur).rgb;
                        if(brushed>0)
                        {
                            // Grain runs along the car. Spread the specular
                            // image across the grain in the vertical direction.
                            float2 stepUV=spread*(.019+.054*roughness);
                            float3 lobes=SAMPLE_TEXTURE2D_LOD(_SaloonImage,sampler_SaloonImage,rc+stepUV,blur).rgb+
                                SAMPLE_TEXTURE2D_LOD(_SaloonImage,sampler_SaloonImage,rc-stepUV,blur).rgb;
                            scene=scene*.48+lobes*.26;
                        }
                        probe=lerp(probe,probe*.41+min(scene,1.12)*1.51,_PlatformAmount*sheen);
                    }
                    if(shellFinish==46)pigment=.53;
                }
                if(_CarBody>.5 && f==17 && inside>0)
                {
                    // Project the silver fittings onto the car's own walls.
                    // The dark droplight, bright sash rail and warm floor
                    // bend across a round pole as the passenger walks past.
                    float3 ray=TransformWorldToObjectDir(r,false);
                    float reach=(1.32-cabin.x*sign(ray.x))/max(.12,abs(ray.x));
                    float h=cabin.y+ray.y*max(0,reach);
                    float pane=smoothstep(.91,1.12,h)*(1-smoothstep(1.74,1.98,h));
                    float sash=softBand(h-1.48,.052)+softBand(h-.92,.062);
                    float3 wall=lerp(float3(.22,.164,.123),float3(.68,.65,.57),smoothstep(.10,.81,h));
                    wall=lerp(wall,float3(.085,.119,.152),pane);
                    wall+=float3(.83,.86,.89)*sash;
                    float across=abs(ray.x)/max(.2,length(ray.xz));
                    float edge=softBand(across-.89,.045);
                    float3 nickel=wall*smoothstep(.06,.72,across)+float3(.82,.88,.93)*edge;
                    probe=lerp(probe,nickel,inside);
                    pigment=lerp(pigment,.34,inside);
                }
                colour=colour*pigment+probe*bright*source*(.49+.69*rim)*ambientOcclusion;
            }
            if(f>=64 && f<96)colour=c*float3(.95,.925,.84)*(.84+.16*ao);
            if(roadSurface && roadLights()>.001 && i.localN.y>.8)
            {
                float pool=roadIllumination(p)*roadLights();
                colour+=float3(1,.79,.49)*pool*(.062+.56*c)*(1+.23*_Wet);
            }
            if(f==58||f==59)
            {
                // Sealed beams and red lenses, with no per-car point lights.
                float on=roadLights();
                float facing=saturate(dot(normalize(i.n),v));
                float3 beam=f==58?float3(2.8,2.24,1.39):float3(1.32,.043,.012);
                colour+=beam*on*(.26+.74*facing*facing);
            }
            if(f==1||f==34)colour=c*(f==1?4.4:1.18);
            if(f==1 && _TubeRect.z>0 && _ShowaDetail>=1)colour*=1.59;
            if(f==5)
            {
                float2 pool=i.relative.xz*float2(.71,.21);
                float2 a=MAP(_ConcreteN,pool*.71+_Time.y*.034).xy-.5;
                float2 b=MAP(_ConcreteN,pool.yx*1.33-_Time.y*.035).xy-.5;
                float wave=1.53*a.x+.94*b.y+.09*(hash(floor(pool*float2(16,32)))-.5);
                float3 reflected=reflect(-v,normalize(float3(.18*a.x+wave*.24,1,b.x*.13)));
                float bank=smoothstep(.23,.41,reflected.y+wave);
                float3 waterSky=lerp(_Haze.rgb,_Zenith.rgb,saturate(reflected.y));
                colour=lerp(c*.27,waterSky,saturate(.072+rim*.46+.22*wave)*(.24+.76*bank));
                if(_ReflectOn>0 && abs(p.y-_ReflectY)<.04)
                {
                    float2 uvWater=GetNormalizedScreenSpaceUV(i.clip);
                    float drift=sin(pool.x*4+pool.y*.78+_Time.y*2.41)*.5+
                        sin(pool.x*2.31-pool.y*1.14+_Time.y*1.45)*.27;
                    float2 offset=float2(a.x*.024+drift*.002,b.y*.043+wave*.036+drift*.009);
                    float2 rc=saturate(uvWater+offset);
                    rc.y=1-rc.y;
                    float3 image=SAMPLE_TEXTURE2D_LOD(_Reflected,sampler_Reflected,rc,1.2).rgb;
                    if(_ShowaDetail>1)
                    {
                        image=.62*image+.38*SAMPLE_TEXTURE2D_LOD(_Reflected,sampler_Reflected,saturate(rc+offset*.55),2.2).rgb;
                    }
                    float fade=smoothstep(0,.05,min(min(rc.x,1-rc.x),min(rc.y,1-rc.y)));
                    colour=lerp(colour,image*float3(.51,.69,.57)+c*.21,fade*(.53+.29*rim));
                }
                colour+=pow(saturate(dot(reflected,sun.direction)),65)*sun.color*.69;
            }
            if(f>=24 && f<=27 && abs(axis.y)<.5)
            {
                float dusk=1-smoothstep(.05,.36,_Solar.y)*_Day;
                colour+=OccupiedRooms(f-24,i.uv,c)*dusk;
            }
            if(f==6 || f==4 || f==16)colour=lerp(colour,float3(.69,.73,.79),_Snow*saturate(n.y)*.81);
            colour=pow(max(.00001,colour),1.065);
            float density=lerp(.005,.00265,_Riverside);
            float fog=1-exp(-dist*lerp(density+_Wet*.004,.0046,under));
            return float4(lerp(colour,lerp(_Haze.rgb,float3(.026,.033,.037),under),fog),1);
        }
        ENDHLSL
    }
    Pass
    {
        Name "ShadowCaster"
        Tags { "LightMode"="ShadowCaster" }
        ColorMask 0
        HLSLPROGRAM
        #pragma target 3.5
        #pragma vertex Shadow
        #pragma fragment Solid
        #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
        float3 _LightDirection,_LightPosition;
        float4 Shadow(float3 p:POSITION,float3 n:NORMAL,float4 col:COLOR,float2 uv:TEXCOORD0):SV_POSITION
        {
            AnimateCoach(p,n,col.a,uv);
            float3 world=TransformObjectToWorld(p);
            #if defined(_CASTING_PUNCTUAL_LIGHT_SHADOW)
            float3 source=normalize(_LightPosition-world);
            #else
            float3 source=_LightDirection;
            #endif
            float3 biased=ApplyShadowBias(world,TransformObjectToWorldNormal(n),source);
            return ApplyShadowClamping(TransformWorldToHClip(biased));
        }
        half4 Solid():SV_Target{return 0;}
        ENDHLSL
    }
    Pass
    {
        Name "DepthNormals"
        Tags { "LightMode"="DepthNormals" }
        HLSLPROGRAM
        #pragma target 3.5
        #pragma vertex Surface
        #pragma fragment Normals
        #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
        #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RenderingLayers.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/PackNormalsTexture.hlsl"
        struct DepthV {float4 clip:SV_POSITION;float3 n:TEXCOORD0;};
        DepthV Surface(float3 p:POSITION,float3 n:NORMAL,float4 col:COLOR,float2 uv:TEXCOORD0)
        {
            AnimateCoach(p,n,col.a,uv);
            DepthV o;
            o.clip=TransformObjectToHClip(p);
            o.n=TransformObjectToWorldNormal(n);
            return o;
        }
        void Normals(DepthV i,out half4 normal:SV_Target0
            #if defined(_WRITE_RENDERING_LAYERS)
                ,out uint layers:SV_Target1
            #endif
        )
        {
            normal=half4(PackNormalWSToTexture(normalize(i.n)),0);
            #if defined(_WRITE_RENDERING_LAYERS)
                layers=EncodeMeshRenderingLayer();
            #endif
        }
        ENDHLSL
    }
 }
}
