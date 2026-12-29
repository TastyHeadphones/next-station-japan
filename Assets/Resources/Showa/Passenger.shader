Shader "Showa/Passenger"
{
    Properties
    {
        _Jacket("Wool dye",Color)=(.13,.25,.38,1)
        _Studio("Portrait lighting",Float)=0
        _Weave("Cloth",2D)="white"{}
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
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D(_Weave); SAMPLER(sampler_Weave);
            CBUFFER_START(UnityPerMaterial)
            float4 _Jacket;
            float _Studio;
            CBUFFER_END
            float _PassengerInside,_Day,_ShowaDetail;
            float4 _Haze;
            struct V
            {
                float4 clip:SV_POSITION;
                float3 world:TEXCOORD0;
                float3 local:TEXCOORD1;
                half3 n:TEXCOORD2;
                half4 tint:COLOR;
            };
            V Vert(float3 p:POSITION,float3 n:NORMAL,float4 col:COLOR)
            {
                V o;
                o.world=TransformObjectToWorld(p);
                o.local=p;
                o.clip=TransformWorldToHClip(o.world);
                o.n=TransformObjectToWorldNormal(n);
                o.tint=half4(SRGBToLinear(col.rgb),col.a*255);
                return o;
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
                bool fabric=finish==9||finish==7;
                bool skin=finish==8;
                if(finish==9)c*=_Jacket.rgb;
                float dist=distance(i.world,_WorldSpaceCameraPos);
                if(fabric && (_ShowaDetail>0||_Studio>0))
                {
                    // Local coordinates keep the twill fixed to the moving cloth.
                    float2 uv=(i.local.xy+float2(.41,-.36)*i.local.z)*3.25;
                    float3 weave=SAMPLE_TEXTURE2D(_Weave,sampler_Weave,uv).rgb;
                    float yarn=sin((uv.x-uv.y*.76)*612)*saturate(1-fwidth(uv.x-uv.y*.76)*190);
                    c*=.81+dot(weave,float3(.42,.97,.31))+.056*yarn;
                }
                float3 key=normalize(float3(.61,.83,.66));
                float3 fill=normalize(float3(-.93,.38,.32));
                float3 side=normalize(float3(-.54,.73,-.93));
                float k=dot(n,key);
                float wrap=skin?.24:.10;
                float diffuse=saturate((k+wrap)/(1+wrap));
                float3 ambient=lerp(float3(.183,.153,.14),float3(.37,.443,.49),n.y*.5+.5);
                float3 fluorescent=ambient+float3(.77,.743,.68)*diffuse+
                    float3(.16,.209,.26)*saturate(dot(n,fill));
                float3 softbox=ambient*.53+float3(1.26,1.12,.99)*diffuse+
                    float3(.25,.29,.34)*saturate(dot(n,fill))+float3(.44,.53,.59)*saturate(dot(n,side));
                float rim=pow(1-saturate(dot(v,n)),3.0);
                float3 h=normalize(v+key);
                float spec=pow(saturate(dot(n,h)),finish==3?58:skin?26:14);
                float3 light;
                float occlusion=1;
                if(_Studio>.5)light=softbox*.88;
                else
                {
                    Light sun=GetMainLight(TransformWorldToShadowCoord(i.world));
                    float3 exterior=ambient*(.31+.92*_Day)+sun.color*(saturate(dot(n,sun.direction))*sun.shadowAttenuation);
                    light=lerp(exterior,fluorescent,_PassengerInside);
                    #if defined(_SCREEN_SPACE_OCCLUSION)
                    occlusion=GetScreenSpaceAmbientOcclusion(GetNormalizedScreenSpaceUV(i.clip)).indirectAmbientOcclusion;
                    #endif
                }
                float3 col=c*light;
                float gleam=finish==3?.39:fabric?.009:skin?.034:.018;
                col+=(spec*gleam+rim*(fabric?.042:.067))*light;
                if(skin)col+=float3(.045,.008,.004)*saturate(1-abs(k)*1.6);
                col*=occlusion;
                if(_Studio>.5)col=lerp(col,SRGBToLinear(saturate(col)),fabric?.93:.67);
                float fog=_Studio>.5?0:1-exp(-dist*.005);
                return half4(lerp(col,lerp(_Haze.rgb,float3(.026,.033,.037),_PassengerInside),fog),1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"
    }
}
