Shader "Apeirophobia/Scullery"
{
    Properties
    {
        _Gain ("Patina brightness", Range(.4,2.5)) = 1
        [HideInInspector] _Cull("Cull",Float)=2
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float _Gain;
            CBUFFER_END
            struct Data
            {
                float4 pos:SV_POSITION;
                float3 world:TEXCOORD0;
                float3 normal:TEXCOORD1;
                float3 local:TEXCOORD2;
                half4 tint:COLOR;
                float fog:TEXCOORD3;
                half2 finish:TEXCOORD4;
            };
            Data Vert(float4 vertex:POSITION,float3 normal:NORMAL,half4 col:COLOR,half2 finish:TEXCOORD0)
            {
                Data o;
                o.local=vertex.xyz;
                o.world=TransformObjectToWorld(vertex.xyz);
                o.pos=TransformWorldToHClip(o.world);
                o.normal=TransformObjectToWorldNormal(normal);
                o.tint=col;
                o.finish=finish;
                o.fog=ComputeFogFactor(o.pos.z);
                return o;
            }
            float hash(float2 q)
            {
                float3 p=frac(q.xyx*float3(.1031,.103,.0973));
                p+=dot(p,p.yzx+33.33);
                return frac((p.x+p.y)*p.z);
            }
            float grain(float2 p)
            {
                float2 i=floor(p),u=frac(p);
                u=u*u*(3-2*u);
                return lerp(lerp(hash(i),hash(i+float2(1,0)),u.x),lerp(hash(i+float2(0,1)),hash(i+1),u.x),u.y);
            }
            half4 Frag(Data i):SV_Target
            {
                // The model stores metalness and smoothness in UV0. Values over 1 mark a lamp.
                float2 p=i.local.xy+i.local.z*float2(.64,.85);
                float2 footprint=fwidth(p);
                half n=grain(p*6.7)*.55+grain(p*22)*.3+.15*grain(p*float2(54,5));
                half detail=lerp(.5,grain(p*121),saturate(1-93*max(footprint.x,footprint.y)));
                half patina=smoothstep(.56,.82,n+.18*detail);
                half glow=step(1.2,i.finish.x);
                half3 paint=SRGBToLinear(i.tint.rgb);
                half3 base=paint*_Gain*(.61+.58*n+.18*detail);
                base=lerp(base,half3(.047,.112,.092),patina*saturate(i.finish.x-.35)*.92);
                InputData input=(InputData)0;
                input.positionWS=i.world;
                input.positionCS=i.pos;
                input.normalWS=normalize(i.normal);
                input.viewDirectionWS=GetWorldSpaceNormalizeViewDir(i.world);
                input.shadowCoord=TransformWorldToShadowCoord(i.world);
                input.normalizedScreenSpaceUV=GetNormalizedScreenSpaceUV(i.pos);
                input.bakedGI=max(SampleSH(input.normalWS),half3(.094,.129,.15));
                input.shadowMask=1;
                SurfaceData s=(SurfaceData)0;
                s.albedo=base;
                s.metallic=saturate(i.finish.x-.26*patina);
                s.smoothness=saturate(i.finish.y-.16*patina+.14*(detail-.5));
                s.alpha=1;
                s.normalTS=half3(0,0,1);
                s.occlusion=lerp(.54,1,smoothstep(.03,.24,i.world.y));
                s.emission=paint*glow*2.85+base*half3(.059,.073,.083);
                // Dedicated UV codes separate the firebox and glazed basement openings from lamps.
                if (i.finish.x>2.04 && i.finish.x<2.23)
                {
                    float2 flame=i.local.xy*float2(8,3);
                    flame.y-=_Time.y*1.82;
                    float curl=grain(flame+grain(flame*.74))+.36*grain(flame*2.63);
                    half heat=smoothstep(.23,.99,curl+.38*(1.74-i.local.y));
                    s.emission=lerp(half3(.98,.045,.003),half3(6.7,2.48,.27),heat);
                }
                if (i.finish.x>1.3 && i.finish.x<1.6)
                    s.emission=paint*(.48+.37*n+.19*grain(p*float2(94,3)));
                half3 color=UniversalFragmentPBR(input,s).rgb;
                return half4(MixFog(color,i.fog),1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
    }
}
