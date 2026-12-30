Shader "HS/Planet"
{
    Properties { _Albedo ("Albedo height", Cube) = "" {} _Normal ("Normal lava", Cube) = "" {} _AtmoColor ("Atmosphere", Color) = (0.6,0.5,0.4,0) _LavaColor ("Lava", Color) = (1,0.25,0.05,1) }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry+400" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            #include "HsLighting.hlsl"
            TEXTURECUBE(_Albedo); SAMPLER(sampler_Albedo); TEXTURECUBE(_Normal); SAMPLER(sampler_Normal);
            CBUFFER_START(UnityPerMaterial)
            float4 _AtmoColor, _LavaColor; float4 _SunDir; float4 _SunColor; float _Close, _FlatDepth, _Lights, _Ocean;
            CBUFFER_END
            struct V { float4 cs : SV_POSITION; float3 os : TEXCOORD0; float3 ws : TEXCOORD1; };
            V vert(float3 p : POSITION) { V o; o.ws = TransformObjectToWorld(p); o.cs = TransformWorldToHClip(o.ws); o.os = p;
                // Close to its ground the globe is only a backdrop: one depth, behind the real terrain (SurfaceView).
                if (_FlatDepth > 0) o.cs.z = (rcp(_FlatDepth) - _ZBufferParams.w) / _ZBufferParams.z * o.cs.w;
                return o; }
            half4 frag(V i) : SV_Target
            {
                float3 d = normalize(i.os);
                float4 a = SAMPLE_TEXTURECUBE(_Albedo, sampler_Albedo, d), n4 = SAMPLE_TEXTURECUBE(_Normal, sampler_Normal, d);
                float3 nos = normalize(n4.xyz * 2 - 1);
                if (_Close > 0.01) // extra relief once the disc fills the view
                {
                    // Three projections blended, so no straight seam shows where they meet.
                    float3 w = pow(abs(d), 6); w /= w.x + w.y + w.z; float3 tilt = 0; float shade = 0;
                    #define REL(uv, W, U, V) { float2 q = (SAMPLE_TEXTURE2D(_HsDetailN, sampler_HsDetailN, (uv) * 22).rg * 2 - 1) + (SAMPLE_TEXTURE2D(_HsDetailN, sampler_HsDetailN, (uv) * 90).rg * 2 - 1) * 0.7; tilt += W * (U * q.x + V * q.y); shade += W * SAMPLE_TEXTURE2D(_HsDetail, sampler_HsDetail, (uv) * 35).a; }
                    REL(d.zy, w.x, float3(0,0,1), float3(0,1,0)) REL(d.xz, w.y, float3(1,0,0), float3(0,0,1)) REL(d.xy, w.z, float3(1,0,0), float3(0,1,0))
                    tilt -= d * dot(d, tilt); nos = normalize(nos + tilt * 0.30 * _Close); a.rgb *= lerp(1, 0.75 + 0.5 * shade, _Close);
                }
                float3 N = TransformObjectToWorldNormal(nos), G = TransformObjectToWorldNormal(d);
                float3 v = GetWorldSpaceNormalizeViewDir(i.ws);
                float gl = dot(G, _SunDir.xyz);
                float ndl = saturate(dot(N, _SunDir.xyz)) * smoothstep(-0.03, 0.10, gl);
                float3 c = a.rgb * _SunColor.rgb * ndl;
                if (_Ocean > 0) c += _SunColor.rgb * a.a * saturate(gl * 4) * (pow(saturate(dot(G, normalize(_SunDir.xyz + v))), 90) * 0.55 + pow(saturate(dot(G, normalize(_SunDir.xyz + v))), 14) * 0.05); // the star on the water
                float rim = pow(1 - saturate(dot(G, v)), 3);
                float3 haze = _AtmoColor.rgb * _AtmoColor.a * _SunColor.rgb * smoothstep(-0.25, 0.45, gl);
                c = lerp(c, haze * 0.8, saturate(_AtmoColor.a * (0.10 + 0.75 * rim)));
                c += _LavaColor.rgb * pow(n4.a, 1.6) * 3.2 * lerp(1, smoothstep(0.08, -0.12, gl), _Lights); // lava always glows, cities only at night
                c += a.rgb * _HsAmbient.rgb * 0.25;
                return half4(c, 1);
            }
            ENDHLSL
        }
    }
}
