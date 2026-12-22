Shader "Lucky Trio/Drum"
{
    Properties
    {
        [PerRendererData] _MainTex ("Symbol", 2D) = "white" {}
        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Stencil
        {
            Ref [_Stencil]
            Comp [_StencilComp]
            Pass [_StencilOp]
            ReadMask [_StencilReadMask]
            WriteMask [_StencilWriteMask]
        }
        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend One OneMinusSrcAlpha
        ColorMask [_ColorMask]

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"
            struct Vertex { float4 vertex : POSITION; fixed4 color : COLOR; float2 uv : TEXCOORD0; float2 speed : TEXCOORD1; };
            struct Interpolated { float4 vertex : SV_POSITION; fixed4 color : COLOR; float3 uv : TEXCOORD0; float2 canvas : TEXCOORD1; };
            sampler2D _MainTex;
            float4 _ClipRect;
            Interpolated vert(Vertex v)
            {
                Interpolated o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.canvas = v.vertex.xy;
                o.color = v.color;
                o.uv = float3(v.uv, v.speed.x);
                return o;
            }
            half4 tap(float2 uv)
            {
                half4 c = tex2D(_MainTex, uv);
                c.a *= step(0.0, uv.y) * step(uv.y, 1.0);
                c.rgb *= c.a;
                return c;
            }
            half4 frag(Interpolated i) : SV_Target
            {
                // Blur in reel space only. At rest the original sprite is a single
                // point sample. Premultiplication avoids dark transparent fringes.
                float2 uv = i.uv.xy;
                float2 dy = float2(0, i.uv.z * 0.037);
                half4 c = tap(uv);
                if (i.uv.z > 0.015)
                {
                    c = (c * 4 + (tap(uv+dy) + tap(uv-dy)) * 3 +
                        (tap(uv+2*dy) + tap(uv-2*dy)) * 2 +
                        tap(uv+3*dy) + tap(uv-3*dy)) / 16;
                }
                c.rgb *= i.color.rgb;
                half opacity = i.color.a;
                #ifdef UNITY_UI_CLIP_RECT
                    opacity *= UnityGet2DClipping(i.canvas, _ClipRect);
                #endif
                return c * opacity;
            }
            ENDCG
        }
    }
}
