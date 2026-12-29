// The calm frame around your view while you move. It shows a quiet room that stands still with your real room,
// so your eyes and your balance agree. The solid part is drawn first: the mountain behind it costs nothing.
Shader "SnowVR/Tunnel"
{
    Properties { _Color ("Colour", Color) = (0.030,0.042,0.062,1) _In ("Open radius at 1 m", Float) = 2 _Soft ("Soft edge", Float) = 0.4 _Solid ("Solid", Float) = 0 _Src ("Src", Float) = 5 _Dst ("Dst", Float) = 10 _ZTest ("ZTest", Float) = 8 _ZWrite ("ZWrite", Float) = 0 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Overlay" }
        Blend [_Src] [_Dst] ZWrite [_ZWrite] Cull Off ZTest [_ZTest]
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
            half4 _Color; float _In, _Soft, _Solid, _Src, _Dst, _ZTest, _ZWrite;
            CBUFFER_END
            float4x4 _Room; // from the world to your real room
            struct A { float4 pos : POSITION; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 cs : SV_POSITION; half s : TEXCOORD0; float3 ws : TEXCOORD1; UNITY_VERTEX_OUTPUT_STEREO };
            // uv.x: 0 the open edge, 1 fully closed, 2 far outside
            V vert(A i)
            {
                V o; UNITY_SETUP_INSTANCE_ID(i); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o); float r = i.uv.x < 1.5 ? _In + _Soft * i.uv.x : max(6, _In + _Soft * 2);
                o.ws = TransformObjectToWorld(float3(i.pos.x * r * 1.10, i.pos.y * r * 0.94, 0)); o.cs = TransformWorldToHClip(o.ws); o.s = min(i.uv.x, 1);
                if (_Solid > 0.5) o.cs.z = o.cs.w * (UNITY_NEAR_CLIP_VALUE > 0.5 ? 0.9999 : UNITY_NEAR_CLIP_VALUE * 0.9999); // in front of everything
                return o;
            }
            half Line(float2 p, float wide) { float2 w = fwidth(p) + 1e-5, d = abs(frac(p + 0.5) - 0.5); float2 l = saturate((wide + w - d) / w) * saturate(1.2 - w * 3); return max(l.x, l.y); }
            half4 frag(V i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 cam = GetCameraPositionWS(), d = normalize(mul((float3x3)_Room, i.ws - cam)), p = mul(_Room, float4(cam, 1)).xyz;
                float down = max(-d.y, 0.02), far = max(p.y, 0.4) / down; half grid;
                if (d.y < 0) grid = Line((p.xz + d.xz * far) * 1.25, 0.010) * exp(-far * 0.16);
                else grid = Line(float2(atan2(d.x, d.z) * 3.8197, asin(d.y) * 3.8197), 0.010) * 0.45 * saturate(1.3 - d.y);
                half glow = exp(-abs(d.y) * 5);
                half3 c = _Color.rgb * (1 + 1.1 * glow) + half3(0.075, 0.105, 0.150) * grid;
                half s = saturate(i.s); return half4(c, _Solid > 0.5 ? 1 : s * s * (3 - 2 * s) * _Color.a);
            }
            ENDHLSL
        }
    }
}
