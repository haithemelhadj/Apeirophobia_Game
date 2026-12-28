Shader "Apeirophobia/Daybreak"
{
    Properties
    {
        _Warm ("Dust", Color) = (1,.75,.46,1)
        _Sun ("Dawn", Color) = (1,.91,.71,1)
        _Amount ("Daybreak", Range(0,1)) = 1
        _Density ("Haze", Range(.1,2)) = .84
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
                float4 _Warm, _Sun;
                float _Amount, _Density;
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

            float motes(float2 p, float time)
            {
                p = p * 7 + float2(.25 * sin(p.y * 2 + time * .55), time * .37);
                float2 cell = floor(p);
                float2 f = frac(p) - .14 - .72 * float2(hash(cell),hash(cell+95));
                float body = 1 - smoothstep(.006,.062,length(f));
                return body * smoothstep(.67,1,hash(cell+19)) * (.6+.4*sin(time*1.31+hash(cell)*21));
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
                if (entry >= end || _Amount < .001) return 0;

                // Slanted shafts share a vanishing point just above the corridor.
                const int taps = 22;
                float stepLen = (end-entry)/taps;
                float t = entry + stepLen*(.435+.13*hash(floor(i.clip.xy)));
                float2 sum = 0;
                float time = _Time.y;
                float drift = .045*sin(time*.43);
                // Filter the narrow streaks when looking straight along the corridor.
                float across = abs(ray.z - .52*ray.y + .16*ray.x);
                float detail = 1 - smoothstep(.055,.205,across*stepLen);
                float3 base = eye - center;
                [loop] for(int j=0; j<taps; ++j)
                {
                    float3 p = base + ray*t;
                    float h = p.y + 2.25;
                    float2 q = float2(p.x + .14*h, p.z + .89 - .52*h);
                    float w = max(.51,1.22-.14*h);
                    float2 d = q / float2(1.46,w);
                    float radial = dot(d,d);
                    float beam = exp2(-3.15*radial);
                    float edge = saturate(1 - .145*radial);
                    float z = d.y + .21*d.x;
                    float bars = .46 + .37*sin(z*15+drift) + .14*sin(z*36+.58);
                    bars = lerp(.53, max(.16,bars) + .27*exp2(-244*(z+.34)*(z+.34)),detail);
                    float veil = edge*edge;
                    float cut = 1-smoothstep(1.93,2.24,abs(p.y));
                    cut *= 1-smoothstep(.41,.5,max(abs(origin.x+dir.x*t),abs(origin.z+dir.z*t)));
                    sum += float2(veil*.032,beam*bars*(.29+.109*h))*cut;
                    t += stepLen;
                }
                sum *= stepLen * _Amount * _Density;
                float depth = sum.x+sum.y;
                float opacity = 1-exp(-.86*depth);
                float3 tone = lerp(_Warm.rgb,_Sun.rgb,sum.y/(depth+.002));
                // Use a camera-facing cross-section for sub-pixel floating dust.
                float3 mid = base+ray*clamp(-dot(base,ray),entry,end);
                float2 plane = float2(dot(mid, UNITY_MATRIX_V[0].xyz),dot(mid, UNITY_MATRIX_V[1].xyz));
                float dust = motes(plane,time) + .45*motes(plane*1.46+18,time*.71);
                float glow = .44*sum.y + min(1,depth*3)*dust*.98;
                return half4(tone*opacity + _Sun.rgb*glow, opacity);
            }
            ENDHLSL
        }
    }
}