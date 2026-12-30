Shader "Strait/Imprints" {
    Properties { _Clock("Simulation time",Float)=0 }
    SubShader {
        Tags {"RenderPipeline"="UniversalPipeline" "Queue"="Transparent-150" "RenderType"="Transparent"}
        Pass {
            ZWrite Off Cull Off Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float _Clock;
            CBUFFER_END
            struct Input { float3 position:POSITION; float4 data:TEXCOORD0; };
            struct Vary {float4 position:SV_POSITION;float4 data:TEXCOORD0;float2 ground:TEXCOORD1;};
            Vary vert(Input v){
                Vary o;
                o.position=TransformObjectToHClip(v.position);
                o.ground=v.position.xz;
                o.data=v.data;
                o.data.z=max(0,_Clock-v.data.z);
                return o;
            }
            half4 frag(Vary i):SV_Target {
                half strength;
                float2 q=i.data.xy;
                float grain=frac(52.982*frac(dot(floor(i.ground*21),float2(.06711056,.00583715))));
                if(i.data.w<.5){
                    half tyre=1-smoothstep(.103,.235,abs(abs(q.x)-.715));
                    half grooves=smoothstep(.17,.37,abs(frac(q.y*1.53+q.x*.565)-.5));
                    strength=tyre*(.145+.072*grooves)*(1-smoothstep(5,21,i.data.z));
                }else{
                    half range=length(q)+.095*grain+.047*sin(q.y*27+q.x*9);
                    half darker=i.data.w>1.5?.76:.42;
                    strength=darker*(1-smoothstep(.18,.98,range))*(1-smoothstep(24,80,i.data.z));
                }
                return half4(.014,.022,.024,strength*(.72+.33*grain));
            }
            ENDHLSL
        }
    }
}
