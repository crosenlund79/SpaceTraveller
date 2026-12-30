Shader "HS/Corona"
{
    Properties { _Tint ("Tint", Color) = (1,1,1,1) _Hot ("Hot", Range(0,1)) = 0 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-80" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" } Blend One One ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "HsFar.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float4 _Tint; float _Hot;
            CBUFFER_END
            struct V { float4 cs : SV_POSITION; float2 uv : TEXCOORD0; };
            // Quad in the star's object space (star radius 1); extends to 5 radii.
            V vert(float2 uv : TEXCOORD0)
            {
                V o; o.uv = (uv * 2 - 1) * 5; float3 c = TransformObjectToWorld(float3(0,0,0)); float R = length(GetObjectToWorldMatrix()._m00_m10_m20);
                float3 r = UNITY_MATRIX_V[0].xyz, u = UNITY_MATRIX_V[1].xyz;
                o.cs = TransformWorldToHClip(c + (r * o.uv.x + u * o.uv.y) * R); return o;
            }
            half4 frag(V i) : SV_Target
            {
                float r = length(i.uv); float2 d = i.uv / max(r, 1e-3); float t = _Time.y * 0.02;
                float rays = 0.65 + 0.7 * fbm(float3(d * 3.2, t), 4) + 0.35 * gnoise(float3(d * 14, t * 2));
                float x = max(r - 0.97, 0);
                float g = exp(-x * 9) * 1.3 + exp(-x * 2.6) * 0.26 * rays + 0.020 / (0.25 + x * x) * rays;
                g *= saturate((5 - r) * 0.6);
                float arc = pow(saturate(1 - abs(r - 1.045 - 0.05 * gnoise(float3(d * 5, t * 3))) * 26), 2) * smoothstep(0.12, 0.5, gnoise(float3(d * 3.5 + 7, t)));
                return half4(_Tint.rgb * (lerp(float3(1.0, 0.36, 0.12), float3(1.0, 0.86, 0.66), _Hot) * g + float3(1, 0.30, 0.10) * arc * 1.4 * (1 - 0.6 * _Hot)) * smoothstep(0.90, 1.0, r) , 1);
            }
            ENDHLSL
        }
    }
}
