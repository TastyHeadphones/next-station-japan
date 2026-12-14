Shader "Showa/Station and rolling stock"
{
 Properties
 {
    _Floor("Terrazzo",2D)="white"{}
    _Tile("Ceramic",2D)="white"{}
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
    _Posters("Advertising",2D)="white"{}
    _Street("Facade",2D)="white"{}
    [HideInInspector] _ContactMap("Local occlusion",2D)="white"{}
    [HideInInspector] _ContactRect("Local bounds",Vector)=(0,0,0,0)
    [HideInInspector] _Interchange("Station interiors",Float)=0
    [HideInInspector] _Cull("Cull",Float)=2
    [HideInInspector] _BaseMap("Base",2D)="white"{}
    [HideInInspector] _BaseColor("Colour",Color)=(1,1,1,1)
    [HideInInspector] _Cutoff("Cut off",Float)=0.5
 }
 SubShader
 {
    Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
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
        TEXTURE2D(_FloorA); TEXTURE2D(_TileA); TEXTURE2D(_SteelA);
        TEXTURE2D(_Posters); TEXTURE2D(_Street);
        SAMPLER(sampler_Floor);
        TEXTURE2D(_ContactMap); SAMPLER(sampler_ContactMap); float4 _ContactRect;
        TEXTURE2D(_Reflected); SAMPLER(sampler_Reflected);
        #define MAP(tex,u) SAMPLE_TEXTURE2D(tex,sampler_Floor,u).rgb
        float4 _Station0,_Station1,_StationDetail,_Showa,_Haze,_Zenith,_Foliage;
        float _Day,_Wet,_Snow,_ReflectOn,_Interchange,_ReflectY;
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
        half4 Frag(V i):SV_Target
        {
            float3 n=normalize(i.n),v=GetWorldSpaceNormalizeViewDir(i.p),p=i.p;
            float3 c=i.c.rgb;
            float dist=distance(p,_WorldSpaceCameraPos);
            int f=(int)round(i.c.a);
            float3 axis=_Interchange>0?i.localN:n;
            float3 u=abs(axis.x)>.65?float3(0,0,1):float3(1,0,0);
            float3 w=abs(axis.y)>.65?float3(0,0,1):float3(0,1,0);
            float2 uv=float2(dot(i.relative,u),dot(i.relative,w));
            float3 tangent=float3(0,0,1);
            float gloss=.06,roughness=.55;
            float3 stains=MAP(_Concrete,uv*.274);
            float grit=dot(stains,float3(.31,.55,.14));
            c*=.916+.23*grit;
            if(f==10)
            {
                float2 t=uv/2.85;
                c*=.32+MAP(_Floor,t)*1.42;
                tangent=MAP(_FloorN,t)*2-1;
                roughness=MAP(_FloorA,t).g;
                gloss=.24;
                float2 seam=abs(frac(uv/.6)-.5);
                c*=1-.33*smoothstep(.491,.499,max(seam.x,seam.y))*saturate(1-dist/23);
            }
            else if(f==11||f==31)
            {
                float2 t=uv*float2(.45,.28);
                c*=.32+MAP(_Tile,t)*1.05;
                tangent=MAP(_TileN,t)*2-1;
                roughness=MAP(_TileA,t).g;
                gloss=.24;
                if(f==31){
                    float2 grout=abs(frac(uv*float2(5,10))-.5);
                    c*=1-.36*smoothstep(.47,.5,max(grout.x,grout.y))*saturate(1-dist/17);
                }
            }
            else if(f==12||f==30||f==29)
            {
                c*=f==12?.2+stains*1.74:.72+stains*.61;
                tangent=MAP(_ConcreteN,uv*.274)*2-1;
                tangent.xy*=f==12?.84:.17;
                if(f==29){
                    float2 seams=abs(frac(uv*float2(4,.55))-.5);
                    c*=1-.39*smoothstep(.483,.498,max(seams.x,seams.y))*saturate(1-dist/26);
                }
            }
            else if(f==13||f==17||f==14||f==18)
            {
                float2 t=uv*.56;
                float amt=f==13?.54:f==17?.21:.065;
                float3 plate=MAP(_Steel,t);
                c*=lerp(1,.42+1.65*plate,amt);
                tangent=MAP(_SteelN,t)*2-1;
                tangent.xy*=amt*.26;
                gloss=f==17?.86:f==13?.51:f==14?.46:.19;
                roughness=MAP(_SteelA,t).g;
            }
            else if(f==15)
            {
                float2 t=uv*2.1;
                c*=.48+dot(MAP(_Cloth,t),float3(2,3,1));
                tangent=MAP(_ClothN,t)*2-1;
                tangent.xy*=.5;
            }
            else if(f==16)
            {
                c*=MAP(_Brick,uv*.42)*1.8;
                tangent=MAP(_BrickN,uv*.42)*2-1;
            }
            else if(f==19) { c*=.73+MAP(_Floor,uv*.61)*.71;gloss=.15; }
            else if(f>=20 && f<28)
            {
                uint k=(uint)(f-20)&3u;
                float2 t=(.014+i.uv*.972+float2(k&1u,1u-(k>>1u)))*.5;
                c*=f<24?MAP(_Posters,t):MAP(_Street,t);
                gloss=.11;
            }
            else if(f==28) c*=.64+.31*sin(uv.y*570)*saturate(1-dist*.21);
            else if(f==35) c*=.68+.36*stains.r+.15*sin(uv.y*330+9*stains.g);
            if(f==7)c*=.64+dot(MAP(_Cloth,uv*2.8),float3(1.4,1.9,.74));
            if(f==4)c*=_Foliage.rgb;
            float3 perturb=u*tangent.x+w*tangent.y;
            n=normalize(n+(_Interchange>0?TransformObjectToWorldDir(perturb,false):perturb));
            float3 r=reflect(-v,n);
            float rim=pow(1-saturate(dot(n,v)),3);
            float4 st=abs(p.z-_Station0.x)<abs(p.z-_Station1.x)?_Station0:_Station1;
            float localZ=p.z-st.x;
            float atStop=1-smoothstep(st.y-2,st.y+3,abs(localZ));
            float inside=(1-smoothstep(1.27,1.51,abs(p.x)))*step(-.05,p.y)*step(p.y,2.52)*step(abs(p.z-_Showa.x),_Showa.y);
            float under=lerp(_Showa.z,st.w,atStop);
            float deck=abs(p.x-st.z);
            float2 detail=abs(p.z-_Station0.x)<abs(p.z-_Station1.x)?_StationDetail.xy:_StationDetail.zw;
            float nearLamp=abs(deck-max(1.1,abs(st.z)-3.39));
            float station=atStop*(.14+.81*bands(nearLamp, .48)+.23*bands(deck,.65));
            float tube=.90+.1*cos(localZ*2.327);
            float l=station*tube*saturate((p.y+1.38)*.86);
            l*=.94+.11*n.y-.086*cos(localZ*1.16)*bands(deck,1.4);
            float car=.615+.145*cos(i.relative.z*1.62);
            car*=.91+.15*n.y+.15*saturate(p.y*.65);
            car*=1-.31*bands(abs(i.relative.z)-_Showa.w*.5,2.8);
            float ambientOcclusion=1;
            #if defined(_SCREEN_SPACE_OCCLUSION)
                ambientOcclusion=GetScreenSpaceAmbientOcclusion(GetNormalizedScreenSpaceUV(i.clip)).indirectAmbientOcclusion;
            #endif
            float3 colourTemp=lerp(float3(.935,1.06,1.025),float3(1.1,1.01,.84),inside);
            float tunnel=.015+.025*bands(fmod(abs(i.relative.z),12)-6,1.4);
            float3 fill=colourTemp*lerp(tunnel+l,car,inside);
            Light sun=GetMainLight(TransformWorldToShadowCoord(i.p));
            float key=saturate(dot(sun.direction,n))*sun.shadowAttenuation;
            float3 outside=(.34+.12*n.y)*lerp(float3(.11,.17,.29),float3(.91,1.07,1.26),_Day)+key*sun.color;
            float3 response=fill*lerp(.74,1,under)+(1-under)*outside*(1-inside*.75);
            float ao=ambientOcclusion*(.68+.32*saturate(p.y*2.4+.35+max(n.y,0)));
            // Contact shadows under the plinths, sales counter, platform edge
            // and seats are present even when screen space occlusion is off.
            if(f==10 && p.y<.03)
            {
                float2 post=float2(abs(deck-detail.x),abs(frac(localZ/5.4+.5)-.5)*5.4);
                float foot=length(max(post-.37,0));
                float stall=length(max(float2(deck,abs(localZ-detail.y))-float2(.76,1.76),0));
                ao*=1-.67*bands(min(foot,stall),2.7);
                ao*=1-.48*bands(abs(p.x)-1.6,1.07);
            }
            if(f==19)ao*=1-.52*bands(abs(p.x)-.77,3);
            if(f==11||f==31||f==29)ao*=.66+.34*saturate(min(abs(p.y)*1.65,abs(p.y-3.46)*2.3));
            if(f==18)ao*=.8+.2*saturate(abs(abs(p.x)-1.21)*3);
            float3 colour=c*response*ao;
            float3 env=lerp(_Haze.rgb,_Zenith.rgb,saturate(r.y*1.8));
            float bright=(gloss+.09*rim)*(1.12-.54*roughness);
            float top=lerp(3.13,2.31,inside);
            float3 hit=p+r*max(0,top-p.y)/max(.04,r.y);
            float strip=lerp(abs(abs(hit.x-st.z)-max(1.1,abs(st.z)-3.39)),abs(abs(hit.x)-.74),inside);
            float fluorescent=bands(strip,9)*(1-.69*smoothstep(.45,.50,abs(frac((hit.z-st.x)/2.7)-.5)));
            float specular=saturate(r.y*6)*(fluorescent*1.38+.09)*max(atStop,inside);
            specular+=pow(saturate(dot(r,sun.direction)),85)*(1-under)*2;
            colour+=bright*(colourTemp*specular+env*(.12+rim*.31)*(1-under))*ao;
            // Every wing rotates when the passenger changes train axes. Keep the
            // ceramic UVs, lamp pools and ambient fill fixed to each local room.
            if(_Interchange>0)
            {
                float3 q=i.relative;
                float3 d=TransformWorldToObjectDir(r,false);
                float pulse=.5+.5*cos(q.z*1.57)*cos(q.x*1.57);
                float age=.5+.5*sin(q.z*.53+q.x*.186);
                float intensity=lerp(.46,.86,pulse)*(.84+.23*age);
                float vLight=lerp(.57,1.13,smoothstep(-.8,1.15,q.y));
                float3 white=lerp(float3(.88,1.035,1.02),float3(1.13,1.017,.829),age);
                float fall=.64+.36*saturate(q.y*1.8+max(n.y,0));
                float occlusion=fall*ambientOcclusion;
                if(f==10 || f==11 || f==31 || f==29)
                    occlusion*=.82+.21*saturate(1.41*abs(q.y-3.12)+max(n.y,0));
                if(f==10 || f==12 || f==13)
                {
                    float2 contactUV=(q.xz-_ContactRect.xy)*_ContactRect.zw;
                    float shade=SAMPLE_TEXTURE2D(_ContactMap,sampler_ContactMap,contactUV).r;
                    occlusion*=lerp(shade,1,saturate(q.y*1.6))*(.91+.12*grit);
                }
                float3 light=white*intensity*(1+.19*n.y)*vLight;
                float3 intercept=q+d*max(0,3.12-q.y)/max(.035,d.y);
                float2 grid=abs(frac((intercept.xz+2)*.25)-.5)*4;
                float stripe=bands(min(grid.x,grid.y),9)*saturate(3.5-2.3*max(grid.x,grid.y));
                float polish=(.045+stripe*lerp(.24,.68,1-abs(n.y)))*saturate(d.y*6)+.083*rim;
                if(f==10)polish*=.42;
                colour=(c*light+white*polish*bright)*occlusion;
            }
            if(f==10 && n.y>.65 && _ReflectOn>0 && abs(p.y-_ReflectY)<.04)
            {
                float2 rc=GetNormalizedScreenSpaceUV(i.clip);
                rc+=float2(tangent.x,tangent.y)*.02+(grit-.36)*.006;
                float3 refl=SAMPLE_TEXTURE2D_LOD(_Reflected,sampler_Reflected,rc,1+roughness*2.3).rgb;
                colour=lerp(colour,refl,(.095+rim*.39)*saturate(1.13-roughness*.42));
            }
            if(f==2)colour+=.08*env*(1-under)+(.018+.11*rim)*tube;
            if(f==33)
            {
                float3 direction=normalize(r+float3(grit*.007,0,0));
                float3 over=p+direction*max(0,3.17-p.y)/max(.012,direction.y);
                float rail=bands(abs(over.x-st.z)-(abs(st.z)-3.39),6);
                float falloff=1-smoothstep(.41,.5,abs(frac(over.z/2.7)-.5));
                float glassLight=rail*falloff*step(.02,direction.y);
                float skyline=smoothstep(.06,.18,direction.y);
                colour=.004+float3(.03,.061,.075)*(.14+.74*skyline+rim);
                colour+=float3(.92,.947,.87)*glassLight*.42+env*(.08+.23*skyline)*(1-under);
                colour+=.043*bands(p.y-1.25,24)*(.39+grit);
            }
            if(f==14)colour+=float3(.064,.068,.059)*bands(p.y-2.26,10)*atStop;
            if(f==13||f==17||f==14)colour*=.86+.14*saturate(p.y+.1);
            if(f==1||f==34)colour=c*(f==1?4.4:1.18);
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
                colour+=pow(saturate(dot(reflected,sun.direction)),65)*sun.color*.69;
            }
            if(f==6 || f==4 || f==16)colour=lerp(colour,float3(.69,.73,.79),_Snow*saturate(n.y)*.81);
            colour=pow(max(.00001,colour),1.065);
            float fog=1-exp(-dist*lerp(.005+_Wet*.004,.0046,under));
            return float4(lerp(colour,lerp(_Haze.rgb,float3(.026,.033,.037),under),fog),1);
        }
        ENDHLSL
    }
    UsePass "Universal Render Pipeline/Lit/ShadowCaster"
    UsePass "Universal Render Pipeline/Lit/DepthNormals"
 }
}
