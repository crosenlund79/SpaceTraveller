#ifndef HS_SKY_INCLUDED
#define HS_SKY_INCLUDED
// Air of the planet the camera is on. Set once per frame by SurfaceView.cs. The dome and the ground haze share this
// function, so the horizon has one colour.
float4 _HsStarDir;      // xyz: towards the star
float4 _HsSkyUp;        // xyz: up at the settlement, w: density after altitude, 0 = space
float4 _HsSkyHorizon, _HsSkyZenith, _HsSkySunset; // linear rgb; horizon.w: daylight 0..1, zenith.w: haze per metre

float3 HsSkyColor(float3 dir)
{
    float up = dot(dir, _HsSkyUp.xyz), sunUp = dot(_HsStarDir.xyz, _HsSkyUp.xyz), toStar = saturate(dot(dir, _HsStarDir.xyz) * 0.5 + 0.5);
    float3 c = lerp(_HsSkyHorizon.rgb, _HsSkyZenith.rgb, pow(saturate(up), 0.45));
    // Low star: warm light along the horizon on its side, and a wide glow around the disc.
    float low = saturate(1 - abs(sunUp) * 1.9) * step(-0.45, sunUp);
    c = lerp(c, _HsSkySunset.rgb, low * pow(toStar, 3) * exp(-max(up, 0) * 3.2) * 0.9);
    c += _HsSkySunset.rgb * (pow(toStar, 24) * 0.55 + pow(toStar, 180) * 0.8) * saturate(sunUp * 4 + 0.5);
    return c * _HsSkyHorizon.w;
}
// How opaque the air is in a direction: thick along the ground, thin overhead.
float HsSkyAlpha(float3 dir) { float up = dot(dir, _HsSkyUp.xyz); return saturate(_HsSkyUp.w * lerp(0.62, 1.45, exp(-max(up, 0) * 4.5))); }
float3 HsHaze(float3 c, float3 ws) { float3 v = ws - _WorldSpaceCameraPos; float d = length(v); float3 dir = v / max(d, 1e-3); dir = normalize(dir - _HsSkyUp.xyz * min(0, dot(dir, _HsSkyUp.xyz))); return lerp(c, HsSkyColor(dir), 1 - exp(-d * _HsSkyZenith.w)); }
#endif
