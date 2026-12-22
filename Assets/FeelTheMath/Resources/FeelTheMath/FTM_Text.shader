// World-space text for TextMesh. Unity's built-in font shader ignores depth, so text shows through solid objects;
// this one is depth tested. It also averages four samples per pixel, so small letters stay smooth at a distance.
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
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float2 dx = ddx(i.uv) * 0.25, dy = ddy(i.uv) * 0.25;
                half a = tex2D(_MainTex, i.uv + dx + dy).a + tex2D(_MainTex, i.uv + dx - dy).a
                        + tex2D(_MainTex, i.uv - dx + dy).a + tex2D(_MainTex, i.uv - dx - dy).a;
                fixed4 c = i.color;
                c.a *= a * 0.25;
                return c;
            }
            ENDCG
        }
    }
}
