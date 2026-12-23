Shader "HS/SpaceSky"
{
    Properties { _Sky ("Sky", Cube) = "" {} _Exposure ("Exposure", Float) = 0.12 }
    SubShader
    {
        Tags { "Queue"="Background" "PreviewType"="Skybox" } Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURECUBE(_Sky); SAMPLER(sampler_Sky); float _Exposure;
            struct V { float4 cs : SV_POSITION; float3 d : TEXCOORD0; };
            V vert(float3 p : POSITION) { V o; o.cs = TransformObjectToHClip(p); o.d = p;
                // Exactly on the far plane, so the sky never covers a distant star or planet.
                #if UNITY_REVERSED_Z
                o.cs.z = 0;
                #else
                o.cs.z = o.cs.w;
                #endif
                return o; }
            half4 frag(V i) : SV_Target { return half4(SAMPLE_TEXTURECUBE(_Sky, sampler_Sky, i.d).rgb * _Exposure, 1); }
            ENDHLSL
        }
    }
}
