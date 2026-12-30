Shader "Showa/Spectacles"
{
    Properties
    {
        [HideInInspector] _Lenses("Lens shape",Vector)=(.032,.023,.02,2)
        [HideInInspector] _Studio("Portrait lighting",Float)=0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent+5" }
        Pass
        {
            // The opaque frames already write depth. Transmit the actual
            // background, including where a lens projects past the cheek.
            Blend One OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float4 _Lenses;
            float _Studio;
            CBUFFER_END
            float4x4 _DeckSpace,_RiderSpace;
            float4 _DeckExtent,_RiderTubes;
            float _ShowaDetail,_PassengerInside;

            struct V { float4 position:SV_POSITION; float3 world:TEXCOORD0; float3 local:TEXCOORD1; };
            V Vert(float3 p:POSITION)
            {
                V o;
                o.local=p;
                o.world=TransformObjectToWorld(p);
                o.position=TransformWorldToHClip(o.world);
                return o;
            }

            // Intersect the reflected ray with both fluorescent banks.
            // The apparent width grows with distance to soften the edge.
            float Tubes(float3 at,float3 ray,float row,float height,float spacing,float offset)
            {
                float travel=max(0,height-at.y)/max(.08,ray.y);
                float2 hit=at.xz+ray.xz*travel;
                float d=abs(abs(hit.x)-row);
                float gap=abs(frac((hit.y+offset)/spacing)-.5);
                float width=.066+travel*.033;
                return exp2(-d*d/(width*width))*(1-.72*smoothstep(.41,.5,gap))*
                    smoothstep(.08,.23,ray.y)*(1-smoothstep(5,9,travel));
            }

            half4 Frag(V i):SV_Target
            {
                float side=i.local.x<0?-1:1;
                float2 p=i.local.xy-float2(side*_Lenses.x,.016);
                float3 v=GetWorldSpaceNormalizeViewDir(i.world);
                float3 n=TransformObjectToWorldDir(float3(side*.14+p.x*9.5,p.y*10.5,1));
                float3 ray=reflect(-v,n);
                float tube=0;
                float room=_PassengerInside;
                if(_Studio<.5 && _ShowaDetail>=1 && _DeckExtent.x>0)
                {
                    float3 at=mul(_DeckSpace,float4(i.world,1)).xyz;
                    if(abs(at.x-_DeckExtent.z)<abs(at.x))at.x-=_DeckExtent.z;
                    float2 span=_DeckExtent.xy-abs(at.xz);
                    float deck=smoothstep(-.08,.44,min(span.x,span.y))*
                        (1-smoothstep(2.12,_DeckExtent.w,at.y))*smoothstep(-.28,0,at.y);
                    bool paired=abs(_DeckExtent.z)>.1;
                    tube=deck*Tubes(at,mul((float3x3)_DeckSpace,ray),
                        _DeckExtent.x-(paired?.94:1.31),paired?3.76:_DeckExtent.w-.15,2.7,_DeckExtent.y);
                    room=max(room,deck);
                }
                if(_Studio<.5 && _ShowaDetail>=2 && _RiderTubes.x>0)
                {
                    float3 at=mul(_RiderSpace,float4(i.world,1)).xyz;
                    float end=min(at.z-_RiderTubes.y,_RiderTubes.z-at.z);
                    float car=(1-smoothstep(1.24,1.51,abs(at.x)))*smoothstep(.02,.34,end)*
                        smoothstep(-.08,.02,at.y)*(1-smoothstep(2.21,2.33,at.y));
                    tube=lerp(tube,Tubes(at,mul((float3x3)_RiderSpace,ray),.766,2.291,_RiderTubes.x,0),car);
                    room=max(room,car);
                }
                // A shallow convex face, with a cooler ceiling and a warm
                // return from the floor. Fade before the distant mesh swap.
                float2 r=pow(saturate(abs(p)/max(.001,_Lenses.yz)),_Lenses.w);
                float edge=smoothstep(.51,.89,r.x+r.y);
                float grazing=pow(1-saturate(abs(dot(n,v))),5);
                float fresnel=.045+.36*grazing;
                float sky=smoothstep(-.14,.42,ray.y);
                float light=lerp(.11,lerp(1.23,.84,room),sky);
                float3 tint=lerp(float3(1,.88,.73),float3(.81,.925,1),sky);
                float fade=1-smoothstep(3.3,6.4,distance(i.world,_WorldSpaceCameraPos));
                float3 reflection=tint*(fresnel*light+.34*tube+.029*edge);
                return half4(reflection,.021+fresnel+.036*edge)*fade;
            }
            ENDHLSL
        }
    }
}
