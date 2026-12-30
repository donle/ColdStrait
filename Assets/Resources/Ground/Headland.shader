Shader "Strait/Headland"
{
    Properties {
        _BaseMap("Outcrop",2D)="gray"{}
        [Normal]_BumpMap("Relief",2D)="bump"{}
        _Grain("Lichen",2D)="gray"{}
        _Canopy("Needles",Float)=0
        [Enum(UnityEngine.Rendering.CullMode)]_Cull("Cull",Float)=2
        [HideInInspector]_BaseColor("Color",Color)=(1,1,1,1)
        [HideInInspector]_Cutoff("Cutoff",Range(0,1))=0
    }
    SubShader
    {
        Tags{"Queue"="Geometry" "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline"}
        Cull [_Cull]
        Pass
        {
            Name "Frost"
            Tags {"LightMode"="UniversalForwardOnly"}
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _FOG_ANALYTIC
            #pragma multi_compile _ _EXPOSURE
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DistanceFog.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareExposureTexture.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half _Canopy;
            CBUFFER_END
            half _StraitSnow;
            TEXTURE2D(_BaseMap);SAMPLER(sampler_BaseMap);
            TEXTURE2D(_BumpMap);SAMPLER(sampler_BumpMap);
            TEXTURE2D(_Grain);SAMPLER(sampler_Grain);

            struct In {
                float3 position:POSITION; float3 normal:NORMAL;
                half4 tangent:TANGENT;float2 uv:TEXCOORD0;half4 col:COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Vary {
                float4 pos:SV_POSITION;float3 p:TEXCOORD0;
                half3 n:TEXCOORD1;half4 tan:TEXCOORD2;
                float2 uv:TEXCOORD3;half4 pigments:TEXCOORD4;
            };
            Vary vert(In i){
                UNITY_SETUP_INSTANCE_ID(i);
                Vary o;
                o.p=TransformObjectToWorld(i.position);
                if(_Canopy>1.5){
                    float wind=.36+.27*sin(dot(o.p.xz,float2(.99,.44))+_Time.y*1.9);
                    o.p.xz+=float2(.154,-.054)*(i.col.g*wind);
                }
                o.pos=TransformWorldToHClip(o.p);
                o.n=TransformObjectToWorldNormal(i.normal);
                o.tan=half4(TransformObjectToWorldDir(i.tangent.xyz,false),i.tangent.w*GetOddNegativeScale());
                o.uv=i.uv;o.pigments=i.col;
                float2 site=GetObjectToWorldMatrix()._m03_m23;
                o.pigments.a=frac(dot(site,float2(.581,.763)));
                return o;
            }
            half4 frag(Vary i):SV_Target{
                half3 n=normalize(i.n);
                half3 sunward=GetWorldSpaceNormalizeViewDir(i.p);
                float2 patchUV=i.p.xz*.37+i.p.y*float2(.19,.29);
                half3 grain=SAMPLE_TEXTURE2D(_Grain,sampler_Grain,patchUV).rgb;
                half3 albedo;
                half variation=i.pigments.a;
                half frost=0;
                half occlusion=1;
                if(_Canopy>1.5){
                    half3 green=lerp(half3(.042,.091,.052),half3(.172,.149,.055),variation);
                    albedo=lerp(half3(.024,.046,.033),green,i.pigments.r);
                    albedo=lerp(albedo,half3(.319,.224,.104),i.pigments.b*.87);
                    occlusion=.43+.57*i.pigments.r;
                }else if(_Canopy>.5){
                    half tip=i.pigments.g;
                    half3 fresh=lerp(half3(.021,.077,.057),half3(.103,.149,.077),variation);
                    half3 needles=lerp(half3(.011,.047,.042),fresh,tip*tip);
                    needles*=.72+grain.g*.56;
                    half3 bark=half3(.084,.048,.03)*(.33+grain.r*1.34);
                    albedo=tip<.055?bark:needles;
                    frost=_StraitSnow*smoothstep(.395,.84,i.pigments.b+grain.g*.76-.44+variation*.09);
                    occlusion=lerp(.27,1.04,i.pigments.r);
                }else{
                    half3 surf=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv).rgb;
                    half3 bump=UnpackNormal(SAMPLE_TEXTURE2D(_BumpMap,sampler_BumpMap,i.uv));
                    half3 tangent=i.tan.xyz/max(.01,length(i.tan.xyz));
                    n=normalize(n+(tangent*bump.x+cross(n,tangent)*(i.tan.w*bump.y))*.72);
                    half ash=dot(surf,half3(.25,.61,.14));
                    half3 shale=lerp(surf,ash*half3(.67,.86,1.02),.21+_StraitSnow*.63);
                    albedo=shale*(.57+.32*variation);
                    half drift=grain.r*.34+SAMPLE_TEXTURE2D(_Grain,sampler_Grain,patchUV*.24).b*.28;
                    frost=_StraitSnow*smoothstep(.38,.85,n.y*.78+drift-.152+bump.g*.097);
                    occlusion=lerp(.5,1,saturate(i.p.y*2));
                }
                albedo=lerp(albedo,half3(.285,.358,.414)*(.72+.53*grain.r),frost);
                Light key=GetMainLight(TransformWorldToShadowCoord(i.p,false),true,false);
                half diffuse=saturate((dot(n,key.direction)+.13)*.89);
                half3 incident=key.color*key.shadowAttenuation;
                half3 ambient=EvaluateAmbientProbe(n);
                half3 lit=albedo*(ambient*.88+incident*diffuse*.78)*occlusion;
                half glint=saturate(dot(n,normalize(key.direction+sunward)));
                lit+=incident*((frost*.023+.004)*glint*glint*glint*glint*glint*glint)*occlusion;
                return half4(ClampExposed(GetPreExposureMultiplier()*BlendDistanceFog(lit,i.pos)),1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"
    }
}
