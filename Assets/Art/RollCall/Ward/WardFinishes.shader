Shader "Apeirophobia/Ward finishes"
{
    Properties {
        _Weave ("Fabric", Range(0,1)) = 0
        _Value ("Reflectance", Range(.5,2)) = 1
        [HideInInspector] _Cutaway("Camera cutaway",Range(0,1))=0
        [HideInInspector] _ShelfWindow("Shelf window",Vector)=(0,0,0,0)
        [HideInInspector] _Cull("Cull",Float)=0
    }
    SubShader
    {
        Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry"}
        Pass
        {
            Tags { "LightMode"="UniversalForwardOnly" }
            Cull Off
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
                float _Weave;
                float _Value;
                float _Cutaway;
                float4 _ShelfWindow;
            CBUFFER_END
            struct Data {float4 pos:SV_POSITION;float3 world:TEXCOORD0;float3 normal:TEXCOORD1;float3 local:TEXCOORD2;half4 tint:COLOR;float fog:TEXCOORD3;};
            Data Vert(float4 vertex:POSITION,float3 normal:NORMAL,half4 col:COLOR){
                Data o;
                o.local=vertex.xyz;
                o.world=TransformObjectToWorld(vertex.xyz);
                o.pos=TransformWorldToHClip(o.world);
                o.normal=TransformObjectToWorldNormal(normal);
                o.tint=col;
                o.fog=ComputeFogFactor(o.pos.z);
                return o;
            }
            float hash(float2 x){
                float3 p=frac(x.xyx*float3(.1031,.103,.0973));
                p+=dot(p,p.yzx+33.33);
                return frac((p.x+p.y)*p.z);
            }
            float grain(float2 p){
                float2 i=floor(p),u=frac(p);u=u*u*(3-2*u);
                return lerp(lerp(hash(i),hash(i+float2(1,0)),u.x),lerp(hash(i+float2(0,1)),hash(i+1),u.x),u.y);
            }
            half3 lit(Light l,half3 n,half3 eye,half3 color){
                half diffuse=saturate((dot(l.direction,n)+.15)*.87);
                half spec=pow(saturate(dot(n,SafeNormalize(l.direction+eye))),28);
                return (color*diffuse+spec*lerp(.047,.003,_Weave))*l.color*l.distanceAttenuation*l.shadowAttenuation;
            }
            half4 Frag(Data i, FRONT_FACE_TYPE facing : FRONT_FACE_SEMANTIC):SV_Target
            {
                if (_Cutaway > .001)
                {
                    float noise = frac(52.982 * frac(dot(floor(i.pos.xy),float2(.06711056,.00583715))));
                    float fade = _Cutaway;
                    if (_ShelfWindow.w > 0)
                    {
                        // Only reveal pixels between the lens and Theo. Both
                        // sections use one continuous opening across the seam.
                        float3 rel = i.world - _ShelfWindow.xyz;
                        float3 view = GetWorldSpaceNormalizeViewDir(i.world);
                        float alongRay = dot(rel,view);
                        float radius = length(rel - alongRay*view);
                        fade *= (1-smoothstep(.48,.81,radius))*smoothstep(0,.2,alongRay);
                    }
                    clip(noise-fade);
                }
                half3 n=normalize(i.normal);
                half3 eye=GetWorldSpaceNormalizeViewDir(i.world);
                n*=IS_FRONT_VFACE(facing,1.0,-1.0);
                float2 uv=i.local.xy+i.local.z*float2(.42,.86);
                float flecks=grain(uv*74);
                float stain=grain(uv*3.6)*.64+grain(uv*12)*.36;
                float wear=smoothstep(.28,.72,stain+flecks*.17);
                float wood=grain(uv*float2(81,4));
                float detail=lerp(.36+.51*wear+.34*wood,.64+.36*stain+.22*flecks,_Weave);
                float2 yarn=float2(uv.x+uv.y,uv.x-uv.y)*930;
                float2 atten=saturate(1-fwidth(yarn)*.33);
                detail+=dot(sin(yarn)*atten,float2(.067,.041))*_Weave;
                half3 base=i.tint.rgb*detail*_Value;
                half3 sum=base*(SampleSH(n)+half3(.079,.096,.103));
                sum+=lit(GetMainLight(TransformWorldToShadowCoord(i.world)),n,eye,base);
                InputData inputData=(InputData)0;
                inputData.positionWS=i.world;
                inputData.normalizedScreenSpaceUV=GetNormalizedScreenSpaceUV(i.pos);
                uint count=GetAdditionalLightsCount();
                LIGHT_LOOP_BEGIN(count)
                    Light l=GetAdditionalLight(lightIndex,i.world);
                    sum+=lit(l,n,eye,base);
                LIGHT_LOOP_END
                sum*=lerp(.41,1,smoothstep(0,.36,i.world.y));
                return half4(MixFog(sum,i.fog),1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
    }
}
