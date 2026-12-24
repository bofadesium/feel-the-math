// The ceiling lamps. Pass-through colour with a slow wave of brightness running along them, moved by the GPU's clock.
// The same shader draws the tubes (opaque) and the soft glow around them (additive strips that turn to face the eye).
Shader "FeelTheMath/Lamp"
{
    Properties
    {
        _Level ("Light level", Float) = 1
        _Glow ("Glow width, metres (0 = tube)", Float) = 0
        [HideInInspector] _DstBlend ("Destination blend", Float) = 0
        [HideInInspector] _ZWrite ("Depth write", Float) = 1
    }
    SubShader
    {
        Tags { "Queue"="Geometry" "RenderType"="Opaque" }
        Cull Off ZWrite [_ZWrite] ZTest LEqual
        Blend One [_DstBlend]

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
                float4 color : COLOR;       // linear; a = which lamp, 0 to 1
                float2 uv : TEXCOORD0;      // glow only: x = side (-1, 1), y = 0 at the very ends, 1 along the lamp
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                half3 color : COLOR;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            half _Level, _Glow;

            v2f vert (appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                // Lamps run along the room's z axis.
                float3 world = mul(unity_ObjectToWorld, v.vertex).xyz;
                float3 along = normalize(mul((float3x3)unity_ObjectToWorld, float3(0, 0, 1)));
                float3 side = normalize(cross(along, _WorldSpaceCameraPos - world) + float3(0, 1e-5, 0));
                world += side * v.uv.x * _Glow;
                o.pos = mul(UNITY_MATRIX_VP, float4(world, 1));
                // One slow breath takes about 14 seconds and travels across the lamps like a wave.
                half wave = 0.86 + 0.14 * sin(v.vertex.z * 0.8 + v.color.a * 6.2832 - _Time.y * 0.45);
                o.color = v.color.rgb * wave * _Level;
                o.uv = v.uv;
                return o;
            }

            half4 frag (v2f i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                half fade = 1;
                if (_Glow > 0)
                {
                    half f = saturate(1 - abs(i.uv.x)) * saturate(i.uv.y);
                    fade = f * f * f * 0.3;
                }
                return half4(i.color * fade, 1);
            }
            ENDCG
        }
    }
}
