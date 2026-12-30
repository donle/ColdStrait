Shader "Strait/Enamel instruments"
{
    Properties
    {
        [PerRendererData] _MainTex ("Canvas", 2D) = "white" {}
        _Patina ("Scuffed steel", 2D) = "gray" {}
        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" }
        Stencil
        {
            Ref [_Stencil]
            Comp [_StencilComp]
            Pass [_StencilOp]
            ReadMask [_StencilReadMask]
            WriteMask [_StencilWriteMask]
        }
        Cull Off Lighting Off ZWrite Off ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        ColorMask [_ColorMask]
        Pass
        {
            Name "Instrument"
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"
            struct inputData
            {
                float4 vertex:POSITION;
                half4 color:COLOR;
                float4 uv:TEXCOORD0;
                float4 shape:TEXCOORD1;
                float4 edge:TEXCOORD2;
            };
            struct varyings
            {
                float4 vertex:SV_POSITION;
                half4 color:COLOR;
                float4 uv:TEXCOORD0;
                float4 shape:TEXCOORD1;
                half4 edge:TEXCOORD2;
                float2 local:TEXCOORD3;
            };
            sampler2D _Patina;
            float4 _ClipRect;
            varyings vert(inputData v)
            {
                varyings o;
                o.local=v.vertex.xy;
                o.vertex=UnityObjectToClipPos(v.vertex);
                o.color=v.color;
                o.uv=v.uv;
                o.shape=v.shape;
                o.edge=v.edge;
                return o;
            }
            half4 frag(varyings i):SV_Target
            {
                float2 size=i.uv.zw;
                float2 q=i.uv.xy*size;
                float2 v=q-size*.5;
                float2 e=size*.5-abs(v);
                float d=min(e.x,e.y);
                float style=abs(i.shape.w);
                float2 n=sign(v)*step(e,e.yx);
                // Ground, raised key, instrument housing and inset rotary keys.
                if(style>2.5) {
                    n=normalize(v+float2(.001,.001));
                    d=min(size.x,size.y)*.5-length(v);
                } else {
                    float dc=(e.x+e.y-i.shape.x)*.707107;
                    if((style>1.5||v.x*v.y*sign(i.shape.w)<0)&&dc<d){
                        d=dc;n=sign(v)*.707107;
                    }
                }
                float px=clamp(fwidth(d)*.55,.38,1.3);
                half4 c=i.color;
                c.a*=smoothstep(-px,px,d);
                if(style<.5){
                    c.rgb*=1-(1-i.uv.y)*abs(i.shape.z);
                    c.a*=i.shape.z<0?1-smoothstep(.61,1.,i.uv.x):1-i.uv.x;
                }else{
                    float2 uv=q*float2(.0029,.0036)+size*.0098;
                    half3 wear=tex2D(_Patina,uv).rgb;
                    half brush=tex2D(_Patina,uv*float2(.37,4.86)).g;
                    half slope=i.shape.z;
                    half light=dot(n,half2(-.42,.91));
                    half glint=saturate(1-abs(i.uv.x+i.uv.y*.14-.26)*3.5);
                    half surf=(wear.g-.50)*1.37+(brush-.48)*1.9;
                    c.rgb*=max(.42,1.05-(1-i.uv.y)*slope+surf+glint*.17);
                    c.rgb+=half3(.009,.012,.014)*saturate(.16+surf+.72*glint)*i.uv.y;
                    // Worn lip, highlight along its chamfer, a narrow rubber gasket.
                    float rim=i.shape.y;
                    half3 border=i.edge.rgb*(1.12+glint*.48+light*.77+surf);
                    half3 slopeTone=c.rgb*(.78+light*.46)+saturate(light)*half3(.102,.108,.114);
                    half3 bevel=lerp(border,slopeTone,smoothstep(rim-px,rim+px,d));
                    float width=style>1.5?2.45:1.66;
                    half gasket=1-smoothstep(.04,1.28,abs(d-(rim+width)));
                    c.rgb=lerp(bevel,c.rgb,smoothstep(rim+width-px,rim+width+px,d));
                    c.rgb*=1-gasket*(style>1.5?.69:.38);
                    c.rgb+=saturate(-light)*max(0,1-abs(d-(rim+width+1.12)))*.027;
                    c.a=lerp(max(c.a,i.edge.a*smoothstep(-px,px,d)),c.a,saturate(d-rim));
                }
                #ifdef UNITY_UI_CLIP_RECT
                c.a*=UnityGet2DClipping(i.local,_ClipRect);
                #endif
                return c;
            }
            ENDCG
        }
    }
}
