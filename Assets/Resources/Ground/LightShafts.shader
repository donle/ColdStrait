Shader "Strait/Coastal haze"
{
    // Camera-aligned quad. Integrate from the first opaque surface up to the top
    // of the marine layer. This also works for the game's orthographic cameras.
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-35" "RenderType"="Transparent" }
        Pass
        {
            Blend One OneMinusSrcAlpha
            ZWrite Off ZTest Always Cull Off
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _Lamp;           // xyz source, w inverse squared range
                float4 _Aim;            // xyz normalized axis, w outer cosine
                float4 _Radiance;       // linear light output, w inverse penumbra width
                float _Density;
                float _Steps;
            CBUFFER_END
            float4 vert(float4 p:POSITION) : SV_POSITION { return float4(p.xy*2,0.5,1); }
            // Integrating only over the visible section of a cone prevents discrete
            // bands near the source where the beam is narrower than a fog step.
            float3 beam(float3 hit,float3 eye,float distanceWS) {
                float3 offset=hit-_Lamp.xyz;
                float u=dot(eye,_Aim.xyz), v=dot(offset,_Aim.xyz), c=_Aim.w*_Aim.w;
                float a=u*u-c, b=u*v-c*dot(eye,offset), d=v*v-c*dot(offset,offset);
                float disc=b*b-a*d;
                float lo=0, hi=distanceWS;
                if(a<-.0001){
                    if(disc<=0)return 0;
                    float delta=sqrt(disc);
                    lo=max(0,(-b+delta)/a);hi=min(hi,(-b-delta)/a);
                }
                if(hi<=lo)return 0;
                float stepSize=(hi-lo)/6;
                float sum=0;
                [unroll] for(int j=0;j<6;j++){
                    float t=lo+(j+.5)*stepSize;
                    float3 p=offset+eye*t;
                    float r2=max(.01,dot(p,p));
                    float cone=saturate(((v+u*t)*rsqrt(r2)-_Aim.w)*_Radiance.w);
                    float range=saturate(1-r2*_Lamp.w);
                    sum+=cone*cone*range*range*saturate(1-(hit.y+t*eye.y)/9.0)/(r2+2.25);
                }
                return _Radiance.rgb*(sum*stepSize*_Density);
            }
            half4 frag(float4 pixel:SV_POSITION): SV_Target
            {
                float2 uv=GetNormalizedScreenSpaceUV(pixel);
                float depth=SampleSceneDepth(uv);
                #if !UNITY_REVERSED_Z
                    depth=lerp(UNITY_NEAR_CLIP_VALUE,1,depth);
                #endif
                float3 hit=ComputeWorldSpacePosition(uv,depth,UNITY_MATRIX_I_VP);
                float3 eye=-GetViewForwardDir();
                // Stop at nine metres and early-out on sky, even on an empty edge of the map.
                float lengthWS=clamp((9.0-hit.y)/max(.1,eye.y),0.0,21.0);
                if (hit.y < -3 || lengthWS<=0) return 0;
                // Distant terrain needs fewer integration samples per pixel.
                int count=(int)clamp(_Steps,4,14);
                float stepWS=lengthWS/count;
                float jitter=frac(52.982*frac(dot(floor(pixel.xy),float2(.06711056,.00583715))));
                float3 p=hit+eye*(stepWS*jitter);
                float3 scatter=0;
                float transmission=1;
                [loop] for(int k=0;k<count;k++)
                {
                    float sun=1;
                    if (_MAIN_LIGHT_SHADOWS_CASCADE || _MAIN_LIGHT_SHADOWS) {
                        float3 sc=TransformWorldToShadowCoord(p,true).xyz;
                        sun=SAMPLE_TEXTURE2D_SHADOW(_MainLightShadowmapTexture,sampler_LinearClampCompare,sc);
                    }
                    float sigma=_Density*saturate(1-p.y/9.0);
                    float alpha=1.0-exp2(-sigma*stepWS*1.442695);
                    float3 source=float3(.057,.076,.103)+sun*_MainLightColor.rgb*.103;
                    scatter=lerp(scatter,source,alpha);
                    transmission*=1-alpha;
                    p+=eye*stepWS;
                }
                // The beam cannot contribute beyond its local influence.
                float3 offset=hit-_Lamp.xyz;
                float3 closest=offset+eye*clamp(-dot(offset,eye),0.0,lengthWS);
                [branch] if(dot(closest,closest)*_Lamp.w<1.0 && _Radiance.r>0.0)
                    scatter+=beam(hit,eye,lengthWS);
                return half4(scatter,1-transmission);
            }
            ENDHLSL
        }
    }
}
