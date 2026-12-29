Shader "Apeirophobia/Traces"
{
    Properties
    {
        _Rise ("Height behind glass",Range(0,1)) = 0
        _Print ("Dust on oak",Float) = 0
    }
    SubShader
    {
        Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent+5"}
        Pass
        {
            ZWrite Off Cull Off Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float _Rise;
                float _Print;
            CBUFFER_END
            struct Varyings { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; };
            Varyings Vert(float4 vertex:POSITION,float2 uv:TEXCOORD0)
            {
                Varyings o;
                o.pos=TransformObjectToHClip(vertex.xyz);
                o.uv=uv;
                return o;
            }
            float grain(float2 p)
            {
                float3 v=frac(p.xyx*float3(.103,.109,.137));
                v+=dot(v,v.zxy+31.17);
                return frac((v.x+v.y)*v.z);
            }
            half4 Frag(Varyings i):SV_Target
            {
                float2 p=i.uv*2-1;
                float grit=grain(floor(i.uv*float2(53,91)));
                if (_Print>.5)
                {
                    p.x+=.065*sin(p.y*4);
                    float sole=length((p-float2(0,.33))/float2(.74,.56));
                    float heel=length((p+float2(0,.56))/float2(.54,.30));
                    float edge=min(sole,heel)+grit*.17;
                    float tread=smoothstep(.05,.23,abs(frac(p.y*6+.3*abs(p.x))-.5));
                    float opacity=(1-smoothstep(.78,1.12,edge))*(.43+.57*grit);
                    return half4(.63,.68,.56,opacity*(.62+.26*tread));
                }
                // Diffuse interruption of the light through the frosted transom.
                p.x+=.04*sin(_Time.y*1.24)+.05*grit;
                p.y+=1.18*(1-_Rise);
                float head=length((p-float2(.09,.34))*float2(2.8,2.62))-.92;
                float shoulders=length((p+float2(.07,.73))*float2(1.36,1.25))-1;
                float mask=1-smoothstep(-.21,.47,min(head,shoulders));
                float frame=1-smoothstep(.81,1,abs(p.x));
                return half4(.004,.011,.014,.91*frame*mask*_Rise);
            }
            ENDHLSL
        }
    }
}