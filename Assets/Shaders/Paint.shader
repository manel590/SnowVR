// Everything made of wood, metal, plastic or cloth. Colour = picture x vertex colour, vertex alpha = how shiny.
// With _SUIT: people in winter clothes. The clothes are drawn per pixel from where that spot is on the standing body, so every seam is sharp.
Shader "SnowVR/Paint"
{
    Properties
    {
        [MainTexture] _BaseMap ("Picture", 2D) = "white" {}
        [Normal] _BumpMap ("Bumps", 2D) = "bump" {}
        _Color ("Colour", Color) = (1,1,1,1)
        _Smooth ("Shiny", Range(0,1)) = 1
        _Glow ("Glow", Color) = (0,0,0,0)
        _Bump ("Bump strength", Float) = 1
        [Toggle(_BUMPS)] _Bumps ("Use bumps", Float) = 0
        [Toggle(_DECO)] _Deco ("Shop design", Float) = 0
        _Kind ("0 deck, 1 helmet, 2 lens, 3 sleeve, 4 legs, 5 plain", Float) = 0
        _Size ("Deck: wide, long, is a board", Vector) = (0.3,1.5,1,0)
        _Logo ("Logo", 2D) = "black" {}
        _Jacket2 ("Jacket 2", Color) = (0.1,0.3,0.7,1)
        _Pants2 ("Pants 2", Color) = (0.1,0.3,0.7,1)
        _PantsA ("Pants bright", Color) = (0.1,0.3,0.7,1)
        _Glove ("Gloves", Color) = (0.03,0.03,0.034,1)
        _GloveA ("Gloves bright", Color) = (0.03,0.03,0.034,1)
        _Design ("Design: jacket, pants, gloves", Vector) = (0,0,0,0)
        [Toggle(_SUIT)] _Suit ("Winter clothes", Float) = 0
        _Cloth ("Cloth", 2D) = "grey" {}
        _Jacket ("Jacket", Color) = (0.1,0.3,0.7,1)
        _Pants ("Pants", Color) = (0.05,0.05,0.06,1)
        _Accent ("Accent", Color) = (0.9,0.5,0.1,1)
        _Fit ("Hem, yoke, neck, scarf height", Vector) = (0.8,1.3,1.5,1.6)
        _Quilt ("Puffer jacket", Range(0,1)) = 1
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 2
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Cull [_Cull]
        HLSLINCLUDE
        #include "Mountain.hlsl"
        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap); TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap); TEXTURE2D(_Cloth); SAMPLER(sampler_Cloth); TEXTURE2D(_Logo); SAMPLER(sampler_Logo);
        CBUFFER_START(UnityPerMaterial)
        float4 _BaseMap_ST, _Fit, _Size, _Design; half4 _Jacket2, _Pants2, _PantsA, _Glove, _GloveA; half _Deco, _Kind; half4 _Color, _Glow, _Jacket, _Pants, _Accent; half _Smooth, _Suit, _Cull, _Bump, _Bumps, _Quilt;
        CBUFFER_END
        ENDHLSL
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            #pragma shader_feature_local _ _SUIT _BUMPS _DECO
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHTS
            struct A { float4 pos : POSITION; float3 n : NORMAL; float4 t : TANGENT; half4 c : COLOR; float2 uv : TEXCOORD0; float4 rest : TEXCOORD1; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; half3 n : TEXCOORD1; half4 c : COLOR; float3 uvf : TEXCOORD2;
                #if defined(_SUIT)
                half4 t : TEXCOORD3; float4 rest : TEXCOORD4;
                #endif
                #if defined(_DECO)
                float3 os : TEXCOORD5;
                #endif
                UNITY_VERTEX_INPUT_INSTANCE_ID UNITY_VERTEX_OUTPUT_STEREO };
            V vert(A i)
            {
                V o; UNITY_SETUP_INSTANCE_ID(i); UNITY_TRANSFER_INSTANCE_ID(i, o); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.ws = TransformObjectToWorld(i.pos.xyz); o.cs = TransformWorldToHClip(o.ws); o.n = TransformObjectToWorldNormal(i.n); o.c = i.c;
                #if defined(_SUIT)
                o.t = half4(TransformObjectToWorldDir(i.t.xyz), i.t.w * GetOddNegativeScale()); o.rest = i.rest;
                #endif
                #if defined(_DECO)
                o.os = i.pos.xyz;
                #endif
                o.uvf = float3(TRANSFORM_TEX(i.uv, _BaseMap), ComputeFogFactor(o.cs.z)); return o;
            }
            #if defined(_SUIT) || defined(_DECO)
            float Tri(float x) { return abs(frac(x) * 2 - 1); }
            float Ridge(float x, float s) { return 0.55 * Tri(x + s) + 0.30 * Tri(x * 2.3 + s * 3.1) + 0.15 * Tri(x * 5.1 + s * 7.7); }
            #define CUT(d) saturate((d) / e + 0.5)
            // The designs of the shop, drawn with maths so they stay sharp close up. q = place in the pattern. Gives: second colour, bright colour, light.
            half3 Pattern(float design, float2 q, bool deck)
            {
                float e = max(fwidth(q.x) + fwidth(q.y), 0.0008); half3 o = 0;
                if (design < 0.5) { if (deck) o.y = CUT(0.02 - abs(q.y - 0.12)); }
                else if (design < 1.5)
                {
                    if (deck) { float a = q.y - 1.0 - 0.9 * Ridge(q.x * 0.55, 0.3), b = q.y + 0.75 - 0.8 * Ridge(q.x * 0.6, 0.71); o.x = 0.55 * CUT(-a) * (1 - CUT(0.25 + a * 1.2 + 0.3 * Ridge(q.x * 3, q.y))); o.y = CUT(-a) * CUT(a + 0.34 * Ridge(q.x * 2.1, 0.13) + 0.1); o.x = max(o.x, 0.7 * CUT(-b)); o.y *= 0.9; }
                    else o.x = CUT(q.x * 0.95 - q.y + 0.75);
                }
                else if (design < 2.5) { float s = frac((q.y + q.x * 0.85) * 0.42 + 0.1); o.x = CUT((s - 0.30) * 2.3) * CUT((0.62 - s) * 2.3); o.y = CUT((s - 0.68) * 2.3) * CUT((0.74 - s) * 2.3); }
                else if (design < 3.5) { float2 c = float2(q.x * 0.9 + q.y * 0.35, q.y * 0.55 - q.x * 0.5), f = frac(c); half h = Hash1(floor(c) + 3.7), up = CUT(f.x - f.y); o.x = up * step(0.38, h); o.y = (1 - up) * step(0.70, h); o.x = max(o.x, (1 - up) * step(h, 0.22) * 0.5); }
                else if (design < 4.5) { float w = 0.30 * Ridge(q.x * 1.1 + q.y * 0.6, 0.2), s = frac((q.y - q.x * 0.9 + w) * 0.36) - 0.5, d = abs(s) * 2.7; o.x = exp(-d * 5); o.y = exp(-d * 34); o.z = 0.8 * exp(-d * 9) * (0.8 + 0.2 * sin(_Time.y * 2 + q.y * 3)); }
                else if (design > 5.5 && design < 6.5) { float side = abs(q.x) - 0.60 - 0.24 * sin(q.y * 1.5 + 0.5); o.x = CUT(side); o.y = CUT(0.045 - abs(side + 0.11)); }
                else if (design > 6.5 && design < 7.5) { float w = Ridge(q.y * 0.45, 0.4), n = Ridge(q.x * 0.55 + w * 0.8, 0.15) + Ridge(q.y * 0.5 + 0.7 * Ridge(q.x * 0.4, 0.6), 0.55); o.x = 0.45 * CUT((n - 0.95) * 1.5) + 0.35 * CUT((n - 1.25) * 1.5); o.y = CUT(0.04 - abs(q.x + q.y * 0.6 - 1.75)) + 0.35 * CUT((0.62 - n) * 1.5); }
                else if (design > 7.5 && design < 8.5)
                {
                    // two rows of mountains with snow on top and mist between them
                    float a = q.y - 1.15 - 1.05 * Ridge(q.x * 0.50, 0.31), b = q.y - 0.45 - 0.95 * Ridge(q.x * 0.62, 0.77), rough = Ridge(q.x * 2.6 + q.y * 0.8, 0.2);
                    float far = CUT(-a), near = CUT(-b); o.x = far * (0.45 + 0.35 * rough) * saturate(1.1 + a * 0.35); o.y = far * CUT(a + 0.42 * rough) * 0.85; o.x = lerp(o.x, 0.95 - 0.45 * rough, near); o.y = lerp(o.y, CUT(b + 0.34 * Ridge(q.x * 3.1 - q.y, 0.6)) * 0.95, near);
                }
                else if (design > 8.5) { float d = abs(abs(q.x) - 0.36 - 0.42 * Tri(q.y * 0.36 + 0.1)); o.y = CUT(0.042 - d); o.z = 1.1 * exp(-d * 11) * (0.85 + 0.15 * sin(_Time.y * 1.6)); }
                else { float t = _Time.y, v = sin(q.x * 2.1 + q.y * 1.3 + t * 0.55) + sin(q.y * 2.6 - t * 0.35 + q.x * 1.2); o.x = 0.5 + 0.25 * v; o.y = pow(saturate(1 - abs(v - 0.5) * 1.5), 3); o.z = o.y * 0.9 + 0.12 * o.x; }
                return saturate(o);
            }
            half Logo(float2 at, float2 middle, float wide) { float2 u = (at - middle) / float2(wide, wide * 0.5) + 0.5; return any(u < 0) || any(u > 1) ? 0 : SAMPLE_TEXTURE2D_LOD(_Logo, sampler_Logo, u, clamp(log2(max(fwidth(at.x), fwidth(at.y)) / wide * 1024), 0, 8)).r; }
            half3 Mark(half3 under) { return dot(under, half3(0.3, 0.6, 0.1)) > 0.35 ? half3(0.02, 0.02, 0.024) : half3(0.82, 0.84, 0.88); }
            #endif
            #if defined(_DECO)
            half3 Decorate(V i, inout half3 n, inout half shiny, inout half spec, inout half3 light)
            {
                half3 a = _Jacket.rgb, b = _Jacket2.rgb, c = _Accent.rgb; float d = _Design.x;
                if (_Kind > 1.5 && _Kind < 2.5)
                {
                    // mirror lens: the colour runs over the glass with the world behind you
                    half3 r = reflect(-normalize(GetWorldSpaceViewDir(i.ws)), n); half g = saturate(r.y * 0.9 + 0.35 + 0.18 * sin(r.x * 7 + d)), band = smoothstep(0.55, 0.9, sin(r.x * 5 + r.z * 3) * 0.5 + 0.5); half3 day = Ambient(half3(0, 1, 0)) + 0.35 * _MainLightColor.rgb;
                    half rich = 0.35 + 0.13 * min(d, 5); shiny = 1; spec = 0.6; light = lerp(b, c, g) * (rich + 0.6 * band) * dot(day, half3(0.5, 0.6, 0.3)); if (d > 4.5) light *= 1 + 0.5 * sin(_Time.y + r.xyx * 5 + half3(0, 2, 4)); return b * 0.25;
                }
                float2 p; float big = 0.16; bool deck = _Kind < 0.5; half mark = 0;
                if (deck)
                {
                    if (i.uvf.y < 0.028) return i.c.rgb; p = float2((i.uvf.x - 0.5) * _Size.x, ((i.uvf.y - 0.03) / 0.97 - 0.5) * _Size.y); big = _Size.z > 0.5 ? 0.20 : 0.13; shiny = 0.86; spec = 0.09;
                    mark = _Size.z > 0.5 ? Logo(p, float2(0, 0.02), 0.19) : Logo(float2(p.y, -p.x), float2(0.44, 0), 0.115);
                }
                else if (_Kind < 1.5) { p = float2(i.os.z, i.os.y); big = 0.085; shiny = d < 0.5 ? 0.35 : 0.72; spec = 0.05; mark = i.os.x > 0 ? Logo(float2(-i.os.z, i.os.y), float2(0.01, 0.045), 0.10) : Logo(p, float2(-0.01, 0.045), 0.10); }
                else if (_Kind < 3.5) { p = float2(i.os.x + i.os.y, i.os.z); big = 0.12; }
                else if (_Kind < 4.5) { p = float2(i.uvf.x * 0.16, -i.uvf.y * 0.11); big = 0.15; }
                else { half w0 = SAMPLE_TEXTURE2D(_Cloth, sampler_Cloth, i.os.xy * 9).r; return a * (0.75 + 0.5 * w0); }
                half3 k = Pattern(d, p / big, deck); half3 col = lerp(a, b, k.x); col = lerp(col, c, k.y); light = c * k.z * (deck ? 0.30 : 0.16); col = lerp(col, Mark(col), mark); light *= 1 - mark;
                if (_Kind > 2.5)
                {
                    col *= 0.62 + 0.75 * SAMPLE_TEXTURE2D(_Cloth, sampler_Cloth, p * 9).r; shiny = 0.38; spec = 0.10; float h = 0.0030 * sin(p.y * 34 + 7 * sin(p.x * 19)) * sin(p.x * 27 + p.y * 9) + 0.0012 * sin(p.y * 90 + 6 * sin(p.x * 40));
                    float3 px = ddx(i.ws), py = ddy(i.ws), r1 = cross(py, n), r2 = cross(n, px); float det = dot(px, r1); n = normalize(abs(det) * n - clamp(sign(det) * (ddx(h) * r1 + ddy(h) * r2), -abs(det), abs(det)));
                    if (_Kind > 3.5) { half knee = saturate((0.09 - abs(i.uvf.y - 3.6) * 0.11) / 0.01); col *= 1 - 0.3 * knee; half side = saturate((0.012 - abs(abs(frac(i.uvf.x / 3) - 0.5) - 0.25) * 0.5) / 0.003); col = lerp(col, c, side * (d < 0.5 ? 0.9 : 0)); }
                }
                return col;
            }
            #endif
            // Turns the normal by a height that is only known per pixel (metres).
            half3 Dent(half3 n, float3 ws, float h)
            {
                float3 px = ddx(ws), py = ddy(ws); float hx = ddx(h), hy = ddy(h); float3 r1 = cross(py, n), r2 = cross(n, px); float det = dot(px, r1);
                float3 g = sign(det) * (hx * r1 + hy * r2); return normalize(abs(det) * n - clamp(g, -abs(det) * 1.4, abs(det) * 1.4));
            }
            #if defined(_SUIT)
            // r: x, y, z on the standing body in metres; w = metres along the arm (below 0 = not an arm)
            half3 Clothes(V i, inout half3 n, inout half shiny, half3 skin, half head, inout half3 light)
            {
                float4 r = i.rest; float ax = abs(r.x), px = max(fwidth(r.y), 0.0004) ; half arm = step(0.03, r.w), front = step(0, r.z); float along = arm > 0.5 ? r.w : r.y;
                #define EDGE(e, v) saturate((v - (e)) / px + 0.5)
                half2 weave = SAMPLE_TEXTURE2D(_Cloth, sampler_Cloth, float2(r.x + r.z, along) * 9).rg; float dist = distance(i.ws, _WorldSpaceCameraPos); half close = saturate(1.6 - dist / 6);
                half3 col; float h = 0; shiny = 0.30;
                if (head > 0.5) // a warm tube scarf up to the goggles
                {
                    half scarf = 1 - EDGE(_Fit.w - 0.012 * saturate(1 - ax * 14), r.y); float rib = r.y * 260 + 3 * sin(r.x * 40);
                    h = scarf * (0.0010 * sin(rib) + 0.003 * sin(r.y * 70 + 8 * r.x)); col = lerp(skin, _Pants.rgb * 0.8 + _Accent.rgb * 0.16 * step(0.5, frac(r.y * 14)), scarf); shiny = lerp(0.35, 0.05, scarf);
                    n = Dent(n, i.ws, h * saturate(1.5 - dist / 8)); return col * lerp(1, 0.75 + 0.5 * weave.r, scarf * close);
                }
                half torso = max(arm, EDGE(_Fit.x, r.y)), glove = i.c.b > 0.5 ? 1 : 0; glove = max(glove, arm * EDGE(_Fit.z - 0.045, r.w)); half boots = i.c.g > 0.5 ? 1 : 0;
                // jacket
                half yoke = (1 - arm) * EDGE(_Fit.y, r.y) + arm * (1 - EDGE(0.135, r.w)); half3 jacket = _Jacket.rgb, pants = _Pants.rgb;
                if (_Design.x < 0.5) jacket = lerp(jacket, _Jacket2.rgb, yoke);
                if (torso > 0.01) { half3 k = Pattern(_Design.x, (arm > 0.5 ? float2(r.z, 0.45 - r.w) : float2(r.x, r.y - _Fit.x)) / 0.19, false); jacket = lerp(lerp(jacket, _Jacket2.rgb, k.x), _Accent.rgb, k.y); light = _Accent.rgb * k.z * 0.22 * torso; }
                else { half3 k = Pattern(_Design.y, float2(ax * 1.6 + r.z, r.y) / 0.21, false); pants = lerp(lerp(pants, _Pants2.rgb, k.x), _PantsA.rgb, k.y); light = _PantsA.rgb * k.z * 0.22; }
                half mark = arm > 0.5 || r.z < 0 ? 0 : Logo(float2(-r.x, r.y), float2(0.088, _Fit.y - 0.085), 0.115); jacket = lerp(jacket, Mark(jacket), mark); light *= 1 - mark;
                float q = along / 0.062, tube = abs(sin(q * 3.14159)); h += torso * _Quilt * 0.011 * sqrt(tube + 0.02); jacket *= lerp(1, 0.62 + 0.38 * saturate(tube * 4), _Quilt * torso);
                h += torso * 0.0035 * _Quilt * sin(q * 9 + 40 * (r.x + r.z)) * (1 - tube); // little gathers at every seam
                float crease = sin(along * 38 + 9 * sin(r.x * 17 + r.z * 23)) * sin(r.x * 29 + r.z * 31 + along * 11); h += 0.0028 * crease * (1 - 0.6 * _Quilt * torso);
                half zip = front * (1 - arm) * torso * (1 - EDGE(0.010, ax)), teeth = step(0.5, frac(r.y * 210)); jacket = lerp(jacket, lerp(half3(0.02,0.02,0.02), half3(0.35,0.35,0.36), teeth * step(ax, 0.004)), zip); h += zip * 0.002;
                float pk = max(abs(ax - 0.105) - 0.052, abs(r.y - (_Fit.x + 0.17)) - 0.006); half pocket = front * (1 - arm) * (1 - EDGE(0, pk)); jacket = lerp(jacket, half3(0.02,0.02,0.022), pocket);
                float cuff = _Fit.z - 0.085; half band = arm * EDGE(cuff, r.w); jacket = lerp(jacket, _Pants.rgb * 0.7, band); h += band * 0.0016 * sin(r.w * 700);
                half hem = (1 - arm) * (1 - EDGE(_Fit.x + 0.022, r.y)); jacket = lerp(jacket, _Accent.rgb * 0.5, hem * torso);
                // ski pants: knees sewn double, a stripe on the side, wide at the boots
                half knee = front * EDGE(0.43, r.y) * (1 - EDGE(0.60, r.y)); pants *= 1 - 0.25 * knee; h += knee * 0.0012;
                h += (1 - torso) * 0.004 * sin(r.y * 55 + 4 * sin(r.x * 30)) * saturate(1 - abs(r.y - 0.30) * 5); pants = lerp(pants, _PantsA.rgb * 0.8, (_Design.y < 0.5 ? 1 : 0) * (1 - EDGE(0.008, abs(r.z + 0.005))) * step(0.11, ax) * (1 - torso));
                col = lerp(pants, jacket, torso); shiny = lerp(0.22, 0.36, torso);
                half3 leather = half3(0.030, 0.030, 0.034); leather = lerp(leather, lerp(_Glove.rgb, _GloveA.rgb, _Design.z < 0.5 ? 0 : step(0.62, frac(r.w * 13))), glove); light *= 1 - max(glove, boots); col = lerp(col, leather, max(glove, boots)); h += glove * 0.0018 * sin(r.w * 160 + r.z * 90); shiny = lerp(shiny, 0.30, glove);
                n = Dent(n, i.ws, h * saturate(1.7 - dist / 12)); return col * lerp(1, 0.72 + 0.55 * weave.r, close);
            }
            #endif
            half4 frag(V i, half face : VFACE) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i); UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                half4 tex = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uvf.xy);
                half3 n = normalize(i.n) * (face > 0 ? 1 : -1), col = tex.rgb * _Color.rgb; half shiny = i.c.a * _Smooth, spec = 0.04 + 0.45 * shiny * shiny, wrap = 0.05; half3 light = _Glow.rgb;
                #if defined(_SUIT)
                half3 b = UnpackNormal(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, i.uvf.xy)); half3 t = normalize(i.t.xyz); half3 bt = cross(n, t) * i.t.w; half head = i.c.r; half k = lerp(0.55, 1.0, head);
                n = normalize(t * b.x * k + bt * b.y * k + n * b.z); col = Clothes(i, n, shiny, col, head, light); spec = 0.05; wrap = 0.18;
                #else
                #if defined(_DECO)
                if (i.c.r > 0.9) { col = Decorate(i, n, shiny, spec, light); if (_Kind > 2.5) wrap = 0.18; } else
                #endif
                col *= i.c.rgb;
                #if defined(_BUMPS)
                {
                    half3 b = UnpackNormal(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, i.uvf.xy)); float3 px = ddx(i.ws), py = ddy(i.ws); float2 ux = ddx(i.uvf.xy), uy = ddy(i.uvf.xy); float3 p2 = cross(py, n), p1 = cross(n, px), t = p2 * ux.x + p1 * uy.x, bt = p2 * ux.y + p1 * uy.y; float m = max(dot(t, t), dot(bt, bt));
                    if (m > 1e-14) { m = rsqrt(m); n = normalize(t * m * b.x * _Bump + bt * m * b.y * _Bump + n * b.z); }
                }
                #endif
                #endif
                half3 c = Film(Shine(col, n, i.ws, shiny, wrap, spec) + light);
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
            struct A { float4 pos : POSITION; float3 n : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            float4 vert(A i) : SV_POSITION
            {
                UNITY_SETUP_INSTANCE_ID(i); float4 p = TransformWorldToHClip(ApplyShadowBias(TransformObjectToWorld(i.pos.xyz), TransformObjectToWorldNormal(i.n), _LightDirection));
                #if UNITY_REVERSED_Z
                p.z = min(p.z, UNITY_NEAR_CLIP_VALUE);
                #else
                p.z = max(p.z, UNITY_NEAR_CLIP_VALUE);
                #endif
                return p;
            }
            half4 frag() : SV_Target { return 0; }
            ENDHLSL
        }
    }
}
