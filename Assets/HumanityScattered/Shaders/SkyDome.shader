Shader "HS/SkyDome"
{
    // Air over the far bodies: drawn after star, planets and stars, behind terrain and everything near.
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-50" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" } Blend One OneMinusSrcAlpha ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "HsFar.hlsl"
            #include "HsSky.hlsl"
            struct V { float4 cs : SV_POSITION; float3 d : TEXCOORD0; };
            V vert(float3 p : POSITION) { V o; o.d = p; o.cs = TransformWorldToHClip(_WorldSpaceCameraPos + p * 39000); return o; }
            half4 frag(V i) : SV_Target
            {
                float3 d = normalize(i.d); float a = HsSkyAlpha(d); float3 c = HsSkyColor(d);
                // Slow veils of dust or cloud, stronger towards the horizon.
                float up = dot(d, _HsSkyUp.xyz); float3 flat = d / (0.16 + abs(up)); float veil = fbm(flat * 0.9 + _Time.y * 0.004, 4);
                c *= 1 + veil * 0.7 * saturate(up * 6); a = saturate(a * (1 + veil * 0.5));
                c += (hash13(floor(i.cs.xyz)) - 0.5) * 0.004;
                return half4(max(c, 0) * a, a);
            }
            ENDHLSL
        }
    }
}
