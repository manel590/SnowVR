// Falling snow: thousands of flakes that always stay in a box around your head. The graphics chip does all the work.
Shader "SnowVR/Flakes"
{
    Properties { _Amount ("Amount", Range(0,1)) = 1 _Colour ("Colour", Color) = (1,1,1,0.8) _Size ("Size", Float) = 0.012 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+50" "RenderType"="Transparent" }
        Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            half _Amount; half4 _Colour; float _Size; float3 _FlakeCenter, _FlakeMoved, _FlakeSpeed;
            struct A { float4 pos : POSITION; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID }; // pos = place in the box 0..1, uv.x = side, uv.y = end
            struct V { float4 cs : SV_POSITION; float3 uva : TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };
            V vert(A i)
            {
                V o; UNITY_SETUP_INSTANCE_ID(i); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                const float3 box = float3(22, 14, 22);
                float3 wob = 0.25 * sin(_Time.y * float3(1.1, 0.7, 1.4) + i.pos.xyz * 40);
                float3 p = (frac((i.pos.xyz * box + wob + _FlakeMoved - _FlakeCenter) / box) - 0.5) * box;
                float3 ws = p + _FlakeCenter, v = normalize(_WorldSpaceCameraPos - ws);
                float3 streak = _FlakeSpeed * 0.011; float len = length(streak); float3 along = len > 0.004 ? streak / len : float3(0, 1, 0);
                float3 side = normalize(cross(along, v)), up = along;
                float s = _Size * (0.6 + 0.8 * frac(i.pos.x * 91.7)) * step(frac(i.pos.y * 57.31 + i.pos.z * 13.7), _Amount);
                ws += side * (i.uv.x * s) + up * (i.uv.y * (s + min(len, 0.35)));
                o.cs = TransformWorldToHClip(ws);
                float d = length(p); o.uva = float3(i.uv, saturate(d * 1.6 - 0.8) * saturate(3.4 - d * 0.32) / (1 + 2.2 * min(len, 0.35) / _Size * 0.05)); return o;
            }
            half4 frag(V i) : SV_Target { half r = saturate(1 - dot(i.uva.xy, i.uva.xy)); return half4(_Colour.rgb, _Colour.a * r * i.uva.z); }
            ENDHLSL
        }
    }
}
