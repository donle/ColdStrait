Shader "Strait/Build survey" {
    Properties{
        _BaseMap("Legal placements",2D)="black"{}
        _Links("Same-bank connection",2D)="black"{}
        _Supply("Connection origin and inverse width",Vector)=(0,0,0,0)
        _Ghost("Schematic",Float)=0
        _BaseColor("Status",Color)=(.09,.83,.91,1)
        _Radius("Footprint",Float)=2
        _At("Site",Vector)=(0,0,0,0)
    }
    SubShader{
        Tags{"RenderPipeline"="UniversalPipeline" "Queue"="Transparent-52" "RenderType"="Transparent"}
        Pass {
            ZWrite Off Cull Back Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);
            TEXTURE2D(_Links);
            SAMPLER(sampler_Links);
            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;half _Ghost;half _Radius;float4 _At;float4 _Supply;
            CBUFFER_END
            struct In { float4 p:POSITION;float3 n:NORMAL; };
            struct Out { float4 p:SV_POSITION;float3 world:TEXCOORD0;half3 n:TEXCOORD1; };
            Out vert(In v){
                Out o;o.world=TransformObjectToWorld(v.p.xyz);
                o.n=TransformObjectToWorldNormal(v.n);
                o.p=TransformWorldToHClip(o.world);return o;
            }
            half4 frag(Out i):SV_Target{
                float3 p=i.world;
                if(_Ghost>.5){
                    half edge=1-saturate(dot(normalize(i.n),GetWorldSpaceNormalizeViewDir(p)));
                    half band=abs(frac(p.y*3.3-_Time.y*.56)-.5);
                    half scan=(1-smoothstep(.03,.11,band))*saturate(1.25-fwidth(band)*2);
                    half lift=1-smoothstep(.01,.13,abs(frac(p.y*.18-_Time.y*.38)-.5));
                    return half4(_BaseColor.rgb*(.56+.43*edge+.64*scan+.66*lift),.29+.28*edge+.19*scan+.16*lift);
                }
                float2 v=p.xz;
                float2 radius=abs(v-_At.xy);
                float extent=max(radius.x,radius.y);
                float2 edge=.5-abs(frac(v+.5)-.5);
                float2 aa=max(.001,fwidth(v));
                float tick=min(edge.x/aa.x,edge.y/aa.y);
                half marks=1-smoothstep(.22,.88,tick);
                half usable=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,v/float2(351,281)+.5).r;
                half footprint=1-smoothstep(_Radius-.04,_Radius+.05,extent);
                half border=1-smoothstep(.028,.10,abs(extent-_Radius));
                half hatch=1-smoothstep(.03,.17,abs(frac((v.x+v.y)*.85)-.5));
                half nearby=1-smoothstep(4,21,extent);
                half tint=usable*(.042+.11*marks+nearby*(.052+.21*marks));
                half4 foot=half4(_BaseColor.rgb,.128+.147*hatch+.38*marks);
                half4 cell=half4(.056,.496,.556,tint);
                // Light green shows the relay's projected connection. The
                // cyan grid still displays eligible pad centres, independently.
                [branch] if(_Supply.w>.5){
                    float2 uv=(v-_Supply.xy)*_Supply.z+.5;
                    half link=SAMPLE_TEXTURE2D_LOD(_Links,sampler_Links,uv,0).r;
                    half width=clamp(max(aa.x,aa.y)*1.4,.20,.43);
                    half rim=1-smoothstep(width*.48,width,abs(link-.5));
                    cell.rgb=lerp(cell.rgb,half3(.25,.89,.43),saturate(.57*link+rim));
                    cell.a=max(cell.a+link*(.052+.05*marks),rim*.86);
                }
                half4 c=lerp(cell,foot,footprint);
                c.a=max(c.a,border*.85);return c;
            }
            ENDHLSL
        }
    }
}
