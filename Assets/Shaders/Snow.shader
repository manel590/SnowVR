// Snow: groomed lines on the run, soft wind-shaped snow beside it, rock where it is steep, crystals that sparkle, blue light in the shade.
// Vertex colour: r = deep snow, g = rock, b = blue paint (jumps). uv = (metres from the middle of the run, metres down the run)
Shader "SnowVR/Snow"
{
    Properties
    {
        _Bumps ("Snow bumps", 2D) = "bump" {}
        _Drift ("Wind-shaped snow", 2D) = "bump" {}
        _Aerial ("Snow from far", 2D) = "white" {}
        _Rock ("Rock", 2D) = "grey" {}
        _RockScale ("Rock size", Float) = 0.12
        _Tint ("Tint", Color) = (0.86,0.88,0.92,1)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry+10" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHTS
            #include "Mountain.hlsl"
            TEXTURE2D(_Bumps); SAMPLER(sampler_Bumps); TEXTURE2D(_Drift); SAMPLER(sampler_Drift); TEXTURE2D(_Aerial); SAMPLER(sampler_Aerial); TEXTURE2D(_Rock); SAMPLER(sampler_Rock);
            CBUFFER_START(UnityPerMaterial)
            half4 _Tint; float _RockScale;
            CBUFFER_END
            half _Sparkle, _Fresh;
            struct A { float4 pos : POSITION; float3 n : NORMAL; half4 c : COLOR; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; half3 n : TEXCOORD1; half4 c : COLOR; float3 uvf : TEXCOORD2; UNITY_VERTEX_INPUT_INSTANCE_ID UNITY_VERTEX_OUTPUT_STEREO };
            V vert(A i)
            {
                V o; UNITY_SETUP_INSTANCE_ID(i); UNITY_TRANSFER_INSTANCE_ID(i, o); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.ws = TransformObjectToWorld(i.pos.xyz); o.cs = TransformWorldToHClip(o.ws); o.n = TransformObjectToWorldNormal(i.n); o.c = i.c; o.uvf = float3(i.uv, ComputeFogFactor(o.cs.z)); return o;
            }
            half4 frag(V i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i); UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 view = GetWorldSpaceViewDir(i.ws); float dist = length(view); half3 v = view / dist; half deep = max(i.c.r, _Fresh * 0.8); half3 n = normalize(i.n);
                // big soft pillows, small drifts, and grains only where you can see them
                half2 b3 = UnpackNormal(SAMPLE_TEXTURE2D_BIAS(_Drift, sampler_Drift, float2(i.ws.x * 0.030 + i.ws.z * 0.031, i.ws.z * 0.030 - i.ws.x * 0.031) + 0.17, 2.6)).xy, b2 = UnpackNormal(SAMPLE_TEXTURE2D_BIAS(_Drift, sampler_Drift, i.ws.zx * 0.15 + 0.3, 1.2)).xy, b1 = 0;
                half close = saturate(1.25 - dist / 22); if (close > 0) b1 = UnpackNormal(SAMPLE_TEXTURE2D(_Bumps, sampler_Bumps, i.ws.xz * 0.71)).xy * close;
                half2 bump = b3 * (0.40 + 1.25 * deep) * saturate(1.25 - dist / 160) + b2 * (0.12 + 0.42 * deep) * saturate(1.3 - dist / 90) + b1 * (0.28 + 0.34 * deep);
                // the fine lines a snow groomer leaves behind; riders have rubbed them out in many places
                half worn = saturate(b3.x * 3.6 + b2.y * 1.2 + 0.45); float across = i.uvf.x * 78, w = fwidth(across); half lines = saturate(1.25 - w * 0.8) * (1 - deep) * saturate(1 - i.c.g * 2) * worn;
                bump.x += cos(across) * 0.24 * lines; n = normalize(n + half3(bump.x, 0, bump.y));
                half spots = SAMPLE_TEXTURE2D(_Aerial, sampler_Aerial, i.ws.zx * 0.0083).g; half3 snow = _Tint.rgb * (0.93 + 0.12 * spots) * (1 - lines * (0.03 + 0.04 * sin(across + 1.2)));
                snow = lerp(snow, half3(0.03, 0.17, 0.72), i.c.b * 0.85);
                half rock = 0; half3 col = snow;
                if (i.c.g > 0.02)
                {
                    float2 ruv = abs(i.n.x) > abs(i.n.z) ? i.ws.zy : i.ws.xy; half3 r1 = SAMPLE_TEXTURE2D(_Rock, sampler_Rock, ruv * _RockScale).rgb; half r2 = SAMPLE_TEXTURE2D(_Rock, sampler_Rock, ruv.yx * _RockScale * 0.12 + 0.37).g;
                    rock = smoothstep(0.42, 0.60, i.c.g + (0.25 - r2) * 0.9 - (n.y - 0.8) * 0.6); half g = dot(r1, half3(0.35, 0.45, 0.2)); half3 stone = lerp(g.xxx * half3(0.88, 0.93, 1.0), r1, 0.2) * (0.5 + 1.6 * r2); col = lerp(snow, stone, rock);
                }
                #if defined(MAIN_LIGHT_CALCULATE_SHADOWS)
                Light sun = GetMainLight(TransformWorldToShadowCoord(i.ws)); half lit = lerp(sun.shadowAttenuation, 1, GetMainLightShadowFade(i.ws));
                #else
                Light sun = GetMainLight(); half lit = 1;
                #endif
                // Light goes into snow and comes out softer. Sides that look away from the sun turn blue: that is what gives snow its shape.
                half ndl = dot(n, sun.direction), d = saturate((ndl + 0.12 * (1 - rock)) / 1.12), flatLight = max(sun.direction.y, 0.25); half shape = saturate(0.5 + 0.9 * (ndl - flatLight) / flatLight);
                half3 c = col * (Ambient(n) * lerp(half3(0.92, 1.0, 1.12), 1, rock) + sun.color * lerp(half3(0.80, 0.90, 1.06), half3(1.04, 1.03, 1.02), shape) * (d * lit));
                c += sun.color * snow * (pow(saturate(dot(-v, sun.direction)), 6) * 0.10 * (1 - rock) * lit);
                #if defined(_ADDITIONAL_LIGHTS)
                uint count = GetAdditionalLightsCount(); for (uint q = 0u; q < count; q++) { Light l = GetAdditionalLight(q, i.ws); c += col * l.color * (l.distanceAttenuation * saturate((dot(n, l.direction) + 0.1) / 1.21)); }
                #endif
                // sparkles: single crystals that flash when your eyes move
                if (dist < 16 && rock < 0.5) { half h = Hash1(floor(i.ws.xz * (dist < 5 ? 190 : 80))), glint = frac(h * 57.3 + dot(v, half3(7.1, 5.3, 6.7)) * 1.7); c += sun.color * (step(0.985, h) * smoothstep(0.84, 1, glint) * saturate(1.3 - dist / 13) * _Sparkle * lit); }
                return half4(MixFog(Film(c), i.uvf.z), 1);
            }
            ENDHLSL
        }
        Pass
        {
            Tags { "LightMode"="DepthOnly" } ColorMask R
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Mountain.hlsl"
            struct A { float4 pos : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID }; struct V { float4 cs : SV_POSITION; UNITY_VERTEX_OUTPUT_STEREO };
            V vert(A i) { V o; UNITY_SETUP_INSTANCE_ID(i); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o); o.cs = TransformObjectToHClip(i.pos.xyz); return o; }
            half4 frag(V i) : SV_Target { return i.cs.z; }
            ENDHLSL
        }
    }
}
