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
            float4 _AtmoColor, _LavaColor; float4 _SunDir; float4 _SunColor; float _Close;
            CBUFFER_END
            struct V { float4 cs : SV_POSITION; float3 os : TEXCOORD0; float3 ws : TEXCOORD1; };
            V vert(float3 p : POSITION) { V o; o.ws = TransformObjectToWorld(p); o.cs = TransformWorldToHClip(o.ws); o.os = p; return o; }
            half4 frag(V i) : SV_Target
            {
                float3 d = normalize(i.os);
                float4 a = SAMPLE_TEXTURECUBE(_Albedo, sampler_Albedo, d), n4 = SAMPLE_TEXTURECUBE(_Normal, sampler_Normal, d);
                float3 nos = normalize(n4.xyz * 2 - 1);
                if (_Close > 0.01) // extra relief once the disc fills the view
                {
                    float3 ad = abs(d); float2 uv = ad.y > max(ad.x, ad.z) ? d.xz : ad.x > ad.z ? d.zy : d.xy;
                    float2 dn = SAMPLE_TEXTURE2D(_HsDetailN, sampler_HsDetailN, uv * 22).rg * 2 - 1, dm = SAMPLE_TEXTURE2D(_HsDetailN, sampler_HsDetailN, uv * 90).rg * 2 - 1;
                    float3 t = normalize(cross(d, float3(0.1, 1, 0.2)));
                    nos = normalize(nos + (t * (dn.x + dm.x * 0.7) + cross(d, t) * (dn.y + dm.y * 0.7)) * 0.30 * _Close);
                    a.rgb *= lerp(1, 0.75 + 0.5 * SAMPLE_TEXTURE2D(_HsDetail, sampler_HsDetail, uv * 35).a, _Close);
                }
                float3 N = TransformObjectToWorldNormal(nos), G = TransformObjectToWorldNormal(d);
                float3 v = GetWorldSpaceNormalizeViewDir(i.ws);
                float gl = dot(G, _SunDir.xyz);
                float ndl = saturate(dot(N, _SunDir.xyz)) * smoothstep(-0.03, 0.10, gl);
                float3 c = a.rgb * _SunColor.rgb * ndl;
                float rim = pow(1 - saturate(dot(G, v)), 3);
                float3 haze = _AtmoColor.rgb * _AtmoColor.a * _SunColor.rgb * smoothstep(-0.25, 0.45, gl);
                c = lerp(c, haze * 0.8, saturate(_AtmoColor.a * (0.10 + 0.75 * rim)));
                c += _LavaColor.rgb * pow(n4.a, 1.6) * 3.2;
                c += a.rgb * _HsAmbient.rgb * 0.25;
                return half4(c, 1);
            }
            ENDHLSL
        }
    }
}
