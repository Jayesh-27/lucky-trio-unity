Shader "Lucky Trio/Paytable"
{
    Properties
    {
        [PerRendererData] _MainTex ("UI texture", 2D) = "white" {}
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct Varying { float4 position : SV_POSITION; float2 uv : TEXCOORD0; };
            Varying vert(appdata_base v)
            {
                Varying o;
                o.position = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord.xy;
                return o;
            }

            // Signed distance to an inset with clipped Art Deco corners.
            float inset(float2 p, float2 size, float bevel)
            {
                float2 q = abs(p) - size;
                return max(max(q.x,q.y), (q.x+q.y+bevel)*.707);
            }
            float cover(float d) { return 1-smoothstep(-.8,.8,d); }
            float3 brass(float x, float y)
            {
                float gloss = pow(.5+.5*cos(x*.033 + y*.024),6);
                return lerp(float3(.69,.32,.07),float3(1,.88,.50),.32+.68*gloss);
            }
            half4 frag(Varying i) : SV_Target
            {
                float2 p = float2((i.uv.x-.5)*1672, (1-i.uv.y)*168);
                float x = abs(p.x);
                float y = p.y;
                float3 gold = brass(x,y);
                float3 black = float3(.029,.011,.013);
                float3 light = float3(1,.91,.58);
                float3 teal = float3(.012,.105,.115);
                float3 c = black;
                float rim = inset(p-float2(0,84),float2(824,78),25);
                c = lerp(c, gold, cover(rim));
                c = lerp(c, light, cover(rim+2));
                c = lerp(c, gold*.72, cover(rim+4));
                c = lerp(c, black, cover(rim+9));
                c = lerp(c, gold, cover(rim+12));
                c = lerp(c, teal*(1.9-.95*y/168),cover(rim+14));

                // Polished inlays and stepped wings either side of the sign.
                float2 rail = float2(x-467, y-39);
                for (int k=-1; k<=1; k++)
                {
                    float bar = inset(rail - float2(0,k*6),float2(315-abs(k)*22,1.2),2);
                    c = lerp(c,gold,cover(bar));
                }
                float jewel = abs(x-401)+abs(y-39);
                c = lerp(c,black,cover(jewel-14));
                c = lerp(c,gold,cover(jewel-10));
                c = lerp(c,light,cover(jewel-5));

                float plaque = inset(p-float2(0,35),float2(151,28),22);
                c = lerp(c,black,cover(plaque-4));
                c = lerp(c,gold,cover(plaque));
                c = lerp(c,light,cover(plaque+2));
                c = lerp(c,gold*.65,cover(plaque+4));
                c = lerp(c,float3(.36,.018,.027)*(.72+.72*saturate((35-y)*.12)),cover(plaque+6));

                // Four individually recessed enamel payout windows.
                float2 q = float2(abs(x-400)-200,y-103);
                float well = inset(q,float2(195,44),14);
                c = lerp(c,gold,cover(well-1));
                c = lerp(c,black,cover(well+2));
                c = lerp(c,gold*.55,cover(well+5));
                float3 bed = lerp(float3(.006,.019,.037),teal,.77*saturate(1-length(q/float2(220,61))));
                bed += float3(.028,.040,.034) * smoothstep(3,8,-q.y);
                c = lerp(c,bed,cover(well+6.5));
                return half4(c,1);
            }
            ENDCG
        }
    }
}
