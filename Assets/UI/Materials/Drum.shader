Shader "Lucky Trio/Drum"
{
    Properties
    {
        [PerRendererData] _MainTex ("Symbol", 2D) = "white" {}
        _Enamel ("Theatre finish", Range(0, 1)) = 0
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
            struct Interpolated { float4 vertex : SV_POSITION; fixed4 color : COLOR; float4 uv : TEXCOORD0; float2 canvas : TEXCOORD1; };
            sampler2D _MainTex;
            float4 _MainTex_TexelSize;
            half _Enamel;
            float4 _ClipRect;
            Interpolated vert(Vertex v)
            {
                Interpolated o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.canvas = v.vertex.xy;
                o.color = v.color;
                o.uv = float4(v.uv, v.speed);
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
                // Blur in reel space only. Premultiplication avoids dark fringes.
                float2 uv = i.uv.xy;
                float2 dy = float2(0, i.uv.z * 0.037);
                half4 c = tap(uv);
                if (i.uv.z > 0.015)
                {
                    c = (c * 4 + (tap(uv+dy) + tap(uv-dy)) * 3 +
                        (tap(uv+2*dy) + tap(uv-2*dy)) * 2 +
                        tap(uv+3*dy) + tap(uv-3*dy)) / 16;
                }
                else if (_Enamel > 0.5)
                {
                    // The same sprites are magnified in the theatre. Smooth their
                    // edges locally, leaving the Classic pixel art point-sampled.
                    float2 pixel = uv * _MainTex_TexelSize.zw - 0.5;
                    float2 fraction = frac(pixel);
                    float2 origin = (floor(pixel) + 0.5) * _MainTex_TexelSize.xy;
                    float2 dx = float2(_MainTex_TexelSize.x, 0);
                    float2 up = float2(0, _MainTex_TexelSize.y);
                    half4 lower = lerp(tap(origin), tap(origin+dx), fraction.x);
                    half4 upper = lerp(tap(origin+up), tap(origin+up+dx), fraction.x);
                    c = lerp(lower, upper, fraction.y);

                    float arc = uv.y - 0.24 * (uv.x-0.5) * (uv.x-0.5);
                    half gloss = smoothstep(0.54, 0.57, arc) * (1.0-smoothstep(0.57,0.88,arc));
                    c.rgb *= lerp(0.84,1.08,uv.y);
                    c.rgb += half3(1.0,0.92,0.68) * c.a * gloss * 0.17;
                }
                // This highlight never covers neighbouring symbols on Classic.
                if (i.uv.w > 0.0)
                {
                    half sweep = abs(uv.x + uv.y * 0.38 - (1.88*i.uv.w - 0.25));
                    half beam = 1 - smoothstep(0.015,0.17,sweep);
                    c.rgb = lerp(c.rgb,half3(1,0.98,0.78)*c.a,beam * 0.64);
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
