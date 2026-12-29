Shader "Apeirophobia/Night air"
{
    Properties
    {
        _Tint ("Colour",Color) = (1,1,1,1)
        _Kind ("Effect",Float) = 0
    }
    SubShader
    {
        Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent"}
        Pass
        {
            ZWrite Off Cull Off Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _Tint;
                float _Kind;
            CBUFFER_END
            struct Varyings {float4 pos:SV_POSITION;float2 uv:TEXCOORD0;float3 world:TEXCOORD1;};
            Varyings Vert(float4 vertex:POSITION,float2 uv:TEXCOORD0)
            {
                Varyings o;
                o.world=TransformObjectToWorld(vertex.xyz);
                o.pos=TransformWorldToHClip(o.world);
                o.uv=uv;
                return o;
            }
            float hash(float2 p)
            {
                float3 v=frac(p.xyx*float3(.1031,.103,.0973));
                v+=dot(v,v.yzx+33.33);
                return frac((v.x+v.y)*v.z);
            }
            float noise(float2 p)
            {
                float2 i=floor(p),f=frac(p);
                f=f*f*(3-2*f);
                return lerp(lerp(hash(i),hash(i+float2(1,0)),f.x),lerp(hash(i+float2(0,1)),hash(i+1),f.x),f.y);
            }
            float bars(float x,float n,float blur)
            {
                return smoothstep(0,blur,abs(frac(x*n+.5)-.5));
            }
            half4 Frag(Varyings i):SV_Target
            {
                float2 uv=i.uv;
                float2 d=abs(uv-.5)*2;
                float4 col=_Tint;
                float t=_Time.y;
                if(_Kind<.5) // feathered contact shadow or glow
                {
                    col.a*=pow(saturate(1-dot(d,d)),2);
                }
                else if(_Kind<1.5) // a slanted window pattern on the boards
                {
                    float2 g=float2(uv.x+.19*(uv.y-.5),uv.y);
                    float2 q=abs(g-.5)*2;
                    col.a*=(1-smoothstep(.68,.93,q.x))*(1-smoothstep(.55,.99,q.y));
                    col.a*=.33+.67*bars(g.x,5,.28)*bars(g.y,4,.23);
                    col.a*=.72+.3*noise(g*float2(21,9));
                }
                else if(_Kind<2.5) // shafts and suspended particles
                {
                    float x=(uv.x-.5+.20*(uv.y-.5))/(1.3-.44*uv.y)+.5;
                    float fog=.6+.3*noise(float2(x*11+t*.04,uv.y*2))+.1*noise(float2(65*x,1));
                    float edge=(1-smoothstep(.22,.43,abs(x-.5)))*smoothstep(0,.36,uv.y)*(1-smoothstep(.78,1,uv.y));
                    float2 grid=uv*float2(25,30)+float2(.25*sin(t*.61+uv.y*7),t*.18);
                    float2 cell=floor(grid);
                    float dotSize=length(frac(grid)-.18-.62*float2(hash(cell),hash(cell+95)));
                    float mote=(1-smoothstep(.009,.055,dotSize))*smoothstep(.77,1,hash(cell+18));
                    col.a*=edge*(fog*(.58+.42*bars(x,6,.24))+5*mote);
                }
                else if(_Kind<3.5) // hand-blown panes with vertical streaks
                {
                    float2 pixel=fwidth(uv);
                    float filter=saturate(1-96*max(pixel.x,pixel.y));
                    float fine=noise(uv*float2(168,16))*.17+noise(uv*174)*.11;
                    float m=noise(uv*float2(8,4))*.47+noise(uv*float2(46,5))*.25+lerp(.14,fine,filter);
                    col.rgb*= (.25+1.35*m)*(.52+.48*uv.y)*(1-.56*smoothstep(.64,1,max(d.x,d.y)));
                }
                else if(_Kind>4.5) // Steam above the serving hatch
                {
                    float phase=t*.34+i.world.z*.63;
                    float2 p=float2(uv.x,uv.y-phase*.59);
                    float bend=noise(p*float2(2,4))-.5;
                    float x=abs(uv.x-.5+bend*(.13+.48*uv.y));
                    float density=noise(p*float2(6,7)+bend)*.75+noise(p*float2(11,19))*.25;
                    float edge=1-smoothstep(.0,.085+.39*uv.y,x);
                    col.a*=edge*smoothstep(.01,.14,uv.y)*(1-smoothstep(.21,.95,uv.y))*smoothstep(.16,.8,density);
                }
                else // condensation and old wash on plaster
                {
                    float n=noise(uv*float2(40,4))*.64+.36*noise(uv*float2(142,16));
                    col.a*=smoothstep(.19,.72,n)*(.26+.74*pow(d.y,2));
                }
                return half4(col.rgb,saturate(col.a));
            }
            ENDHLSL
        }
    }
}
