// The room's floor, walls and ceiling. The ceiling lamps' light is worked out once per vertex when the app starts
// (see RoomLights), so a pixel only costs the metre grid and a little noise that hides bands in the dark gradients.
Shader "FeelTheMath/Room"
{
    Properties
    {
        _Level ("Light level", Float) = 1
    }
    SubShader
    {
        // After the board and the graphs, so nothing is shaded behind them.
        Tags { "Queue"="Geometry+100" "RenderType"="Opaque" }
        Cull Back ZWrite On ZTest LEqual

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
                float4 color : COLOR;       // light arriving here times the surface colour (linear); a = grid strength
                float2 uv : TEXCOORD0;      // metres along the surface
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            half _Level;

            v2f vert (appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.pos = UnityObjectToClipPos(v.vertex);
                o.color = half4(v.color.rgb * _Level, v.color.a);
                o.uv = v.uv;
                return o;
            }

            half4 frag (v2f i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                // A 1 cm line every metre. Where a pixel is wider than the line, the line gets fainter, not jagged.
                float2 wide = max(fwidth(i.uv), 1e-4);
                float2 away = abs(frac(i.uv + 0.5) - 0.5);
                float2 hit = saturate((0.005 - away) / wide + 0.5) * saturate(0.01 / wide);
                half3 c = i.color.rgb * (1 + i.color.a * max(hit.x, hit.y));
                half noise = frac(52.9829189 * frac(dot(i.pos.xy, float2(0.06711056, 0.00583715)))) - 0.5;
                c += noise * sqrt(max(c, 1e-5)) * (2.0 / 255.0);
                return half4(c, 1);
            }
            ENDCG
        }
    }
}
