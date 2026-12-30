Shader "Strait/Optical scope"
{
    Properties
    {
        [PerRendererData] _MainTex ("Aerial survey",2D)="black" {}
        _Profile ("Size",Float)=0
        _Gain ("Exposure",Float)=1
        _Relief ("Delta elevation and cover",2D)="black" {}
        _Layer ("Overlay",Float)=0
        _Large ("Delta",Float)=0
        _Reach ("Headwaters",Float)=0
        _Lots ("Outpost sites",2D)="black" {}
        _Sites ("Deployment",Float)=0
    }
    SubShader
    {
        Tags {"Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True"}
        Cull Off Lighting Off ZWrite Off ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            sampler2D _Relief, _Lots;
            float _Sites;
            float _Profile, _Gain, _Layer, _Large, _Reach;
            struct Varyings{float4 p:SV_POSITION;float2 uv:TEXCOORD0;half4 color:COLOR;};
            Varyings vert(appdata_full v){
                Varyings o;
                o.p=UnityObjectToClipPos(v.vertex);
                o.uv=v.texcoord.xy;
                o.color=v.color;
                return o;
            }
            half4 frag(Varyings i):SV_Target{
                half3 sampleColor=tex2D(_MainTex,i.uv).rgb;
                float2 normalized=i.uv-.5;
                float2 coords=normalized*lerp(float2(96,66),lerp(float2(224,154),float2(350,280),_Reach),_Large);
                // Contrast for the live inset, a larger monochrome command chart,
                // and full-colour terrain for the deployment screen.
                half small=1-step(.5,_Profile);
                half survey=step(1.5,_Profile);
                half3 raw=sampleColor*_Gain;
                half level=saturate(dot(raw,half3(.262,.67,.068)));
                half3 scope=lerp(half3(.004,.015,.021),half3(.103,.217,.245),saturate(level*2.52));
                half3 field=lerp(scope,raw*.72,lerp(.27,.85,survey));
                field=lerp(field,scope*.76,small);
                field*=1.11-dot(normalized,normalized)*.74;
                if(_Layer>.5){
                    half4 terrain=tex2D(_Relief,i.uv);
                    half h=terrain.r*(3+_Reach);
                    half shade=.59+.41*level;
                    half terrace=smoothstep(1.65,1.77,h);
                    float contourDistance=abs(frac(h*1.83+.5)-.5);
                    half contour=(1-smoothstep(.027,.127,contourDistance))*smoothstep(.12,.22,h);
                    half edge=(1-smoothstep(.04,.125,abs(h-1.72)));
                    half hatch=smoothstep(.33,.72,frac((coords.x+coords.y)*.62));
                    field*=.62;
                    field=lerp(field,half3(.388,.246,.063)*shade,terrace*.83);
                    field+=half3(.45,.305,.081)*(contour*.38+edge*.71);
                    field=lerp(field,half3(.042,.344,.151)*shade,terrain.g*(.58+.32*hatch));
                    field=lerp(field,half3(.019,.296,.422)*shade,terrain.b*(.77+.22*hatch));
                    field=lerp(field,half3(.015,.018,.026)+half3(.082,.067,.052)*hatch,terrain.a*.95);
                }
                if(_Sites>.5){
                    float2 siteUV=coords/float2(351,281)+.5;
                    half legal=tex2D(_Lots,siteUV).r;
                    half hatch=smoothstep(.18,.69,frac(dot(coords,float2(.311,.311))));
                    field=lerp(field*.74,field+half3(.006,.117,.104)*(.68+.32*hatch),legal);
                }
                float2 grid=coords*(.125-small*.0625)*lerp(1,.5,_Large);
                float2 dp=abs(frac(grid+.5)-.5)/max(fwidth(grid),.000001);
                float major=1-smoothstep(.1,.96,min(dp.x,dp.y));
                float crosshair=1-smoothstep(2.9,5.4,max(dp.x,dp.y));
                half3 graticule=half3(.52,.777,.802);
                half ink=lerp(.077,.032,small)+crosshair*(1-small)*.28;
                field=lerp(field,graticule,ink*major);
                float2 frame=(.5-abs(normalized))/max(fwidth(normalized),.000001);
                float hairline=1-smoothstep(.81,1.85,min(frame.x,frame.y));
                half ruler=(1-smoothstep(4,8,min(frame.x,frame.y)))*major;
                field+=graticule*(hairline*.10+ruler*.44)*(1-small);
                // Fresnel falloff at the edge of the glass.
                field*=.84+.16*smoothstep(0,14,min(frame.x,frame.y));
                return half4(field*i.color.rgb,i.color.a);
            }
            ENDCG
        }
    }
}
