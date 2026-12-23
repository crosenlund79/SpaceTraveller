Shader "HS/FarPoints"
{
    // Stars (_Mode 0: position is a direction) and distant belt rocks (_Mode 1: position is km from the star).
    Properties { _Mode ("Mode", Float) = 0 _MinPixels ("Min pixels", Float) = 1.5 _Tex ("Sprite", 2D) = "white" {} }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-90" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" } Blend One One ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "HsFar.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float _Mode, _MinPixels, _NearFade, _Bright; float4 _CamKm, _SunColor;
            CBUFFER_END
            struct A { float3 pos : POSITION; float4 col : COLOR; float2 uv : TEXCOORD0; float2 size : TEXCOORD1; };
            struct V { float4 cs : SV_POSITION; float2 uv : TEXCOORD0; float3 c : TEXCOORD1; };
            V vert(A v)
            {
                V o; float2 q = v.uv * 2 - 1; o.uv = q; float3 c = v.col.rgb * _Bright; float px = v.size.x; float4 cs;
                if (_Mode < 0.5) { cs = TransformWorldToHClip(_WorldSpaceCameraPos + v.pos * 1000); cs.z = cs.w * 1e-7; px = max(px, _MinPixels); }
                else
                {
                    float3 km = v.pos - _CamKm.xyz; float d = length(km);
                    cs = TransformWorldToHClip(_WorldSpaceCameraPos + HsCompressKm(km));
                    float want = v.size.x / d * UNITY_MATRIX_P._m11 * -0.5 * _ScreenParams.y; want = abs(want);
                    px = max(v.size.x > 5 ? want : min(want, 2.2), _MinPixels); // single rocks stay specks, dust clouds may be large
                    c *= _SunColor.rgb * saturate(want / _MinPixels * v.size.y) * smoothstep(_NearFade, _NearFade * 2.2, d);
                    float phase = dot(normalize(km), normalize(v.pos)); c *= 0.35 + 0.65 * saturate(phase * 0.5 + 0.5);
                }
                #if !UNITY_REVERSED_Z
                if (_Mode < 0.5) cs.z = cs.w * 0.999999;
                #endif
                cs.xy += q * px * 2 / _ScreenParams.xy * cs.w * 0.5 * 2;
                if (dot(c, 1) < 1e-4) cs = float4(2, 2, 2, 1);
                o.cs = cs; o.c = c; return o;
            }
            half4 frag(V i) : SV_Target { float r = dot(i.uv, i.uv); float a = saturate(1 - r); return half4(i.c * a * a, 1); }
            ENDHLSL
        }
    }
}
