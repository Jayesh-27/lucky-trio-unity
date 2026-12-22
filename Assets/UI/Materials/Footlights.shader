Shader "Lucky Trio/Footlights"
{
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct Vertex
            {
                float4 position : POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
                float2 shape : TEXCOORD1;
            };

            struct Varyings
            {
                float4 position : SV_POSITION;
                half4 color : COLOR;
                float3 data : TEXCOORD0;
            };

            Varyings vert(Vertex v)
            {
                Varyings o;
                o.position = UnityObjectToClipPos(v.position);
                o.color = v.color;
                o.data = float3(v.uv, v.shape.x);
                return o;
            }

            // Cabinet-space measurements keep the dust and the optical cone aligned.
            half4 Spotlight(float2 uv)
            {
                float x = uv.x * 112;
                float y = (1 - uv.y) * 90;
                float t = saturate((y - 25) / 144);
                float a = x - 5 + 41 * t;
                float width = 12 + 69 * t;
                float cone = 1 - smoothstep(.08, 1.0, abs(a) / width);
                float3 col = float3(.115,.032,.022) + float3(.12,.055,.025) * saturate(1 - abs(x)/97);
                col += float3(1,.69,.28) * cone * (.92 - .66*t) * smoothstep(19,26,y);
                col += float3(.40,.22,.06) * exp(-.00047 * (a*a + (y-26)*(y-26)));

                // Fluted brass hood, rolled rim and luminous recessed aperture.
                float h = y - 22 - .15*(x-5);
                float dx = x-5 + .16*h;
                float radius = 21 + .32 * h;
                float shell = (1-smoothstep(radius-1,radius,abs(dx))) * (1-smoothstep(0,1,h));
                float metal = .42 + .36*cos(dx*.30) + .15*cos(dx*1.05);
                col = lerp(col, float3(1,.59,.18)*metal, shell);
                float ring = length(float2(dx/22,h/6.3));
                col = lerp(col,float3(.95,.57,.19),1-smoothstep(.9,1.1,ring));
                col = lerp(col,float3(1,.95,.68),1-smoothstep(.61,.82,ring));
                float edge = 1-smoothstep(73,110,abs(x));
                edge *= 1-smoothstep(138,173,y);
                edge *= 1-smoothstep(146,163,y+.86*x);
                return half4(col,edge);
            }

            // Different quads in one batch share the same optical primitives.
            half4 frag(Varyings i) : SV_Target
            {
                half4 result = i.color;
                float2 p = i.data.xy;
                float r = length(p);
                float kind = i.data.z;
                if (kind < 0.5) return result;
                if (kind > 7.5) return Spotlight(p);

                if (kind < 1.5) // soft glow
                {
                    float f = saturate(1 - r);
                    result.a *= f * f;
                }
                else if (kind < 2.5) // jewel bulb with a white core and spill
                {
                    float halo = saturate(1 - r);
                    float glass = 1 - smoothstep(0.22, 0.28, r);
                    result.a *= saturate(glass + 0.86 * halo * halo * halo);
                    result.rgb = lerp(result.rgb, half3(1,1,0.95), 1 - smoothstep(0,0.20,r));
                }
                else if (kind < 3.5) // tapered moving spotlights and firework trails
                {
                    result.a *= (1 - smoothstep(0.05,1,abs(p.x))) * saturate(0.5 + 0.5 * p.y);
                }
                else if (kind < 4.5) // expanding rings
                {
                    result.a *= saturate(1 - abs(r - 0.90) * 15);
                }
                else if (kind < 5.5) // sparkle
                {
                    float axis = saturate(1 - abs(p.x*p.y)*55);
                    result.a *= saturate(axis * axis * (1 - r) * 1.7);
                }
                else if (kind < 6.5) // Fade the shadow behind the sign before it reaches the reels.
                {
                    result.a *= 1 - smoothstep(0.58, 1.0, abs(p.y));
                }
                else
                {
                    result.a *= 1 - smoothstep(0.71, 1.0, r);
                }
                return result;
            }
            ENDCG
        }
    }
}
