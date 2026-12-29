Shader "Showa/Passenger contact"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-20" "RenderType"="Transparent" }
        Pass
        {
            ZWrite Off
            Blend DstColor Zero
            ColorMask RGB
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct V {float4 clip:SV_POSITION; float2 local:TEXCOORD0;};
            V Vert(float3 p:POSITION)
            {
                V v;
                v.clip=TransformObjectToHClip(p);
                v.local=p.xz;
                return v;
            }
            half4 Frag(V i):SV_Target
            {
                float2 centre=i.local*float2(4.2,4.7);
                float2 shoe=float2(abs(i.local.x)-.09,i.local.y)*float2(13,7.2);
                float shade=.39*exp2(-dot(centre,centre))+.43*exp2(-dot(shoe,shoe));
                return half4(1-shade,1-shade,1-shade*.95,1);
            }
            ENDHLSL
        }
    }
}
