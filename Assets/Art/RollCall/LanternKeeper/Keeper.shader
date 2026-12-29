Shader "Apeirophobia/Keeper"
{
    Properties
    {
        [HDR] _EmissionColor("Flame", Color)=(0,0,0,0)
        _BaseMap("Wax and wear",2D)="white"{}
        _BaseColor("Dye",Color)=(1,1,1,1)
        _BumpMap("Grain",2D)="bump"{}
        _BumpScale("Relief",Range(0,1))=.5
        _MetallicGlossMap("Oxidation and gloss",2D)="white"{}
        _Metallic("Metallic",Range(0,1))=0
        _Smoothness("Gloss",Range(0,1))=.5
        [HideInInspector] _Window("Theo",Vector)=(0,0,0,0)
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
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap);
            TEXTURE2D(_MetallicGlossMap); SAMPLER(sampler_MetallicGlossMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _Window;
                half4 _BaseColor, _EmissionColor;
                half _Metallic, _Smoothness, _BumpScale;
            CBUFFER_END
            struct Varyings
            {
                float4 pos:SV_POSITION;
                float3 world:TEXCOORD0;
                float2 uv:TEXCOORD1;
                half3 normal:TEXCOORD2;
                half4 tangent:TEXCOORD3;
                half fog:TEXCOORD4;
            };
            Varyings Vert(float3 pos:POSITION, float3 normal:NORMAL, float4 tangent:TANGENT, float2 uv:TEXCOORD0)
            {
                Varyings o;
                o.world=TransformObjectToWorld(pos);
                o.pos=TransformWorldToHClip(o.world);
                o.uv=uv;
                o.normal=TransformObjectToWorldNormal(normal);
                o.tangent=half4(TransformObjectToWorldDir(tangent.xyz),tangent.w*GetOddNegativeScale());
                o.fog=ComputeFogFactor(o.pos.z);
                return o;
            }
            half4 Frag(Varyings i, FRONT_FACE_TYPE facing:FRONT_FACE_SEMANTIC):SV_Target
            {
                float3 eye=GetWorldSpaceNormalizeViewDir(i.world);
                float3 rel=i.world-_Window.xyz;
                float along=dot(rel,eye);
                float r=length(rel-along*eye);
                float aperture=(1-smoothstep(.39,.82,r))*smoothstep(-.04,.2,along);
                float grain=frac(52.982*frac(dot(floor(i.pos.xy),float2(.06711,.00584))));
                clip(grain-.95*_Window.w*aperture);
                half3 n=normalize(i.normal)*IS_FRONT_VFACE(facing,1,-1);
                half3 t=normalize(i.tangent.xyz);
                half3 b=cross(n,t)*i.tangent.w;
                half3 detail=UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap,sampler_BumpMap,i.uv),_BumpScale);
                n=normalize(mul(detail,half3x3(t,b,n)));
                half4 mask=SAMPLE_TEXTURE2D(_MetallicGlossMap,sampler_MetallicGlossMap,i.uv);
                SurfaceData s=(SurfaceData)0;
                s.albedo=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv).rgb*_BaseColor.rgb;
                s.metallic=_Metallic*mask.r;
                s.smoothness=_Smoothness*mask.a;
                s.emission=_EmissionColor.rgb*(.4+1.7*pow(saturate(dot(n,eye)),3));
                s.occlusion=1;
                s.alpha=1;
                s.normalTS=detail;
                InputData d=(InputData)0;
                d.positionWS=i.world;
                d.normalWS=n;
                d.viewDirectionWS=eye;
                d.shadowCoord=TransformWorldToShadowCoord(i.world);
                d.normalizedScreenSpaceUV=GetNormalizedScreenSpaceUV(i.pos);
                d.bakedGI=SampleSH(n)+half3(.12,.14,.173);
                d.shadowMask=1;
                d.vertexLighting=VertexLighting(i.world,n);
                half3 col=UniversalFragmentPBR(d,s).rgb;
                return half4(MixFog(col,i.fog),1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
    }
}
