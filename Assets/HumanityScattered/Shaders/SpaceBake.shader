Shader "Hidden/HS/SpaceBake"
{
    // Pass 0: planet albedo. Pass 1: planet normal + lava. Pass 2: deep-space background. Pass 3: height, cracks and crater
    // rays, which passes 0 and 1 read back, so the expensive terrain function runs once per texel.
    SubShader
    {
        ZTest Always ZWrite Off Cull Off
        HLSLINCLUDE
        #pragma target 4.5
        #pragma vertex vert
        #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"
        #include "HsFar.hlsl"
        TEXTURECUBE(_Height); SAMPLER(sampler_Height);
        float3 Terrain(float3 d) { return SAMPLE_TEXTURECUBE_LOD(_Height, sampler_Height, d, 0).xyz; }
        int _Face; float _Size;
        float4 _Low, _High, _Accent; float4 _P0; // craters, ridges, lava, frost
        float4 _P1; // share under water, white cloud, city lights, 1: it turns, so its cold is at the poles
        float _Seed, _Bands; // bands > 0: a giant, all cloud
        float Water(float h, float3 d) { return _P1.x > 0 ? smoothstep(0.03, -0.03, h - lerp(-0.45, 0.45, _P1.x) - 0.10 * fbm(d * 9 + _Seed, 4)) : 0; }
        float White(float3 d) { float3 q = d * float3(1, 1.7, 1); float3 w = float3(fbm(q * 2.2 + _Seed, 4), fbm(q * 2.2 + 17 + _Seed, 4), fbm(q * 2.2 + 41 + _Seed, 4)); return saturate(smoothstep(0.34 - 0.52 * _P1.y, 0.78 - 0.52 * _P1.y, fbm(q * 3.1 + w * 2.6, 7) + 0.25 * abs(d.y))) * saturate(_P1.y * 2.5); }
        float4 _Rect; // tile in 0..1 of the face: min xy, max zw
        float4 vert(uint id : SV_VertexID) : SV_POSITION
        {
            float2 c = float2(id == 1 || id == 2 || id == 4, id == 2 || id == 4 || id == 5); return float4(lerp(_Rect.xy, _Rect.zw, c) * 2 - 1, 0, 1);
        }

        float Craters(float3 d, out float ray)
        {
            float h = 0; ray = 0; float f = 3.2, a = 1;
            for (int l = 0; l < 5; l++)
            {
                float3 p = d * f + _Seed * (l + 1.7); float3 ip = floor(p);
                for (int i = 0; i < 27; i++)
                {
                    float3 c = ip + float3(i % 3, (i / 3) % 3, i / 9) - 1;
                    float3 r = hash33(c + 3.1); if (hash13(c + 9.7) > 0.45) continue;
                    float3 q = c + 0.5 + r * 0.35; float rad = 0.12 + 0.30 * hash13(c + 5.5) * hash13(c + 1.5);
                    float t = length(p - q) / rad;
                    if (t < 2.6)
                    {
                        float bowl = t < 1 ? (t * t - 1) * 0.8 + 0.12 * exp(-t * t * 30) : 0;
                        float rim = exp(-(t - 1) * (t - 1) * (t < 1 ? 60 : 9)) * 0.38;
                        h += (bowl + rim) * a * rad * 2;
                        if (l < 2 && hash13(c + 2.2) > 0.7) { float3 e = normalize(p - q); ray += saturate(gnoise(e * 7 + c) * 2.2) * saturate(1 - t / 2.6) * smoothstep(0.8, 1.2, t); }
                    }
                }
                f *= 2.1; a *= 0.55;
            }
            return h;
        }

        // Cloud belts along the latitude, sheared and curled where they meet, with a few storms.
        float Clouds(float3 d, out float storm)
        {
            float3 q = float3(d.x, d.y * 3.2, d.z); float w = fbm(q * 2.4 + _Seed, 5), lat = d.y + w * 0.07 * _Bands + 0.022 * fbm(float3(d.x * 7, d.y * 22, d.z * 7) + _Seed, 4);
            float b = sin(lat * 15 + sin(lat * 6.3 + _Seed) * 1.7 + _Seed) * 0.5 + 0.3 * sin(lat * 37 + _Seed * 2);
            float streak = fbm(float3(d.x * 5, lat * 46, d.z * 5) + _Seed, 5); storm = 0;
            for (int i = 0; i < 4; i++) { float a = i * 2.4 + _Seed, la = (i - 1.5) * 0.27 + 0.05; float3 c = normalize(float3(cos(a), la, sin(a))); float3 o = d - c; o.y *= 2.1; storm = max(storm, smoothstep(0.13 - i * 0.018, 0.02, length(o) + 0.02 * w)); }
            return b * _Bands * 0.75 + streak * 0.8 + storm * 0.5;
        }

        float Height(float3 d, out float ray, out float crack)
        {
            if (_Bands > 0) { crack = 0; return Clouds(d, ray); }
            float3 p = d * 1.6 + _Seed;
            float3 warp = float3(fbm(p * 1.3 + 7, 4), fbm(p * 1.3 + 19, 4), fbm(p * 1.3 + 31, 4));
            float base = fbm(p + warp * 0.9, 7) * 1.1;
            float rid = ridged(p * 1.7 + warp * 0.6, 7) - 0.45;
            float cr = Craters(d, ray);
            float c1 = 1 - abs(gnoise(d * 4.5 + warp * 1.6 + _Seed) * 2.6), c2 = 1 - abs(gnoise(d * 11 + warp * 2.4 + _Seed) * 2.6);
            crack = max(pow(saturate(c1), 9), pow(saturate(c2), 10) * 0.7);
            return base + rid * _P0.y * 0.75 + cr * _P0.x * 0.55 - crack * _P0.z * 0.12;
        }
        ENDHLSL
        Pass
        {
            HLSLPROGRAM
            #pragma fragment frag
            float4 frag(float4 pos : SV_POSITION) : SV_Target
            {
                float3 d = CubeDir(_Face, pos.xy / _Size * 2 - 1); float3 t0 = Terrain(d); float h = t0.x, ray = t0.z;
                if (_Bands > 0) { float3 g = lerp(_Low.rgb, _High.rgb, saturate(h * 0.55 + 0.5)); g = lerp(g, _Accent.rgb, saturate(smoothstep(0.35, 1.0, h) * 0.6 + ray * 0.5)); return float4(g * (0.92 + 0.16 * fbm(d * 30, 3)), saturate(h * 0.4 + 0.5)); }
                float t = saturate(h * 1.1 + 0.45 + fbm(d * 14 + _Seed, 4) * 0.35);
                float3 c = lerp(_Low.rgb, _High.rgb, smoothstep(0.2, 0.8, t));
                float acc = smoothstep(0.10, 0.42, fbm(d * 2.2 - _Seed * 2, 6) + 0.12 * fbm(d * 17, 3));
                c = lerp(c, _Accent.rgb, acc * 0.75);
                c *= 0.78 + 0.5 * saturate(fbm(d * 40, 3) + 0.5);
                c = lerp(c, _High.rgb * 1.35, saturate(ray) * _P0.x * 0.55);
                float wet = Water(h, d); c = lerp(c, float3(0.016, 0.042, 0.070) * (0.8 + 0.6 * saturate(fbm(d * 3, 4) + 0.5)), wet);
                float cold = _P1.w > 0.5 ? smoothstep(0.74, 0.90, abs(d.y) + fbm(d * 6, 5) * 0.22) : smoothstep(0.35, -0.35, d.z + fbm(d * 5, 5) * 0.7); // at the poles, or far from the substellar point
                c = lerp(c, float3(0.62, 0.70, 0.76), cold * _P0.w * smoothstep(0.2, 0.7, t + 0.15));
                float hot = smoothstep(0.15, 0.95, d.z + fbm(d * 3, 4) * 0.5) * _P0.z;
                c = lerp(c, c * 0.35, hot * 0.7);
                float white = _P1.y > 0 ? White(d) : 0; c = lerp(c, float3(0.72, 0.73, 0.74), white * 0.92);
                return float4(saturate(c), _P1.x > 0 ? wet * (1 - white) : 0);
            }
            ENDHLSL
        }
        Pass
        {
            HLSLPROGRAM
            #pragma fragment frag
            float4 frag(float4 pos : SV_POSITION) : SV_Target
            {
                float3 d = CubeDir(_Face, pos.xy / _Size * 2 - 1);
                float3 t = normalize(cross(d, abs(d.y) < 0.9 ? float3(0,1,0) : float3(1,0,0))), b = cross(d, t);
                float e = 2.2 / _Size; float3 g = Terrain(d);
                float h0 = g.x, c0 = g.y, h1 = Terrain(normalize(d + t * e)).x, h2 = Terrain(normalize(d + b * e)).x;
                float3 n = normalize(d - (t * (h1 - h0) + b * (h2 - h0)) / e * (_Bands > 0 ? 0.004 : 0.045));
                float hot = smoothstep(0.05, 0.9, d.z + fbm(d * 3, 4) * 0.6);
                float lava = saturate(c0 * hot * 1.6 + smoothstep(0.55, 0.9, hot * (0.5 - h0 * 0.8)) * 0.35) * _P0.z;
                if (_P1.x > 0) n = normalize(lerp(n, d, Water(h0, d)));
                if (_P1.y > 0) n = normalize(lerp(n, d, 0.7 * White(d)));
                if (_P1.z > 0) { float dry = 1 - Water(h0, d), region = smoothstep(0.02, 0.35, fbm(d * 5 + 3, 4)); lava = max(lava, _P1.z * dry * region * (0.35 * saturate(fbm(d * 38, 4) * 2) + pow(saturate(gnoise(d * 95) * 1.9), 2) + pow(saturate(gnoise(d * 210) * 1.7), 2)) * smoothstep(0.85, 0.6, abs(d.y))); }
                return float4(n * 0.5 + 0.5, lava);
            }
            ENDHLSL
        }
        Pass
        {
            HLSLPROGRAM
            #pragma fragment frag
            float4 frag(float4 pos : SV_POSITION) : SV_Target
            {
                float3 d = CubeDir(_Face, pos.xy / _Size * 2 - 1);
                float3 pole = normalize(float3(0.35, 0.55, 0.76)), core = normalize(cross(pole, float3(0.3, 1, 0.2)));
                float lat = dot(d, pole), lon = dot(d, core);
                float w = fbm(d * 2.5, 5) * 0.22;
                float band = exp(-pow((lat + w * 0.35) / (0.13 + 0.10 * saturate(lon)), 2));
                float clouds = saturate(fbm(d * 5 + 3, 7) * 1.4 + 0.55);
                float dust = smoothstep(0.02, 0.34, fbm(d * 4.2 - 9, 7) + 0.20 - abs(lat + w * 0.2) * 2.4);
                float3 milky = lerp(float3(0.20, 0.25, 0.36), float3(0.62, 0.47, 0.34), saturate(lon * 0.7 + 0.45));
                float3 c = milky * band * clouds * (0.35 + 0.85 * saturate(lon * 0.6 + 0.55)) * (1 - 0.88 * dust);
                float neb = pow(saturate(fbm(d * 1.7 + 21, 6) * 1.5 + 0.22), 3);
                c += float3(0.10, 0.045, 0.055) * neb + float3(0.012, 0.017, 0.028) * (0.6 + 0.8 * saturate(fbm(d * 1.2 + 40, 4) + 0.5));
                float grain = hash13(floor(d * 900)); c *= 0.9 + 0.2 * grain;
                return float4(c, 1);
            }
            ENDHLSL
        }
        Pass
        {
            HLSLPROGRAM
            #pragma fragment frag
            float4 frag(float4 pos : SV_POSITION) : SV_Target { float ray, crack; float h = Height(CubeDir(_Face, pos.xy / _Size * 2 - 1), ray, crack); return float4(h, crack, ray, 1); }
            ENDHLSL
        }
    }
}
