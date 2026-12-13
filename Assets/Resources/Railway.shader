Shader "Shiosai/Railway"
{
    Properties { _Cull("Cull",Float)=2 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            float4 _Haze, _Zenith, _Foliage;
            float _Day, _Wet, _Snow, _Visibility, _CarZ;
            struct V { float4 clip:SV_POSITION; float3 p:TEXCOORD0; half3 n:TEXCOORD1; half4 c:COLOR; };
            V Vert(float4 p:POSITION, float3 n:NORMAL, half4 c:COLOR)
            {
                V o;
                o.p=TransformObjectToWorld(p.xyz);
                o.clip=TransformWorldToHClip(o.p);
                o.n=TransformObjectToWorldNormal(n);
                o.c=half4(Gamma22ToLinear(c.rgb),c.a*255);
                return o;
            }
            half hash(float2 p) { float3 q=frac(p.xyx*.1031); q+=dot(q,q.yzx+33.33); return frac((q.x+q.y)*q.z); }
            half4 Frag(V i):SV_Target
            {
                half3 n=normalize(i.n), view=GetWorldSpaceNormalizeViewDir(i.p);
                float dist=distance(i.p,_WorldSpaceCameraPos);
                half3 c=i.c.rgb;
                int f=(int)round(i.c.a);
                Light sun=GetMainLight(TransformWorldToShadowCoord(i.p));
                half ao=1;
                #if defined(_SCREEN_SPACE_OCCLUSION)
                    ao=GetScreenSpaceAmbientOcclusion(GetNormalizedScreenSpaceUV(i.clip)).indirectAmbientOcclusion;
                #endif
                half facing=saturate(dot(n,sun.direction));
                half spec=pow(saturate(dot(normalize(sun.direction+view),n)),56);
                half fres=pow(1-saturate(dot(n,view)),3);
                half3 env=lerp(_Haze.rgb,_Zenith.rgb,saturate(reflect(-view,n).y*1.8));
                if(f==4) c*=_Foliage.rgb;
                if(f==6 || f==4) c=lerp(c,half3(.77,.84,.94),saturate(n.y*1.6)*_Snow);
                if(f==6 || f==7) {
                    float2 uv=i.p.xz+i.p.y*float2(.7,1);
                    c*=1+(hash(floor(uv*135))-.5)*.26*saturate(1-dist*.07);
                    if(f==6) c*=1-_Wet*.29;
                }
                half3 ambient=(.31+n.y*.11)*lerp(half3(.17,.22,.39),half3(.88,1.02,1.25),_Day);
                if(f==8 || f==7) ambient+=half3(.48,.445,.37);
                half3 light=sun.color*sun.shadowAttenuation;
                half3 result=c*(ambient*ao+facing*light*lerp(.55,1,ao));
                // Falloff from ceiling fixtures and the warm platform lamps.
                float z=min(abs(i.p.z),min(abs(i.p.z-660),abs(i.p.z-1420)));
                float hall=step(z,8.85)*step(i.p.x,-9)*step(-21.55,i.p.x);
                float platform=step(z,i.p.z<100?15:10)*step(-9,i.p.x)*step(i.p.x,-1.57);
                float carriage=step(abs(i.p.x),1.45)*step(abs(i.p.z-_CarZ),9.7)*step(i.p.y,2.48)*step(-.08,i.p.y);
                float canopy=(.69+.28*cos(z*1.55))*saturate(1-abs(i.p.x+5.5)*.193);
                float lum=hall*(.69+.23*cos(z*2.16))+platform*canopy+carriage*.47;
                result+=c*half3(1,.88,.67)*lum*ao*lerp(.69,.083,_Day);
                if(f==1) result=c*lerp(2.85,1.86,_Day);
                if(f==2) {
                    float3 r=reflect(-view,n);
                    half clouds=pow(saturate(r.y+.24),2);
                    half skyline=step(r.y,.055+.125*hash(floor((r.xz+1)*17)));
                    result=lerp(c*(.34+.51*_Day),lerp(_Haze.rgb,_Zenith.rgb,.72),.07+fres*.51+clouds*.45);
                    result*=1-.49*skyline;
                    // Clear coat over the cab windscreens.
                    float sweep=smoothstep(.12,.17,r.y+r.x*.18)-smoothstep(.26,.31,r.y+r.x*.18);
                    result+=sweep*half3(.042,.072,.095)*_Day;
                    result+=saturate(r.y)*half3(.05,.11,.19)*_Day;
                    result+=spec*light*.25;
                }
                if(f==3) result+=light*spec*.42+env*(.004+fres*.07)+c*.12;
                result*=1.13;
                if(f==6) result+=_Wet*env*(.08+fres*.32);
                if(f==5) {
                    float wave=sin(i.p.z*1.61+i.p.x*.75+_Time.y*1.4)+sin(i.p.x*4+i.p.z*6-_Time.y*2);
                    wave*=saturate(1-dist/165);
                    result=lerp(c*(.18+_Day),env,.23+.38*fres+.046*wave);
                    result+=light*pow(saturate(dot(reflect(-view,n),sun.direction)+.018*wave),100);
                }
                float fog=1-exp(-pow(max(0,dist*_Visibility),1.37));
                return half4(lerp(result,_Haze.rgb,fog),1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"
    }
}
