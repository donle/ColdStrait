Shader "Strait/Range markings" {
    Properties {
        _BaseColor("Signal",Color)=(.05,.81,.97,1)
        _Mode("Mark",Float)=0
        _Claim("Claim",Float)=0
        _Second("Attacker",Color)=(1,.65,.24,1)
    }
    SubShader {
        Tags{"RenderPipeline"="UniversalPipeline" "Queue"="Transparent-33" "RenderType"="Transparent"}
        Pass {
            Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _Second;
                half _Mode;
                half _Claim;
            CBUFFER_END
            struct Input { float3 p:POSITION;float2 uv:TEXCOORD0; };
            struct Vary { float4 p:SV_POSITION;float2 v:TEXCOORD0; };
            Vary vert(Input v){
                Vary o;
                o.p=TransformObjectToHClip(v.p);
                o.v=(v.uv-.5)*2.4;
                return o;
            }
            half lineWeight(float radius,float centre,float width,float aa){
                return 1-smoothstep(max(.0,width-aa*.6),width+aa*.63,abs(radius-centre));
            }
            half4 frag(Vary i):SV_Target {
                float r=length(i.v);
                float px=max(fwidth(r),.0001);
                float a=frac(atan2(i.v.x,.00001+i.v.y)*.15915494+1);
                float age=_Time.y;
                half4 ink=_BaseColor;
                half alpha=0,lamp=0;
                if(_Mode<.5){
                    half arcs=smoothstep(0,.031,abs(frac(a*4+.5)-.5));
                    half width=max(px*.78,.021);
                    lamp=lineWeight(r,1,width,px)*arcs;
                    half direction=step(abs(a-.5)*.04+.943,r)*step(r,1.19)*step(abs(a-.5),.027);
                    half ticks=1-smoothstep(.018,.051,abs(frac(a*4+.5)-.5));
                    lamp=max(lamp,ticks*lineWeight(r,1.03,.089,px));
                    alpha=saturate(.16*smoothstep(.3,1,r)*(1-smoothstep(.98,1.004,r))+
                        .27*lineWeight(r,1,width+px,px)*arcs+lamp*.72);
                }else if(_Mode<1.5){
                    half outer=lineWeight(r,.995,max(.005,px*.69),px);
                    half notch=abs(frac(a*4+.5)-.5);
                    half indices=step(.72,frac(a*44+.36))*lineWeight(r,.944,max(.016,px*.55),px);
                    half cardinals=(1-smoothstep(.004,.018,notch))*lineWeight(r,.993,.049,px);
                    half territory=outer*smoothstep(.012,.042,notch);
                    half advancing=step(a,_Claim)*step(.007,_Claim)*lineWeight(r,.899,max(.015,px*.96),px);
                    ink=lerp(ink,_Second,advancing);
                    lamp=saturate(territory*.94+indices*.77+cardinals+advancing);
                    alpha=saturate(lamp+.116*smoothstep(.51,.99,r)*(1-smoothstep(.98,1.03,r)));
                }else if(_Mode<2.5){
                    half outer=lineWeight(r,1,max(.004,px*.91),px);
                    half hair=lineWeight(r,.913,max(.002,px*.47),px)*step(.45,frac(64*a));
                    half cross=step(min(abs(i.v.x),abs(i.v.y)),px*.86)*step(r,1.08);
                    half sweep=pow(frac(a+age*.37),9);
                    lamp=saturate(outer+hair+cross*.59);
                    alpha=saturate(lamp+(.079+.153*sweep)*step(r,1));
                }else if(_Mode<3.5){
                    half curl=lineWeight(r,.79,max(.039,px*.84),px);
                    half tick=(1-smoothstep(.065,.156,abs(frac(a*4+.5)-.5)));
                    lamp=max(curl*.82,tick*lineWeight(r,.99,.13,px));
                    alpha=lamp;
                }else{
                    // Barrel range or vision footprint. A dark keyline makes the
                    // narrow calibrated arc readable against both snow and rock.
                    half divisions=abs(frac(a*48+.5)-.5);
                    half major=1-smoothstep(.007,.015,abs(frac(a*8+.5)-.5));
                    half ticks=(1-smoothstep(.032,.102,divisions))*lineWeight(r,.968,.019,px);
                    half band=lineWeight(r,1,max(.002,px*.95),px);
                    half rim=lineWeight(r,1,max(.003,px*2),px);
                    half arc=step(.22,frac(a*24+.12));
                    lamp=max(max(ticks,major*lineWeight(r,.984,.043,px)),band*arc);
                    half keyline=saturate(rim*arc-lamp);
                    ink.rgb=lerp(ink.rgb,half3(.008,.021,.033),keyline);
                    alpha=saturate(lamp*.93+keyline*.74+
                        .12*smoothstep(.62,.992,r)*(1-smoothstep(.994,1.01,r)));
                }
                half3 c=ink.rgb*(.84+.96*lamp);
                return half4(c,ink.a*alpha);
            }
            ENDHLSL
        }
    }
}
