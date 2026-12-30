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
        #pragma target 3.5
        #pragma vertex Vert
        #pragma fragment Frag
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"
        float4 _Haze,_Zenith,_Showa;
        float _Wet,_Snow,_ShowaDetail,_Day,_SaloonSide;
        float4 _PlatformPane;
        float _PlatformAmount;
        TEXTURE2D(_SaloonImage); SAMPLER(sampler_SaloonImage);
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
            // Stationary drops stay with the sash. A small number coalesce
            // into heavier beads and leave narrow moving trails on the glass.
            float drop=0,trail=0,shine=0;
            float2 slope=0;
            if(_Wet>.01 && _Showa.z<.5)
            {
                float2 uv=i.local.zy*float2(41,34);
                float2 tile=floor(uv);
                float seed=hash(tile);
                float2 centre=.22+.56*float2(hash(tile+14.21),hash(tile+57.83));
                float2 d=(frac(uv)-centre)*float2(1.23,.92);
                float size=lerp(.038,.189,pow(seed,4));
                float pixel=length(fwidth(uv));
                float mask=(1-smoothstep(size*.64,size+pixel*.64,length(d)))*
                    step(.37,seed)*(1-smoothstep(.13,.76,pixel));
                drop=mask;
                slope=d/size*mask;
                if(_ShowaDetail>=2)
                {
                    float lane=floor(i.local.z*12);
                    float key=hash(float2(lane,7));
                    float phase=_Time.y*(.13+.21*key)+key*9;
                    float y=frac(i.local.y*1.6+phase+.043*sin(phase*13));
                    float x=frac(i.local.z*12)-.5+.24*sin(lane*711)+.026*sin(i.local.y*54+lane);
                    float2 bead=float2(x,(y-.104)*4.9);
                    float edgeWidth=min(.09,pixel*.16);
                    float active=smoothstep(.43,.79,key)*(1-smoothstep(.35,1.35,pixel));
                    trail=(1-smoothstep(.003,.025+edgeWidth,abs(x)))*smoothstep(.095,.12,y)
                        *(1-smoothstep(.128,.44,y))*active;
                    float weight=(1-smoothstep(.043,.065+edgeWidth,length(bead)))*active;
                    slope=lerp(slope,bead/.063,weight)+float2(trail*x*31,0);
                    drop=max(weight,drop*(1-trail));
                }
                // Diffuse light on the lower lip and a pinpoint at the crown.
                shine=drop*(.027+.44*smoothstep(.33,.91,-slope.y)
                    +.75*smoothstep(.5,.86,slope.y)*saturate(1-abs(slope.x)*3));
                shine*=.29+.71*_Day;
                drop*=_Wet;
            }
            float3 tint=lerp(float3(.061,.089,.096),sky*.72+.053,(1-inside)*saturate(.6+edge));
            float halo=exp2(-abs(r.y-.21)*8);
            tint+=float3(.22,.236,.229)*halo*(1-inside);
            tint+=float3(.29,.27,.22)*opposing*inside*lerp(.4,1,_Showa.z)+
                float3(1.14,1.1,.92)*ceiling*(.4+.6*inside)+shine*1.7+trail*.063;
            float alpha=.079+fresnel*.61+.145*ceiling+.26*drop+.09*trail;
            float localX=TransformWorldToObjectDir(normal).x;
            // The moving leaf sits 72 mm behind the fixed sash. Only apply
            // this image to the near glass, never to the opposite train.
            if(_PlatformAmount>0 && abs(dot(float4(i.p,1),_PlatformPane))<.09 &&
                dot(normal,_PlatformPane.xyz)>.98)
            {
                float2 uv=GetNormalizedScreenSpaceUV(i.pos);
                uv.x=1-uv.x;
                // Two air/glass boundaries. At normal incidence a brightly lit
                // saloon shows through both. At grazing angles the reflected
                // platform dominates. Limit local changes in transmission
                // to the weak film at the lower end of the exposure range.
                float cosine=1-edge;
                float refractedCosine=sqrt(1-(1-cosine*cosine)/2.31);
                float s=(cosine-1.52*refractedCosine)/(cosine+1.52*refractedCosine);
                float p=(1.52*cosine-refractedCosine)/(1.52*cosine+refractedCosine);
                float reflectance=.5*(s*s+p*p);
                float both=2*reflectance/(1+reflectance);
                float2 shift=TransformWorldToViewDir(normal).xy*.0037;
                float3 primary=SAMPLE_TEXTURE2D_LOD(_SaloonImage,sampler_SaloonImage,uv,.83).rgb;
                float3 secondary=SAMPLE_TEXTURE2D_LOD(_SaloonImage,sampler_SaloonImage,uv+shift,1.61).rgb;
                float3 reflected=lerp(primary,secondary,.41*(1-reflectance));
                float luminance=dot(reflected,float3(.2126,.7152,.0722));
                // Old tempered windows scatter more near the sash. Preserve
                // the lights above the lane and soften dark reflected clothing.
                float sash=exp2(-abs(i.local.y-1.477)*47);
                float dirt=(.5+.5*sin(i.local.y*137+i.local.z*4.1))*sash;
                // Retain a weak dark silhouette under the secondary image.
                // Otherwise the highlights on skin read as isolated hands.
                float oblique=smoothstep(.105,.38,edge);
                float veil=(.034+.048*oblique)*(1-smoothstep(.008,.109,luminance));
                float a=both+(1-both)*(.132+.066*edge+.064*sash+veil);
                // At a shallow angle the platform signs and fluorescent
                // strips must still read in front of the lit interior. Keep
                // the response smooth near the edge of the reflection pass.
                float response=both+(1-both)*.26*oblique;
                float3 body=reflected*float3(.9,.966,.99)*response/(1+lerp(1.35,.48,edge)*luminance);
                a+=(1-a)*.095*oblique;
                body+=float3(.003,.005,.006)*(.75+.48*edge+.48*dirt);
                tint=lerp(tint,body/a,_PlatformAmount);
                alpha=lerp(alpha,a,_PlatformAmount);
            }
            float side=saturate(-localX*_SaloonSide)*inside;
            if(side>0)
            {
                float2 uv=GetNormalizedScreenSpaceUV(i.pos);
                uv.x=1-uv.x;
                float3 image=SAMPLE_TEXTURE2D_LOD(_SaloonImage,sampler_SaloonImage,uv,.55).rgb;
                if(_ShowaDetail>=2)
                {
                    // Slight displacement of the fainter second glass surface.
                    float2 shift=TransformWorldToViewDir(normal).xy*.0037;
                    float3 rear=SAMPLE_TEXTURE2D_LOD(_SaloonImage,sampler_SaloonImage,uv+shift,1.43).rgb;
                    image=lerp(image,rear,.29);
                }
                float reflectance=(.097+.25*pow(edge,3))*lerp(.51,1,max(_Showa.z,1-_Day));
                float a=saturate(.081+reflectance+.15*drop+.05*trail);
                float3 body=image*float3(.91,.994,1.02)*reflectance;
                body+=float3(.0015,.0024,.0026)+shine*.57+trail*.024;
                tint=lerp(tint,body/a,side);
                alpha=lerp(alpha,a,side);
            }
            if(_ShowaDetail>=2 && _Wet>.01 && inside>0 && _Showa.z<.5 && drop+trail>.005)
            {
                float2 uv=GetNormalizedScreenSpaceUV(i.pos);
                float3 refracted=SampleSceneColor(uv+float2(sign(localX)*slope.x,-slope.y)*float2(.017,.031));
                float lens=saturate(drop+.37*trail);
                float a=alpha+(1-alpha)*lens;
                tint=(tint*alpha+refracted*(1-alpha)*lens)/a;
                alpha=a;
            }
            return half4(tint,saturate(alpha));
        }
        ENDHLSL
    }
 }
}
