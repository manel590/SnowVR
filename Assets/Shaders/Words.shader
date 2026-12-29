// Letters in the world. Things in front of them hide them, and far away they fade into the mist.
Shader "SnowVR/Words"
{
    Properties { _MainTex ("Letters", 2D) = "white" {} _Color ("Colour", Color) = (1,1,1,1) }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull Off ZTest LEqual Offset -1, -1
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
            float4 _MainTex_ST; half4 _Color;
            CBUFFER_END
            struct A { float4 pos : POSITION; half4 c : COLOR; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 cs : SV_POSITION; half4 c : COLOR; float3 uvf : TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };
            V vert(A i) { V o; UNITY_SETUP_INSTANCE_ID(i); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o); o.cs = TransformObjectToHClip(i.pos.xyz); o.c = i.c * _Color; o.uvf = float3(i.uv, ComputeFogFactor(o.cs.z)); return o; }
            half4 frag(V i) : SV_Target { half4 c = i.c; c.a *= SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uvf.xy).a; c.rgb = MixFog(c.rgb, i.uvf.z); return c; }
            ENDHLSL
        }
    }
}
