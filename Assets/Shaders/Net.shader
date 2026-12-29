// Orange safety net: thin diamonds that never flicker, also far away.
Shader "SnowVR/Net"
{
    Properties { _Color ("Colour", Color) = (1, 0.2, 0.01, 1) }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent-60" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            #include "Mountain.hlsl"
            CBUFFER_START(UnityPerMaterial)
            half4 _Color;
            CBUFFER_END
            struct A { float4 pos : POSITION; float3 n : NORMAL; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 cs : SV_POSITION; float3 uvf : TEXCOORD0; half3 light : TEXCOORD1; UNITY_VERTEX_OUTPUT_STEREO };
            V vert(A i)
            {
                V o; UNITY_SETUP_INSTANCE_ID(i); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o); o.cs = TransformObjectToHClip(i.pos.xyz); o.uvf = float3(i.uv, ComputeFogFactor(o.cs.z)); half3 n = TransformObjectToWorldNormal(i.n);
                Light sun = GetMainLight(); o.light = _AmbSide.rgb + sun.color * (0.25 + 0.55 * abs(dot(n, sun.direction))); return o;
            }
            half Line(float x, half wide) { float w = fwidth(x), d = abs(frac(x) - 0.5); return lerp(saturate((wide * 0.5 - (0.5 - d)) / max(w, 1e-4) + 0.5), wide, saturate(w * 2.2 - 0.3)); }
            half4 frag(V i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float2 u = i.uvf.xy; half a = Line((u.x + u.y) * 9, 0.13), b = Line((u.x - u.y) * 9, 0.13), net = 1 - (1 - a) * (1 - b);
                half hem = saturate(max(0.05 - u.y, u.y - 1.83) * 60 + 0.5); net = max(net, hem);
                half3 c = Film(_Color.rgb * i.light); return half4(MixFog(c, i.uvf.z), net);
            }
            ENDHLSL
        }
    }
}
