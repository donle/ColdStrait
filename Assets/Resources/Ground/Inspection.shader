Shader "Strait/Inspection deck"
{
    Properties {
        _Patina("Runway",2D)="grey"{}
        _Plate("Centre XZ and radius",Vector)=(0,0,1,0)
    }
    SubShader
    {
        Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry"}
        Pass
        {
            Tags {"LightMode"="UniversalForwardOnly"}
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vertex
            #pragma fragment Fragment
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float4 _Plate;
            CBUFFER_END
            TEXTURE2D(_Patina); SAMPLER(sampler_Patina);
            struct Data { float4 clip:SV_POSITION;float3 world:TEXCOORD0; };
            Data Vertex(float3 p:POSITION){
                Data v;
                v.world=TransformObjectToWorld(p);
                v.clip=TransformWorldToHClip(v.world);
                return v;
            }
            float ruleMark(float v,float h,float aa) {return 1-smoothstep(h,h+aa,abs(v));}
            half4 Fragment(Data v):SV_Target{
                float2 p=(v.world.xz-_Plate.xy)/_Plate.z;
                float r=length(p),aa=clamp(fwidth(r),.0004,.055);
                float w=atan2(p.y,p.x)/6.2831853;
                float pulse=abs(frac(w*96+.5)-.5);
                float large=abs(frac(w*12+.5)-.5);
                half3 patina=SAMPLE_TEXTURE2D(_Patina,sampler_Patina,p*.57).rgb;
                half streaks=SAMPLE_TEXTURE2D(_Patina,sampler_Patina,v.world.zx*.97).r;
                half3 col=half3(.041,.066,.081)+.064h*exp(-r*r*.773);
                half rim=ruleMark(r-1,.019,aa);
                half band=ruleMark(r-1.089,.033,aa);
                col*=1-.64*rim;
                col+=half3(.049,.069,.082)*band;
                col+=.041*ruleMark(r-.972,.003,aa);
                col+=.034*ruleMark(r-1.021,.002,aa);
                half major=1-smoothstep(.038,.041+aa,large);
                half minor=1-smoothstep(.058,.159+aa,pulse);
                half paint=major*ruleMark(r-.912,.036,aa);
                paint+=minor*ruleMark(r-.929,.019,aa)*.45;
                paint+=ruleMark(r-.959,.002,aa)*.54;
                paint+=ruleMark(r-1.087,.026,aa)*step(.499,frac(w*96+r*8))*step(.382,large)*.82;
                half3 dye=lerp(half3(.298,.385,.389),half3(.628,.346,.092),step(.38,large));
                col=lerp(col,dye,saturate(paint)*.62h);
                half3 grass=half3(.036,.084,.106);
                col*=saturate(.52h+patina*.698h+streaks*.371h);
                float4 sc=TransformWorldToShadowCoord(v.world,false);
                Light sun=GetMainLight(sc);
                col*=.39h+.61h*sun.shadowAttenuation;
                half3 distanceTint=lerp(half3(.016,.031,.047),grass,smoothstep(2,12,r));
                col=lerp(col,distanceTint,smoothstep(1.024,2.82,r));
                float2 uv=GetNormalizedScreenSpaceUV(v.clip);
                col*=.82h+.23h*uv.y;
                col+=.021*smoothstep(.43,.927,uv.y);
                return half4(col,1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"
    }
}
