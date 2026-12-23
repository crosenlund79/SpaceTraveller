Shader "HS/VoxelGlass"
{
    Properties { _Tint ("Tint", Color) = (0.35,0.5,0.55,0.10) _Dirt ("Dirt", Range(0,1)) = 0.5 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent+20" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" } Blend One OneMinusSrcAlpha ZWrite Off Cull Back
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #include "HsLighting.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float4 _Tint; float _Dirt;
            CBUFFER_END
            struct V { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; float3 os : TEXCOORD1; float3 n : TEXCOORD2; float3 lamp : TEXCOORD3; };
            V vert(float3 pos : POSITION, float4 n : NORMAL, float4 light : TEXCOORD0)
            {
                V o; o.ws = TransformObjectToWorld(pos); o.cs = TransformWorldToHClip(o.ws); o.os = pos; o.n = TransformObjectToWorldNormal(n.xyz);
                o.lamp = light.rgb * light.rgb * 4; return o;
            }
            half4 frag(V i) : SV_Target
            {
                float3 N = normalize(i.n), v = GetWorldSpaceNormalizeViewDir(i.ws);
                float f = 0.03 + 0.5 * pow(1 - saturate(dot(N, v)), 5);
                Light L = GetMainLight();
                float3 h = normalize(L.direction + v);
                half4 d = SAMPLE_TEXTURE2D(_HsDetail, sampler_HsDetail, (i.os.xy + i.os.zz * 0.6) * 0.55);
                half smudge = (smoothstep(0.5, 0.9, d.b) * 0.6 + d.g * 0.8) * _Dirt;
                half glint = step(0, dot(N, L.direction)) * max(0, pow(saturate(dot(N, h)), 600) - 0.002); // a mirror image needs star and eye on the same side of the pane
                #if defined(_MAIN_LIGHT_SHADOWS) || defined(_MAIN_LIGHT_SHADOWS_CASCADE)
                if (glint > 0) glint *= GetMainLight(TransformWorldToShadowCoord(i.ws)).shadowAttenuation; // and the hull may stand between them
                #endif
                half3 c = L.color * (glint * 6 + smudge * 0.012 * saturate(dot(-v, L.direction) + 0.6));
                c += _HsAmbient.rgb * f * 2 + i.lamp * (f * 0.18 + smudge * 0.012);
                half a = saturate(_Tint.a + f * 0.5 + smudge * 0.03);
                return half4(c + _Tint.rgb * _Tint.a * 0.02, a);
            }
            ENDHLSL
        }
    }
}
