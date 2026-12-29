Shader "Apeirophobia/Clock tower threshold"
{
    Properties
    {
        [Toggle] _Floor ("Project onto landing", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent-8" }
        Pass
        {
            Cull Off ZWrite Off Blend One OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float _Floor;
            CBUFFER_END
            struct Varyings { float4 position : SV_POSITION; float3 local : TEXCOORD0; };
            Varyings Vert(float4 vertex:POSITION)
            {
                Varyings o;
                o.position=TransformObjectToHClip(vertex.xyz);
                o.local=vertex.xyz;
                return o;
            }
            half4 Frag(Varyings i):SV_Target
            {
                half3 amber=half3(1,.451,.116);
                if(_Floor>.5)
                {
                    // The angled shaft widens toward the camera, then fades at the nosing.
                    float d=saturate(.5-i.local.y);
                    float x=i.local.x+.5;
                    float offset=x-(.746-.453*d);
                    float edge=abs(offset)/(.183+.126*d);
                    half penumbra=1-smoothstep(.74-.36*d,1,edge);
                    half fade=(1-smoothstep(.46,1,d))*exp2(-1.96*d);
                    half stripe=.91+.09*smoothstep(.013,.028,abs(offset+.043));
                    return half4(amber*penumbra*fade*stripe*.88,0);
                }
                // Frosted service glass. The projected sash breaks up the light.
                float u=i.local.x/.774;
                float h=i.local.y/2.415;
                half edge=smoothstep(.67,1,abs(u));
                half sash=1-.26*(1-smoothstep(.016,.045,abs(h+.183*u-.71)));
                sash*=1-.21*(1-smoothstep(.022,.077,abs(u-.27)));
                half shine=.58+.75*(1-h)+.28*cos(u*2.8);
                return half4(amber*shine*sash*(1-.39*edge),1);
            }
            ENDHLSL
        }
    }
}
