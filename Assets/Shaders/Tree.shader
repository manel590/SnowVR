// Fir trees: pictures of real branches. Vertex colour r = how far out on the branch (wind moves it).
Shader "SnowVR/Tree"
{
    Properties { [MainTexture] _BaseMap ("Branches", 2D) = "white" {} _Cutoff ("Cutoff", Range(0,1)) = 0.42 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="TransparentCutout" "Queue"="AlphaTest" }
        Cull Off
        HLSLINCLUDE
        #include "Mountain.hlsl"
        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
        CBUFFER_START(UnityPerMaterial)
        float4 _BaseMap_ST; half _Cutoff;
        CBUFFER_END
        half _Gust;
        float3 Sway(float3 ws, half far) { float t = _Time.y; ws.xz += (sin(t * 1.3 + ws.x * 0.35 + ws.z * 0.21) + 0.5 * sin(t * 3.1 + ws.y)) * far * _Gust * float2(0.05, 0.03); return ws; }
        ENDHLSL
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHTS
            struct A { float4 pos : POSITION; float3 n : NORMAL; half4 c : COLOR; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; half3 n : TEXCOORD1; float3 uvf : TEXCOORD2; half ao : TEXCOORD3; UNITY_VERTEX_INPUT_INSTANCE_ID UNITY_VERTEX_OUTPUT_STEREO };
            V vert(A i)
            {
                V o; UNITY_SETUP_INSTANCE_ID(i); UNITY_TRANSFER_INSTANCE_ID(i, o); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.ws = Sway(TransformObjectToWorld(i.pos.xyz), i.c.r); o.cs = TransformWorldToHClip(o.ws); o.n = TransformObjectToWorldNormal(i.n);
                o.uvf = float3(i.uv, ComputeFogFactor(o.cs.z)); o.ao = i.c.g; return o;
            }
            half4 frag(V i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i); UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                half4 t = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uvf.xy); half thin = abs(dot(normalize(cross(ddy(i.ws), ddx(i.ws))), normalize(GetWorldSpaceViewDir(i.ws)))); clip(t.a * smoothstep(0.03, 0.22, thin) - _Cutoff); // a branch layer seen from its edge would be a hard line
                half snow = smoothstep(0.34, 0.62, t.b); // snow lies flat and catches the sky, needles don't
                half3 n = normalize(i.n + half3(0, snow * 0.9, 0));
                half3 c = Film(Shine(t.rgb * i.ao * lerp(1.45, 1.25, snow), n, i.ws, 0.1, 0.45, 0.015));
                return half4(MixFog(c, i.uvf.z), 1);
            }
            ENDHLSL
        }
        Pass
        {
            Tags { "LightMode"="ShadowCaster" } ColorMask 0
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection;
            struct A { float4 pos : POSITION; float3 n : NORMAL; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID }; struct V { float4 cs : SV_POSITION; float2 uv : TEXCOORD0; };
            V vert(A i)
            {
                V o; UNITY_SETUP_INSTANCE_ID(i); o.uv = i.uv; o.cs = TransformWorldToHClip(ApplyShadowBias(TransformObjectToWorld(i.pos.xyz), 0, _LightDirection));
                #if UNITY_REVERSED_Z
                o.cs.z = min(o.cs.z, UNITY_NEAR_CLIP_VALUE);
                #endif
                return o;
            }
            half4 frag(V i) : SV_Target { clip(SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).a - _Cutoff); return 0; }
            ENDHLSL
        }
    }
}
