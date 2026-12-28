Shader "Strait/Survey" {
    Properties { _BaseMap("Visibility",2D)="white"{} }
    SubShader {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-100" "RenderType"="Transparent" }
        Pass {
            ZWrite Off Cull Off Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Attr { float4 vertex:POSITION;float2 tex:TEXCOORD0; };
            struct Vary { float4 vertex:SV_POSITION;float2 tex:TEXCOORD0; };
            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);
            Vary vert(Attr input){
                Vary o;
                o.vertex=TransformObjectToHClip(input.vertex.xyz);
                o.tex=input.tex;return o;
            }
            half4 frag(Vary i):SV_Target {
                return SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.tex);
            }
            ENDHLSL
        }
    }
}
