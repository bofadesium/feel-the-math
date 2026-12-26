// World-space text for TextMesh. Unity's built-in font shader ignores depth, so text shows through solid objects;
// this one is depth tested. It also averages four samples per pixel, so small letters stay smooth at a distance, and
// thins the strokes a little here and there, the way chalk skips over a board.
Shader "FeelTheMath/Text"
{
    Properties
    {
        _MainTex ("Font Texture", 2D) = "white" {}
        _Color ("Text Color", Color) = (1,1,1,1)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" }
        Lighting Off Cull Off ZWrite Off ZTest LEqual
        Blend SrcAlpha OneMinusSrcAlpha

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
                fixed4 color : COLOR;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                fixed4 color : COLOR;
                float2 uv : TEXCOORD0;
                float2 grain : TEXCOORD1;   // 3 mm cells
                UNITY_VERTEX_OUTPUT_STEREO
            };

            sampler2D _MainTex;
            fixed4 _Color;

            v2f vert (appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.pos = UnityObjectToClipPos(v.vertex);
                o.color = v.color * _Color;
                o.uv = v.uv;
                o.grain = v.vertex.xy * 330;
                return o;
            }

            float Hash(float2 p) { return frac(sin(dot(p, float2(12.9898, 78.233))) * 43758.5453); }

            half Chalk(float2 p)
            {
                float2 cell = floor(p), f = frac(p);
                f = f * f * (3 - 2 * f);
                cell = frac(cell / 289) * 289;   // keeps the numbers small enough for every GPU
                half n = lerp(lerp(Hash(cell), Hash(cell + float2(1, 0)), f.x), lerp(Hash(cell + float2(0, 1)), Hash(cell + 1), f.x), f.y);
                // Gone where a pixel is wider than a grain, so distant text doesn't sparkle.
                float2 wide = fwidth(p);
                return 1 - 0.38 * n * saturate(1.6 - max(wide.x, wide.y));
            }

            fixed4 frag (v2f i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float2 dx = ddx(i.uv) * 0.25, dy = ddy(i.uv) * 0.25;
                half a = tex2D(_MainTex, i.uv + dx + dy).a + tex2D(_MainTex, i.uv + dx - dy).a
                        + tex2D(_MainTex, i.uv - dx + dy).a + tex2D(_MainTex, i.uv - dx - dy).a;
                fixed4 c = i.color;
                c.a *= a * 0.25 * Chalk(i.grain);
                return c;
            }
            ENDCG
        }
    }
}
