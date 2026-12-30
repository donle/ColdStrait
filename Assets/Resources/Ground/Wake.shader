Shader "Strait/Boat wake" {
 Properties { _Noise("Foam grains",2D)="gray"{} }
 SubShader {
    Tags { "Queue"="Transparent-22" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
    Pass {
        Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
        HLSLPROGRAM
        #pragma vertex vert
        #pragma fragment frag
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        TEXTURE2D(_Noise); SAMPLER(sampler_Noise);
        struct Vertex {float4 positionOS:POSITION;float4 uv:TEXCOORD0;};
        struct Vary {float4 pos:SV_POSITION;float4 data:TEXCOORD0;float2 sea:TEXCOORD1;};
        Vary vert(Vertex v){
            Vary o;
            o.pos=TransformObjectToHClip(v.positionOS.xyz);
            o.sea=TransformObjectToWorld(v.positionOS.xyz).xz;
            o.data=v.uv;
            return o;
        }
        half4 frag(Vary i):SV_Target{
            float x=i.data.x, t=i.data.y, clock=_Time.y;
            float2 grain=i.sea*float2(.064,.036)+float2(.029,-.037)*clock;
            half wash=SAMPLE_TEXTURE2D(_Noise,sampler_Noise,grain).r;
            half spray=SAMPLE_TEXTURE2D(_Noise,sampler_Noise,grain.yx*1.83-float2(0,clock*.091)).g;
            float crossStream=abs(x)+.051*sin(t*97+i.data.w+clock*3.31)+.37*(wash-.5);
            float crest=.59+.21*smoothstep(-.03,.28,t);
            float bow=1-smoothstep(.018,.118+.105*spray,abs(crossStream-crest));
            float wake=(1-smoothstep(.025,.27,abs(crossStream-.14)))*smoothstep(.207,.295,t);
            float fine=.53+.43*sin((x*x+t)*56-clock*9+spray*2+i.data.w);
            float washout=smoothstep(0,.074,t)*(1-smoothstep(.30,1,t))*(1-smoothstep(.86,1,abs(x)));
            float pressure=saturate((.59*bow+.41*wake+.104*fine)*(.60+.72*spray));
            half3 froth=lerp(half3(.057,.23,.299),half3(.64,.893,.932),saturate(pressure*(.36+1.36*wash)+fine*.27));
            return half4(froth,pressure*washout*i.data.z);
        }
        ENDHLSL
    }
 }
}
