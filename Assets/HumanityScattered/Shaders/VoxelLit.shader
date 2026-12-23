Shader "HS/VoxelLit"
{
    Properties
    {
        _VoxelSize ("Voxel size", Float) = 0.05
        _VoxelLook ("Voxel visibility", Range(0,1)) = 0.5
        _PatternScale ("Pattern scale", Float) = 1
        _WearAmount ("Wear", Range(0,2)) = 1
        _Tint ("Hull tint", Color) = (1,1,1,1)
        _LampScale ("Baked lamp scale", Float) = 1
        _EmissiveScale ("Emissive scale", Float) = 1
        _Highlight ("Inspection highlight", Color) = (0,0,0,0)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        HLSLINCLUDE
        #include "HsLighting.hlsl"
        CBUFFER_START(UnityPerMaterial)
        float _VoxelSize, _VoxelLook, _PatternScale, _WearAmount, _LampScale, _EmissiveScale;
        float4 _Tint, _Highlight;
        CBUFFER_END
        ENDHLSL

        Pass
        {
            Name "Forward" Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT

            struct A { float3 pos : POSITION; float4 n : NORMAL; float4 surf : COLOR; float4 light : TEXCOORD0; };
            struct V
            {
                float4 cs : SV_POSITION;
                float3 ws : TEXCOORD0; float3 os : TEXCOORD1; float3 nos : TEXCOORD2; float3 nws : TEXCOORD3;
                float3 surf : TEXCOORD4;              // ao, edge, sky
                float3 lamp : TEXCOORD5;
                nointerpolation float4 pa : TEXCOORD6; nointerpolation float4 pb : TEXCOORD7;
            };

            V vert(A v)
            {
                V o;
                o.ws = TransformObjectToWorld(v.pos);
                o.cs = TransformWorldToHClip(o.ws);
                o.os = v.pos; o.nos = v.n.xyz; o.nws = TransformObjectToWorldNormal(v.n.xyz);
                int m = (int)(v.surf.g * 255 + 0.5);
                o.pa = _HsPalA[m]; o.pb = _HsPalB[m];
                o.surf = v.surf.rba;
                o.lamp = v.light.rgb * v.light.rgb * 4 * _LampScale;
                return o;
            }

            float Line(float d, float w, float aa) { return 1 - smoothstep(w, w + aa, d); }

            half4 frag(V i) : SV_Target
            {
                float3 N0 = normalize(i.nos), an = abs(N0);
                float3 p = i.os;
                // Dominant-axis projection: one sample per map, which voxel faces make nearly seamless.
                float2 uv; float3 T, B;
                if (an.y > an.x && an.y > an.z) { uv = p.xz; T = float3(1,0,0); B = float3(0,0,1); }
                else if (an.x > an.z) { uv = p.zy; T = float3(0,0,1); B = float3(0,1,0); }
                else { uv = p.xy; T = float3(1,0,0); B = float3(0,1,0); }
                float2 suv = uv / _PatternScale;
                float2 fw = fwidth(suv) + 1e-5; float aa = max(fw.x, fw.y);

                half4 d1 = SAMPLE_TEXTURE2D(_HsDetail, sampler_HsDetail, suv * 0.85);
                // Large-scale wear is looked up per voxel, so paint flakes off voxel by voxel up close.
                float2 quv = (floor(uv / _VoxelSize) + 0.5) * _VoxelSize / _PatternScale;
                float2 wuv = lerp(suv, quv, saturate(1.5 - max(fwidth(uv.x), fwidth(uv.y)) / _VoxelSize * 1.5));
                half4 d2 = SAMPLE_TEXTURE2D_GRAD(_HsDetail, sampler_HsDetail, wuv * 0.17 + 0.37, ddx(suv) * 0.17, ddy(suv) * 0.17);
                half4 d3 = SAMPLE_TEXTURE2D_GRAD(_HsDetail, sampler_HsDetail, wuv * 0.85, ddx(suv) * 0.85, ddy(suv) * 0.85);
                half2 dn = SAMPLE_TEXTURE2D(_HsDetailN, sampler_HsDetailN, suv * 1.3).rg * 2 - 1;

                float3 albedo = i.pa.rgb * _Tint.rgb; float smooth = i.pa.w, metal = i.pb.x, wear = i.pb.z * _WearAmount;
                int pat = (int)(i.pb.y + 0.5);
                float bump = 0.05, lines = 0;

                if (pat == 1) // hull panels: staggered plates with individual tone
                {
                    float2 cell = float2(1.15, 0.6);
                    float row = floor(suv.y / cell.y);
                    float2 q = float2(suv.x / cell.x + HsHash21(float2(row, 3)) , suv.y / cell.y);
                    float2 id = floor(q); float2 f = abs(frac(q) - 0.5); float2 dist = (0.5 - f) * cell;
                    float h = HsHash21(id + 17);
                    albedo *= 0.88 + 0.22 * h; smooth += (h - 0.5) * 0.12;
                    lines = Line(min(dist.x, dist.y), 0.004, aa) * saturate(0.02 / aa);
                }
                else if (pat == 2) { float2 g = abs(frac(suv / 0.1) - 0.5); float hole = smoothstep(0.22, 0.22 + aa * 10, min(0.5 - g.x, 0.5 - g.y) * 1.0 + 0.0); hole *= saturate(0.03 / aa); albedo *= 1 - 0.85 * hole; smooth *= 1 - 0.6 * hole; metal *= 1 - hole; }
                else if (pat == 3) { float w = sin(suv.x * 420) * sin(suv.y * 420); w *= saturate(0.002 / aa); albedo *= 0.86 + 0.14 * w + d1.a * 0.25; bump = 0.16; }
                else if (pat == 4) { float s = frac((suv.x + suv.y) / 0.24); float b = smoothstep(0.48, 0.48 + aa * 6, abs(s - 0.5) * 2 * 1.0); albedo = lerp(float3(0.018, 0.018, 0.02), albedo, b); }
                else if (pat == 5) { bump = 0.55; }
                else if (pat == 6) { bump = 0.5; albedo *= 0.6 + 0.8 * d2.b; }
                else if (pat == 7) { float r = abs(frac(suv.x / 0.08) - 0.5) * 2; lines = Line(r, 0.25, aa * 20) * 0.55 * saturate(0.02 / aa); }

                // Voxel identity: each cell has its own tone, with a hairline bevel that fades with distance.
                float3 vc = p / _VoxelSize - N0 * 0.5; float3 vid = floor(vc);
                float vfade = saturate(1.2 - aa * _PatternScale / _VoxelSize * 2.2) * _VoxelLook;
                float vh = HsHash31(vid);
                albedo *= 1 + (vh - 0.5) * 0.20 * vfade; smooth += (vh - 0.5) * 0.10 * vfade;
                float2 vuv = frac(uv / _VoxelSize) - 0.5; float2 ve = saturate((abs(vuv) - 0.40) * 10) * sign(vuv);

                // Dirt gathers in corners, paint wears off edges.
                float edge = (i.surf.y - 0.5) * 2;
                float grunge = d2.b * 0.65 + d3.b * 0.35;
                float dirt = saturate((0.95 - i.surf.x) * 1.1 + saturate(-edge) * 0.6 + smoothstep(0.52, 0.85, d2.b) * 0.55) * saturate(wear + 0.15);
                albedo *= lerp(1, float3(0.42, 0.37, 0.32), dirt * 0.75); smooth *= 1 - 0.45 * dirt;
                float chip = smoothstep(0.55, 0.72, saturate(edge) * 1.25 + grunge * 0.55 - 0.18 + d1.r * 0.12);
                chip = max(chip, smoothstep(0.76, 0.80, grunge + d3.a * 0.10) * 0.7);
                chip = saturate(chip * wear) * (metal < 0.6 ? 1 : 0.35);
                albedo = lerp(albedo, float3(0.30, 0.29, 0.28), chip); metal = lerp(metal, 0.85, chip); smooth = lerp(smooth, 0.52, chip);
                float scratch = d1.g * (0.25 + 0.5 * wear);
                smooth = saturate(smooth + (d1.r - 0.5) * 0.14 + scratch * 0.12); albedo *= 0.92 + 0.16 * d1.r;
                albedo *= 1 - 0.65 * lines; smooth *= 1 - 0.5 * lines;

                float3 nos = normalize(N0 + T * (dn.x * bump + ve.x * 0.16 * vfade) + B * (dn.y * bump + ve.y * 0.16 * vfade));
                float3 N = TransformObjectToWorldNormal(nos);
                float3 view = GetWorldSpaceNormalizeViewDir(i.ws);

                HsSurface s;
                s.albedo = albedo; s.metallic = metal; s.smoothness = smooth;
                s.emission = i.pa.rgb * i.pb.w * _EmissiveScale + _Highlight.rgb * (0.25 + 0.75 * pow(1 - saturate(dot(N, view)), 2));
                s.ao = i.surf.x; s.sky = i.surf.z; s.baked = i.lamp;
                return half4(HsShade(s, i.ws, N, view), 1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster" Tags { "LightMode"="ShadowCaster" } ColorMask 0
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection;
            float4 vert(float3 pos : POSITION, float4 n : NORMAL) : SV_POSITION
            {
                float4 cs = TransformWorldToHClip(ApplyShadowBias(TransformObjectToWorld(pos), TransformObjectToWorldNormal(n.xyz), _LightDirection));
            #if UNITY_REVERSED_Z
                cs.z = min(cs.z, UNITY_NEAR_CLIP_VALUE);
            #else
                cs.z = max(cs.z, UNITY_NEAR_CLIP_VALUE);
            #endif
                return cs;
            }
            half4 frag() : SV_Target { return 0; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly" Tags { "LightMode"="DepthOnly" } ColorMask R
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            float4 vert(float3 pos : POSITION) : SV_POSITION { return TransformObjectToHClip(pos); }
            half4 frag() : SV_Target { return 0; }
            ENDHLSL
        }
    }
}
