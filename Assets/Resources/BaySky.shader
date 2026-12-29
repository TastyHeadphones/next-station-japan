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
            #pragma target 3.5
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            float4 _Haze, _Zenith, _Solar;
            float _Day,_Wet,_Snow,_ShowaDetail;
            struct V { float4 clip:SV_POSITION; float3 d:TEXCOORD0; };
            V Vert(float4 p:POSITION) { V o; o.clip=TransformObjectToHClip(p.xyz); o.d=p.xyz; return o; }

            // Sample the four corners together. The analytic slope in the sun
            // direction gives the broken cloud bank a lit side without a
            // second set of samples or a ray march.
            float2 Layer(float2 p,float2 light)
            {
                uint2 cell=asuint(int2(floor(p)));
                uint4 key=cell.x*1597334677u+cell.y*3812015801u+
                    uint4(0u,1597334677u,3812015801u,1114383182u);
                key=(key^(key>>16))*2246822519u;
                key=(key^(key>>13))*3266489917u;
                float4 v=float4(key>>8)*(1.0/16777216.0);
                float2 a=frac(p),t=a*a*(3-2*a);
                float2 rows=lerp(v.xz,v.yw,t.x);
                float2 slope=float2(lerp(v.y-v.x,v.w-v.z,t.y),rows.y-rows.x);
                return float2(lerp(rows.x,rows.y,t.y),dot(light,slope*6*a*(1-a)));
            }

            float2 RotateLayer(float2 p)
            {
                return float2(.8*p.x-.6*p.y,.6*p.x+.8*p.y);
            }

            float2 Clouds(float3 d,float h)
            {
                // Intersect a shallow curved layer. Its finite distance at
                // grazing angles avoids the streaks of a flat horizon plane.
                float2 p=d.xz*float2(2.12,3.74)/(h+sqrt(h*h+.019));
                p+=float2(11.3,-7.8)+_Time.y*float2(.0047,-.0029);
                float2 light=_Solar.xz;
                float2 bank=Layer(p,light);
                // Shear successive octaves with the wind. Reduce the fine
                // detail as the cloud base approaches the horizon.
                float footprint=max(length(ddx(p)),length(ddy(p)));
                float2 result=(bank-.5*float2(1,0))*float2(.48,.49);
                p=RotateLayer(p)*2.09+bank.x*.32;
                light=RotateLayer(light);
                float2 middle=Layer(p,light);
                result+=(middle-float2(.5,0))*float2(.265,.32);
                p=RotateLayer(p)*2.17+middle.x*.41;
                light=RotateLayer(light);
                result+=(Layer(p,light)-float2(.5,0))*float2(.15,.19)*(1-smoothstep(.08,.23,footprint));
                p=RotateLayer(p)*2.13;
                light=RotateLayer(light);
                result+=(Layer(p,light)-float2(.5,0))*float2(.073,.095)*(1-smoothstep(.037,.11,footprint));
                if(_ShowaDetail>1)
                    result+=(Layer(RotateLayer(p)*2.22,RotateLayer(light))-float2(.5,0))*
                        float2(.037,.057)*(1-smoothstep(.018,.053,footprint));
                return result;
            }
            half4 Frag(V i):SV_Target
            {
                float3 d=normalize(i.d);
                float h=saturate(d.y);
                float day=saturate(_Day),wet=saturate(_Wet/.83);
                float dawn=saturate(.5-.75*_Solar.x);
                float lowSun=(1-smoothstep(.135,.69,_Solar.y))*(1-wet);
                float facing=saturate(.5+.5*dot(d.xz,_Solar.xz));
                float warmth=lowSun*(.26+.74*facing*facing);
                float3 peach=lerp(float3(1,.55,.275),float3(1,.714,.52),dawn);
                float3 sunlight=lerp(float3(1,.956,.865),peach,lowSun);

                // Match the railway's fog colour at the skyline. A cooler
                // band opposite the sun separates the blue vault from the
                // low amber light. At night the city lights the haze from below.
                float3 middle=lerp(float3(.17,.415,.728),float3(.49,.32,.315),warmth);
                middle=lerp(middle,lerp(_Haze.rgb,_Zenith.rgb,.56),wet);
                middle=lerp(float3(.009,.021,.047),middle,day);
                float3 zenith=_Zenith.rgb*lerp(.55,.94,day);
                float3 sky=lerp(_Haze.rgb,middle,1-exp2(-h*7.3));
                sky=lerp(sky,zenith,smoothstep(.105,.88,h));
                float rim=smoothstep(0,.105,h);
                sky+=rim*exp2(-h*9)*lerp(float3(.024,.012,.004),peach*.24*warmth,day);

                float3 ray=d-_Solar.xyz;
                float angle2=dot(ray,ray);
                float angularRadius=sqrt(angle2);
                float aa=max(.00022,.62*fwidth(angularRadius));
                float disc=1-smoothstep(.006-aa,.006+aa,angularRadius);
                // The scene light stops at seven degrees even after dusk.
                // Suppress the solar disc before the light reaches that floor.
                float visible=smoothstep(.51,.775,day)*(1-wet);
                float aureole=exp2(-angle2*5.7)*.209+exp2(-angle2*116)*.426;
                sky+=sunlight*visible*(aureole+disc*5.4);

                float2 bank=Clouds(d,h);
                float density=bank.x;
                float edge=saturate(.49-.94*bank.y);
                float coverage=smoothstep(.027,.165,density+wet*.164);
                float thick=smoothstep(.09,.30,density);
                float3 shade=lerp(float3(.385,.472,.573),float3(.354,.291,.328),warmth);
                float3 bright=lerp(float3(.908,.929,.947),peach,lowSun*.84);
                float3 cloud=lerp(shade,bright,saturate(.16+.82*edge-.43*thick));
                cloud+=sunlight*visible*exp2(-angle2*4.3)*(.36+.71*edge)*(1-thick);
                // The rain deck remains textured in diffuse light. Snow
                // brightens the base, as does reflected urban light at night.
                float3 grey=lerp(_Haze.rgb,_Zenith.rgb,.47+.19*h);
                grey*=clamp(.91-.82*density+.22*(edge-.5)+_Snow*.23,.53,1.32);
                cloud=lerp(cloud,grey,wet);
                float3 nightCloud=lerp(float3(.037,.045,.06),float3(.013,.018,.029),h);
                cloud=lerp(nightCloud*(.87+.66*density+wet*.32),cloud,day);
                float opacity=lerp(.93*coverage,.55+.45*coverage,wet);
                float3 colour=lerp(sky,cloud,opacity*rim);
                return half4(colour,1);
            }
            ENDHLSL
        }
    }
}
