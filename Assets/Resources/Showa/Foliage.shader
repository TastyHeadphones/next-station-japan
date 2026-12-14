Shader "Showa/Riverside trees"
{
    Properties { _Trees("Species",2D)="white"{} }
    SubShader
    {
        Tags {"RenderPipeline"="UniversalPipeline" "Queue"="AlphaTest" "RenderType"="TransparentCutout"}
        Pass
        {
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_Trees); SAMPLER(sampler_Trees);
            float4 _Haze,_Foliage;
            float _Day,_Wet,_Snow;
            struct V { float4 pos:SV_POSITION; float3 p:TEXCOORD0; float2 uv:TEXCOORD1; float light:TEXCOORD2; };
            V Vert(float3 p:POSITION,float2 uv:TEXCOORD0,half4 c:COLOR)
            {
                V o;
                float species=round(c.a*255);
                float row=floor(species*.5);
                o.uv=(.007+uv*.986+float2(species-2*row,1-row))*.5;
                o.p=TransformObjectToWorld(p);
                o.light=c.r*(.64+.58*uv.y);
                o.p.x+=sin(_Time.y*1.7+p.z*.64)*.058*uv.y*uv.y;
                o.pos=TransformWorldToHClip(o.p);
                return o;
            }
            half4 Frag(V i):SV_Target
            {
                half4 tex=SAMPLE_TEXTURE2D(_Trees,sampler_Trees,i.uv);
                clip(tex.a-.39);
                float3 colour=tex.rgb*lerp(1,_Foliage.rgb,.64)*i.light;
                colour=lerp(colour,.64,_Snow*saturate(tex.g-.08)*1.8);
                colour*=.13+_Day*(1.27-.32*_Wet);
                float fog=1-exp(-distance(i.p,_WorldSpaceCameraPos)*(.0031+_Wet*.005));
                return float4(lerp(colour,_Haze.rgb,fog),1);
            }
            ENDHLSL
        }
    }
}
