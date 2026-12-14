Shader "Showa/Laminated glass"
{
 SubShader
 {
    Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
    Pass
    {
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        HLSLPROGRAM
        #pragma vertex Vert
        #pragma fragment Frag
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        float4 _Haze,_Zenith,_Showa;
        float _Wet;
        struct V {float4 pos:SV_POSITION;float3 p:TEXCOORD0;float3 n:TEXCOORD1;float3 local:TEXCOORD2;};
        V Vert(float3 p:POSITION,float3 n:NORMAL)
        {
            V o;o.local=p;o.p=TransformObjectToWorld(p);o.pos=TransformWorldToHClip(o.p);
            o.n=TransformObjectToWorldNormal(n);return o;
        }
        float hash(float2 p){float3 q=frac(p.xyx*.1031);q+=dot(q,q.yzx+33.33);return frac((q.x+q.y)*q.z);}
        half4 Frag(V i):SV_Target
        {
            float3 v=GetWorldSpaceNormalizeViewDir(i.p),r=reflect(-v,i.n);
            float edge=1-saturate(dot(v,i.n));
            float inside=step(abs(_WorldSpaceCameraPos.x),1.4);
            float3 sky=lerp(_Haze.rgb,_Zenith.rgb,saturate(r.y*2))*(1-_Showa.z);
            float3 hit=i.local+r*2.7/max(abs(r.x),.03);
            float pane=abs(frac(hit.z/1.18)-.5);
            float opposing=step(.94,hit.y)*step(hit.y,1.94)*step(.45,pane);
            float3 light=i.local+r*(2.32-i.p.y)/max(r.y,.015);
            float ceiling=exp2(-abs(abs(light.x)-.75)*20)*step(.01,r.y)*(.7+.3*sin(light.z*3));
            float2 uv=(i.local.zy+float2(0,_Time.y*.096))*float2(80,37);
            float drop=_Wet*(1-_Showa.z)*step(.81,hash(floor(uv)))*(1-smoothstep(.06,.18,length(frac(uv)-.5)));
            float3 tint=lerp(float3(.058,.09,.103),sky*.65+.035,(1-inside)*(.6+edge));
            tint+=float3(.44,.43,.35)*opposing*inside+ceiling*1.35+drop;
            return half4(tint,.118+edge*edge*.47+.23*ceiling+drop*.48);
        }
        ENDHLSL
    }
 }
}
