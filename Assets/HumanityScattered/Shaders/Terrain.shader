Shader "HS/Terrain"
{
    // Ground around a surface settlement. Vertex colour: r shore of the lava lakes, g slope, b fade at the rim, a relative height.
    Properties { _Low ("Low", Color) = (0.1,0.1,0.1,1) _High ("High", Color) = (0.4,0.3,0.2,1) _Accent ("Accent", Color) = (0.5,0.3,0.1,1) _P ("lava frost smoothness fade", Vector) = (0,0,0.2,1) _Streams ("Lava streams", 2D) = "black" {} }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Geometry+430" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" } Blend SrcAlpha OneMinusSrcAlpha ZWrite On
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #include "HsLighting.hlsl"
            #include "HsFar.hlsl"
            #include "HsSky.hlsl"
            TEXTURE2D(_Streams); SAMPLER(sampler_Streams);
            CBUFFER_START(UnityPerMaterial)
            float4 _Low, _High, _Accent, _P, _StreamMap;
            CBUFFER_END
            struct V { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; float3 os : TEXCOORD1; float3 n : TEXCOORD2; float4 col : TEXCOORD3; };
            V vert(float3 p : POSITION, float3 n : NORMAL, float4 col : COLOR) { V o; o.ws = TransformObjectToWorld(p); o.cs = TransformWorldToHClip(o.ws); o.os = p; o.n = n; o.col = col; return o; }

            half4 frag(V i) : SV_Target
            {
                float2 uv = i.os.xz; float dist = length(i.ws - _WorldSpaceCameraPos); float near = saturate(1.3 - dist / 420), mid = saturate(1.2 - dist / 3500);
                half4 d0 = SAMPLE_TEXTURE2D(_HsDetail, sampler_HsDetail, uv * 0.21), d1 = SAMPLE_TEXTURE2D(_HsDetail, sampler_HsDetail, uv * 0.031 + 0.3), d2 = SAMPLE_TEXTURE2D(_HsDetail, sampler_HsDetail, uv * 0.0041 + 0.7);
                half2 n0 = SAMPLE_TEXTURE2D(_HsDetailN, sampler_HsDetailN, uv * 0.27).rg * 2 - 1, n1 = SAMPLE_TEXTURE2D(_HsDetailN, sampler_HsDetailN, uv * 0.034).rg * 2 - 1, n2 = SAMPLE_TEXTURE2D(_HsDetailN, sampler_HsDetailN, uv * 0.0052).rg * 2 - 1;
                float3 nos = normalize(i.n + float3(1, 0, 0) * (n0.x * 0.5 * near + n1.x * 0.6 * mid + n2.x * 0.35) + float3(0, 0, 1) * (n0.y * 0.5 * near + n1.y * 0.6 * mid + n2.y * 0.35));
                float broad = fbm(float3(uv * 0.0011, 3), 3);
                float slope = i.col.g, t = saturate(i.col.a * 0.9 + broad * 0.5 + (d2.b - 0.5) * 0.5);
                float3 c = lerp(_Low.rgb, _High.rgb, t);
                c = lerp(c, _Accent.rgb, saturate(smoothstep(0.42, 0.78, d1.b * 0.6 + d2.a * 0.5 + broad * 0.4) * (1 - slope * 1.6)) * 0.55); // dust settles on level ground
                c = lerp(c, _Low.rgb * 0.8, smoothstep(0.35, 0.75, slope) * 0.7);   // bare rock on cliffs
                c *= (0.72 + 0.5 * d0.r * near + 0.25 * (1 - near)) * (0.78 + 0.44 * d1.a);
                float frost = _P.y * saturate((nos.y - 0.72) * 4 + (d1.b - 0.5)); c = lerp(c, float3(0.25, 0.29, 0.33), frost * 0.85);
                HsSurface s; s.metallic = 0; s.smoothness = _P.z * (0.5 + 0.7 * d1.r) + frost * 0.25; s.ao = 0.75 + 0.25 * d1.a; s.sky = 1; s.baked = 0; s.emission = 0;
                // Lava: a dark crust that drifts and cracks; brighter where it is deep or thin-skinned.
                float melt = _P.x > 0 ? max(saturate((i.col.r - 0.5) * 4.3 + fbm(float3(uv * 0.012, 5), 3) * 0.10 * step(0.44, i.col.r)), SAMPLE_TEXTURE2D(_Streams, sampler_Streams, (uv - _StreamMap.xy) * _StreamMap.z + 0.5).r) : 0;
                if (melt > 0.004)
                {
                    float depth = melt, tm = _Time.y; float3 q = float3(uv * 0.045, tm * 0.012); float2 flow = float2(gnoise(q), gnoise(q + 7)) * 5 + tm * float2(0.10, 0.05);
                    float plates = 1 - abs(gnoise(float3((uv + flow) * 0.052, tm * 0.02)) * 2.4), fine = 1 - abs(gnoise(float3((uv + flow * 1.4) * 0.21, tm * 0.05)) * 2.2);
                    float crack = lerp(0.10 + 0.22 * saturate(gnoise(float3(uv * 0.0035, 1)) + 0.4), pow(saturate(plates), 7), saturate(1.25 - dist / 1500)) + 0.45 * pow(saturate(fine), 9) * near; float shore = smoothstep(0.10, 0.0, depth) * mid; float heat = saturate(crack + shore * 0.8 + smoothstep(0.1, 0.5, gnoise(float3(uv * 0.006, tm * 0.01))) * 0.35);
                    float m = smoothstep(0.004, 0.03, depth) * _P.x; c = lerp(c, float3(0.02, 0.016, 0.015), m); nos = normalize(lerp(nos, float3(n1.x * 0.2, 1, n1.y * 0.2), m)); s.smoothness = lerp(s.smoothness, 0.45, m);
                    s.emission = m * (float3(3.4, 0.62, 0.07) * heat + float3(4, 2.0, 0.5) * pow(heat, 5) * 0.7);
                }
                s.albedo = c; float3 N = TransformObjectToWorldNormal(nos);
                half3 col = HsShade(s, i.ws, N, GetWorldSpaceNormalizeViewDir(i.ws));
                return half4(HsHaze(col, i.ws), i.col.b * _P.w);
            }
            ENDHLSL
        }
    }
}
