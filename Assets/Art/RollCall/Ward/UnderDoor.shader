Shader "Apeirophobia/Under the door"
{
    Properties
    {
        [HDR] _Colour ("Light", Color) = (1,.45,.13,1)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent-5" }
        Pass
        {
            Cull Off ZWrite Off Blend One One
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Colour;
            CBUFFER_END
            struct Varyings { float4 clip: SV_POSITION; float2 uv: TEXCOORD0; };
            Varyings Vert(float4 vertex: POSITION)
            {
                Varyings o;
                o.clip = TransformObjectToHClip(vertex.xyz);
                o.uv = vertex.xy + .5;
                return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                float d = saturate(1-i.uv.y);
                float width = abs(i.uv.x-.5)*2 / (.66+.32*d);
                float edge = 1-smoothstep(.88-.34*d, 1, width);
                float pool = exp2(-5.6*d) * (1-smoothstep(.65,1,d));
                float slats = .97+.03*sin(24*width+2*d);
                return half4(_Colour.rgb * (edge * pool * slats * .39),0);
            }
            ENDHLSL
        }
    }
}