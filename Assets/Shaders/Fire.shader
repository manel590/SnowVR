// Flames drawn with moving noise on a few standing cards.
Shader "SnowVR/Fire"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Blend One One ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Mountain.hlsl"
            struct A { float4 pos : POSITION; half4 c : COLOR; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 cs : SV_POSITION; float3 uv : TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };
            V vert(A i) { V o; UNITY_SETUP_INSTANCE_ID(i); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o); o.cs = TransformObjectToHClip(i.pos.xyz); o.uv = float3(i.uv, i.c.r * 17); return o; }
            float Value(float2 p) { float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f); return lerp(lerp(Hash1(i + 0.7), Hash1(i + float2(1.7, 0.7)), f.x), lerp(Hash1(i + float2(0.7, 1.7)), Hash1(i + 1.7), f.x), f.y); }
            half4 frag(V i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float2 u = i.uv.xy; float t = _Time.y + i.uv.z; float n = Value(float2(u.x * 5 + i.uv.z, u.y * 3.2 - t * 2.3)) * 0.6 + Value(float2(u.x * 11, u.y * 7 - t * 4.1 + i.uv.z)) * 0.4;
                float x = abs(u.x - 0.5 + (n - 0.5) * 0.28 * u.y) * 2, body = 1 - x * x - pow(u.y, 0.75) * (0.55 + 0.85 * n); half f = saturate(body * 2.2) * smoothstep(0, 0.06, u.y);
                half3 c = lerp(half3(0.75, 0.08, 0.005), half3(1, 0.42, 0.06), smoothstep(0.15, 0.6, f)); c = lerp(c, half3(1, 0.80, 0.38), smoothstep(0.65, 1, f)); return half4(c * f * 0.8, 0);
            }
            ENDHLSL
        }
    }
}
