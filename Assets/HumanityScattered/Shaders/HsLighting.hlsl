#ifndef HS_LIGHTING_INCLUDED
#define HS_LIGHTING_INCLUDED
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

// Set once per frame by SpaceLighting.cs
float4 _HsAmbient;      // rgb: starlight ambient
float4 _HsFillDir;      // xyz: direction towards the brightest nearby planet
float4 _HsFillColor;    // rgb
float4 _HsPalA[64];     // linear rgb, smoothness
float4 _HsPalB[64];     // metallic, pattern, wear, emission
TEXTURE2D(_HsDetail);   SAMPLER(sampler_HsDetail);   // r fine, g scratches, b grunge, a mid
TEXTURE2D(_HsDetailN);  SAMPLER(sampler_HsDetailN);

struct HsSurface { float3 albedo; float metallic; float smoothness; float3 emission; float ao; float sky; float3 baked; };

float HsHash31(float3 p) { p = frac(p * float3(0.1031, 0.1030, 0.0973)); p += dot(p, p.yxz + 33.33); return frac((p.x + p.y) * p.z); }
float HsHash21(float2 p) { float3 q = frac(p.xyx * 0.1031); q += dot(q, q.yzx + 33.33); return frac((q.x + q.y) * q.z); }

half3 HsShade(HsSurface s, float3 posWS, float3 N, float3 V)
{
    BRDFData brdf;
    half alpha = 1;
    InitializeBRDFData(s.albedo, s.metallic, half3(0, 0, 0), s.smoothness, alpha, brdf);

#if defined(_MAIN_LIGHT_SHADOWS) || defined(_MAIN_LIGHT_SHADOWS_CASCADE)
    float4 sc = TransformWorldToShadowCoord(posWS);
#else
    float4 sc = 0;
#endif
    Light L = GetMainLight(sc, posWS, half4(1, 1, 1, 1));
    float ndl = saturate(dot(N, L.direction));
    half3 rad = L.color * (ndl * L.shadowAttenuation);
    half3 col = rad * (brdf.diffuse + brdf.specular * DirectBRDFSpecular(brdf, N, L.direction, V));

#if defined(_ADDITIONAL_LIGHTS)
    uint n = GetAdditionalLightsCount();
    for (uint i = 0; i < n; i++)
    {
        Light a = GetAdditionalLight(i, posWS, half4(1, 1, 1, 1));
        half3 r = a.color * (saturate(dot(N, a.direction)) * a.distanceAttenuation * a.shadowAttenuation);
        col += r * (brdf.diffuse + brdf.specular * DirectBRDFSpecular(brdf, N, a.direction, V));
    }
#endif
    // Space has almost no ambient light: starlight, planetshine and a faint reflection of the star itself.
    float occ = s.ao * s.sky;
    half3 amb = _HsAmbient.rgb * (0.75 + 0.25 * N.y) + _HsFillColor.rgb * saturate(dot(N, _HsFillDir.xyz) * 0.6 + 0.4);
    float3 R = reflect(-V, N);
    float lobe = pow(saturate(dot(R, L.direction) * 0.5 + 0.5), lerp(2.0, 14.0, s.smoothness));
    half3 env = _HsAmbient.rgb * 1.6 + _HsFillColor.rgb * saturate(dot(R, _HsFillDir.xyz)) * 1.6 + L.color * lobe * 0.10;
    half fres = pow(1 - saturate(dot(N, V)), 4) * s.smoothness * s.smoothness;
    half3 F = brdf.specular + (max(s.smoothness.xxx, brdf.specular) - brdf.specular) * fres;
    col += amb * brdf.diffuse * occ + env * F * occ;
    // Baked lamps: diffuse plus a broad specular stand-in so metals inside the ship are not black.
    col += s.baked * (brdf.diffuse + F * (0.55 + 0.45 * saturate(R.y * 0.5 + 0.5)) * lerp(0.8, 0.45, s.ao));
    return col + s.emission;
}
#endif
