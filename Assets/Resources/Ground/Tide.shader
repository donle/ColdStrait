Shader "Strait/Tidal shelf" {
 Properties {
    _BaseMap("Ground",2D)="gray"{}
    [Normal]_BumpMap("Relief",2D)="bump"{}
    _Region("Region",Float)=0
    _Ferry("Bow",Vector)=(200,200,0,0)
 }
 SubShader {
    Tags{"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry"}
    Pass {
        Name "Shelf"
        Tags{"LightMode"="UniversalForwardOnly"}
        HLSLPROGRAM
        #pragma target 3.5
        #pragma vertex vert
        #pragma fragment frag
        #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
        #pragma multi_compile_fragment _ _ADDITIONAL_LIGHTS
        #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
        #pragma multi_compile_fragment _ _CLUSTER_LIGHT_LOOP
        #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
        #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
        #pragma multi_compile_fragment _ _REFLECTION_PROBE_ATLAS
        #pragma multi_compile_fragment _ _FOG_ANALYTIC
        #pragma multi_compile _ _EXPOSURE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DistanceFog.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareExposureTexture.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float _Region;
            float4 _Ferry;
        CBUFFER_END
        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
        TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap);
        struct Input{float4 p:POSITION;float2 uv:TEXCOORD0;};
        struct Vertex{float4 pos:SV_POSITION;float3 world:TEXCOORD0;float2 uv:TEXCOORD1;};
        Vertex vert(Input i){
            Vertex o;o.world=TransformObjectToWorld(i.p.xyz);o.pos=TransformWorldToHClip(o.world);o.uv=i.uv;return o;
        }
        half4 frag(Vertex i):SV_Target{
            float2 p=i.world.xz;
            float2 uv=i.uv;
            half3 stone=SAMPLE_TEXTURE2D_BIAS(_BaseMap,sampler_BaseMap,uv,.36).rgb;
            half3 bump=UnpackNormal(SAMPLE_TEXTURE2D_BIAS(_BumpMap,sampler_BumpMap,uv,.52));
            // Use only the unmarked western moor. Sampling the asphalt here would stamp a
            // repeating pattern of chevrons into the snow and change road wear with zoom.
            float2 a=mul(float2x2(.84,-.54,.54,.84),p);
            float2 detailUV=abs(frac(a*.037)*2-1)*.127+float2(.029,.417);
            float2 bankUV=abs(frac(p.yx*.015+float2(.19,.67))*2-1)*.117+float2(.037,.429);
            half3 grit=SAMPLE_TEXTURE2D_BIAS(_BaseMap,sampler_BaseMap,detailUV,.82).rgb;
            half bank=SAMPLE_TEXTURE2D_BIAS(_BaseMap,sampler_BaseMap,bankUV,1.36).g;
            half grain=saturate(dot(grit,half3(.87,1.29,.27))+bank*1.33);
            float road=min(abs(.877*p.y-.48*p.x)-2.26,abs(.964*p.x-.267*p.y)-1.78);
            float2 yard=abs(p*(p.x>=0?1:-1)-float2(30,16))-float2(10.8,8.3);
            float useRoad=1-smoothstep(-.4,.68,min(road,max(0.0,max(yard.x,yard.y)))+grain*.54-.38);
            half3 colour=stone*half3(.206,.228,.231)*(.84+.32*grain);
            half smooth=.19;
            float relief=.34;
            if(_Region>.5 && _Region<1.5){
                half frost=saturate(.83+.48*(grain-.52)+bump.x*.072-useRoad*.62);
                half3 slate=dot(stone,half3(.28,.56,.16))*half3(.184,.244,.32);
                colour=lerp(slate,half3(.219,.283,.331)*(.82+.46*grain),frost);
                colour+=max(0,stone.r-stone.b-.19)*half3(.32,.23,.049);
                smooth=lerp(.26,.48,useRoad);
                relief=.18;
            }
            if(_Region>1.5){
                half asphalt=smoothstep(-.6,.9,abs(p.y)-11.3+grain);
                float2 squares=abs(frac((p+.61)/4.82)-.5);
                half seam=1-smoothstep(.003,.014,min(squares.x,squares.y));
                half g=dot(stone,half3(.24,.57,.19))*(.79+.37*grain);
                colour=lerp(colour,half3(.18,.22,.26)*g*(1-.47*seam),asphalt*.86);
                float mark=abs(abs(p.y)-30.6);
                colour+=half3(.176,.111,.015)*(1-smoothstep(.06,.109,mark))*step(.3,frac(p.x*.27))*grain;
                smooth=.33+asphalt*.18;
                relief=.246;
            }
            half3 n=normalize(half3(bump.x*relief,1,bump.y*relief));
            // Road grit, the worn shoulder and intermittent paint all follow the route.
            float track=.877*p.y-.48*p.x;
            float distance=.877*p.x+.48*p.y;
            float lane=abs(track);
            half shoulder=1-smoothstep(.02,.10,abs(lane-1.92));
            half dash=(1-smoothstep(.035,.087,lane))*step(.42,frac(distance*.172));
            half traffic=1-smoothstep(.04,.23,abs(abs(lane-1.0)-.47+grit.g*.16));
            colour*=1-traffic*(.10+grit.x*.19);
            half weathering=smoothstep(.33,.71,grain+.23*grit.r);
            colour+=half3(.137,.092,.041)*(dash+.63*shoulder)*weathering;
            half melt=(1-smoothstep(.14,.53,grain+.18*abs(bump.x)))*saturate(.79-road);
            smooth=lerp(smooth,.71,melt*.62);
            colour*=1-melt*.31;
            float coast=max(abs(p.y)-37.8-1.64*sin(.19*p.x),abs(p.x)-54.3-1.36*sin(.235*p.y));
            float foam=0;
            if(coast>-3){
                float t=_Time.y;
                float2 wateruv=float2(p.x+.19*p.y,p.y-.072*p.x)*float2(.014,.046);
                wateruv+=.024*float2(sin(p.y*.37+t*.69),cos(p.x*.31-t*.74));
                half2 wave=UnpackNormal(SAMPLE_TEXTURE2D(_BumpMap,sampler_BumpMap,abs(frac(wateruv+float2(.013,-.051)*t)*2-1)*.17+.215)).xy;
                float chop=wave.y*.58+sin(dot(p,float2(.63,2.87))+t*2.4)*.103;
                chop+=sin(dot(p,float2(-.27,1.55))-t*1.7)*.12;
                half2 ripples=UnpackNormal(SAMPLE_TEXTURE2D(_BumpMap,sampler_BumpMap,
                     abs(frac(wateruv.yx*float2(1.94,-3.2)+float2(.049,.008)*t)*2-1)*.12+.31)).xy;
                chop+=.30*ripples.x+.071*cos((p.y-.08*p.x)*6.4-t*3);
                float tidal=coast+chop+(grain-.55)*1.13;
                float water=smoothstep(-.17,.47,tidal);
                float depth=saturate(.08*tidal+.08*grain);
                half3 ocean=lerp(half3(.023,.121,.137),half3(.010,.046,.074),depth);
                float beam=smoothstep(.10,.82,wave.y+ripples.y*.42+chop*.3);
                ocean+=lerp(half3(.026,.057,.079),half3(.29,.12,.038),step(1.5,_Region))*beam*beam;
                n=normalize(lerp(n,half3(wave.x*.28+ripples.x*.058,1,chop*.47),water));
                colour=lerp(colour,ocean*(.89+chop*.36),water);
                smooth=lerp(smooth,.639+wave.x*.053,water);
                foam=(1-smoothstep(.04,.78,abs(tidal)))*(.32+.59*grain);
                foam+=smoothstep(.64,1.23,ripples.x+wave.y)*.32*water;
                float2 wake=p-_Ferry.xy;
                float d=abs(abs(wake.y)-max(0,1.65-wake.x*.20)+chop*.5);
                float crest=(1-smoothstep(.09,1.22,d))*smoothstep(-17,0,wake.x)*(1-smoothstep(2,7,wake.x));
                float prop=(1-smoothstep(.08,1.97,abs(wake.y-.56*chop)))*smoothstep(-21,-6,wake.x)*(1-smoothstep(-6,-4,wake.x));
                half turbulence=saturate(.49+wave.x*.67+ripples.y*.55+chop*.39);
                foam+=_Ferry.z*(.86*crest+prop)*(.37+.74*turbulence);
                colour=lerp(colour,half3(.294,.39,.403),saturate(foam));
            }
            InputData data=(InputData)0;
            data.positionWS=i.world;data.normalWS=n;
            data.viewDirectionWS=GetWorldSpaceNormalizeViewDir(i.world);
            data.shadowCoord=TransformWorldToShadowCoord(i.world,false);
            data.bakedGI=EvaluateAmbientProbe(n);
            data.normalizedScreenSpaceUV=GetNormalizedScreenSpaceUV(i.pos);
            data.shadowMask=1;data.preExposureMultiplier=GetPreExposureMultiplier();
            SurfaceData surf=(SurfaceData)0;
            surf.albedo=colour;surf.smoothness=smooth;surf.alpha=1;surf.occlusion=1;
            surf.normalTS=half3(0,0,1);
            URP_LIGHT_ACCUM4 lit=UniversalFragmentPBR(data,surf,false,true,false,false,true,false,true);
            return half4(ClampExposed(data.preExposureMultiplier*BlendDistanceFog(lit.rgb,i.pos)),1);
        }
        ENDHLSL
    }
    UsePass "Universal Render Pipeline/Lit/DepthOnly"
    UsePass "Universal Render Pipeline/Lit/DepthNormals"
 }
}
