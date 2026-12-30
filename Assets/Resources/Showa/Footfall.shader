Shader "Showa/Passenger contact"
{
    Properties
    {
        _ShoeLead("Foot stagger", Float)=0
        _ShoeInset("Inward step", Float)=0
    }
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
            CBUFFER_START(UnityPerMaterial)
                float _ShoeLead,_ShoeInset;
            CBUFFER_END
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
                // Follow both staggered heels and the longer toe caps. A
                // tight shadow under the welt softens toward the instep.
                float2 centre=(i.local+float2(0,.047))*float2(3.31,3.54);
                float2 dz=i.local.y+float2(-_ShoeLead,_ShoeLead);
                // Narrow the track of the heels without shrinking the shoe
                // itself or the broad occlusion below the passenger.
                float2 dx=abs(i.local.x+float2(1,-1)*(.09-_ShoeInset));
                float2 toe=dz-.043;
                float2 heel=dz+.092;
                float2 shade=exp2(-177*dx*dx-53*toe*toe)*.42
                    +exp2(-225*dx*dx-172*heel*heel)*.38;
                float2 edge=float2(.068,.068)-dx;
                float2 tight=saturate(.5+edge*10)*exp2(-168*pow(max(0,abs(dz)-.101),2));
                float soft=.34*exp2(-dot(centre,centre));
                float falloff=1-smoothstep(.35,.484,max(abs(i.local.x),abs(i.local.y)));
                float amount=falloff*(1-(1-soft)*(1-max(shade.x,shade.y))*(1-.61*max(tight.x,tight.y)));
                return half4(1-amount,1-amount,1-amount*.964,1);
            }
            ENDHLSL
        }
    }
}
