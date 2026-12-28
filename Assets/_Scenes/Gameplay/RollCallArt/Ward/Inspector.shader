Shader "Apeirophobia/Inspector"
{
    Properties
    {
        _Tint ("Dust",Color) = (1,.71,.35,1)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent+12" }
        Pass
        {
            // Integrate to the first solid surface. The box itself never contributes a colour.
            Cull Front ZTest Always ZWrite Off Blend One OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _Tint;
            CBUFFER_END

            struct Varyings { float4 clip : SV_POSITION; float3 world : TEXCOORD0; };

            Varyings Vert(float4 vertex : POSITION)
            {
                Varyings o;
                o.world = TransformObjectToWorld(vertex.xyz);
                o.clip = TransformWorldToHClip(o.world);
                return o;
            }

            float hash(float2 p)
            {
                float3 v = frac(p.xyx * float3(.1031, .103, .0973));
                v += dot(v, v.yzx + 33.33);
                return frac((v.x + v.y) * v.z);
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float2 uv = GetNormalizedScreenSpaceUV(i.clip);
                float raw = SampleSceneDepth(uv);
                #if !UNITY_REVERSED_Z
                    raw = lerp(UNITY_NEAR_CLIP_VALUE,1,raw);
                #endif
                float3 eye = GetCameraPositionWS();
                float3 ray = normalize(i.world - eye);
                float3 hit = ComputeWorldSpacePosition(uv,raw,UNITY_MATRIX_I_VP);
                float3 center = TransformObjectToWorld(float3(0,0,0));
                float3 origin = TransformWorldToObject(eye);
                float3 dir = TransformWorldToObjectDir(ray,false);
                float3 inv = rcp(dir + 1e-7);
                float3 a = (-.5-origin)*inv, b = (.5-origin)*inv;
                float3 nearPlane = min(a,b), farPlane = max(a,b);
                float entry = max(0,Max3(nearPlane.x,nearPlane.y,nearPlane.z));
                float end = min(dot(hit-eye,ray),Min3(farPlane.x,farPlane.y,farPlane.z));
                if (entry >= end) return 0;

                const int taps = 16;
                float stride = (end-entry)/taps;
                float t = entry + stride * (.4 + .2 * hash(floor(i.clip.xy)));
                float sum = 0;
                [unroll]
                for(int j=0; j<taps; ++j)
                {
                    float3 p = origin + t * dir;
                    float depth = .5-p.y;
                    float r = length(p.xz)/(.046 + depth*.45);
                    sum += (1-smoothstep(.48,1,r)) * (1-smoothstep(.88,1,depth))/(1+depth*4);
                    t += stride;
                }
                float opacity = 1-exp(-sum * stride * .32);
                return half4(_Tint.rgb * opacity, opacity*.43);
            }
            ENDHLSL
        }
    }
}