Shader "Apeirophobia/Wool"
{
    Properties { _Tint("Rust",Color)=(.74,.22,.075,1) }
    SubShader
    {
        Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque"}
        Pass
        {
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _Tint;
                float4 _Wind;
                float4 _Anchor;
                float4 _Right;
            CBUFFER_END
            struct Varyings { float4 pos:SV_POSITION;float2 uv:TEXCOORD0;float3 normal:TEXCOORD1;float fog:TEXCOORD2; };
            Varyings Vert(float4 vertex:POSITION,float3 normal:NORMAL,float2 uv:TEXCOORD0)
            {
                float3 p=TransformObjectToWorld(vertex.xyz);
                float k=saturate((_Anchor.y-p.y-.08)*2.04);
                float3 w=_Wind.xyz;
                float bend=k*k;
                // Twist around the length of the scarf so the hem stays visible in profile.
                float width=dot(p-_Anchor.xyz,_Right.xyz);
                float3 back=float3(_Right.z,0,-_Right.x);
                float twist=k*(.87+.14*sin(_Time.y*3.8-k*3));
                p+=width*((cos(twist)-1)*_Right.xyz+sin(twist)*back);
                p+=bend*(w+float3(w.z,0,-w.x)*.15*sin(_Time.y*7-5*k));
                p.y+=bend*length(w)*(.48+.11*sin(_Time.y*10-6*k));
                Varyings o;
                o.pos=TransformWorldToHClip(p);
                o.normal=TransformObjectToWorldNormal(normal);
                o.uv=uv;
                o.fog=ComputeFogFactor(o.pos.z);
                return o;
            }
            half4 Frag(Varyings i):SV_Target
            {
                float shade=.32+.55*abs(dot(normalize(i.normal),normalize(float3(.55,.79,.24))));
                return half4(MixFog(_Tint.rgb*shade*(1+.07*sin(i.uv.x*270)),i.fog),1);
            }
            #pragma multi_compile_fog
            ENDHLSL
        }
    }
}