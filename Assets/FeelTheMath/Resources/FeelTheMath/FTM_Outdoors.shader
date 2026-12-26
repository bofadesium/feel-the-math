// The view from the lecture hall's windows: rolling land ruled with glowing green grid lines, under an evening sky.
Shader "FeelTheMath/Outdoors"
{
    SubShader
    {
        // After the hall, so only the pixels inside the windows are shaded.
        Tags { "Queue"="Geometry+200" "RenderType"="Opaque" }
        Cull Off ZWrite On ZTest LEqual

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
                float4 color : COLOR;       // a = 1 on land, 0 in the sky
                float2 uv : TEXCOORD0;      // land only: metres
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float4 uv : TEXCOORD0;      // xy = metres, z = height above the horizon (0 to 1), w = land
                half fog : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            v2f vert (appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.pos = UnityObjectToClipPos(v.vertex);
                float away = length(v.vertex.xz);
                o.uv = float4(v.uv, v.vertex.y / 157.5, v.color.a);
                o.fog = saturate(away / 150);
                return o;
            }

            // Lines this wide (metres) every step. Where a pixel is wider than a line, the line gets fainter, not jagged.
            half Lines(float2 p, float every, float width)
            {
                float2 wide = max(fwidth(p), 1e-4);
                float2 away = abs(frac(p / every + 0.5) - 0.5) * every;
                float2 hit = saturate((width * 0.5 - away) / wide + 0.5) * saturate(width / wide);
                return max(hit.x, hit.y);
            }

            half4 frag (v2f i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                // Colours are linear.
                half3 horizon = half3(0.10, 0.36, 0.24);
                half3 sky = lerp(horizon, half3(0.012, 0.045, 0.10), pow(saturate(i.uv.z * 1.6), 0.55));
                half lines = max(Lines(i.uv.xy, 2, 0.07), Lines(i.uv.xy, 10, 0.22));
                half3 land = lerp(half3(0.006, 0.040, 0.020), half3(0.13, 0.85, 0.28), lines);
                land = lerp(land, horizon, i.fog * i.fog);
                half3 c = i.uv.w > 0.5 ? land : sky;
                half noise = frac(52.9829189 * frac(dot(i.pos.xy, float2(0.06711056, 0.00583715)))) - 0.5;
                c += noise * sqrt(max(c, 1e-5)) * (2.0 / 255.0);
                return half4(c, 1);
            }
            ENDCG
        }
    }
}
