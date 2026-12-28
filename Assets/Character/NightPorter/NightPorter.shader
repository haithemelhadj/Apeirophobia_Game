Shader "Apeirophobia/Night Porter"
{
    Properties {
        _Value ("Reflectance", Range(.5,2)) = 1
        [NoScaleOffset] _Melton ("Brushed wool", 2D) = "gray" {}
        [NoScaleOffset] _RibKnit ("Scarf knit", 2D) = "gray" {}
        [NoScaleOffset] _Calfskin ("Worn leather", 2D) = "gray" {}
        [NoScaleOffset] _Brass ("Tarnished brass", 2D) = "gray" {}
        _Repeat ("Repeats per metre", Range(1,10)) = 3.5
        _Relief ("Surface relief", Range(0,2)) = .78
        _Bounce ("Window bounce", Range(0,2)) = 1
        [HideInInspector] _Cutaway("Camera cutaway",Range(0,1))=0
        [HideInInspector] _Cull("Cull",Float)=0
    }
    SubShader
    {
        Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry"}
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float4 _Anchor, _Right, _Wind;
            float _Value, _Repeat, _Relief, _Bounce, _Cutaway;
        CBUFFER_END

        float3 GarmentPosition(float4 vertex)
        {
            float3 p=TransformObjectToWorld(vertex.xyz);
            // The scarf is the only piece given a trailing direction by TheoGait.
            if (dot(_Right.xyz,_Right.xyz)>.5) {
                float k=saturate((_Anchor.y-p.y-.055)*2.24);
                float3 w=_Wind.xyz;
                float bend=k*k;
                // Twist around the length of the scarf so the hem stays visible in profile.
                float width=dot(p-_Anchor.xyz,_Right.xyz);
                float3 back=float3(_Right.z,0,-_Right.x);
                float lift=saturate(length(w)*3.25);
                float twist=k*(.82+.14*sin(_Time.y*3.8-k*3));
                p+=width*((cos(twist)-1)*_Right.xyz+sin(twist)*lerp(back,float3(0,-1,0),lift));
                p+=bend*(w+float3(w.z,0,-w.x)*.15*sin(_Time.y*7-5*k));
                p.y+=bend*length(w)*(.48+.11*sin(_Time.y*10-6*k));
            }
            return p;
        }

        void CameraCutaway(float2 pixel)
        {
            if (_Cutaway > .001)
            {
                float pattern = frac(52.982 * frac(dot(floor(pixel), float2(.06711056,.00583715))));
                clip(pattern - _Cutaway);
            }
        }

        half4 ShadowFrag() : SV_Target { return 0; }
        half4 DepthFrag(float4 pos : SV_POSITION) : SV_Target
        {
            CameraCutaway(pos.xy);
            return 0;
        }
        ENDHLSL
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
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BLENDING
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BOX_PROJECTION
            TEXTURE2D(_Melton);
            TEXTURE2D(_RibKnit);
            TEXTURE2D(_Calfskin);
            TEXTURE2D(_Brass);
            SAMPLER(sampler_Melton);
            struct Data {float4 pos:SV_POSITION;float3 world:TEXCOORD0;float3 normal:TEXCOORD1;float2 uv:TEXCOORD2;half4 tint:COLOR;float fog:TEXCOORD3;float2 finish:TEXCOORD4;half4 tangent:TEXCOORD5;half3 vertexLight:TEXCOORD6;};
            Data Vert(float4 vertex:POSITION,float3 normal:NORMAL,half4 col:COLOR,float2 uv:TEXCOORD0,float2 finish:TEXCOORD1,float4 tangent:TANGENT){
                Data o;
                o.uv=uv*_Repeat;
                o.finish=finish;
                o.tangent=half4(TransformObjectToWorldDir(tangent.xyz),tangent.w*GetOddNegativeScale());
                float3 p=GarmentPosition(vertex);
                o.world=p;
                o.pos=TransformWorldToHClip(o.world);
                o.normal=TransformObjectToWorldNormal(normal);
                o.tint=col;
                o.vertexLight=VertexLighting(p,o.normal);
                o.fog=ComputeFogFactor(o.pos.z);
                return o;
            }

            // Linear RGBA stores tangent normal XY, perceptual roughness and dye variation.
            half4 SurfaceMap(int id, float2 uv)
            {
                float2 dx=ddx(uv), dy=ddy(uv);
                half roughness=id==4 ? .52 : id==5 ? .26 : id==6 ? .79 : .94;
                half4 result=half4(.5,.5,roughness,.5);
                if (id==0) result=SAMPLE_TEXTURE2D_GRAD(_Melton,sampler_Melton,uv,dx,dy);
                else if (id==1) result=SAMPLE_TEXTURE2D_GRAD(_Calfskin,sampler_Melton,uv,dx,dy);
                else if (id==2) result=SAMPLE_TEXTURE2D_GRAD(_Brass,sampler_Melton,uv,dx,dy);
                else if (id==3) result=SAMPLE_TEXTURE2D_GRAD(_RibKnit,sampler_Melton,uv,dx,dy);
                return result;
            }

            half4 Frag(Data i, FRONT_FACE_TYPE facing : FRONT_FACE_SEMANTIC):SV_Target
            {
                CameraCutaway(i.pos.xy);
                int id=(int)round(i.finish.x);
                half4 map=SurfaceMap(id,i.uv);
                half3 normal=normalize(i.normal)*IS_FRONT_VFACE(facing,1.0,-1.0);
                half3 tangent=SafeNormalize(i.tangent.xyz);
                half3 bitangent=cross(normal,tangent)*i.tangent.w;
                half2 xy=(map.rg*2-1)*_Relief;
                half3 n=SafeNormalize(xy.x*tangent+xy.y*bitangent+sqrt(saturate(1-dot(xy,xy)))*normal);
                half3 eye=GetWorldSpaceNormalizeViewDir(i.world);
                half sky=saturate(dot(n,normalize(half3(.27,.83,-.49)))*.77+.23);

                InputData inputData=(InputData)0;
                inputData.positionWS=i.world;
                inputData.normalWS=n;
                inputData.viewDirectionWS=eye;
                inputData.normalizedScreenSpaceUV=GetNormalizedScreenSpaceUV(i.pos);
                inputData.shadowCoord=TransformWorldToShadowCoord(i.world);
                inputData.vertexLighting=i.vertexLight;
                inputData.shadowMask=half4(1,1,1,1);
                inputData.bakedGI=SampleSH(n)+_Bounce*(half3(.18,.20,.24)+sky*half3(.47,.61,.70));

                SurfaceData surface=(SurfaceData)0;
                surface.albedo=saturate(i.tint.rgb*(.56+.88*map.a)*_Value);
                surface.metallic=id==2?1:0;
                surface.smoothness=1-map.b;
                surface.occlusion=saturate(i.finish.y);
                surface.alpha=1;
                surface.normalTS=half3(0,0,1);
                if (id==5) surface.emission=surface.albedo*.28;
                half3 color=UniversalFragmentPBR(inputData,surface).rgb;
                // Grazing fibre sheen along the wool silhouette.
                if (id==0 || id==3) {
                    half edge=pow(1-saturate(dot(n,eye)),3);
                    color+=_Bounce*half3(.35,.54,.72)*edge*(.033+surface.albedo*.36)*surface.occlusion;
                }
                return half4(MixFog(color,i.fog),1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ColorMask 0
            Cull Off
            HLSLPROGRAM
            #pragma vertex ShadowVert
            #pragma fragment ShadowFrag
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            float3 _LightDirection;
            float3 _LightPosition;
            float4 ShadowVert(float4 vertex:POSITION, float3 normal:NORMAL):SV_POSITION
            {
                float3 p=GarmentPosition(vertex);
                #if defined(_CASTING_PUNCTUAL_LIGHT_SHADOW)
                    float3 lightDir=normalize(_LightPosition-p);
                #else
                    float3 lightDir=_LightDirection;
                #endif
                float3 biased=ApplyShadowBias(p,TransformObjectToWorldNormal(normal),lightDir);
                return ApplyShadowClamping(TransformWorldToHClip(biased));
            }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ColorMask R
            Cull Off
            HLSLPROGRAM
            #pragma vertex DepthVert
            #pragma fragment DepthFrag
            float4 DepthVert(float4 vertex:POSITION):SV_POSITION
            {
                return TransformWorldToHClip(GarmentPosition(vertex));
            }
            ENDHLSL
        }
    }
}