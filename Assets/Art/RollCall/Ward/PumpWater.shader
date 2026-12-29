Shader "Apeirophobia/Pump water"
{
    Properties
    {
        _Deep("Deep",Color)=(.023,.117,.137,1)
        _Sky("North light",Color)=(.52,.77,.86,1)
        _Wake("Footstep",Vector)=(0,0,-10,0)
        _Fold("Paper",Vector)=(0,0,0,0)
        _Origin("Basin",Vector)=(0,0,0,0)
    }
    SubShader
    {
        Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent-50"}
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _Deep, _Sky, _Wake, _Fold, _Origin;
            CBUFFER_END
            struct Input { float4 position : SV_POSITION; float3 world : TEXCOORD0; };
            Input Vert(float4 vertex:POSITION)
            {
                Input o;
                o.world=TransformObjectToWorld(vertex.xyz);
                o.position=TransformWorldToHClip(o.world);
                return o;
            }
            float hash(float2 p)
            {
                float3 a=frac(p.xyx*float3(.1031,.103,.0973));
                a+=dot(a,a.yzx+33.33);
                return frac((a.x+a.y)*a.z);
            }
            float tide(float2 p)
            {
                float2 i=floor(p), f=frac(p);
                f=f*f*(3-2*f);
                return lerp(lerp(hash(i),hash(i+float2(1,0)),f.x),
                    lerp(hash(i+float2(0,1)),hash(i+1),f.x),f.y);
            }
            float ring(float r,float t,float spread)
            {
                return (1-smoothstep(.01,.058,abs(r-.09-t*spread)))*(1-smoothstep(.05,1.6,t));
            }
            half4 Frag(Input i):SV_Target
            {
                float t=_Time.y;
                float2 p=i.world.xz;
                float3 eye=GetWorldSpaceNormalizeViewDir(i.world);
                float d=length(p-_Wake.xy);
                float age=max(0,t-_Wake.z);
                float bird=length(p-_Fold.xy);
                float ripples=ring(d,age,.8)*_Wake.w+ring(d,max(0,age-.22),.75)*_Wake.w*.52;
                ripples+=ring(bird,frac(t*.65)*1.54,.44)*.68;
                float2 uv=p*float2(7.4,1.69);
                float drift=tide(uv+float2(.86*t,-.45*t));
                float n=tide(uv*2.8+float2(-1.12*t,t*.55)+drift);
                float m=tide(uv*5.5+float2(t*1.8,.66*t));
                float wave=drift*.47+n*.32+m*.21-.5;
                // Project the line of arched windows into the moving surface, clipped by the tanks.
                float travel=(i.world.x-_Origin.x)/max(.11,eye.x);
                float z=i.world.z-_Origin.z-eye.z*travel+wave*.94;
                float y=i.world.y+travel*(eye.y+wave*.31);
                float pane=abs(z-4.46*clamp(round(z/4.46),-1,1));
                float glass=(1-smoothstep(.84,1.16,pane))*smoothstep(.96,1.48,y)*(1-smoothstep(4.9,5.96,y));
                glass*=.61+.39*smoothstep(0,.132,abs(frac(pane*1.82+.5)-.5));
                glass*=smoothstep(.14,.57,eye.x);
                float rim=pow(1-saturate(eye.y),3.2);
                float3 col=_Deep.rgb*(1.06+wave)+float3(.012,.041,.046)*(.34+rim);
                col+=_Sky.rgb*(glass*(.21+rim*.81)*(.57+n*.74+wave*.72));
                col+=float3(.97,.424,.094)*exp(-abs(z-5.34+wave)*3.3)*(.12+rim*.46);
                col+=_Sky.rgb*(ripples*.86+smoothstep(.204,.372,wave)*(.46+glass*1.33));
                col+=float3(.063,.164,.174)*smoothstep(.51,.79,m)*(.18+rim*.72);
                col*=.63+.37*smoothstep(.05,.31,bird);
                return half4(col,saturate(.63+rim*.53+glass*.2+ripples*.28));
            }
            ENDHLSL
        }
    }
}
