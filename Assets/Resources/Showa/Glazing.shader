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
            float3 normal=normalize(i.n);
            float3 v=GetWorldSpaceNormalizeViewDir(i.p),r=reflect(-v,normal);
            float edge=1-saturate(dot(v,normal));
            float fresnel=.043+.957*pow(edge,5);
            float inside=step(abs(_WorldSpaceCameraPos.x),1.4);
            float3 sky=lerp(_Haze.rgb,_Zenith.rgb,saturate(r.y*2))*(1-_Showa.z);
            float3 localRay=TransformWorldToObjectDir(r,false);
            float3 hit=i.local+localRay*2.7/max(abs(localRay.x),.06);
            float pane=abs(frac(hit.z/1.18+.5)-.5);
            float fw=clamp(fwidth(hit.z),.012,.42);
            float opposing=smoothstep(.92,.97,hit.y)*(1-smoothstep(1.9,1.95,hit.y))*
                (1-smoothstep(.024,.046+fw,pane))*.065/(fw+.065);
            float3 light=i.local+localRay*(2.30-i.p.y)/max(localRay.y,.04);
            float width=.049+min(.25,fwidth(light.x)*.4);
            float ceiling=exp2(-abs(abs(light.x)-.766)/width)*smoothstep(.04,.13,r.y)*(.049/width);
            ceiling*=.85+.15*cos(light.z*2.6);
            float2 uv=(i.local.zy+float2(0,_Time.y*.096))*float2(80,37);
            float radius=length(frac(uv)-.5);
            float pixel=length(fwidth(uv));
            float drop=_Wet*(1-_Showa.z)*step(.81,hash(floor(uv)))*(1-smoothstep(.06,.18+pixel*.33,radius))*
                (1-smoothstep(.14,.69,pixel));
            float3 tint=lerp(float3(.061,.089,.096),sky*.72+.053,(1-inside)*saturate(.6+edge));
            float halo=exp2(-abs(r.y-.21)*8);
            tint+=float3(.22,.236,.229)*halo*(1-inside);
            tint+=float3(.37,.34,.29)*opposing*inside+float3(1.14,1.1,.92)*ceiling+drop;
            float alpha=.079+fresnel*.61+.145*ceiling+.37*drop;
            return half4(tint,saturate(alpha));
        }
        ENDHLSL
    }
 }
}
