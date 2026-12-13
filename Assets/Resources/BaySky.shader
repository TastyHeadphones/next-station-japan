Shader "Shiosai/BaySky"
{
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            float4 _Haze, _Zenith, _Solar;
            float _Day,_Wet;
            struct V { float4 clip:SV_POSITION; float3 d:TEXCOORD0; };
            V Vert(float4 p:POSITION) { V o; o.clip=TransformObjectToHClip(p.xyz); o.d=p.xyz; return o; }
            float hash(float2 p) { float3 q=frac(p.xyx*.1031); q+=dot(q,q.yzx+33.33); return frac((q.x+q.y)*q.z); }
            float noise(float2 p){
                float2 a=floor(p), b=frac(p); b=b*b*(3-2*b);
                return lerp(lerp(hash(a),hash(a+float2(1,0)),b.x),lerp(hash(a+float2(0,1)),hash(a+1),b.x),b.y);
            }
            half4 Frag(V i):SV_Target
            {
                float3 d=normalize(i.d);
                float a=saturate(dot(_Solar.xyz,d));
                float3 c=lerp(_Haze.rgb,_Zenith.rgb,pow(saturate(d.y*1.8),.66));
                float2 uv=d.xz/max(d.y,.02)*float2(1.9,3.6)+_Time.y*.005;
                float cloud=noise(uv)*.54+noise(uv*2.2)*.27+noise(uv*5)*.13+noise(uv*11)*.06;
                c+=step(.9987,hash(floor(d.xz*530)))*(1-_Day)*(1-_Wet)*saturate(d.y*3)*.7;
                c=lerp(c,_Haze.rgb*1.16+.14*_Day,smoothstep(.46,.74,cloud)*saturate(d.y*11)*.88);
                c+=(1-_Wet)*float3(1,.66,.37)*(pow(a,14)*.18+pow(a,280)*.68+smoothstep(.99955,.99968,a)*4)*_Day;
                return half4(c,1);
            }
            ENDHLSL
        }
    }
}
