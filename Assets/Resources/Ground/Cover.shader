Shader "Strait/Survey" {
    Properties { _BaseMap("Visibility",2D)="white"{} _Coast("Public coast",2D)="white"{} _Field("Limit to battlefield",Float)=0 }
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
            TEXTURE2D(_Coast);
            SAMPLER(sampler_Coast);
            CBUFFER_START(UnityPerMaterial)
                half _Field;
                float4 _Extents;
            CBUFFER_END
            Vary vert(Attr input){
                Vary o;
                o.vertex=TransformObjectToHClip(input.vertex.xyz);
                o.tex=input.tex;return o;
            }
            half4 frag(Vary i):SV_Target {
                half4 c=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.tex);
                // Fade reconnaissance at the coast rather than exposing the square texture.
                float2 p=(i.tex-.5)*256;
                // The fog quad is level but the stone banks rise around |x|=48.
                // Ease out before the intersection, without revealing hidden units.
                float2 d=abs(p)-_Extents.xy;
                c.a*=1-_Field*smoothstep(0,7.95,max(d.x,d.y));
                if(_Extents.z>.5){
                    float2 uv=(i.tex-.5)*float2(1,384./304.)+.5;
                    half coast=SAMPLE_TEXTURE2D(_Coast,sampler_Coast,uv).r;
                    c.a*=smoothstep(.015,.53,coast);
                }
                return c;
            }
            ENDHLSL
        }
    }
}
