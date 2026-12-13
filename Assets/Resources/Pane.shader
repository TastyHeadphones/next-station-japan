Shader "Shiosai/Pane"
{
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            float4 _Haze, _Zenith;
            float _Wet;
            struct V { float4 clip:SV_POSITION; float3 p:TEXCOORD0; float3 n:TEXCOORD1; };
            V Vert(float4 p:POSITION, float3 n:NORMAL)
            {
                V o; o.p=TransformObjectToWorld(p.xyz); o.clip=TransformWorldToHClip(o.p);
                o.n=TransformObjectToWorldNormal(n); return o;
            }
            half4 Frag(V i):SV_Target
            {
                float3 v=normalize(_WorldSpaceCameraPos-i.p);
                float3 r=reflect(-v,i.n);
                float fres=pow(1-saturate(dot(i.n,v)),2);
                float band=smoothstep(.047,.0,abs(r.y-.26));
                float2 uv=(float2(i.p.z+i.p.x,i.p.y)+float2(0,_Time.y*.13))*float2(39,15);
                float seed=frac(sin(dot(floor(uv),float2(32.5,12.9)))*4364);
                float drop=_Wet*step(.87,seed)*smoothstep(.13,.045,length(frac(uv)-.5));
                float3 sky=lerp(_Haze.rgb,_Zenith.rgb,saturate(r.y*2));
                return half4(lerp(half3(.075,.18,.22),sky,fres+.13)+band*.6+drop,.18+.54*fres+band*.09+drop*.4);
            }
            ENDHLSL
        }
    }
}
