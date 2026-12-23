Shader "HS/Decal"
{
    Properties { _Tex ("Atlas", 2D) = "white" {} _Color ("Ink", Color) = (0.1,0.1,0.1,1) }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-100" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" } Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Offset -2, -2
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #include "HsLighting.hlsl"
            TEXTURE2D(_Tex); SAMPLER(sampler_Tex);
            CBUFFER_START(UnityPerMaterial)
            float4 _Color;
            CBUFFER_END
            struct V { float4 cs : SV_POSITION; float2 uv : TEXCOORD0; float3 ws : TEXCOORD1; float3 n : TEXCOORD2; float4 col : TEXCOORD3; };
            V vert(float3 p : POSITION, float3 n : NORMAL, float2 uv : TEXCOORD0, float4 col : COLOR) { V o; o.ws = TransformObjectToWorld(p); o.cs = TransformWorldToHClip(o.ws); o.uv = uv; o.n = TransformObjectToWorldNormal(n); o.col = col; return o; }
            half4 frag(V i) : SV_Target
            {
                half a = SAMPLE_TEXTURE2D(_Tex, sampler_Tex, i.uv).a * i.col.a * _Color.a;
                HsSurface s; s.albedo = i.col.rgb * _Color.rgb; s.metallic = 0; s.smoothness = 0.35; s.emission = 0; s.ao = 1; s.sky = 1; s.baked = 0;
                return half4(HsShade(s, i.ws, normalize(i.n), GetWorldSpaceNormalizeViewDir(i.ws)), a);
            }
            ENDHLSL
        }
    }
}
