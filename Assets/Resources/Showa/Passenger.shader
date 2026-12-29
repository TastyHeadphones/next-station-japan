Shader "Showa/Passenger"
{
    Properties
    {
        _Jacket("Wool dye",Color)=(.13,.25,.38,1)
        _Studio("Portrait lighting",Float)=0
        _Weave("Cloth",2D)="white"{}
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
        float4 _Jacket, _Ankle;
        float _Studio;
        CBUFFER_END

        // The shin mesh includes trousers (finish 7) and shoe (finish 0).
        // Flex the cuff slightly with the shoe. Keep all passes on the same
        // silhouette so a raised toe casts the right shadow and occlusion.
        float3 AnkleRotate(float3 v)
        {
            return v+2*cross(_Ankle.xyz,cross(_Ankle.xyz,v)+_Ankle.w*v);
        }
        void FitAnkle(inout float3 p,inout float3 n,float finish)
        {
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
                o.local=p;
                FitAnkle(p,n,col.a);
                o.world=TransformObjectToWorld(p);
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
                    c*=.81+dot(weave,float3(.42,.97,.31))+.056*yarn*(1-smoothstep(1.8,4,dist));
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
                bool shoe=_Ankle.w!=0 && finish==0;
                float spec=pow(saturate(dot(n,h)),finish==3?58:shoe?37:skin?26:14);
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
                // Polished leather above the matte sole, with the uppers
                // darkened beneath the trouser hem.
                float polish=shoe?smoothstep(-.439,-.425,i.local.y):0;
                if(shoe)col*=.72+.28*smoothstep(.045,.13,i.local.z);
                float gleam=finish==3?.39:fabric?.009:skin?.034:.018+.113*polish;
                col+=(spec*gleam+rim*(fabric?.042:.067))*light;
                if(skin)col+=float3(.045,.008,.004)*saturate(1-abs(k)*1.6);
                col*=occlusion;
                if(_Studio>.5)col=lerp(col,SRGBToLinear(saturate(col)),fabric?.93:.67);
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
            float4 Shadow(float3 p:POSITION,float3 n:NORMAL,float4 col:COLOR):SV_POSITION
            {
                FitAnkle(p,n,col.a);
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
            DepthV Surface(float3 p:POSITION,float3 n:NORMAL,float4 col:COLOR)
            {
                FitAnkle(p,n,col.a);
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
