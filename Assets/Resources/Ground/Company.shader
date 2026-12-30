Shader "Strait/Company contact" {
    Properties { _Signal ("Signal", Color)=(.08,.86,.98,0) }
    SubShader {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-34" "RenderType"="Transparent" }
        Pass {
            Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Signal;
            CBUFFER_END
            struct Vertex { float3 p:POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Pixel { float4 p:SV_POSITION; float2 uv:TEXCOORD0; };
            Pixel vert(Vertex v){
                UNITY_SETUP_INSTANCE_ID(v);
                Pixel o;
                o.p=TransformObjectToHClip(v.p);
                o.uv=v.p.xz*2.6;
                return o;
            }
            half4 frag(Pixel i):SV_Target {
                float r=length(i.uv);
                half shadow=.63*(1-smoothstep(.025,1.29,r));
                half light=0;
                if(_Signal.a>.5){
                    float a=frac(atan2(i.uv.x,i.uv.y+.00001)*.15915494+1);
                    float marks=abs(frac(a*4+.5)-.5);
                    float px=max(.006,fwidth(r));
                    light=(1-smoothstep(.015,px*1.18+.017,abs(r-1)))*smoothstep(0,.035,marks);
                    light+=step(abs(a-.5)*36+.938,r)*step(r,1.21);
                    light+=smoothstep(.4,.97,r)*(1-smoothstep(.97,1,r))*.14;
                }
                half alpha=saturate(shadow+light);
                return half4(lerp(half3(.009,.018,.028),_Signal.rgb*1.18,saturate(light/max(.002,alpha))),alpha);
            }
            ENDHLSL
        }
    }
}
