Shader "Strait/Plume"
{
    Properties {
        [Enum(UnityEngine.Rendering.BlendMode)] _Dst("Destination", Float)=10
        _Glow("Emissive intensity",Float)=0
    }
    SubShader
    {
        Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent+8" "IgnoreProjector"="True"}
        Pass
        {
            Blend SrcAlpha [_Dst]
            ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half _Glow;
            CBUFFER_END
            struct Vertex {float4 vertex:POSITION;half4 color:COLOR;float2 uv:TEXCOORD0;};
            struct Vary {float4 pos:SV_POSITION;half4 color:COLOR;float2 uv:TEXCOORD0;};
            Vary vert(Vertex i){
                Vary o;
                o.pos=TransformObjectToHClip(i.vertex.xyz);
                o.uv=i.uv*2-1;o.color=i.color;
                return o;
            }
            float hash(float2 p) {
                float3 h=frac(p.xyx*float3(.1031,.1030,.0973));
                h+=dot(h,h.yzx+33.33);
                return frac((h.x+h.y)*h.z);
            }
            float noise(float2 q){
                float2 g=floor(q),t=frac(q);
                t=t*t*(3-2*t);
                return lerp(lerp(hash(g),hash(g+float2(1,0)),t.x),
                            lerp(hash(g+float2(0,1)),hash(g+1),t.x),t.y);
            }
            half4 frag(Vary i):SV_Target{
                half r=dot(i.uv,i.uv);
                half f=saturate(1-r);
                half4 c=i.color;
                // Swirling edges break up circular billboards, including at close zoom.
                float2 p=i.uv*2.37+float2(.17,-.39)*_Time.y;
                half eddy=noise(p+.49*noise(p*2.3));
                half curl=eddy*.51h+noise(p*2.64+eddy)*.29h+noise(p*6.38-eddy)*.20h;
                if(_Glow>0){
                    half core=saturate((curl-.27h)*2.27h+.19h*f);
                    half envelope=smoothstep(.18h,.77h,f*.61h+curl*.87h-.139h);
                    c.rgb*=lerp(half3(1,.34,.083),half3(1,.87,.68),core*core)*(_Glow*f);
                    c.a*=f*envelope*(.098h+core*core*.94h);
                } else {
                    half shade=saturate(.21h+.73h*curl+.16h*i.uv.y);
                    c.rgb*=.31h+shade*_MainLightColor.rgb*.49h;
                    c.a*=smoothstep(.29h,.88h,f*.69h+curl*.9h-.106h)*sqrt(f);
                }
                return c;
            }
            ENDHLSL
        }
    }
}
