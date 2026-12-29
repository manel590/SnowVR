// The big mountains around the resort. The map says where rock, forest and hollows are; close-up rock decides the exact edge of the snow.
// Real shadows of the peaks are worked out beforehand for the morning sun and for the sunset.
Shader "SnowVR/Ridge"
{
    Properties { _Mask ("Rock, forest, dust", 2D) = "black" {} _Shade ("Shadows: morning, sunset, hollows", 2D) = "white" {} _Shape ("Shape", 2D) = "bump" {} _Rock ("Rock", 2D) = "grey" {} _RockBump ("Rock bumps", 2D) = "bump" {} _Area ("x, z, size", Vector) = (-6000,-4500,12000,0) }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry+20" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            #include "Mountain.hlsl"
            TEXTURE2D(_Mask); SAMPLER(sampler_Mask); TEXTURE2D(_Shade); SAMPLER(sampler_Shade); TEXTURE2D(_Shape); SAMPLER(sampler_Shape); TEXTURE2D(_Rock); SAMPLER(sampler_Rock); TEXTURE2D(_RockBump); SAMPLER(sampler_RockBump);
            CBUFFER_START(UnityPerMaterial)
            float4 _Area;
            CBUFFER_END
            half4 _RidgeSun; // x: morning shadows, y: sunset shadows
            struct A { float4 pos : POSITION; float3 n : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; half4 nf : TEXCOORD1; UNITY_VERTEX_OUTPUT_STEREO };
            V vert(A i) { V o; UNITY_SETUP_INSTANCE_ID(i); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o); o.ws = TransformObjectToWorld(i.pos.xyz); o.cs = TransformWorldToHClip(o.ws); o.nf = half4(i.n, ComputeFogFactor(o.cs.z)); return o; }
            half4 frag(V i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float2 uv = (i.ws.xz - _Area.xy) / _Area.z; half3 m = SAMPLE_TEXTURE2D(_Mask, sampler_Mask, uv).rgb, s = SAMPLE_TEXTURE2D(_Shade, sampler_Shade, uv).rgb, q = SAMPLE_TEXTURE2D(_Shape, sampler_Shape, uv).rgb * 2 - 1;
                half3 n = normalize(half3(q.x, q.z, q.y)); float dist = distance(i.ws, _WorldSpaceCameraPos);
                // rock seen from its own side, in two sizes, and layers that follow the height
                bool sideX = abs(n.x) > abs(n.z); float2 r = sideX ? i.ws.zy : i.ws.xy; float bent = i.ws.y + 26 * q.x + 0.06 * i.ws.x;
                half d1 = SAMPLE_TEXTURE2D(_Rock, sampler_Rock, r * 0.0165).g, d2 = SAMPLE_TEXTURE2D(_Rock, sampler_Rock, r.yx * 0.0042 + 0.31).g, band = SAMPLE_TEXTURE2D(_Rock, sampler_Rock, float2(bent * 0.0105, (i.ws.x + i.ws.z) * 0.0011)).g;
                half detail = (d1 - 0.27) * 1.1 * saturate(1.7 - dist / 3600) + (d2 - 0.27) * 1.0 + (band - 0.27) * 0.8;
                half rock = smoothstep(0.55, 0.55 + 0.06 + saturate(dist / 9000) * 0.08, m.r + detail * 0.62 - (n.y - 0.7) * 0.10);
                half3 stone = lerp(half3(0.105, 0.108, 0.118), half3(0.37, 0.355, 0.34), saturate(0.22 + detail * 1.9)); half3 snow = half3(0.80, 0.85, 0.93) * (0.94 + 0.22 * (d2 - 0.27));
                half3 col = lerp(snow, stone, rock);
                half3 b = UnpackNormal(SAMPLE_TEXTURE2D(_RockBump, sampler_RockBump, r * 0.0165)); half3 off = sideX ? half3(0, b.y, b.x) : half3(b.x, b.y, 0); n = normalize(n + off * (rock * 0.95 + 0.12) * saturate(1.8 - dist / 4200));
                // forest: a dark, uneven carpet
                if (m.g > 0.02)
                {
                    half k = saturate(d1 * 1.6), tree = saturate(m.g * (0.45 + 1.5 * (d1 - 0.1) + 0.8 * (d2 - 0.27))) * (1 - rock * 0.7);
                    col = lerp(col, half3(0.030, 0.050, 0.046) + 0.10 * k * k, tree * 0.94); n = normalize(n + half3(0, tree * 0.6, 0));
                }
                half light = lerp(1, s.r, _RidgeSun.x) * lerp(1, s.g, _RidgeSun.y), hollow = 0.45 + 0.55 * s.b; half d = saturate((dot(n, _MainLightPosition.xyz) + 0.06) / 1.06);
                half3 c = col * (Ambient(n) * hollow * 1.35 + _MainLightColor.rgb * (d * light * 1.12));
                return half4(MixFog(Film(c), i.nf.w), 1);
            }
            ENDHLSL
        }
    }
}
