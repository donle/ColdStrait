Shader "Strait/Engraving"
{
    Properties
    {
        [PerRendererData] _MainTex ("Canvas", 2D) = "white" {}
        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
    }
    SubShader
    {
        Tags {"Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent"}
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
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"
            struct vertexData {
                float4 vertex:POSITION;
                half4 color:COLOR;
                float4 segment:TEXCOORD0;
            };
            struct drawData {
                float4 vertex:SV_POSITION;
                half4 color:COLOR;
                float4 segment:TEXCOORD0;
                float2 local:TEXCOORD1;
            };
            float4 _ClipRect;
            drawData vert(vertexData v){
                drawData o;
                o.local=v.vertex.xy;
                o.vertex=UnityObjectToClipPos(v.vertex);
                o.segment=v.segment;
                o.color=v.color;
                return o;
            }
            half4 frag(drawData i):SV_Target {
                float2 p=i.segment.xy;
                p.x-=clamp(p.x,0.,i.segment.z);
                float d=length(p);
                float pixel=max(fwidth(d)*.52,.01);
                half4 shade=i.color;
                shade.a*=1-smoothstep(i.segment.w-pixel,i.segment.w+pixel,d);
                #ifdef UNITY_UI_CLIP_RECT
                shade.a*=UnityGet2DClipping(i.local,_ClipRect);
                #endif
                return shade;
            }
            ENDCG
        }
    }
}
