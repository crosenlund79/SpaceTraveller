Shader "HS/Fold"
{
    // Folded space seen from inside: a shell around the ship. _Open 0..1 how far it has closed over the stars.
    Properties { _Open ("Open", Range(0,1)) = 0 _Rush ("Rush", Float) = 1 _ColorA ("A", Color) = (0.10,0.30,0.55,1) _ColorB ("B", Color) = (1,0.62,0.28,1) }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-40" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" } Blend One OneMinusSrcAlpha ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "HsFar.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float4 _ColorA, _ColorB; float _Open, _Rush;
            CBUFFER_END
            struct V { float4 cs : SV_POSITION; float3 d : TEXCOORD0; };
            V vert(float3 p : POSITION) { V o; o.d = p; o.cs = TransformObjectToHClip(p); return o; }
            half4 frag(V i) : SV_Target
            {
                float3 d = normalize(i.d); float t = _Time.y; float r = length(d.xy) / max(1e-3, 1 + d.z) ; // stereographic: 0 ahead, large behind
                float depth = log(max(r, 1e-3)); float2 a = normalize(d.xy + 1e-5); float turn = depth * 0.35 + t * 0.12;
                a = float2(a.x * cos(turn) - a.y * sin(turn), a.x * sin(turn) + a.y * cos(turn));
                float flow = depth * 1.4 - t * 1.5 * _Rush;
                float folds = 1 - abs(gnoise(float3(a * 2.6, flow * 0.55)) * 2.1), thread = 1 - abs(gnoise(float3(a * 9, flow * 0.35)) * 2.4), mist = fbm(float3(a * 1.7, flow * 0.5 + 9), 4) + 0.5;
                float3 c = _ColorA.rgb * (0.05 + 0.42 * mist * mist) + _ColorA.rgb * pow(saturate(folds), 6) * 0.7 + _ColorB.rgb * pow(saturate(thread), 16) * 1.0;
                float mouth = exp(-r * r * 60); c += lerp(_ColorA.rgb, 1, 0.5) * mouth * 1.1; c *= 0.55 + 0.45 * smoothstep(-0.95, 0.4, d.z);
                // It closes from behind the bow outwards, with a bright rim.
                float edge = (_Open * 1.3 - 0.15) - (d.z * -0.5 + 0.5); float m = smoothstep(0, 0.10, edge), rim = smoothstep(-0.02, 0.03, edge) * smoothstep(0.16, 0.03, edge) * step(0.001, _Open) * step(_Open, 0.999);
                return half4(c * m + float3(1.6, 2.2, 3.0) * rim, saturate(m));
            }
            ENDHLSL
        }
    }
}
