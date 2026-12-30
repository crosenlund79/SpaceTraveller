Shader "HS/Rings"
{
    // Rings of a giant: a flat disc in the planet's own units, with gaps, lit through and shadowed by the planet.
    Properties { _Color ("Colour", Color) = (0.8,0.7,0.55,1) }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-70" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" } Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "HsFar.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float4 _Color, _Edges, _SunDir, _SunColor;
            CBUFFER_END
            struct V { float4 cs : SV_POSITION; float3 os : TEXCOORD0; float3 ws : TEXCOORD1; };
            V vert(float3 p : POSITION) { V o; o.ws = TransformObjectToWorld(p); o.cs = TransformWorldToHClip(o.ws); o.os = p; return o; }
            half4 frag(V i) : SV_Target
            {
                float r = length(i.os.xz), t = (r - _Edges.x) / (_Edges.y - _Edges.x); if (t < 0 || t > 1) discard;
                // Fades with distance, or the finest grooves would flicker.
                float fine = saturate(1 - fwidth(t) * 60), n = gnoise(float3(r * 9, _Edges.z, 1.5)) * 0.5 + gnoise(float3(r * 31, _Edges.z, 4.5)) * 0.35 * fine;
                float dens = smoothstep(0, 0.22, t) * smoothstep(1, 0.985, t) * saturate(0.72 + n) * (1 - 0.93 * smoothstep(0.028, 0.016, abs(t - 0.755))); dens *= t < 0.27 ? 0.35 : 1;
                float3 s = normalize(TransformWorldToObjectDir(_SunDir.xyz)); float along = dot(i.os, s); float dark = along < 0 ? smoothstep(0.985, 1.02, length(i.os - s * along)) : 1;
                float3 v = GetWorldSpaceNormalizeViewDir(i.ws), up = TransformObjectToWorldNormal(float3(0, 1, 0)); float same = dot(v, up) * dot(_SunDir.xyz, up) > 0 ? 1 : 0.35; // the side away from the star is lit through
                float3 c = lerp(_Color.rgb * 0.7, _Color.rgb * 1.15, saturate(0.5 + n)) * _SunColor.rgb * (0.02 + 0.55 * same * dark);
                return half4(c, saturate(dens * 0.92));
            }
            ENDHLSL
        }
    }
}
