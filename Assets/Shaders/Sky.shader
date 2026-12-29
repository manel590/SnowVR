// A real sky photo (upper half). It melts into the mist at the horizon.
Shader "SnowVR/Sky"
{
    Properties { [NoScaleOffset] _Tex ("Sky", 2D) = "grey" {} _Turn ("Turn", Float) = 0 _Bright ("Bright", Float) = 1 _Mist ("Mist", Range(0,1)) = 0.1 _MistColor ("Mist colour", Color) = (.7,.8,.9,1) }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_Tex); SAMPLER(sampler_Tex); float _Turn; half _Bright, _Mist; half4 _MistColor;
            struct A { float4 pos : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID }; struct V { float4 cs : SV_POSITION; float3 d : TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };
            V vert(A i) { V o; UNITY_SETUP_INSTANCE_ID(i); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o); o.cs = TransformObjectToHClip(i.pos.xyz); o.d = i.pos.xyz; return o; }
            half4 frag(V i) : SV_Target
            {
                float3 d = normalize(i.d); float u = atan2(d.x, d.z) / 6.2831853 + _Turn, v = asin(saturate(d.y)) / 1.5707963;
                half3 c = SAMPLE_TEXTURE2D_LOD(_Tex, sampler_Tex, float2(u, max(v, 0.004)), 0).rgb * _Bright;
                half m = saturate(_Mist + (1 - _Mist) * exp(-max(d.y, 0) * 14) * 0.75 + step(d.y, 0));
                return half4(lerp(c, _MistColor.rgb, m), 1);
            }
            ENDHLSL
        }
    }
}
