// Light for everything in SnowVR: one sun (or moon) with shadows, light from the sky and from the bright snow, and lamps at night.
#ifndef SNOWVR_LIGHT
#define SNOWVR_LIGHT
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

half4 _AmbSky, _AmbSide, _AmbGround;

half3 Ambient(half3 n) { return n.y > 0 ? lerp(_AmbSide.rgb, _AmbSky.rgb, n.y) : lerp(_AmbSide.rgb, _AmbGround.rgb, -n.y); }

half Hash1(float2 p) { p = frac(p * float2(123.34, 456.21)); p += dot(p, p + 45.32); return frac(p.x * p.y); }

// Like photo film: deep shade, soft bright light, never a hard white.
half3 Film(half3 x) { x *= 0.92; return saturate((x * (2.51 * x + 0.03)) / (x * (2.43 * x + 0.59) + 0.14)); }

// wrap: 0 = hard surfaces, 0.5 = light goes a bit through it (snow, needles)
half3 Shine(half3 albedo, half3 n, float3 ws, half smooth, half wrap, half spec)
{
    #if defined(MAIN_LIGHT_CALCULATE_SHADOWS)
    Light sun = GetMainLight(TransformWorldToShadowCoord(ws));
    #else
    Light sun = GetMainLight();
    #endif
    half3 v = normalize(GetWorldSpaceViewDir(ws));
    half shade = lerp(sun.shadowAttenuation, 1, GetMainLightShadowFade(ws));
    half d = saturate((dot(n, sun.direction) + wrap) / ((1 + wrap) * (1 + wrap)));
    half3 c = albedo * (Ambient(n) + sun.color * (d * shade));
    half p = exp2(1 + 9 * smooth);
    half3 h = normalize(sun.direction + v);
    c += sun.color * (spec * shade * pow(saturate(dot(n, h)), p) * (p + 8) * 0.03);
    // mirror of the sky, stronger when you look along the surface
    half f = spec * (0.25 + 0.75 * pow(1 - saturate(dot(n, v)), 4)) * smooth;
    c += Ambient(reflect(-v, n)) * f;
    #if defined(_ADDITIONAL_LIGHTS)
    uint count = GetAdditionalLightsCount();
    for (uint i = 0u; i < count; i++)
    {
        Light l = GetAdditionalLight(i, ws);
        half k = saturate((dot(n, l.direction) + wrap) / ((1 + wrap) * (1 + wrap)));
        c += albedo * l.color * (l.distanceAttenuation * k);
    }
    #endif
    return c;
}
#endif
