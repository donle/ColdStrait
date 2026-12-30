Shader "Strait/Shipyard"
{
    Properties
    {
        [MainColor] _BaseColor("Command tint", Color) = (1,1,1,1)
        [NoScaleOffset] _Enamel("Surface library",2D)="white"{}
        [NoScaleOffset] _Patina("Scratches and panel seams",2D)="gray"{}
        [NoScaleOffset][Normal] _PatinaNormal("Micro surface",2D)="bump"{}
        _Belt("Chain phase",Range(0,1))=0
        _Lights("Working lights",Range(0,2))=1
        _Wear("Weathering",Range(0,2))=1
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        Cull Back ZWrite On
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
            half4 _BaseColor;
            float _Belt;
            half _Lights;
            half _Wear;
        CBUFFER_END
        half _StraitSnow;
        struct VertexData
        {
            float3 vertex : POSITION;
            float3 normal : NORMAL;
            float4 chip : COLOR;
            float3 pitch : TEXCOORD2;
            UNITY_VERTEX_INPUT_INSTANCE_ID
        };
        float3 Animated(VertexData v) {return v.vertex+v.pitch*_Belt;}
        struct DepthVaryings
        {
            float4 positionCS:SV_POSITION;
            half3 normalWS:TEXCOORD0;
        };
        DepthVaryings DepthVertex(VertexData v){
            UNITY_SETUP_INSTANCE_ID(v);
            DepthVaryings o;
            o.positionCS=TransformObjectToHClip(Animated(v));
            o.normalWS=TransformObjectToWorldNormal(v.normal);
            return o;
        }
        half4 OpaqueDepth(DepthVaryings i):SV_TARGET {return 0;}
        ENDHLSL

        Pass
        {
            Name "Cold paint"
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex ArmourVertex
            #pragma fragment ArmourFragment
            #pragma multi_compile_instancing
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_ATLAS
            #pragma multi_compile_fragment _ _FOG_ANALYTIC
            #pragma multi_compile _ _EXPOSURE
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DistanceFog.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareExposureTexture.hlsl"
            TEXTURE2D(_Enamel); SAMPLER(sampler_Enamel);
            TEXTURE2D(_Patina); SAMPLER(sampler_Patina);
            TEXTURE2D(_PatinaNormal); SAMPLER(sampler_PatinaNormal);
            struct FragmentData
            {
                float4 positionCS:SV_POSITION;
                float3 positionWS:TEXCOORD0;
                float3 objectPos:TEXCOORD1;
                half3 normalOS:TEXCOORD2;
                float3 chip:TEXCOORD3;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            FragmentData ArmourVertex(VertexData v){
                UNITY_SETUP_INSTANCE_ID(v);
                FragmentData o;
                UNITY_TRANSFER_INSTANCE_ID(v,o);
                o.positionWS=TransformObjectToWorld(Animated(v));
                o.positionCS=TransformWorldToHClip(o.positionWS);
                o.objectPos=v.vertex;
                o.normalOS=v.normal;
                o.chip=v.chip.rgb;
                return o;
            }
            half3 Dirt(float2 uv){return SAMPLE_TEXTURE2D(_Patina,sampler_Patina,uv).rgb;}
            half2 Relief(float2 uv){return UnpackNormal(SAMPLE_TEXTURE2D(_PatinaNormal,sampler_PatinaNormal,uv)).xy;}
            half4 ArmourFragment(FragmentData i):SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                // Each face stores a finish index, ambient visibility and bevel exposure.
                float id=round(i.chip.x*255);
                float u=(id+.5)/64;
                half3 pigment=SAMPLE_TEXTURE2D_LOD(_Enamel,sampler_Enamel,float2(u,.25),0).rgb;
                half3 alloy=SAMPLE_TEXTURE2D_LOD(_Enamel,sampler_Enamel,float2(u,.75),0).rgb;
                half3 n=normalize(i.normalOS);
                half3 weights=n*n;
                weights*=weights;
                weights/=max(dot(weights,1.0h),.001h);
                float3 p=i.objectPos*.39+float3(.371,.237,.123);
                // Object-space tri-planar projection keeps seams fixed to moving parts.
                half3 d=Dirt(p.zy)*weights.x+Dirt(p.xz)*weights.y+Dirt(p.xy)*weights.z;
                half2 dx=Relief(p.zy)*weights.x;
                half2 dy=Relief(p.xz)*weights.y;
                half2 dz=Relief(p.xy)*weights.z;
                half3 grad=half3(dy.x+dz.x,dx.y+dz.y,dx.x+dy.y);
                half rough=saturate(alloy.x);
                half grain=smoothstep(.23h,.49h,rough)*_Wear;
                n=normalize(n+grad*(.21h+1.02h*grain));
                half3 normalWS=TransformObjectToWorldNormal(n);
                half3 dirty=clamp(d*2,.48h,1.55h);
                half damage=smoothstep(.57h,.77h,(d.r-.43h)*1.9h+i.chip.b*.52h)*grain;
                half3 albedo=pigment*lerp(1.0h,dirty,grain*.81h);
                albedo=lerp(albedo,half3(.362,.287,.194),damage*.65h);
                albedo*=lerp(.58h,1,i.chip.g);
                half frost=_StraitSnow*smoothstep(.71h,.99h,normalWS.y)*smoothstep(.33h,.74h,d.g+i.chip.b*.21h)*grain;
                albedo=lerp(albedo,half3(.54,.623,.68),frost*.48);
                InputData lighting=(InputData)0;
                lighting.positionWS=i.positionWS;
                lighting.normalWS=normalWS;
                lighting.viewDirectionWS=GetWorldSpaceNormalizeViewDir(i.positionWS);
                lighting.shadowCoord=TransformWorldToShadowCoord(i.positionWS,false);
                lighting.bakedGI=EvaluateAmbientProbe(normalWS);
                lighting.normalizedScreenSpaceUV=GetNormalizedScreenSpaceUV(i.positionCS);
                lighting.shadowMask=1;
                lighting.preExposureMultiplier=GetPreExposureMultiplier();
                SurfaceData surface=(SurfaceData)0;
                surface.albedo=albedo*_BaseColor.rgb;
                surface.normalTS=half3(0,0,1);
                surface.alpha=1;
                surface.metallic=saturate(alloy.y+damage*.21h);
                surface.smoothness=saturate(1-rough+(.51h-d.g)*.39h+_StraitSnow*.08h);
                surface.occlusion=i.chip.g;
                surface.emission=pigment*alloy.z*_Lights;
                URP_LIGHT_ACCUM4 lit=UniversalFragmentPBR(lighting,surface,false,true,false,false,true,false,true);
                return half4(ClampExposed(lighting.preExposureMultiplier*BlendDistanceFog(lit.rgb,i.positionCS)),1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ColorMask 0 ZTest LEqual
            HLSLPROGRAM
            #pragma multi_compile_instancing
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #pragma vertex Cast
            #pragma fragment OpaqueDepth
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection;
            float3 _LightPosition;
            DepthVaryings Cast(VertexData v){
                UNITY_SETUP_INSTANCE_ID(v);
                DepthVaryings o=(DepthVaryings)0;
                float3 world=TransformObjectToWorld(Animated(v));
                float3 normal=TransformObjectToWorldNormal(v.normal);
                #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                float3 sun=normalize(_LightPosition-world);
                #else
                float3 sun=_LightDirection;
                #endif
                o.positionCS=ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(world,normal,sun)));
                return o;
            }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ColorMask R
            HLSLPROGRAM
            #pragma multi_compile_instancing
            #pragma vertex DepthVertex
            #pragma fragment DepthFragment
            float DepthFragment(DepthVaryings i):SV_Target{return i.positionCS.z;}
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode"="DepthNormalsOnly" }
            HLSLPROGRAM
            #pragma multi_compile_instancing
            #pragma vertex DepthVertex
            #pragma fragment NormalFragment
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/PackNormalsTexture.hlsl"
            half4 NormalFragment(DepthVaryings i):SV_Target{
                return half4(PackNormalWSToTexture(normalize(i.normalWS)),0);
            }
            ENDHLSL
        }
    }
}
