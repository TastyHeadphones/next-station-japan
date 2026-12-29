Shader "Shiosai/Weather"
{
    SubShader
    {
        Tags { "Queue"="Transparent+1" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            float _CarZ, _Snow, _Day, _TokyoRain;
            float4x4 _RainCar;
            float4 _RainConsist,_CanopyA,_CanopyB;
            bool Covered(float3 p,float4 roof)
            {
                return abs(p.x-roof.x)<roof.z && abs(p.z-roof.y)<roof.w && p.y<3.9;
            }
            struct V { float4 clip:SV_POSITION; float2 uv:TEXCOORD0; float3 p:TEXCOORD1; };
            V Vert(float4 p:POSITION,float2 uv:TEXCOORD0)
            {
                V o; o.p=TransformObjectToWorld(p.xyz); o.clip=TransformWorldToHClip(o.p); o.uv=uv; return o;
            }
            half4 Frag(V i):SV_Target
            {
                float3 p=i.p;
                if(_TokyoRain>.5)
                {
                    float3 car=mul(_RainCar,float4(p,1)).xyz;
                    if(car.y<2.72 && abs(car.x)<1.48 && abs(car.z+_RainConsist.x)<_RainConsist.y)discard;
                    if(Covered(p,_CanopyA) || Covered(p,_CanopyB))discard;
                }
                else
                {
                    float station=min(abs(p.z),min(abs(p.z-660),abs(p.z-1420)));
                    if(p.y<3.9 && p.x< -1.53 && p.x> -9.5 && station<(p.z<100?15:10)) discard;
                    if(p.y<4 && p.x< -9 && p.x> -21.6 && station<9) discard;
                    if(p.y<2.75 && abs(p.x)<1.55 && abs(p.z-_CarZ)<10) discard;
                }
                half a=(1-smoothstep(.23,.51,length(i.uv-.5)))*lerp(.32,.91,_Snow);
                return half4(lerp(half3(.39,.53,.67),half3(.84,.91,1),_Day),a);
            }
            ENDHLSL
        }
    }
}
