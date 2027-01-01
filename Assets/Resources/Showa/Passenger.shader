Shader "Showa/Passenger"
{
    Properties
    {
        _Jacket("Wool dye",Color)=(.13,.25,.38,1)
        _Studio("Portrait lighting",Float)=0
        [HideInInspector] _Pattern("Cloth cut",Float)=0
        [HideInInspector] _Lenses("Spectacle lenses",Vector)=(0,0,0,0)
        [HideInInspector] _Elbow("Forearm swing",Vector)=(0,0,0,0)
        [HideInInspector] _ArmBasis("Upper arm in jacket space",Vector)=(0,0,0,1)
        [HideInInspector] _ArmRoot("Armhole centre and contact",Vector)=(0,0,0,0)
        [HideInInspector] _YokeL("Left shoulder",Vector)=(0,0,0,0)
        [HideInInspector] _YokeR("Right shoulder",Vector)=(0,0,0,0)
        [HideInInspector] _Hem("Thigh clearance",Vector)=(0,0,0,0)
        [HideInInspector] _Drape("Silk swing, lift and turn",Vector)=(0,0,0,0)
        [HideInInspector] _SkinRed("Skin reference",Float)=0
        [HideInInspector] _Flexion("Wrist rotation",Vector)=(0,0,0,1)
        [HideInInspector] _PalmShade("Hand on thigh",Vector)=(0,0,0,0)
        [HideInInspector] _OpenHand("Hand extension",Float)=0
        [HideInInspector] _Neck("Head rotation",Vector)=(0,0,0,1)
        [HideInInspector] _Locks("Hair movement, brow and jaw",Vector)=(0,0,0,0)
        [HideInInspector] _Orbit("Eye geometry",Vector)=(.032,0,.0044,.0054)
        [HideInInspector] _Gaze("Fixation, lid closure and greeting",Vector)=(0,0,0,0)
        _Weave("Cloth",2D)="white"{}
        _Cards("Rail diagrams",2D)="white"{}
        _Rows("Four lines",Vector)=(0,3,4,8)
        _Paper("Evening edition",2D)="white"{}
        _Faces("Passenger faces",2D)="white"{}
        [HideInInspector] _Ankle("Ankle rotation",Vector)=(0,0,0,0)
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
        CBUFFER_START(UnityPerMaterial)
        float4 _Flexion, _PalmShade, _Lenses, _Elbow, _YokeL, _YokeR;
        float4 _ArmBasis, _ArmRoot, _Drape;
        float4 _Jacket, _Ankle, _Rows, _Hem, _Gaze, _Locks, _Orbit, _Neck;
        float _Studio, _Pattern, _OpenHand, _SkinRed;
        CBUFFER_END

        // The shin mesh includes trousers (finish 7) and shoe (finish 0).
        // Flex the cuff slightly with the shoe. Keep all passes on the same
        // silhouette so a raised toe casts the right shadow and occlusion.
        float3 AnkleRotate(float3 v)
        {
            return v+2*cross(_Ankle.xyz,cross(_Ankle.xyz,v)+_Ankle.w*v);
        }
        float3 Swing(float4 q,float3 v)
        {
            return v+2*cross(q.xyz,cross(q.xyz,v)+q.w*v);
        }
        // Give overlapping pieces of wool a continuous roll over the
        // shoulder pad. Work in jacket space so the highlight crosses
        // the set-in seam without swivelling with the elbow.
        float3 ShoulderRoll(float3 p,float3 n,float contact)
        {
            float u=abs(p.x);
            float blend=smoothstep(.15,.215,u)*smoothstep(.336,.41,p.y)
                       *(1-smoothstep(.45,.486,p.y));
            float3 roll=float3(sign(p.x)*(u-.163),max(0,p.y-.397)*1.43,(p.z-.006)*1.23);
            return SafeNormalize(lerp(n,SafeNormalize(roll),.91*blend*contact));
        }
        void BendSleeve(inout float3 p,inout float3 n)
        {
            // A quadratic arc joins the two straight bones with matching
            // tangents. Rotate each ring as a unit to preserve thickness.
            const float3 hinge=float3(0,-.265,0),down=float3(0,-1,0);
            float t=hinge.y-p.y;
            float3 fore=Swing(_Elbow,down);
            float halfSpan=.044+.059*saturate(1+fore.y);
            if(t<=-halfSpan)return;
            if(t>=halfSpan)
            {
                p=hinge+Swing(_Elbow,p-hinge);
                n=Swing(_Elbow,n);
                return;
            }
            float u=.5+.5*t/halfSpan;
            float3 centre=hinge+t*down+u*u*halfSpan*(fore-down);
            float3 tangent=normalize(lerp(down,fore,u));
            float4 q=normalize(float4(cross(down,tangent),1-tangent.y));
            float3 ring=float3(p.x,0,p.z);
            // Cloth gathers in the crook. Pad the opposite side over
            // the bone, letting its outline survive the tightest bends.
            float inside=clamp(dot(ring,fore)*18,-1,1);
            float bend=4*u*(1-u)*saturate(1+fore.y);
            float folds=.033*sin(t*187+22*p.x)*max(inside,0);
            ring*=1+bend*(folds-.164*inside);
            p=centre+Swing(q,ring);
            n=Swing(q,n);
        }
        void PoseVertex(inout float3 p,inout float3 n,float channel,float2 uv)
        {
            // Vertex COLOR is normalized. Decode once for all three passes.
            int finish=(int)round(channel*255);
            if(finish==9)
            {
                if(_Elbow.w>0)
                {
                    if(p.y>-.145 && _ArmRoot.w>0)
                    {
                        float3 cap=_ArmRoot.xyz+Swing(_ArmBasis,p);
                        float3 roll=ShoulderRoll(cap,Swing(_ArmBasis,n),_ArmRoot.w);
                        n=Swing(float4(-_ArmBasis.xyz,_ArmBasis.w),roll);
                    }
                    BendSleeve(p,n);
                }
                else if(p.y>.265 && abs(p.x)>.10)
                {
                    float4 pull=p.x<0?_YokeL:_YokeR;
                    float span=smoothstep(.10,.212,abs(p.x));
                    float high=smoothstep(.265,.443,p.y);
                    p+=pull.xyz*(span*high);
                    n=SafeNormalize(n-float3(sign(p.x)*pull.y,0,pull.z)*span*high*4);
                    n=ShoulderRoll(p,n,1-pull.w);
                }
            }
            if(finish==8 && _OpenHand>0 && abs(uv.x)>=1)
            {
                float digit=abs(uv.x);
                float side=sign(uv.x);
                if(digit<4.5)
                {
                    // Release the distal joints further than the knuckle.
                    // The little finger stays slightly bent at full reach.
                    float tip=digit<1.5?.393:digit<2.5?.399:digit<3.5?.392:.377;
                    float flex=uv.y/(.015+.006*(digit-1));
                    tip-=(flex-1)*.019;
                    float t=saturate((-p.y-.329)/(tip-.329));
                    // The index extends before the ring and little
                    // finger. Release the knuckles before the fingertips.
                    float release=_OpenHand*(1-.24*(digit-1)*(1-_OpenHand)*t);
                    float falloff=release*t*t;
                    p.x+=side*uv.y*falloff*.86;
                    p.y-=.34*uv.y*uv.y/(tip-.329)*falloff;
                    p.z+=.0054*(2.42-digit)*_OpenHand*t;
                    float twist=side*.49*falloff;
                    n.xy=mul(float2x2(1,-twist,twist,1),n.xy);
                }
                else
                {
                    // The first web shares its vertices with the palm.
                    // Roll the thumb out of opposition about the saddle
                    // joint, then abduct it. The tip and nail stay rigid.
                    float w=uv.y*_OpenHand;
                    float sa,ca,sb,cb;
                    sincos(.315*w,sa,ca);
                    sincos(.55*w,sb,cb);
                    float2x2 roll=float2x2(ca,-side*sa,side*sa,ca);
                    float2x2 spread=float2x2(cb,sb,-sb,cb);
                    float3 pivot=float3(-.020*side,-.286,.020);
                    p-=pivot;
                    p.xy=mul(roll,p.xy);
                    p.yz=mul(spread,p.yz);
                    p+=pivot;
                    n.xy=mul(roll,n.xy);
                    n.yz=mul(spread,n.yz);
                }
                n=SafeNormalize(n);
            }
            if(finish==8 && dot(_Flexion.xyz,_Flexion.xyz)>.000001)
            {
                // Bend between the cuff and the knuckles, never across
                // the thumb tip or the pads touching the paper.
                float w=smoothstep(.253,.318,-p.y);
                float3 pivot=float3(0,-.34,0);
                p=lerp(p,pivot+Swing(_Flexion,p-pivot),w);
                n=SafeNormalize(lerp(n,Swing(_Flexion,n),w));
            }
            if(finish==8 && p.y>.51)
            {
                // The upper ring follows the base of the skull. Keep the
                // collar fixed during a nod, turn, bow or look down at a map.
                float w=.63*smoothstep(.524,.623,p.y);
                float3 pivot=float3(0,.647,.037);
                p=lerp(p,pivot+Swing(_Neck,p-pivot),w);
                n=SafeNormalize(lerp(n,Swing(_Neck,n),w));
            }
            if(finish==40)
            {
                // Keep the part anchored. Drag increases down each lock
                // and towards the nape. All passes share this silhouette.
                float end=1-smoothstep(-.08,.32,uv.y);
                float weight=end*(.32+.68*(1-smoothstep(-.08,.065,p.y)));
                float2 trail=_Locks.xy*weight;
                p.x+=.0068*trail.x;
                p.y-=.0023*trail.y;
                p.z+=.0046*trail.y-.0019*trail.x*clamp(p.x*12,-1,1);
                n=normalize(n+float3(.033*trail.x,-.038*trail.y,0));
            }
            if(finish==47)
            {
                if(uv.y>180)
                {
                    // The front scarf end rides above the shorter end.
                    // Corners and turned edges share the same hem distance.
                    float outer=step(380,uv.y);
                    float height=uv.y-(200+200*outer);
                    float free=1-smoothstep(-9,113,height);
                    float twist=_Drape.z*free;
                    float swing=_Drape.x+twist*(.24*outer-.11);
                    float lift=_Drape.y+.18*abs(twist);
                    p.x+=lerp(.006,.011,outer)*free*swing;
                    p.z+=free*(.003*abs(swing)+lerp(.008,.014,outer)*lift);
                    p.y+=free*(.0018*swing*swing+.003*lift);
                    n=SafeNormalize(n+float3(.073*twist,.127*free*lift,0)*n.z);
                }
                else if(_Pattern!=1 && _Pattern!=4)
                {
                    // The tie is tucked between the lapels. Keep the
                    // knot and the point near the jacket button still.
                    float free=(1-smoothstep(.26,.435,p.y))*smoothstep(.15,.23,p.y);
                    float swing=clamp(_Hem.w+.26*_Drape.x*(1-saturate(abs(_Hem.w))),-1,1);
                    p.x+=.007*free*swing;
                    p.z+=free*(.0026*abs(swing)+.005*_Drape.y);
                }
            }
            // The mouth is centred 49 mm below the head origin. Pull the
            // corners up and back, lifting the cheeks and a little of the
            // lower lid with them. The UVs travel with the same vertices
            // in colour, depth and normal passes, including in reflections.
            if(_Gaze.w>0 && finish==43 && p.z>.045 && _Studio<.5)
            {
                float side=sign(p.x);
                float2 at=float2(abs(p.x),p.y);
                float2 lip=(at-float2(.024,-.049))*float2(76,63);
                float2 cheek=(at-float2(.039,-.019))*float2(46,42);
                float2 brow=(at-float2(.030,.036))*float2(51,116);
                float strength=_Gaze.w*smoothstep(.045,.074,p.z)*(.96+.04*side);
                float corner=exp2(-dot(lip,lip))*strength;
                float apple=exp2(-dot(cheek,cheek))*strength;
                float lift=exp2(-dot(brow,brow))*strength;
                float2 draw=float2(.0029*side,.0059)*corner;
                // No lateral movement along the central seam of the lips.
                p.xy+=draw+float2(.0006*side,.0037)*apple;
                p.y+=.0017*lift;
                p.z+=.0023*apple-.0015*corner;
                // Update the surface slope for the rounded cheek and
                // slight indentation at the mouth. Work in head metres.
                float2 slope=1.386294*(.0023*apple*cheek*float2(46,42)
                    -.0015*corner*lip*float2(76,63));
                n=normalize(n+float3(slope*float2(side,1)*n.z,0));
            }
            if(finish==43 && _Studio<.5 && p.z>.044)
            {
                // A small asymmetric brow response follows a new glance.
                // The mouth, chin and front of the jaw relax together so
                // the lips remain in contact. Keep the neck seam fixed.
                float front=smoothstep(.044,.078,p.z);
                float2 brow=(float2(abs(p.x),p.y)-float2(.031,.036))*float2(45,94);
                float lift=.0019*abs(_Locks.z)+.0011*sign(p.x)*_Locks.z;
                float jaw=smoothstep(.026,.071,-p.y)*(1-smoothstep(.092,.108,-p.y));
                float relax=front*jaw*_Locks.w;
                p.y+=front*lift*exp2(-dot(brow,brow))-.00168*relax;
                p.z-=.00056*relax;
            }
            // Contract the dense rows around each eye and draw the brow
            // side of the lid down over the cornea. All passes use the
            // same deformation. The fitting-room atlas stays open-eyed.
            if(finish==43 && _Studio<.5 && p.z>.048 && p.y>.0 && p.y<.036)
            {
                float2 globe=float2(abs(p.x)-_Orbit.x,p.y-.018);
                float edge=1-smoothstep(.012,.021,abs(globe.x));
                float lid=edge*(1-smoothstep(.008,.017,abs(p.y-.018)));
                float w=_Gaze.z*lid;
                // The upper lid tracks the iris on a downward glance.
                // Anchor the lower lid and corners. Leave a full blink
                // independent of where the rider was looking.
                float follow=.00105*saturate(_Gaze.y)-.00175*saturate(-_Gaze.y);
                float raise=sign(p.x)*_Locks.z;
                follow+=.00068*max(0,raise);
                p.y+=follow*smoothstep(-.003,.005,globe.y)*lid*(1-_Gaze.z);
                // Ease the corneal apex backwards under the closing lid.
                float2 arc=globe*float2(93,177);
                p.z+=w*(.0007-.00265*exp2(-dot(arc,arc)));
                p.y=lerp(p.y,.016,w*.995);
            }
            if((_Hem.x!=0 || _Hem.y!=0) && p.y<.128)
            {
                float bottom=1-smoothstep(-.103,.12,p.y);
                float front=smoothstep(-.04,.081,p.z);
                float lift=max(0,_Hem.x+_Hem.y*clamp(9*p.x,-1,1));
                p.z+=bottom*front*lift*(.83+.33*_Hem.z);
                p.y+=bottom*front*lift;
                n=normalize(n+float3(0,front*bottom*lift*3,0));
            }
            if(_Ankle.w!=0 && p.y<-.296)
            {
                float weight=finish==0?1:saturate((-p.y-.296)*6.5);
                float3 pivot=float3(0,-.364,0);
                p=lerp(p,pivot+AnkleRotate(p-pivot),weight);
                n=lerp(n,AnkleRotate(n),weight);
            }
        }
        ENDHLSL
        Pass
        {
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D(_Weave); SAMPLER(sampler_Weave);
            TEXTURE2D(_Paper); SAMPLER(sampler_Paper);
            TEXTURE2D(_Cards); SAMPLER(sampler_Cards);
            TEXTURE2D(_Faces); SAMPLER(sampler_Faces);
            TEXTURE2D(_DeckTubes); SAMPLER(sampler_DeckTubes);
            float4x4 _DeckSpace;
            float4 _DeckUV,_DeckExtent;
            float4x4 _RiderSpace;
            float4 _RiderTubes;
            float _PassengerInside,_Day,_ShowaDetail;
            float4 _Haze;
            struct V
            {
                float4 clip:SV_POSITION;
                float3 world:TEXCOORD0;
                float3 local:TEXCOORD1;
                half3 n:TEXCOORD2;
                float2 comb:TEXCOORD3;
                half3 groom:TEXCOORD4;
                half4 tint:COLOR;
            };
            V Vert(float3 p:POSITION,float3 n:NORMAL,float4 col:COLOR,float2 uv:TEXCOORD0,float3 groom:TEXCOORD1)
            {
                V o;
                o.local=p;
                o.comb=uv;
                o.groom=groom;
                PoseVertex(p,n,col.a,uv);
                // The jaw shadow is in the torso's posed frame. Texture
                // coordinates on the face and hands stay in the bind pose.
                if(abs(col.a*255-8)<.5 && p.y>.50)o.local=p;
                o.world=TransformObjectToWorld(p);
                o.clip=TransformWorldToHClip(o.world);
                o.n=TransformObjectToWorldNormal(n);
                o.tint=half4(SRGBToLinear(col.rgb),col.a*255);
                return o;
            }
            // Band-limit individual threads as the passenger recedes.
            float Thread(float phase)
            {
                return sin(phase)*(1-smoothstep(.8,3.05,fwidth(phase)));
            }
            // Each interval in comb space represents a different section
            // of hair. Interpolate the colour across that section, then
            // integrate it out as soon as it falls below a pixel.
            float Fibre(float phase)
            {
                float2 p=frac((floor(phase)+float2(0,1))*.1031);
                p*=p+33.33;
                p=frac(p*(p+p));
                float t=frac(phase);
                return (2*lerp(p.x,p.y,t*t*(3-2*t))-1)*(1-smoothstep(.21,1.15,fwidth(phase)));
            }
            // The motif is woven into both the blade and the crosswise wrap.
            // Integrate a stripe across the pixel, fading to its coverage
            // when a whole repeat no longer fits on screen. Units are mm.
            float Stripe(float position,float width,float pixel)
            {
                float d=abs(frac(position/47+.5)-.5)*47;
                float coverage=clamp(.5*(width+pixel)-d,0,min(width,pixel))/pixel;
                return lerp(coverage,width/47,smoothstep(9,24,pixel));
            }
            // A pressed cloth ridge casts a narrow return shadow beside a
            // broader highlight. The derivative keeps it stable at oblique
            // angles, including the reflection and a moving shoulder camera.
            float FoldLight(float axis,float radius)
            {
                float footprint=fwidth(axis);
                float p=axis/max(radius,footprint*.58);
                return (.14*exp2(-p*p)-.226*exp2(-1.8*(p-1.26)*(p-1.26)))*
                    (1-smoothstep(1,5,footprint/radius));
            }
            // The transparent lenses share the mesh with the rims.
            // Keep their contact shadow on the skin when looking away.
            float Aperture(float2 p)
            {
                float2 ratio=p/max(_Lenses.yz,.00001);
                float2 edge=pow(abs(clamp(ratio,-2,2)),_Lenses.w);
                return edge.x+edge.y;
            }
            float3 RimShadow(float3 col,V i,float3 key,float fade)
            {
                float3 p=i.local;
                float side=p.x<0?-1:1;
                float depth=.109-.14*abs(p.x)-p.z;
                float2 centre=float2(side*_Lenses.x,.016);
                float gate=fade*smoothstep(.028,.063,p.z)*smoothstep(-.002,.002,depth);

                // A narrow contact shadow under the bridge and rims. Aim
                // down the local light instead of painting on the portrait.
                float3 sun=TransformWorldToObjectDir(key);
                float2 delta=sun.xy*min(.012,max(0,depth)*.46);
                float2 shade=p.xy+delta-centre;
                float band=Aperture(shade)-.91;
                float bridge=(1-smoothstep(.005,.014,abs(p.x)))*
                    (1-smoothstep(.001,.004,abs(p.y+delta.y-.024)));
                float shadow=exp2(-band*band*7)*(_Lenses.w>3?.24:.16)+.16*bridge;
                return col*(1-gate*shadow);
            }
            half4 Frag(V i):SV_Target
            {
                float3 n=SafeNormalize(i.n),v=GetWorldSpaceNormalizeViewDir(i.world);
                int finish=(int)round(i.tint.a);
                float3 c=i.tint.rgb;
                if(finish==25)
                {
                    float2 d=(i.local.xy-float2(.14,1.3))*float2(1.28,.71);
                    float grad=exp2(-dot(d,d));
                    float3 backdrop=lerp(float3(.014,.032,.042),float3(.097,.191,.201),grad);
                    float2 base=i.local.xy*float2(2.83,26);
                    backdrop*=1-.78*exp2(-dot(base,base));
                    return half4(SRGBToLinear(backdrop),1);
                }
                if(finish==45)
                {
                    float2 uv=i.comb;
                    float gutter=step(.5,uv.x)*.5;
                    uv.x=clamp(uv.x,gutter+.001,gutter+.499);
                    float3 ink=SAMPLE_TEXTURE2D(_Paper,sampler_Paper,uv).rgb;
                    float crease=exp2(-abs(i.local.x)*150)+.44*exp2(-abs(i.local.y)*238);
                    float sheen=.64+.27*abs(dot(n,normalize(float3(.53,.62,-.73))));
                    float grain=Thread((i.local.x+i.local.y*.312)*1415);
                    float2 touch=(float2(abs(i.local.x),i.local.y)-float2(.189,-.091))*float2(37,17);
                    float shade=.48*exp2(-dot(touch,touch));
                    return half4(ink*(sheen-.123*crease+.033*grain)*(1-shade),1);
                }
                if(finish==44)
                {
                    float2 f=float2(i.comb.x,(1-i.comb.y)*4);
                    int slot=(int)_Rows[clamp((int)f.y,0,3)];
                    float2 card=float2(saturate((f.x-.069)/.862),1-frac(f.y));
                    float2 scale=float2(.5,.0625);
                    float2 atlas=(float2(slot&1,15-(slot>>1))+.012+.976*card)*scale;
                    // A shared mip footprint across folds prevents a blurred line
                    // where two diagram numbers are far apart on the atlas.
                    float2 grad=f*scale*float2(.976/.862,-.976);
                    float3 paper=SAMPLE_TEXTURE2D_GRAD(_Cards,sampler_Cards,atlas,ddx(grad),ddy(grad)).rgb;
                    float border=min(f.x,1-f.x);
                    paper=lerp(float3(.84,.772,.642),paper,smoothstep(.068,.070,border));
                    float margin=min(card.y,1-card.y);
                    paper=lerp(float3(.6,.53,.39),paper,smoothstep(.004,.025,margin));
                    float fold=1-.23*exp2(-abs(f.x-.5)*101);
                    float illumination=.86+.27*abs(dot(n,normalize(float3(-.48,.72,-.59))));
                    return half4(paper*illumination*fold,1);
                }
                bool fabric=finish==9||finish==7;
                bool face=finish==43;
                bool skin=finish==8||face;
                bool hair=finish==40;
                bool shirt=finish==46;
                bool silk=finish==47;
                bool lapel=finish==9 && i.comb.y< -1.5;
                if(finish==9)c*=_Jacket.rgb;
                float dist=distance(i.world,_WorldSpaceCameraPos);
                bool close=(_ShowaDetail>0||_Studio>0)&&dist<6;
                float textureFade=1-smoothstep(2.5,6,dist);
                if(silk && _Pattern!=1 && _Pattern!=4 && _Pattern!=5)
                {
                    float3 mm=i.local*1000;
                    float slope=_Pattern==3?-.46:.46;
                    float repeatPos=mm.y-430-slope*mm.x;
                    if(mm.y>=480)
                        repeatPos=mm.x+slope*(mm.y-495)+.13*(mm.z-120)-5;
                    float pixel=max(fwidth(repeatPos),.55);
                    float3 yarn=_Pattern==0?float3(.52,.34,.20):
                                _Pattern==2?float3(.59,.44,.29):float3(.71,.52,.30);
                    float stripe=Stripe(repeatPos,_Pattern==2?2:3.8,pixel);
                    c=lerp(c,yarn*(.72+.28*saturate(n.y+.5)),stripe);
                    if(_Pattern==0)
                        c=lerp(c,float3(.32,.073,.051),Stripe(repeatPos+8,3.2,pixel));
                }
                // Shirt cotton has a fine plain weave. A broad wool or denim
                // pattern here looks like fur under the chin at talking range.
                if((shirt||silk) && close)
                {
                    float2 uv=i.local.xy+i.local.z*float2(.61,-.31);
                    float warp=Thread(uv.x*2490+uv.y*69);
                    float weft=Thread(uv.y*2250-uv.x*91);
                    c*=1+textureFade*(.027*warp+.017*weft);
                    if(silk)
                    {
                        // A Windsor dimple sits just below the knot.
                        float2 d=(i.local.xy-float2(.001,.467))*float2(284,61);
                        if(_Pattern!=1 && _Pattern!=4)
                        {
                            float under=abs(i.local.x)-.012-.104*max(0,.466-i.local.y);
                            float gutter=exp2(-abs(under)*271)*smoothstep(.420,.479,i.local.y);
                            c*=1-.31*exp2(-dot(d,d))-.23*gutter;
                        }
                        // Small repeating woven motifs on the wrap and blade.
                        // Fade the whole repeat before individual dots alias.
                        float2 weavePos=float2(i.local.x+i.local.y*.42,
                            i.local.y-i.local.x*.42)*float2(81,92);
                        float repeatFade=textureFade*(1-smoothstep(.16,.43,
                            max(fwidth(weavePos.x),fwidth(weavePos.y))));
                        float2 tile=abs(frac(weavePos)-.5);
                        float diamond=tile.x+tile.y;
                        float piping=1-smoothstep(.013,.065,abs(diamond-.27));
                        float dotting=1-smoothstep(.048,.132,length(tile));
                        if(_Pattern==1 || _Pattern==4)
                        {
                            float border=i.comb.y>380?i.comb.y-400:i.comb.y-200;
                            float aa=max(.54,.56*fwidth(border));
                            float band=1-smoothstep(1.8-aa,1.8+aa,abs(border-22));
                            float stripe=1-smoothstep(.9-aa,.9+aa,abs(border-16));
                            float ink=saturate(band+stripe)*(1-smoothstep(2,7,aa));
                            float3 thread=_Pattern==1?float3(.84,.476,.178):float3(.578,.68,.455);
                            c=lerp(c,thread,ink*.87);
                            c+=float3(.112,.083,.034)*repeatFade*(piping*.50+dotting)*(1-ink);
                            // The raised piping turns down over the hem.
                            float seam=min(abs(border),i.comb.x*44);
                            if(i.comb.y>180)c*=1+textureFade*(.17*exp2(-abs(seam-1.5)*1.6)-.23*exp2(-seam));
                        }
                        if(_Pattern==3 || _Pattern==5)
                            c+=float3(.18,.135,.087)*repeatFade*dotting;
                    }
                    if(shirt && i.local.y>.18)
                    {
                        // Points roll out over the shirt front. Darken the
                        // neighbouring placket and the crease below the knot.
                        float y=i.local.y;
                        float u=abs(i.local.x);
                        float throat=1-smoothstep(.008,.029,abs(u-.019-.092*(.465-y)));
                        float roll=smoothstep(.398,.48,y)*(1-smoothstep(.47,.53,y));
                        float pull=Thread((u+.32*y)*202)*exp2(-abs(y-.417)*14);
                        float scarf=_Pattern==1||_Pattern==4?1:0;
                        float tieWidth=.015+.012*saturate((.46-y)*8);
                        float underKnot=exp2(-abs(u-tieWidth)*129)*(1-scarf);
                        float chest=smoothstep(.17,.28,y)*(1-smoothstep(.42,.50,y));
                        float placket=FoldLight(u-.018,.004);
                        if(i.comb.y>.9)
                        {
                            // Rolled cotton stand. A line of short stitches
                            // runs down both sides to the opening at the tie.
                            float edge=i.comb.y-1;
                            float seam=FoldLight(edge-4.3,.78);
                            float thread=Thread(2.42*i.comb.x);
                            float stitch=exp2(-pow(abs(edge-4.6)*1.6,2));
                            float ridge=FoldLight(edge-1,1.7);
                            c*=1+textureFade*(.82*seam+.15*stitch*thread+.72*ridge
                                -.28*exp2(-edge*1.1)-.16*smoothstep(16,31,edge));
                        }
                        else if(i.comb.y< -2.5)
                        {
                            // The pressed seam follows the actual leading edge
                            // through the turn, even on the shorter collar.
                            float edge=i.comb.x*.001;
                            float seam=FoldLight(edge-.003,.00115);
                            float thread=Thread(1950*y-860*u);
                            float stitch=exp2(-pow(abs(edge-.0035)*1170,2));
                            c*=1+textureFade*(seam+.11*stitch*thread-.23*exp2(-edge*540));
                        }
                        else
                        {
                            // The projecting point casts a diagonal shadow on
                            // the shirt beneath it, separate from the tie.
                            float creaseOffset=u-(.017+.54*(.492-y));
                            float tip=_Pattern==2?.419:_Pattern==5?.447:_Pattern==3?.425:.432;
                            float shadow=exp2(-abs(creaseOffset+.003)*97)*smoothstep(tip-.019,tip+.004,y)*
                                         (1-smoothstep(.481,.513,y))*(1-scarf);
                            c*=1+textureFade*(.071*pull-.22*throat*roll+chest*(placket-.43*underKnot)-.45*shadow);
                        }
                    }
                }
                if(fabric && close)
                {
                    // Change the grain direction where the lapel folds back.
                    float2 uv=(i.local.xy+float2(.41,-.36)*i.local.z)*3.25;
                    if(lapel)uv.x=abs(uv.x)-.87*uv.y;
                    float3 weave=SAMPLE_TEXTURE2D(_Weave,sampler_Weave,uv).rgb;
                    float yarn=.052*Thread((uv.x-uv.y*.76)*512)+.026*Thread((uv.y+uv.x*.46)*731);
                    float grain=dot(weave,float3(.19,.4,.12))-.089;
                    c*=1+(.73*grain+yarn)*textureFade;
                    if(finish==7)
                    {
                        // The pressed leg breaks at the knee and again
                        // above the shoe. The front catches the tube light
                        // while the cloth on the outside forms a dark welt.
                        float3 p=i.local;
                        float side=abs(p.x);
                        if(_PalmShade.w>0)
                        {
                            float2 d=p.xy-_PalmShade.xy;
                            d.x-=d.y*_PalmShade.z;
                            d*=float2(25,13);
                            float contact=exp2(-dot(d,d))*smoothstep(.012,.08,p.z);
                            c*=1-.68*contact*_PalmShade.w;
                        }
                        float dart=abs(p.z)-.003+.015*p.y;
                        float crease=FoldLight(p.x+.003*sin(13*p.y),.0038);
                        float welt=FoldLight(dart,.0026)*smoothstep(.042,.063,side);
                        float heel=p.y+.334-.12*p.x+.13*p.z;
                        float gather=FoldLight(heel,.009)+.76*FoldLight(-heel-.022+.29*p.x,.006);
                        float press=smoothstep(.023,.071,p.z);
                        c*=1+textureFade*(.94*crease*press+.8*welt+.83*gather);
                    }
                    if(finish==9)
                    {
                        float2 p=i.local.xy;
                        // Pressed cloth puckers slightly where it meets
                        // the sleeve. Follow the slope of each shoulder.
                        float seam=abs(p.x)-.177+.37*(p.y-.439)-.13*i.local.z;
                        float cap=smoothstep(.34,.431,p.y)*(1-smoothstep(.468,.503,p.y));
                        float stitch=exp2(-seam*seam*420000);
                        float lip=exp2(-(seam+.003)*(seam+.003)*251000);
                        c*=1+cap*textureFade*(.102*lip-.24*stitch);
                        // Shallow drag lines fan down from the sleeve head.
                        // Keep a broad dark return under the turned lapel.
                        float u=abs(p.x);
                        float slack=smoothstep(.107,.185,u)*(1-smoothstep(.19,.226,u));
                        float tension=p.y-.37+.68*(u-.17)+.095*p.x;
                        float fold=Thread(169*tension)*exp2(-abs(tension)*17);
                        float lapelEdge=u-(.035+.50*(p.y-.24));
                        float returnShade=exp2(-lapelEdge*lapelEdge*6900)*smoothstep(.206,.338,p.y)*
                            (1-smoothstep(.39,.482,p.y));
                        c*=1+textureFade*(slack*.147*fold-(lapel?0:.34)*returnShade);
                        // Diagonal tension folds run from the fastening
                        // towards the side seam. The rising thigh compresses
                        // its side of the coat as a walker steps or sits.
                        if(_Elbow.w==0)
                        {
                            float sideLift=saturate((_Hem.x+_Hem.y*clamp(p.x*9,-1,1))*8);
                            float offset=p.y-.166+.018*_Hem.w*sign(p.x);
                            float pull=offset+.35*u-.088*sideLift*(1-u*3.5);
                            float load=FoldLight(pull,.009)+.74*FoldLight(-offset+.48*u,.007);
                            float hip=p.y-.014-.077*sideLift+.17*u;
                            float foldOver=FoldLight(hip,.013)+.7*FoldLight(-hip+.044-.23*u,.009);
                            float front=smoothstep(.018,.115,i.local.z)*smoothstep(.012,.11,u);
                            float vent=FoldLight(p.x+.002*_Hem.w,.003)*(1-smoothstep(-.13,-.061,i.local.z));
                            c*=1+textureFade*(front*(.87*load+sideLift*foldOver)+.84*vent);
                        }
                        // Cut the front and sleeve along the bolt and the
                        // revers on the bias. Leave the original dye visible
                        // between fibres, including on the palest jacket.
                        float across=p.x+.14*i.local.z-.044*p.y;
                        float along=p.y-.095*i.local.z+.014*p.x;
                        if(lapel)
                        {
                            across=u*.81-.59*p.y;
                            along=u*.59+.81*p.y;
                        }
                        float nap=Thread(across*1860+along*1130);
                        if(_Pattern==0 || _Pattern==3)
                        {
                            // Two weights of chalk stripe with a thin shadow
                            // on one side. Fine yarn breaks up the highlight.
                            float phase=across*(_Pattern==0?468:356);
                            float chalk=pow(saturate(.5+.5*Thread(phase)),10);
                            float mate=pow(saturate(.5+.5*Thread(phase-.94)),13);
                            c*=1+textureFade*(.045*nap-.077*mate);
                            c+=float3(.022,.024,.026)*textureFade*(chalk*(1+.31*nap)+.39*mate);
                        }
                        else if(_Pattern==2)
                        {
                            // Unequal bands of wool over a small tattersall
                            // check. Separate the fine and coarse repeats.
                            float2 grid=float2(across,along)*160;
                            float2 field=float2(Thread(grid.x),Thread(grid.y));
                            float2 bars=pow(saturate(.5+.5*field),8);
                            float tick=Thread(4*grid.x)+Thread(4*grid.y);
                            c*=1+textureFade*(.054*(field.x+field.y)+.047*tick+.052*nap-
                                float3(.22,.29,.32)*(bars.x+bars.y));
                        }
                        else
                        {
                            // Each return of the twill slopes the opposite
                            // way. Fade the chevron before the yarn aliases.
                            float lane=across*91;
                            float tooth=abs(frac(lane)-.5)*2;
                            float reverse=Thread(along*1550+tooth*8.5);
                            float block=Thread(lane*6.283);
                            float fade=1-smoothstep(.10,.39,fwidth(lane));
                            float wool=_Pattern==5?.20:.13;
                            c*=1+textureFade*fade*(wool*reverse+.043*block+.033*nap);
                        }
                        float bend=p.y+.44*p.x-.16*i.local.z;
                        float elbow=1-smoothstep(.012,.092,abs(p.y+.265));
                        float cuff=1-smoothstep(.001,.004,abs(p.y+.501));
                        float crease=Thread(bend*208+1.15*sin(p.x*45));
                        float crook=dot(float3(p.x,0,i.local.z),Swing(_Elbow,float3(0,-1,0)));
                        float tensionShade=smoothstep(.004,.053,crook);
                        c*=1+((.095*crease-.32*tensionShade)*elbow-.17*cuff)*textureFade;
                        if(lapel)
                        {
                            float edge=.001*i.comb.x;
                            float tacking=exp2(-pow(abs(edge-.004)*920,2));
                            float cord=FoldLight(edge-.0016,.0016);
                            float thread=Thread(1310*p.y+520*u);
                            c*=1+textureFade*(.035+cord-.28*exp2(-edge*470)+tacking*(.17*thread-.16));
                        }
                    }
                }
                // The two bottom rows share height zero with the closing
                // fan. Their angles collapse into a single point under the
                // fringe. Carry neither the comb nor its sheen across it.
                float combWeight=hair && close?smoothstep(0,.014,abs(i.comb.y)):1;
                float spread=0,breaks=0,rootBounce=0,fibreLight=0;
                if(hair && close)
                {
                    // Follow the sculpted part and sweep from root to crown.
                    float a=i.comb.x,t=i.comb.y;
                    // Across a bob the comb courses turn almost vertically
                    // from brow to ear. On the folded underside the mesh
                    // angle then runs up the temple, painting crossbars.
                    // Comb across that edge in head space, keeping the
                    // crown, back and short sideburns in their own UVs.
                    float bob=(_Pattern==1 || _Pattern==4)?1:0;
                    float temple=bob*smoothstep(.044,.068,abs(i.local.x))*
                        smoothstep(-.05,.022,i.local.z)*(1-smoothstep(.044,.079,i.local.y))*
                        (1-smoothstep(.088,.34,t));
                    float ripple=sin(4*a+9*t+.7*sin(17*a-3*t));
                    // Fine strands on either side of the nape follow a
                    // shallow S-bend between the broader combed sections.
                    float rear=1-smoothstep(-.082,-.014,i.local.z);
                    float meander=sin(11*t+5*a+.74*ripple);
                    float comb=a+rear*(.010*meander+.004*sin(17*t+19*a))+.004*sin(19*a+t*8)+.006*sin(7*a-t*11)+.009*ripple;
                    // Offset neighbouring fibres by different amounts along
                    // the arc. Fine hairs cross the wide lock at its ends.
                    float drift=.005*sin(41*a+5*t)+.0028*sin(61*a-13*t);
                    float wisps=comb+drift+.035*sin(6*a)*t;
                    float loose=.5*Thread(267*wisps+10*t)+.5*Thread(504*wisps-14*t);
                    // Follow darker channels from the root into the curl,
                    // breaking up the wide, even reflection on the crown.
                    float furrow=Thread(36*comb+2.5*t)*.55+Thread(83*comb-t*5)*.45;
                    n=normalize(n+float3(n.z,0,-n.x)*.080*furrow*textureFade*combWeight);
                    // Long highlights follow the turn of a lock. Individual
                    // fibres separate into narrower groups toward the tips.
                    float ends=1-smoothstep(.03,.54,t);
                    float strand=comb+(.32+.68*ends)*drift+.002*sin(26*a+17*t);
                    float bank=Fibre(37*strand+1.32*t);
                    float tuft=Fibre(94*strand-1.75*t);
                    float filament=Fibre(217*strand+1.35*t);
                    float silkLine=Fibre(342*wisps-2.25*t);
                    float fibres=.26*bank+.35*tuft+.47*filament+.44*silkLine;
                    // Leave darker, irregular channels between sections.
                    // The broadest highlights survive a few metres away.
                    float silver=smoothstep(.068,.29,c.g);
                    float clumps=.13*Thread(23*comb-t*2)+.112*Thread(57*comb+3*t)+.07*furrow;
                    // White and dark fibres mix along the same line of
                    // growth, even where the broader lock catches a lamp.
                    clumps*=1-.58*silver;
                    // The lower courses tuck under the larger sweep.
                    // Fade the warm bounce into the shadow over the nape.
                    float undercut=1-smoothstep(-.067,.065,i.local.y);
                    float sweep=Thread(9*comb-6*t+.6*ripple);
                    c*=1+rear*(.138*sweep*combWeight-.43*undercut-.14*(1-smoothstep(.008,.21,t)));
                    fibres=lerp(fibres,.62*fibres+.13*Thread(512*comb-2*t),silver);
                    // Finer strands continue below the root and catch light
                    // over the temple. Avoid a black line across the fringe.
                    float tip=1-smoothstep(-.074,0,t);
                    float root=(1-tip)*(1-smoothstep(.01,.19,t));
                    // A few finer threads pick up reflected light at the
                    // edge of a dark clump. Keep the silver cut translucent.
                    float split=pow(saturate(.42+.34*filament+.31*tuft+.12*loose),4)*ends;
                    // Keep the folded underside dark. Its triangles converge
                    // on one point inside the head and have no comb direction.
                    float visible=combWeight*(1-smoothstep(.017,.065,fwidth(a)));
                    // Light through separated fibres at a short cut picks
                    // up warm skin reflected from the temples. Keep the
                    // cool silver sheen of grey hair across the part.
                    float nearBrow=smoothstep(.004,.042,i.local.z)*smoothstep(-.002,.031,i.local.y);
                    // The temple is less dense at the sideburn than
                    // across the forehead, especially on short cuts.
                    float temples=smoothstep(.043,.076,abs(i.local.x));
                    float breakUp=saturate(.50+.26*bank+.43*tuft+.39*filament+.14*loose);
                    // Vary how far the scalp shows up each lock. Keep
                    // the narrow tips below the hem dark against the face.
                    float sparse=(1-tip)*(1-smoothstep(-.014,.016+.102*breakUp,abs(t)));
                    // Let warm skin show between tapering groups over the
                    // brow. Keep the underside, side silhouette and nape
                    // dense. This surface stays opaque in the depth passes.
                    float widowsPeak=smoothstep(.026,.065,i.local.y);
                    float3 bounce=_SkinRed*float3(.64,.276,.153);
                    float coverage=nearBrow*(.27+.57*widowsPeak+.15*temples)*(1-.89*temple);
                    breaks=coverage*textureFade*sparse*(.14+.86*breakUp)*(1-.24*silver);
                    // Short hairs at the ear let patches of warm scalp
                    // show between the darker banks. Fade the effect up
                    // the cut and keep the ends of a long bob opaque.
                    float sideCut=temples*smoothstep(-.01,.025,i.local.y)*
                        (1-smoothstep(.044,.088,i.local.y))*(1-smoothstep(.057,.084,i.local.z));
                    float gaps=saturate(.43+.48*loose+.41*Thread(78*wisps+2*t)-.39*furrow);
                    float scalp=sideCut*(1-smoothstep(-.027,.204,t))*gaps*(1-.88*temple);
                    c=lerp(c,_SkinRed*float3(.58,.305,.185),scalp*textureFade*(.315+.19*silver));
                    // A few fine fibres split away from a bundle, then
                    // rejoin it. Use the same filtered detail in the
                    // pigment and the reflected strip of light.
                    float fine=Thread(1321*wisps-3*t)*.54+Thread(1869*strand+14*t)*.46;
                    // At the boundary small bundles separate, exposing
                    // different amounts of scalp. Sample in comb space,
                    // so that the pattern follows the head during a turn.
                    float border=1-smoothstep(.008,.134,abs(t));
                    float patch=saturate(.53+.29*furrow+.26*loose+.34*fine+.27*tuft);
                    // Bounce from the scalp peaks where the comb folds under
                    // the part. Fade along the fibres, including short stubble
                    // at narrow temples where the face meets the cut.
                    float fringe=smoothstep(.022,.056,i.local.y)*smoothstep(.008,.053,i.local.z);
                    float thin=1-smoothstep(.006,.043+.084*patch,abs(t));
                    rootBounce=fringe*textureFade*thin*(1-.81*temple)*(.14+.49*silver+.21*patch);
                    float rootLight=temples*border*textureFade*(1-.94*temple)*
                        smoothstep(-.018,.034,i.local.y)*(1-smoothstep(.063,.098,i.local.y))*
                        smoothstep(-.038,.017,i.local.z);
                    float3 undercoat=_SkinRed*float3(.54,.239,.128);
                    c=lerp(c,undercoat,rootLight*(.24+.65*patch));
                    breaks=max(breaks,rootLight*patch*.66);
                    float section=.61*Thread(14*comb+3*t)+.39*Thread(29*comb-4*t);
                    float contrast=.71*fibres+.38*clumps+.12*section+.42*fine+.23*loose;
                    // Blend the two directions after filtering. Blending
                    // phase instead would create whorls along the seam.
                    float fall=abs(i.local.x)-.47*i.local.z+.17*i.local.y+.0013*sin(69*i.local.y);
                    float wall=bob>0?.52*Fibre(699*fall)+.34*Fibre(1327*fall)+.12*Thread(1181*fall):0;
                    contrast=lerp(contrast,wall,temple);
                    fibreLight=lerp(.31*tuft+.46*filament+.54*silkLine+.47*fine,wall,temple);
                    fibreLight*=visible*textureFade;
                    c*=max(.19,1+(contrast*visible-.21*root+.15*tip)*textureFade);
                    c+=visible*textureFade*split*lerp(float3(.033,.024,.02),float3(.13,.12,.105),silver);
                    // The rolled underside sees less light than the
                    // exposed scalp. Suppress the pale band under dark
                    // fringes without removing the scattered silver hairs.
                    float shadow=fringe*(1-.86*silver)*smoothstep(.018,.053,i.local.z);
                    c=lerp(c,bounce,saturate(breaks+.45*rootBounce*(1-breaks))*(1-.46*shadow));
                    spread=(.081*bank+.059*tuft+.043*filament)*visible*textureFade*(1-.73*temple);
                }
                float catchlight=0,faceGloss=.01,tearFilm=0;
                if(face)
                {
                    float3 p=i.local;
                    float jaw=smoothstep(.018,.097,-p.y);
                    float cheek=1-smoothstep(.048-.022*jaw,.066-.019*jaw,abs(p.x));
                    float chin=smoothstep(-.099,-.076,p.y);
                    // Fade along the curve of the temples, well above the
                    // brows. Preserve forehead texture under the part.
                    float brow=1-smoothstep(.046,.078,p.y+.18*abs(p.x));
                    float opacity=smoothstep(.024,.056,p.z)*cheek*chin*brow;
                    float2 uv=i.comb;
                    float2 eye=float2(p.x-sign(p.x)*_Orbit.x,p.y-.018);
                    float outward=eye.x*sign(p.x);
                    float tilt=_Orbit.y*outward*(1-smoothstep(.003,.019,abs(outward)));
                    eye.y-=tilt;
                    // Follow the tilted opening in the undeformed lid UVs.
                    // A closing eyelid reflects like skin, even on the far LOD.
                    float2 aperture=eye/float2(.013,max(_Orbit.z,.001));
                    float radiusSq=dot(aperture,aperture);
                    if(p.z>.053)tearFilm=(1-smoothstep(.62,1.17,radiusSq))*(1-_Gaze.z);
                    if(close && p.z>.053 && _Studio<.5)
                    {
                        // The atlas runs right to left, at about three texels
                        // per millimetre. Anchor the lids and both canthi.
                        float2 r=eye*float2(70,140);
                        float mask=(1-smoothstep(.19,1,dot(r,r)))*(1-_Gaze.z)*textureFade;
                        float2 shift=_Gaze.xy*float2(.00225,.00146);
                        uv+=shift*float2(2,-3)*mask;
                        // Model the convex tear film in head space. Its
                        // reflected highlight travels across the iris as we
                        // walk past. The brow clips it when the eye closes.
                        float3 look=TransformWorldToObjectDir(v);
                        float2 glint=shift+.0047*look.xy+float2(-.0013,.00155);
                        float2 size=float2(.00152,.00051);
                        float2 pixel=fwidth(eye);
                        float2 width=max(size,pixel*.66);
                        float2 d=(eye-glint)/width;
                        // Conserve the area of the reflected tube when one
                        // axis falls below a pixel. A faint broad reflection
                        // surrounds its bright core on the curved cornea.
                        float anti=(size.x*size.y)/(width.x*width.y);
                        float halo=exp2(-.25*dot(d,d));
                        float core=halo*halo;
                        float lit=smoothstep(.02,.33,1-radiusSq)*smoothstep(.04,.44,look.z);
                        float lid=eye.y+_Orbit.z-.003*aperture.x*aperture.x;
                        float band=.00052+fwidth(lid);
                        float wetEdge=(1-smoothstep(.00011,band,abs(lid)))*(.00052/band);
                        catchlight=((1.36*core*core+.08*halo)*anti*lit+
                            .23*wetEdge*saturate(1-aperture.x*aperture.x))*textureFade*(1-_Gaze.z);
                    }
                    // Keep the small pigment variations of the original
                    // atlas up close. Return to normal mips with distance.
                    // The upper forehead has a lower texel density. Blend
                    // the fine colour detail out before it stretches.
                    float bias=close?(-.46+1.62*smoothstep(.044,.065,p.y))*textureFade:0;
                    float3 map=SAMPLE_TEXTURE2D_BIAS(_Faces,sampler_Faces,uv,bias).rgb;
                    // Carry the baked contact under this specific cut
                    // through the portrait as well. The relative value
                    // keeps the effect consistent across complexions.
                    float contact=saturate(1-c.r/max(.001,_SkinRed));
                    contact*=smoothstep(.036,.058,p.y)*smoothstep(.03,.067,p.z);
                    if(close)
                    {
                        // Scattered roots over the brow and short sideburns
                        // inherit this cut's contact mask. Never darken eyes.
                        float u=p.x+.38*p.y+.002*sin(105*p.x+23*p.y);
                        float roots=.55*Thread(1980*u)+.45*Thread(3360*u+64*p.y);
                        float feather=smoothstep(.025,.19,contact)*(1-smoothstep(.19,.3,contact));
                        contact+=.145*textureFade*feather*pow(saturate(.52+.48*roots),3);
                    }
                    map*=1-contact*float3(.65,.77,.84);
                    c=lerp(c,map*float3(1.072,1.042,1.004),opacity);
                    if(close && p.y>.009 && p.z>.001)
                    {
                        // Fine roots continue onto the actual temple, including
                        // the exposed side under a pair of glasses. The contact
                        // field is measured against this passenger's haircut.
                        float front=smoothstep(.027,.053,p.y);
                        float side=smoothstep(.050,.072,abs(p.x))*smoothstep(.009,.026,p.y);
                        float density=smoothstep(.32,.96,i.groom.x)*max(side,front)*textureFade;
                        float azimuth=atan2(p.x*1.28,p.z+.008);
                        float path=azimuth-.16*i.groom.y*i.groom.x+.009*sin(24*azimuth-255*p.y);
                        float locks=Fibre(93*path+.04*sin(530*p.y));
                        float hairs=Thread(867*path-37*p.y)*.46+Thread(1302*path+29*p.y)*.54;
                        float strands=smoothstep(-.49,.94,hairs+.57*locks);
                        float3 pigment=lerp(float3(.019,.012,.009),float3(.27,.244,.221),i.groom.z);
                        c=lerp(c,pigment,density*(.23+.45*strands));
                    }
                    if(close && p.z>.053 && abs(eye.x)<.018 && abs(eye.y)<.01)
                    {
                        // Keep the original pupil and iris colour. Vary its
                        // optical density through the rim, radial fibres and
                        // the upper lid's shadow. Soften subpixel details.
                        float2 iris=eye-_Gaze.xy*float2(.00225,.00146);
                        float r=length(iris)/_Orbit.w;
                        float irisFade=textureFade*tearFilm*
                            (1-smoothstep(.18,.62,fwidth(r)));
                        float rim=1-smoothstep(.02,.15+fwidth(r),abs(r-.88));
                        float irisRing=smoothstep(.35,.58,r)*(1-smoothstep(.62,.94,r));
                        float radial=Thread(26*atan2(iris.y,iris.x+.000001)+r*3);
                        float pupil=1-smoothstep(.32,.53,r);
                        float lower=saturate(.42-aperture.y);
                        c*=1-irisFade*(.43*rim+.53*pupil+.22*saturate(aperture.y));
                        c+=float3(.036,.017,.007)*irisRing*irisFade*lower*(1+.41*radial);
                    }
                    if(close)
                    {
                        // Carry this passenger's own skin grain around the
                        // jaw and temples. The central cheek on either side
                        // of each tile stays clear of the hair, eye and lip.
                        // Subtract the low-frequency lighting already baked
                        // into the portrait before applying it to the side.
                        float2 surface=float2(abs(p.x)-.84*p.z,p.y+.12*p.z);
                        float2 pos=surface*float2(18,15)+.014*sin(106*surface.yx);
                        float2 folded=abs(4*frac(pos)-2)-1;
                        float2 tile=float2(fmod(_Pattern,3),floor(_Pattern/3));
                        float2 patch=float2(256-sign(p.x)*142,262)+float2(39,44)*folded;
                        float2 sampleUV=(tile*512+patch)/float2(1536,1024);
                        sampleUV.y=1-sampleUV.y;
                        float3 fine=SAMPLE_TEXTURE2D_BIAS(_Faces,sampler_Faces,sampleUV,-.35).rgb;
                        float3 base=SAMPLE_TEXTURE2D_LOD(_Faces,sampler_Faces,sampleUV,2.15).rgb;
                        float3 variation=clamp((fine-base)/max(base,.055),-.42,.36);
                        float outside=(1-opacity)*smoothstep(-.041,.033,p.z);
                        float flush=smoothstep(.01,.062,p.z)*(1-smoothstep(.015,.042,p.y));
                        float mouth=smoothstep(-.09,-.07,p.y)*(1-smoothstep(-.045,-.01,p.y));
                        float stubble=_Pattern==0||_Pattern==2||_Pattern==5?.15:.024;
                        float sideSkin=smoothstep(.034,.065,abs(p.x));
                        c*=1+textureFade*(outside*.54*variation+sideSkin*(
                            flush*float3(.106,.025,.016)-mouth*stubble*float3(1,.79,.58)));
                    }
                    // The nose and the lip catch narrow highlights. Let
                    // the cheeks stay matte, including at grazing angles.
                    float nose=(1-smoothstep(.005,.019,abs(p.x)))*(1-smoothstep(.014,.035,abs(p.y)));
                    float2 lip=float2(p.x,p.y+.053)*float2(54,320);
                    faceGloss+=opacity*(.013*nose+.018*exp2(-dot(lip,lip)));
                    // Soft contact beneath the fringe, cheek and eye socket.
                    float fringe=smoothstep(.036,.089,p.y+.29*abs(p.x));
                    float temple=smoothstep(.045,.084,abs(p.x))*smoothstep(-.054,.028,p.y);
                    float2 socket=eye*float2(41,74);
                    // The actual hairline casts a baked contact shadow on
                    // the skin beyond the atlas. Ease into it at the temples.
                    float shade=.22*fringe+.15*temple+.19*exp2(-dot(socket,socket));
                    if(close)
                    {
                        // Thin shadow from the upper lid and soft occlusion
                        // in the new nostril recesses and below the lower lip.
                        float2 wing=float2(abs(p.x)-.009,p.y+.023)*float2(192,269);
                        float2 fold=float2(p.x,p.y+.061)*float2(67,188);
                        float2 lash=(eye-float2(0,.004))*float2(91,367);
                        shade+=textureFade*(.32*exp2(-dot(wing,wing))+.18*exp2(-dot(fold,fold))
                            +.2*exp2(-dot(lash,lash))*(1-_Gaze.z));
                        // A narrow lid fold and the shallow shadow under
                        // the eye follow the drop of the upper eyelid.
                        float open=1-_Gaze.z;
                        float drop=.0015*saturate(-_Gaze.y);
                        float arc=eye.y-.007+drop+.003*pow(min(1,abs(eye.x)*75),2);
                        float crease=1-smoothstep(.0003,.0015+fwidth(arc),abs(arc));
                        float2 under=float2(eye.x,eye.y+.009)*float2(76,209);
                        shade+=textureFade*open*(.152*crease*(1-smoothstep(.006,.014,abs(eye.x)))
                            +.072*exp2(-dot(under,under)));
                        // Contact on the skin behind the ear, in the head's
                        // own frame. Follow the backward lean of the upper
                        // rim. Fade the shadow into the cheek at the front.
                        float size=_Pattern==3?1.065:(_Pattern==1||_Pattern==4?.91:1);
                        float2 pinna=float2(.001-p.z,-p.y-.009)/size;
                        pinna.x+=.19*pinna.y;
                        float2 reach=pinna*float2(49,29);
                        float contactEar=(1-smoothstep(.65,1.56,dot(reach,reach)))*
                            smoothstep(-.015,.004,pinna.x)*smoothstep(.044,.068,abs(p.x));
                        c*=1-textureFade*contactEar*float3(.35,.42,.46);
                    }
                    c*=1-float3(.9,1,1.04)*shade*smoothstep(.006,.046,p.z);
                    // Let the coloured return from the neck reach up
                    // under the rear of the jaw, where the two meet.
                    float underEar=1-smoothstep(-.011,.059,p.z);
                    c*=1-(.235-.128*underEar)*jaw;
                }
                if(skin && close)
                {
                    if(finish==8 && i.local.y<-.264 && abs(i.comb.y)>.9 && abs(i.comb.x)<1)
                    {
                        // Palm creases and a shallow web at the base of
                        // the thumb. Keep these off the back of the hand.
                        float u=i.local.z;
                        float h=-i.local.y;
                        float pad=h-.284-.12*u-10*u*u;
                        float head=h-.317-.09*u+4*u*u;
                        float life=h-.300+.36*u+17*u*u;
                        float wide=.0007+.56*fwidth(h);
                        float lines=.14*exp2(-pow(abs(head)/wide,2))
                            +.11*exp2(-pow(abs(life)/wide,2))+.09*exp2(-pow(abs(pad)/wide,2));
                        float palm=smoothstep(.002,.016,-i.local.x*i.comb.y);
                        float edge=smoothstep(.267,.28,h)*(1-smoothstep(.319,.331,h));
                        // Low relief of the four extensor tendons and
                        // the shallow valleys across the metacarpals.
                        float span=saturate((h-.264)*16);
                        float rays=(u-.003)*(.72+.28*span);
                        float tendon=.5+.5*cos((rays-.008)*322);
                        float joint=smoothstep(.303,.327,h);
                        float back=smoothstep(.004,.016,i.local.x*i.comb.y);
                        float flush=joint*back*tendon;
                        c*=1+edge*textureFade*(back*(.135*tendon-.074)-lines*palm);
                        c*=1+float3(.065,-.022,-.046)*flush*textureFade;
                    }
                    if(finish==8 && abs(i.comb.x)>=1 && abs(i.comb.x)<4.5)
                    {
                        // Curved flexion creases stay on the finger pads
                        // through the wave and the relaxed return swing.
                        float d=abs(i.comb.x);
                        float end=d<1.5?.393:d<2.5?.399:d<3.5?.392:.377;
                        end-=(i.comb.y/(.015+.006*(d-1))-1)*.019;
                        float u=i.local.z-(.031-.0195*(d-1));
                        float h=end+i.local.y+u*.09;
                        float pad=i.local.x*sign(i.comb.x)-.004+
                            .22*i.comb.y*(1-smoothstep(.020,.044,h));
                        float w=.00061+.51*fwidth(h);
                        float fold=exp2(-pow((abs(h-.030+19*u*u))/w,2))
                            +.7*exp2(-pow((abs(h-.013+12*u*u))/w,2));
                        float back=smoothstep(-.006,.005,pad);
                        float edge=h-.033+11*u*u;
                        float knuckle=exp2(-abs(edge)*193);
                        float wrinkle=exp2(-abs(edge-.002)*1080)+.6*exp2(-abs(edge+.002)*1310);
                        c*=1-textureFade*(.26*fold*(1-back)+.14*wrinkle*back);
                        c*=1+float3(.065,-.039,-.052)*knuckle*back*textureFade;
                    }
                    if(finish==8 && abs(i.local.x)>.065 && abs(i.local.y)<.05 && _Orbit.x>0)
                    {
                        // The coordinates on the pinna follow its folds.
                        // Shadow the arch and canal, leave a thin warm edge.
                        float2 ear=i.comb*2-1;
                        float radius=length(ear);
                        float2 canal=(ear+float2(.29,.19))*float2(5.8,8.5);
                        float hollow=exp2(-dot(canal,canal));
                        float sidewall=smoothstep(-.78,-.1,ear.x);
                        float upper=smoothstep(-.68,.04,ear.y);
                        // Recess the scapha behind the turned outer rim.
                        // The two branches of the inner ridge enclose a
                        // shallow triangular hollow just above the bowl.
                        float roll=FoldLight(.88-radius,.076);
                        float inner=ear.x-.34+1.13*ear.y*ear.y+.16*ear.y;
                        float stem=FoldLight(-inner,.119)*(1-smoothstep(.31,.59,abs(ear.y)));
                        float fork=FoldLight(.27-.24*ear.x-ear.y,.071)*
                            smoothstep(-.51,-.2,ear.x)*(1-smoothstep(.08,.34,ear.x));
                        float lobe=FoldLight(-.438+.29*ear.x-ear.y,.079)*(1-smoothstep(.14,.41,abs(ear.x)));
                        float2 pit=(ear-float2(-.04,.47))*float2(4.7,7.5);
                        float relief=1.95*roll*upper+1.43*stem+1.74*fork+1.1*lobe-.29*exp2(-dot(pit,pit));
                        // The root crosses the bowl, ending just above
                        // the tragus. Keep the thin notch under its tip.
                        float root=FoldLight(.038-.21*ear.x+.47*ear.x*ear.x-ear.y,.062);
                        root*=smoothstep(-.85,-.47,ear.x)*(1-smoothstep(-.23,.08,ear.x));
                        float2 flap=(ear+float2(.49,.16))*float2(6.9,8.1);
                        float2 notch=(ear+float2(.32,.41))*float2(8.3,10);
                        float detail=1.77*root+.43*exp2(-dot(flap,flap))-.48*exp2(-dot(notch,notch));
                        // Let the rear roll merge into the temple. A
                        // second painted groove on this return used to
                        // read as a dark seam beside the cheek.
                        float frontFade=smoothstep(-.98,-.58,ear.x);
                        relief*=frontFade;
                        float warm=smoothstep(.76,.99,radius)*frontFade;
                        float detailFade=1-smoothstep(.075,.27,fwidth(ear.x)+fwidth(ear.y));
                        float arch=smoothstep(-.45,.14,ear.y)*(1-smoothstep(.57,.84,radius));
                        float reliefLight=relief*sidewall+detail-.65*hollow;
                        c*=1+textureFade*(max(-.85,reliefLight)*detailFade+
                            float3(.13,.011,-.038)*warm-float3(.09,.19,.23)*arch);
                    }
                    // Subtle local mottling and fine pores, fixed to the skin.
                    float2 p=(i.local.xy+i.local.z*float2(.76,-.38));
                    float2 grid=p*float2(621,737)+.19;
                    float2 cell=frac(grid)-.5;
                    float pores=saturate(1-6*dot(cell,cell));
                    if(face)
                    {
                        // Break up the regular rows visible at the temples.
                        // The pore stays inside its cell as the head turns.
                        float2 seed=frac(floor(grid)*float2(.1031,.1137));
                        seed+=dot(seed,seed.yx+19.19);
                        cell-=.46*(frac(seed*float2(11.17,7.13))-.5);
                        pores=saturate(1-15*dot(cell,cell))*(1-tearFilm);
                    }
                    float warmth=sin(p.x*297+sin(523*p.y))*sin(316*p.y-397*p.x);
                    float footprint=max(fwidth(p.x),fwidth(p.y));
                    // Keep pore and pigment variation out of distant faces.
                    c*=1+textureFade*(warmth*float3(.011,.019,.024)*(1-smoothstep(.001,.0045,footprint))
                        -.045*pores*(1-smoothstep(.0004,.0011,footprint)));
                }
                float3 key=normalize(float3(.61,.83,.66));
                float3 fill=normalize(float3(-.93,.38,.32));
                float3 side=normalize(float3(-.54,.73,-.93));
                // Sample the same local fluorescent sources as the platform.
                // Fade at the edge of the slab and above the stair opening.
                // Inside the train and in portraits retain their own lighting.
                float deckMix=0;
                float3 room=0;
                if(_DeckExtent.x>0 && _ShowaDetail>=1 && _Studio<.5)
                {
                    float3 at=mul(_DeckSpace,float4(i.world,1)).xyz;
                    if(abs(at.x-_DeckExtent.z)<abs(at.x))at.x-=_DeckExtent.z;
                    float2 edge=_DeckExtent.xy-abs(at.xz);
                    deckMix=smoothstep(-.08,.44,min(edge.x,edge.y))*
                        (1-smoothstep(2.12,_DeckExtent.w,at.y))*smoothstep(-.28,0,at.y);
                    if(deckMix>0)
                    {
                        float2 uv=(at.xz-_DeckUV.xy)*_DeckUV.zw;
                        float4 field=SAMPLE_TEXTURE2D_LOD(_DeckTubes,sampler_DeckTubes,uv,0);
                        float2 tilt=clamp((field.gb*2-field.rr)/max(.045,field.r),-.85,.85);
                        float3 tube=normalize(float3(tilt.x,lerp(.91,.53,saturate(.56*at.y)),tilt.y));
                        float3 direction=mul(tube,(float3x3)_DeckSpace);
                        key=normalize(lerp(key,direction,deckMix));
                        float incidence=saturate((dot(n,direction)+.28)/1.28);
                        float strength=min(field.r,.73);
                        // Warm bounce from terrazzo, cooler skylight from the
                        // enamel walls. A broad highlight rolls over the coat.
                        float3 bounce=lerp(float3(.30,.233,.195),float3(.22,.279,.30),n.y*.5+.5);
                        room=bounce+float3(.941,1.016,.978)*strength*(.64+1.81*incidence);
                        room+=float3(.082,.087,.09)*saturate(at.y*.61);
                    }
                }
                // The car's two rows of tubes run along Z. Integrate the
                // broad direct contribution in the transverse section, then
                // fade the small gaps between tubes as the receiver gets
                // further from the ceiling. Carried on the same moving frame
                // as the seat, including in the platform reflection.
                float cabinMix=0;
                float3 cabinLight=0;
                if(_RiderTubes.x>0 && _ShowaDetail>=2 && _Studio<.5)
                {
                    float3 at=mul(_RiderSpace,float4(i.world,1)).xyz;
                    float end=min(at.z-_RiderTubes.y,_RiderTubes.z-at.z);
                    cabinMix=(1-smoothstep(1.24,1.51,abs(at.x)))*smoothstep(.02,.34,end)*
                        smoothstep(-.08,.02,at.y)*(1-smoothstep(2.21,2.33,at.y));
                    if(cabinMix>0)
                    {
                        float3 across=mul((float3x3)_RiderSpace,n);
                        float dy=max(.08,2.291-at.y);
                        float2 dx=float2(-.766,.766)-at.x;
                        float2 inv=rsqrt(dx*dx+dy*dy+.034);
                        float2 reach=dy*inv;
                        float2 lambert=saturate(((dx*across.x+dy*across.y)*inv+.19)/1.19);
                        float2 diffuse=reach*(.12+.50*lambert);
                        float gap=abs(frac(at.z/_RiderTubes.x+.5)-.5)*_RiderTubes.x;
                        float seam=1-.145*exp2(-8*gap*gap/(dy*dy+.06))/(1+dy);
                        float3 bounce=lerp(float3(.16,.139,.12),float3(.28,.303,.30),across.y*.5+.5);
                        // Soft fill from the opposite wall, with a cooler
                        // second source at window height on open-air tracks.
                        float sideFill=1-saturate(across.x*at.x);
                        bounce+=float3(.105,.118,.127)*sideFill;
                        bounce+=float3(.24,.29,.35)*_Day*_RiderTubes.w*abs(across.x)*smoothstep(.36,1.36,at.y);
                        cabinLight=bounce+float3(1.04,1,.893)*(diffuse.x+diffuse.y)*seam;
                        cabinLight*=lerp(.60,1,smoothstep(.025,.68,at.y));
                        // A long source has a continuous highlight along Z.
                        float3 eye=mul((float3x3)_RiderSpace,v);
                        float2 weights=inv*inv;
                        float slope=dot(dx,weights)/(weights.x+weights.y);
                        float3 dominant=normalize(float3(slope,dy,-eye.z*.42));
                        key=normalize(lerp(key,mul(dominant,(float3x3)_RiderSpace),cabinMix));
                    }
                }
                float k=dot(n,key);
                float wrap=skin?.31:.10;
                float diffuse=saturate((k+wrap)/(1+wrap));
                float3 ambient=lerp(float3(.183,.153,.14),float3(.37,.443,.49),n.y*.5+.5);
                float3 fluorescent=ambient+float3(.77,.743,.68)*diffuse+
                    float3(.16,.209,.26)*saturate(dot(n,fill));
                float3 softbox=ambient*.53+float3(1.26,1.12,.99)*diffuse+
                    float3(.25,.29,.34)*saturate(dot(n,fill))+float3(.44,.53,.59)*saturate(dot(n,side));
                float rim=pow(1-saturate(dot(v,n)),3.0);
                float3 h=normalize(v+key);
                bool shoe=_Ankle.w!=0 && finish==0;
                float spec=pow(saturate(dot(n,h)),finish==3?58:shoe?37:face?34+40*tearFilm:skin?22:14);
                float3 light;
                float occlusion=1;
                if(_Studio>.5)light=softbox*.88;
                else
                {
                    Light sun=GetMainLight(TransformWorldToShadowCoord(i.world));
                    float3 exterior=ambient*(.31+.92*_Day)+sun.color*(saturate(dot(n,sun.direction))*sun.shadowAttenuation);
                    light=lerp(lerp(exterior,fluorescent,_PassengerInside),room,deckMix);
                    light=lerp(light,cabinLight,cabinMix);
                    #if defined(_SCREEN_SPACE_OCCLUSION)
                    occlusion=GetScreenSpaceAmbientOcclusion(GetNormalizedScreenSpaceUV(i.clip)).indirectAmbientOcclusion;
                    #endif
                }
                if(face)
                {
                    // Skin scatters warm light into the shadow side of the
                    // face. Preserve contrast around the brow and jaw.
                    float3 fillColour=float3(.88,.796,.733);
                    light=lerp(light,(_Studio>.5?float3(.99,.965,.95):fillColour),_Studio>.5?.25:.12);
                    float soft=textureFade*saturate(.55-.5*k)*smoothstep(-.107,-.025,i.local.y);
                    light+=soft*float3(.098,.048,.036);
                }
                float3 col=c*light;
                if(face && close && _Lenses.x>0 && abs(i.local.y-.016)<.045)
                    col=RimShadow(col,i,key,textureFade);
                // Polished leather above the matte sole, with the uppers
                // darkened beneath the trouser hem.
                float polish=shoe?smoothstep(-.439,-.425,i.local.y):0;
                if(shoe)col*=.72+.28*smoothstep(.045,.13,i.local.z);
                float gleam=finish==3?.39:fabric?.008:face?lerp(faceGloss,.069,tearFilm):skin?.024:hair?.004:silk?.038:shirt?.009:.018+.113*polish;
                col+=(spec*gleam+rim*(fabric?.017:hair?.009:face?.016:skin?.035:.039)+.38*catchlight)*light;
                if(fabric && close)
                {
                    // Broad grazing sheen on brushed wool. The nap changes
                    // direction where the lapel turns and the elbow folds.
                    float grazing=1-saturate(dot(v,n));
                    float nap=grazing*grazing*(.27+.73*saturate(.28+k));
                    col+=light*(.017+sqrt(max(c,0))*.096)*nap*textureFade*(lapel?1.28:1);
                }
                // The projecting chin cuts the strip light off at the
                // collar. Carry the penumbra down the shirt and lapels.
                if(i.local.y>.33 && i.local.y<.61 && _Studio<.5)
                {
                    float2 collar=(i.local.xy-float2(0,.546))*float2(8.6,8);
                    col*=1-.54*exp2(-dot(collar,collar))*smoothstep(-.08,.05,i.local.z);
                }
                if(hair)
                {
                    // Strand direction follows the swept locks, including
                    // around the temples. Differentiate across the part to
                    // find a line of constant comb angle in the surface.
                    float sheen=pow(saturate(dot(n,h)),7);
                    if(close)
                    {
                        float a=i.comb.x;
                        float3 along=ddx(i.world)*ddy(a)-ddy(i.world)*ddx(a);
                        // A continuous tangent carries the same highlight
                        // across adjacent facets. Use the actual comb as
                        // it turns over the crown and at the parting.
                        // Prefer the centred, per-lock direction on the main
                        // cut. Extra flyaways retain their own UV derivative.
                        float3 flow=TransformObjectToWorldDir(i.groom,false);
                        float3 derivative=SafeNormalize(along-n*dot(along,n));
                        float3 tangent=SafeNormalize(flow-n*dot(flow,n));
                        float3 axis=TransformObjectToWorldDir(float3(0,1,0));
                        derivative*=dot(derivative,axis)<0?-1:1;
                        tangent=lerp(derivative,tangent,smoothstep(.04,.62,dot(flow,flow)));
                        float3 upright=axis-n*dot(axis,n);
                        upright*=dot(upright,tangent)<0?-1:1;
                        float3 strand=SafeNormalize(tangent+.8*upright);
                        float longitudinal=dot(strand,h)+spread+.043*fibreLight;
                        float alignment=saturate(1-longitudinal*longitudinal);
                        // The overhead strip is reflected in narrow groups
                        // of fibres. A smoother, warmer return sits behind
                        // the bright band where light passes through hair.
                        float band=pow(alignment,37)*smoothstep(.05,.62,dot(n,h));
                        float wave=saturate(.72+.13*Thread(39*a-3*i.comb.y)+2.3*spread);
                        float valid=combWeight*saturate(dot(strand,strand))*(1-smoothstep(.027,.12,fwidth(a)));
                        float glint=clamp(1+.86*fibreLight,.22,2);
                        sheen=lerp(sheen,(.91*band*glint+.17*sheen)*wave,valid*textureFade);
                        float glow=pow(saturate(1-(longitudinal-.16)*(longitudinal-.16)),12)
                            *saturate(k+.35)*valid*textureFade;
                        col+=light*glow*wave*c*float3(.46,.31,.21)*(1-breaks);
                        // Backlit hairs at the outline pick up the cool
                        // ceiling fill. Keep the effect off the underside
                        // and let it fade as the fibres become subpixel.
                        float scatter=rim*saturate(.32+.68*n.y-.36*k)*max(0,.36+fibreLight);
                        col+=light*float3(.026,.03,.034)*scatter*valid*textureFade*(1-breaks);
                    }
                    // A grey forelock is partly backlit where it folds
                    // toward the brow. Keep the brighter edge off the nape.
                    float edge=(1-smoothstep(.032,.114,abs(i.comb.y)))*smoothstep(.050,.084,i.local.z);
                    col+=light*(.066+.176*c)*sheen*lerp(.2,1,combWeight)*(1-breaks);
                    float pale=edge*textureFade*smoothstep(.042,.21,c.g);
                    occlusion=lerp(occlusion,1,max(.6*pale,rootBounce));
                    col+=rootBounce*_SkinRed*float3(.081,.043,.021);
                    col+=c*(light*(.18*edge*textureFade)+float3(.21,.186,.16)*pale);
                }
                if(skin)
                {
                    // Warmth at the light boundary follows the underlying
                    // pigment. Preserve the shadows in nostrils and folds.
                    float3 scatter=face?c*light*float3(.073,.038,.026):float3(.042,.009,.005);
                    col+=scatter*saturate(1-abs(k)*1.6);
                    // The jaw casts a soft shadow across the neck.
                    float jawShade=smoothstep(.46,.56,i.local.y);
                    // The back of the neck receives cool skylight below the
                    // haircut. The shadow is strongest under the chin.
                    col*=1-jawShade*(.12+.24*smoothstep(-.036,.06,i.local.z));
                    if(i.local.y>.50 && close)
                    {
                        // The hair overhang and collar shade opposite ends
                        // of the neck. Leave a soft return over the tendon.
                        float3 p=i.local;
                        float rear=1-smoothstep(-.041,.019,p.z);
                        float front=smoothstep(.002,.061,p.z);
                        // Measure clearance below the moving jaw in head
                        // space. A turn shifts the shadow to the leading side.
                        float3 under=Swing(float4(-_Neck.xyz,_Neck.w),p-float3(0,.647,.037));
                        float edge=-.088-.46*under.z+.17*abs(under.x);
                        float contact=smoothstep(edge-.037,edge+.006,under.y);
                        // The curved underside of the jaw shades the side
                        // of the neck well before the throat. Fade the
                        // shadow under the ear into the cooler nape.
                        float cheek=smoothstep(-.085,-.024,under.z);
                        float throat=smoothstep(-.009,.049,under.z);
                        // Follow the height of the actual turned-up collar.
                        // The scarf sits a little higher on the right side.
                        float stand=.553-.039*front*front;
                        if(_Pattern==1||_Pattern==4)stand+=.001+.005*p.x/.055;
                        float rim=exp2(-abs(p.y-stand)*130);
                        float nape=smoothstep(.556,.616,p.y);
                        float tendon=p.z-.05+.42*(p.y-.559);
                        float groove=exp2(-tendon*tendon*5400);
                        float sideNeck=smoothstep(.021,.044,abs(p.x));
                        float shade=.53*contact*cheek+.22*nape+.13*rear;
                        float muscle=.17*groove-.13*exp2(-abs(tendon+.018)*102);
                        col*=max(.21,1-.38*rim+sideNeck*muscle-shade);
                        col*=1+float3(.05,-.015,-.04)*contact*throat;
                        // Scattered light returns from the shirt. Keep
                        // the throat out of the hard hair shadow.
                        col+=c*float3(.055,.043,.034)*(1-nape)*(1-rear);
                        occlusion=lerp(occlusion,1,.29);
                    }
                }
                // Diffuse bounce in overlapping light fabric lifts the
                // narrow black seams generated by screen-space occlusion.
                col*=shirt?lerp(1,occlusion,.56):occlusion;
                if(_Studio>.5)col=lerp(col,SRGBToLinear(saturate(col)),fabric?.93:skin?.77:hair?.82:.67);
                float fog=_Studio>.5?0:1-exp(-dist*.005);
                return half4(lerp(col,lerp(_Haze.rgb,float3(.026,.033,.037),_PassengerInside),fog),1);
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
                PoseVertex(p,n,col.a,uv);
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
                PoseVertex(p,n,col.a,uv);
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
