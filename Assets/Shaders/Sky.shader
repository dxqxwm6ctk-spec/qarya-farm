Shader "Qarya/Sky"
{
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            float4 _QaryaSkyTop, _QaryaSkyHorizon, _QaryaSunColor, _QaryaSunDir;
            float _QaryaNight;
            struct V { float4 pos : SV_POSITION; float3 d : TEXCOORD0; };
            V vert(float4 p : POSITION) { V o; o.pos = TransformObjectToHClip(p.xyz); o.d = p.xyz; return o; }
            float hash(float3 p) { p = frac(p * 0.3183 + 0.1); p *= 17; return frac(p.x * p.y * p.z * (p.x + p.y + p.z)); }
            float noise(float2 p)
            {
                float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f);
                return lerp(lerp(hash(i.xyx), hash((i + float2(1, 0)).xyx), f.x), lerp(hash((i + float2(0, 1)).xyx), hash((i + 1).xyx), f.x), f.y);
            }
            half4 frag(V i) : SV_Target
            {
                float3 d = normalize(i.d);
                float3 c = lerp(_QaryaSkyHorizon.rgb, _QaryaSkyTop.rgb, pow(saturate(d.y * 1.6), 0.55));
                float s = saturate(dot(d, _QaryaSunDir.xyz));
                c += _QaryaSunColor.rgb * (pow(s, 8) * 0.22 + pow(s, 90) * 0.5 + smoothstep(0.9988, 0.9993, s) * 5);
                if (d.y > 0.01)
                {
                    float2 uv = d.xz / (d.y + 0.18) * 1.6 + _Time.y * 0.01;
                    float n = noise(uv) * 0.55 + noise(uv * 2.3) * 0.28 + noise(uv * 5.1) * 0.17;
                    c = lerp(c, c * 0.5 + _QaryaSunColor.rgb * 0.55 + 0.08, smoothstep(0.5, 0.78, n) * saturate(d.y * 7) * 0.75 * (1 - _QaryaNight * 0.7));
                    c += step(0.9975, hash(floor(d * 170))) * _QaryaNight * saturate(d.y * 4);
                }
                return half4(c, 1);
            }
            ENDHLSL
        }
    }
}
