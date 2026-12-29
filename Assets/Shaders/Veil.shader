// Simple see-through things without light: tracks in the snow, spray, dark edges, fades, glows and laser lines.
Shader "SnowVR/Veil"
{
    Properties
    {
        [MainTexture] _BaseMap ("Picture", 2D) = "white" {} _Color ("Colour", Color) = (1,1,1,1)
        [Enum(UnityEngine.Rendering.BlendMode)] _Src ("Src", Float) = 5
        [Enum(UnityEngine.Rendering.BlendMode)] _Dst ("Dst", Float) = 10
        [Enum(UnityEngine.Rendering.CompareFunction)] _ZTest ("Depth", Float) = 4
        _Mode ("0 normal, 1 darken, 2 add", Float) = 0
        _Push ("Closer", Float) = 0
        _From ("Only farther than", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Blend [_Src] [_Dst] ZWrite Off Cull Off ZTest [_ZTest] Offset [_Push], [_Push]
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST; half4 _Color; float _Src, _Dst, _ZTest, _Mode, _Push, _From;
            CBUFFER_END
            struct A { float4 pos : POSITION; half4 c : COLOR; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 cs : SV_POSITION; half4 c : COLOR; half far : TEXCOORD1; float3 uvf : TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };
            V vert(A i) { V o; UNITY_SETUP_INSTANCE_ID(i); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o); o.cs = TransformObjectToHClip(i.pos.xyz); o.c = i.c * _Color; o.far = _From > 0 ? saturate((distance(TransformObjectToWorld(i.pos.xyz), _WorldSpaceCameraPos) - _From) / 9) : 1; o.uvf = float3(TRANSFORM_TEX(i.uv, _BaseMap), ComputeFogFactor(o.cs.z)); return o; }
            half4 frag(V i) : SV_Target
            {
                half4 c = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uvf.xy) * i.c;
                c.a *= i.far; if (_Mode < 0.5) { if (_ZTest < 7.5) c.rgb = MixFog(c.rgb, i.uvf.z); return c; }
                half clear = 1;
                #if defined(FOG_LINEAR) || defined(FOG_EXP) || defined(FOG_EXP2)
                clear = saturate(ComputeFogIntensity(i.uvf.z));
                #endif
                if (_Mode < 1.5) return half4(lerp(half3(1, 1, 1), c.rgb, c.a * clear), 1);
                return half4(c.rgb * c.a * clear, 1);
            }
            ENDHLSL
        }
    }
}
