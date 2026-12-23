#ifndef HS_FAR_INCLUDED
#define HS_FAR_INCLUDED
// Must match FarScale in WorldSpace.cs. Input in kilometres relative to the camera, output in Unity metres.
float3 HsCompressKm(float3 km) { float d = max(length(km), 1e-3); return km / d * (40000 + 45000 * d / (d + 2000)); }

float hash13(float3 p) { p = frac(p * 0.1031); p += dot(p, p.zyx + 31.32); return frac((p.x + p.y) * p.z); }
float3 hash33(float3 p) { p = frac(p * float3(0.1031, 0.1030, 0.0973)); p += dot(p, p.yxz + 33.33); return frac((p.xxy + p.yxx) * p.zyx) * 2 - 1; }
float gnoise(float3 x)
{
    float3 i = floor(x), f = frac(x); float3 u = f * f * f * (f * (f * 6 - 15) + 10);
    #define G(o) dot(hash33(i + o), f - o)
    return lerp(lerp(lerp(G(float3(0,0,0)), G(float3(1,0,0)), u.x), lerp(G(float3(0,1,0)), G(float3(1,1,0)), u.x), u.y),
                lerp(lerp(G(float3(0,0,1)), G(float3(1,0,1)), u.x), lerp(G(float3(0,1,1)), G(float3(1,1,1)), u.x), u.y), u.z);
}
float fbm(float3 p, int oct) { float s = 0, a = 0.5; for (int i = 0; i < oct; i++) { s += a * gnoise(p); p = p * 2.03 + 11.3; a *= 0.5; } return s; }
float ridged(float3 p, int oct) { float s = 0, a = 0.5, w = 1; for (int i = 0; i < oct; i++) { float n = 1 - abs(gnoise(p) * 1.6); n *= n; s += a * n * w; w = saturate(n); p = p * 2.07 + 5.7; a *= 0.5; } return s; }

float3 CubeDir(int face, float2 uv)
{
    float u = uv.x, v = uv.y;
    float3 d = face == 0 ? float3(1, -v, -u) : face == 1 ? float3(-1, -v, u) : face == 2 ? float3(u, 1, v) : face == 3 ? float3(u, -1, -v) : face == 4 ? float3(u, -v, 1) : float3(-u, -v, -1);
    return normalize(d);
}
#endif
