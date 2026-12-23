Shader "HS/Fx"
{
    // One additive effect shader. _Mode 0: textured sprite/particle, 1: engine plume, 2: beam or tracer, 3: hologram line, 4: speed dust.
    Properties
    {
        _Tex ("Texture", 2D) = "white" {} [HDR] _Color ("Colour", Color) = (1,1,1,1) _Mode ("Mode", Float) = 0
        _Power ("Power", Float) = 1 [Enum(One,1,SrcAlpha,5)] _Src ("Src", Float) = 5 [Enum(One,1,OneMinusSrcAlpha,10)] _Dst ("Dst", Float) = 1
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+30" "RenderType"="Transparent" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" } Blend [_Src] [_Dst] ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "HsFar.hlsl"
            TEXTURE2D(_Tex); SAMPLER(sampler_Tex);
            CBUFFER_START(UnityPerMaterial)
            float4 _Tex_ST, _Color; float _Mode, _Power, _Src, _Dst;
            CBUFFER_END
            float4 _HsDustOffset, _HsDustStreak; // xyz box offset / velocity streak
            struct A { float3 pos : POSITION; float4 col : COLOR; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 cs : SV_POSITION; float4 col : COLOR; float2 uv : TEXCOORD0; float3 os : TEXCOORD1; };
            V vert(A v)
            {
                UNITY_SETUP_INSTANCE_ID(v);
                V o; o.col = v.col; o.uv = v.uv; o.os = v.pos;
                if (_Mode > 3.5)
                {
                    // Dust lives in a box that wraps around the camera; pos is the grain, uv the quad corner.
                    float box = 160; float3 c = frac((v.pos * box + _HsDustOffset.xyz) / box) * box - box * 0.5;
                    float dist = length(c); float3 dir = _HsDustStreak.xyz; float len = max(length(dir), 1e-4);
                    float3 ax = dir / len; float3 side = normalize(cross(ax, c) + 1e-5);
                    float wdt = 0.012 + 0.0011 * dist; float3 p = c + side * (v.uv.x - 0.5) * 2 * wdt + ax * (v.uv.y - 0.5) * max(len, wdt * 2);
                    o.cs = TransformWorldToHClip(_WorldSpaceCameraPos + p);
                    o.col.a *= smoothstep(box * 0.5, box * 0.25, dist) * smoothstep(3, 12, dist) * saturate(wdt * 6 / len + 0.10) ;
                    return o;
                }
                o.cs = TransformObjectToHClip(v.pos); return o;
            }
            half4 frag(V i) : SV_Target
            {
                half4 c = _Color * i.col;
                if (_Mode < 0.5) c *= SAMPLE_TEXTURE2D(_Tex, sampler_Tex, i.uv);
                else if (_Mode < 1.5)
                {
                    // uv.x across, uv.y along the exhaust (0 nozzle)
                    float r = abs(i.uv.x * 2 - 1), y = i.uv.y, t = _Time.y;
                    float n = gnoise(float3(i.uv.x * 3 + i.os.x, y * 4 - t * 9, t)) * 0.35 + 0.9;
                    float core = exp(-r * r * lerp(7, 26, y)) , sheath = exp(-r * r * 2.6) * 0.35;
                    float shock = 0.75 + 0.45 * pow(saturate(cos(y * 30) * 0.5 + 0.5), 3) * (1 - y);
                    float a = (core * shock + sheath) * pow(saturate(1 - y), 1.7) * n * saturate((1 - r) * 5);
                    c.rgb = lerp(c.rgb, float3(1, 1, 1) * max(c.r, max(c.g, c.b)), core * (1 - y) * 0.6); c.a *= a * _Power;
                }
                else if (_Mode < 2.5) { float r = abs(i.uv.x * 2 - 1); float a = exp(-r * r * 9); c.rgb = lerp(c.rgb, c.ggg + 1, exp(-r * r * 60) * 0.6); c.a *= a * smoothstep(0, 0.1, i.uv.y) * _Power; }
                else if (_Mode < 3.5) { c.a *= _Power; }
                else { float2 q = i.uv * 2 - 1; c.a *= saturate(1 - q.x * q.x) * saturate(1 - q.y * q.y); }
                return half4(c.rgb, saturate(c.a));
            }
            ENDHLSL
        }
    }
}
