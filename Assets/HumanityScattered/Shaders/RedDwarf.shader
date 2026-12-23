Shader "HS/RedDwarf"
{
    Properties { _Tint ("Tint", Color) = (1,1,1,1) }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Geometry+420" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "HsFar.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float4 _Tint;
            CBUFFER_END
            struct V { float4 cs : SV_POSITION; float3 os : TEXCOORD0; float3 ws : TEXCOORD1; };
            V vert(float3 p : POSITION) { V o; o.ws = TransformObjectToWorld(p); o.cs = TransformWorldToHClip(o.ws); o.os = p; return o; }
            half4 frag(V i) : SV_Target
            {
                float3 d = normalize(i.os); float t = _Time.y;
                float mu = saturate(dot(TransformObjectToWorldNormal(d), GetWorldSpaceNormalizeViewDir(i.ws)));
                float3 w = float3(gnoise(d * 5 + t * 0.012), gnoise(d * 5 + 9 - t * 0.010), gnoise(d * 5 + 21));
                float gran = fbm(d * 26 + w * 1.6 + float3(0, t * 0.03, 0), 4) + 0.5;
                float large = fbm(d * 3.5 + w * 0.8 + 4, 4);
                float net = pow(1 - abs(gnoise(d * 11 + w * 2.0 - t * 0.015) * 1.8), 5);
                float spot = smoothstep(0.22, 0.38, fbm(d * 2.3 + 13 + w * 0.15, 3) + 0.05 * gran);
                float heat = 0.62 + 0.42 * gran + 0.35 * large + 0.30 * net - 0.75 * spot;
                float limb = 0.35 + 0.65 * pow(mu, 0.55);
                float3 c = lerp(float3(0.75, 0.085, 0.012), float3(1.0, 0.52, 0.20), saturate(heat));
                c = lerp(c, float3(1.0, 0.80, 0.52), saturate(heat - 0.85));
                return half4(c * _Tint.rgb * limb * lerp(1.6, 3.4, saturate(heat)), 1);
            }
            ENDHLSL
        }
    }
}
