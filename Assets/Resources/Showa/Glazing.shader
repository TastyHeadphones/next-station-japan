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
        float _Wet,_ShowaDetail;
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
            float3 eye=TransformWorldToObject(_WorldSpaceCameraPos);
            float inside=step(abs(eye.x),1.42)*step(0,eye.y)*step(eye.y,2.49)
                *step(abs(eye.z),max(1,_Showa.w*.5));
            float3 sky=lerp(_Haze.rgb,_Zenith.rgb,saturate(r.y*2))*(1-_Showa.z);
            float3 localRay=TransformWorldToObjectDir(r,false);
            float3 hit=i.local+localRay*2.7/max(abs(localRay.x),.06);
            float pane=abs(frac(hit.z/1.18+.5)-.5);
            float fw=clamp(fwidth(hit.z),.012,.42);
            float opposing=smoothstep(.92,.97,hit.y)*(1-smoothstep(1.9,1.95,hit.y))*
                (1-smoothstep(.024,.046+fw,pane))*.065/(fw+.065);
            float3 light=i.local+localRay*(2.291-i.local.y)/max(localRay.y,.04);
            float width=.049+min(.25,fwidth(light.x)*.4);
            float ceiling=exp2(-abs(abs(light.x)-.766)/width)*smoothstep(.04,.13,r.y)*(.049/width);
            ceiling*=.85+.15*cos(light.z*2.6);
            // A few larger beads slide independently over stationary droplets.
            // Both use the pane frame so the glass can move relative to the street.
            float drop=0,trail=0;
            if(_Wet>.01 && _Showa.z<.5)
            {
                float2 uv=i.local.zy*float2(51,42);
                float2 tile=floor(uv);
                float seed=hash(tile);
                float2 centre=.27+.46*float2(hash(tile+14.21),hash(tile+57.83));
                float2 beadOffset=frac(uv)-centre;
                float radius=lerp(.045,.178,seed*seed);
                float pixel=length(fwidth(uv));
                float bead=length(beadOffset*float2(1.19,.87));
                float mask=1-smoothstep(radius*.48,radius+pixel*.57,bead);
                drop=mask*step(.58,seed)*(1-smoothstep(.18,.92,pixel))*(.21+.79*saturate(beadOffset.y*14+.4));
                if(_ShowaDetail>=2)
                {
                    float lane=floor(i.local.z*12);
                    float key=hash(float2(lane,7));
                    float phase=_Time.y*(.15+.19*key)+key*9;
                    float y=frac(i.local.y*1.6+phase);
                    float x=frac(i.local.z*12)-.5+.24*sin(lane*711)+.026*sin(i.local.y*54+lane);
                    float drip=length(float2(x,y*4-.32));
                    float edgeWidth=min(.09,pixel*.16);
                    float active=smoothstep(.42,.81,key)*(1-smoothstep(.35,1.35,pixel));
                    trail=(1-smoothstep(.002,.029+edgeWidth,abs(x)))*smoothstep(.079,.104,y)
                        *(1-smoothstep(.1,.44,y))*active;
                    drop+=(1-smoothstep(.019,.056+edgeWidth,drip))*active*.81;
                }
                drop*=_Wet;
            }
            float3 tint=lerp(float3(.061,.089,.096),sky*.72+.053,(1-inside)*saturate(.6+edge));
            float halo=exp2(-abs(r.y-.21)*8);
            tint+=float3(.22,.236,.229)*halo*(1-inside);
            tint+=float3(.29,.27,.22)*opposing*inside*lerp(.4,1,_Showa.z)+
                float3(1.14,1.1,.92)*ceiling*(.4+.6*inside)+drop*.87+trail*.29;
            float alpha=.079+fresnel*.61+.145*ceiling+.37*drop+.14*trail;
            return half4(tint,saturate(alpha));
        }
        ENDHLSL
    }
 }
}
