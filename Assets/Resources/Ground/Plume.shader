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
                if(_Glow>0){
                    c.rgb*=(_Glow*f);
                    c.a*=f*f;
                } else {
                    half curl=noise(i.uv*3.3)*.66+noise(i.uv*8.7)*.34;
                    half shade=saturate(.36+.44*curl+.18*i.uv.y);
                    c.rgb*=.39+shade*_MainLightColor.rgb*.45;
                    c.a*=saturate(f*1.9-.82+curl)*f;
                }
                return c;
            }
            ENDHLSL
        }
    }
}
