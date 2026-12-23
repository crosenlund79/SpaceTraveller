Shader "HS/Asteroid"
{
    Properties { _VoxelSize ("Voxel size", Float) = 0.035 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry+10" }
        HLSLINCLUDE
        #include "HsLighting.hlsl"
        CBUFFER_START(UnityPerMaterial)
        float _VoxelSize;
        CBUFFER_END
        ENDHLSL
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            struct A { float3 pos : POSITION; float4 n : NORMAL; float4 surf : COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; float4 os : TEXCOORD1; float3 nos : TEXCOORD2; float4 surf : TEXCOORD3; nointerpolation float4 pa : TEXCOORD4; nointerpolation float metal : TEXCOORD5; UNITY_VERTEX_INPUT_INSTANCE_ID };
            V vert(A v)
            {
                V o; UNITY_SETUP_INSTANCE_ID(v); UNITY_TRANSFER_INSTANCE_ID(v, o);
                o.ws = TransformObjectToWorld(v.pos); o.cs = TransformWorldToHClip(o.ws); o.nos = v.n.xyz;
                float scale = length(GetObjectToWorldMatrix()._m00_m10_m20);
                o.os = float4(v.pos, scale); o.surf = v.surf; int m = (int)(v.surf.g * 255 + 0.5); o.pa = _HsPalA[m]; o.metal = _HsPalB[m].x;
                float tone = frac(scale * 7.31); o.pa.rgb *= lerp(float3(0.62, 0.60, 0.60), float3(1.15, 1.02, 0.90), tone);
                return o;
            }
            half4 frag(V i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                float3 N0 = normalize(i.nos), w = pow(abs(N0), 6); w /= dot(w, 1);
                float3 p = i.os.xyz; float s = i.os.w; float f1 = 1.7, f2 = s * 0.11;
                #define TRI(t, f) (SAMPLE_TEXTURE2D(t, sampler_HsDetail, p.zy * f) * w.x + SAMPLE_TEXTURE2D(t, sampler_HsDetail, p.xz * f) * w.y + SAMPLE_TEXTURE2D(t, sampler_HsDetail, p.xy * f) * w.z)
                half4 a = TRI(_HsDetail, f1), b = TRI(_HsDetail, f2);
                half2 na = TRI(_HsDetailN, f1 * 1.9).rg * 2 - 1, nb = TRI(_HsDetailN, f2 * 2.1).rg * 2 - 1;
                float3 t = normalize(cross(N0, float3(0.13, 0.98, 0.11))), bt = cross(N0, t);
                float3 nos = normalize(N0 + (t * (na.x * 0.55 + nb.x * 0.75) + bt * (na.y * 0.55 + nb.y * 0.75)));
                float3 N = TransformObjectToWorldNormal(nos);
                float vh = HsHash31(floor(p / _VoxelSize - N0 * 0.5)); float fade = saturate(1.3 - fwidth(p.x + p.y + p.z) / _VoxelSize);
                float edge = (i.surf.b - 0.5) * 2;
                HsSurface sf; sf.albedo = i.pa.rgb * (0.45 + 0.75 * a.b + 0.45 * b.b) * (1 + (vh - 0.5) * 0.22 * fade) * (1 + clamp(edge, -0.5, 0.6) * 0.7);
                sf.metallic = i.metal; sf.smoothness = i.pa.w * (0.6 + 0.8 * b.a); sf.emission = 0; sf.ao = i.surf.r * lerp(0.7, 1, a.a); sf.sky = 1; sf.baked = 0;
                return half4(HsShade(sf, i.ws, N, GetWorldSpaceNormalizeViewDir(i.ws)), 1);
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
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection;
            struct A { float3 pos : POSITION; float4 n : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            float4 vert(A v) : SV_POSITION
            {
                UNITY_SETUP_INSTANCE_ID(v);
                float4 cs = TransformWorldToHClip(ApplyShadowBias(TransformObjectToWorld(v.pos), TransformObjectToWorldNormal(v.n.xyz), _LightDirection));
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
    }
}
