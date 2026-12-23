Shader "HS/Atmosphere"
{
    Properties { _AtmoColor ("Colour", Color) = (0.6,0.5,0.4,1) }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-60" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" } Blend One One ZWrite Off Cull Front
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float4 _AtmoColor, _SunDir, _SunColor; float _Shell;
            CBUFFER_END
            struct V { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; };
            V vert(float3 p : POSITION) { V o; o.ws = TransformObjectToWorld(p); o.cs = TransformWorldToHClip(o.ws); return o; }
            half4 frag(V i) : SV_Target
            {
                float3 c = GetObjectToWorldMatrix()._m03_m13_m23; float R = length(GetObjectToWorldMatrix()._m00_m10_m20);
                float3 rd = normalize(i.ws - _WorldSpaceCameraPos), oc = c - _WorldSpaceCameraPos;
                float3 q = _WorldSpaceCameraPos + rd * dot(oc, rd) - c; float b = length(q) / R; // closest approach, 1 = shell edge
                float inner = 1 / _Shell; float h = saturate((b - inner) / (1 - inner));
                float dens = pow(1 - h, 3.5) * smoothstep(inner - 0.02, inner + 0.004, b);
                float lit = smoothstep(-0.35, 0.5, dot(normalize(q), _SunDir.xyz));
                return half4(_AtmoColor.rgb * _SunColor.rgb * dens * lit * _AtmoColor.a, 1);
            }
            ENDHLSL
        }
    }
}
