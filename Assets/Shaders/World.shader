// One shader for the whole world: vertex colour, wrapped light, leaf translucency, wind (UV.x) and night glow (UV.y).
Shader "Qarya/World"
{
    Properties { _WindStrength("Wind strength", Float) = 0.35 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Cull Off
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float _WindStrength;
        CBUFFER_END
        float _QaryaNight;
        float4 _QaryaLamps[12]; // xyz position, w reach
        float3 _LightDirection;

        float3 WorldWithWind(float3 os, float weight)
        {
            float3 ws = TransformObjectToWorld(os);
            float phase = dot(ws.xz, float2(0.30, 0.22));
            float gust = 0.55 + 0.45 * sin(_Time.y * 0.6 - phase * 0.6);
            float sway = sin(_Time.y * 1.7 - phase) + 0.35 * sin(_Time.y * 4.3 + phase * 3.1 + ws.y * 2.0);
            ws.xz += float2(0.8, 0.6) * (0.3 + sway * 0.5) * gust * weight * _WindStrength;
            return ws;
        }
        ENDHLSL

        Pass
        {
            Name "Forward"
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fog
            struct A { float4 pos : POSITION; float3 n : NORMAL; half4 color : COLOR; float2 uv : TEXCOORD0; };
            struct V { float4 pos : SV_POSITION; float3 ws : TEXCOORD0; float3 n : TEXCOORD1; half4 color : COLOR; float3 uvFog : TEXCOORD2; };
            V vert(A i)
            {
                V o;
                o.ws = WorldWithWind(i.pos.xyz, i.uv.x);
                o.pos = TransformWorldToHClip(o.ws);
                o.n = TransformObjectToWorldNormal(i.n);
                o.color = half4(SRGBToLinear(i.color.rgb), i.color.a);
                o.uvFog = float3(i.uv, ComputeFogFactor(o.pos.z));
                return o;
            }
            float Hash3(float3 p) { p = frac(p * 0.3183 + 0.1); p *= 17; return frac(p.x * p.y * p.z * (p.x + p.y + p.z)); }
            float Noise3(float3 p)
            {
                float3 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f);
                return lerp(lerp(lerp(Hash3(i), Hash3(i + float3(1,0,0)), f.x), lerp(Hash3(i + float3(0,1,0)), Hash3(i + float3(1,1,0)), f.x), f.y),
                            lerp(lerp(Hash3(i + float3(0,0,1)), Hash3(i + float3(1,0,1)), f.x), lerp(Hash3(i + float3(0,1,1)), Hash3(i + 1), f.x), f.y), f.z);
            }
            float Rand(float2 p) { return frac(sin(dot(p, float2(12.9898, 78.233))) * 43758.5453); }
            // Dry stone wall drawn per pixel where the terrain marks a terrace riser (vertex alpha below 1).
            float3 StoneWall(float3 c, float3 ws, float3 n, float amount)
            {
                float2 side = normalize(float2(-n.z, n.x) + 1e-4);
                side = abs(side.x) > abs(side.y) ? float2(1, 0) : float2(0, 1);
                float2 p = float2(dot(ws.xz, side) / 0.55, ws.y / 0.27);
                float row = floor(p.y);
                p.x += Rand(float2(row, 3)) * 7 + sin(p.x * 1.7 + row) * 0.18;
                float2 f = abs(frac(p) - 0.5);
                float gap = smoothstep(0.36, 0.48, max(f.x, f.y - 0.02));
                float3 stone = lerp(float3(0.42, 0.33, 0.21), float3(0.74, 0.63, 0.45), Rand(float2(floor(p.x), row)));
                return lerp(c, lerp(stone, stone * 0.28, gap), amount);
            }
            half4 frag(V i, bool front : SV_IsFrontFace) : SV_Target
            {
                float3 n = normalize(i.n);
                float3 view = GetWorldSpaceNormalizeViewDir(i.ws);
                float leaf = saturate(i.uvFog.x * 6);
                // Leaves keep their soft crown normals, solid surfaces face the viewer.
                if (leaf < 0.01 && dot(n, view) < 0 && !front) n = -n;
                Light sun = GetMainLight(TransformWorldToShadowCoord(i.ws));
                float cloud = Noise3(float3(i.ws.xz * 0.055 + _Time.y * float2(0.035, 0.02), _Time.y * 0.015));
                sun.shadowAttenuation *= lerp(1, 0.45, smoothstep(0.52, 0.72, cloud) * (1 - _QaryaNight));
                float ndl = dot(n, sun.direction);
                float lit = saturate(lerp(ndl, ndl * 0.6 + 0.4, 0.35 + 0.4 * leaf)) * sun.shadowAttenuation;
                float back = pow(saturate(dot(-view, sun.direction) * 0.5 + 0.5), 3) * leaf * sun.shadowAttenuation;
                float rim = pow(1 - saturate(dot(n, view)), 4) * saturate(n.y + 0.3);
                float3 light = SampleSH(n) + sun.color * (lit + back * 0.5 + rim * 0.22 * sun.shadowAttenuation);
                UNITY_LOOP for (int k = 0; k < 12; k++)
                {
                    float3 to = _QaryaLamps[k].xyz - i.ws;
                    float fall = saturate(1 - dot(to, to) / max(_QaryaLamps[k].w * _QaryaLamps[k].w, 0.01));
                    light += float3(1.0, 0.56, 0.20) * fall * fall * (0.35 + 0.65 * saturate(dot(n, normalize(to)))) * 1.9 * _QaryaNight;
                }
                float3 albedo = i.color.rgb;
                // Hand-painted looking variation, broad strokes plus grain.
                albedo *= lerp(0.86 + 0.18 * Noise3(i.ws * 2.3) + 0.12 * Noise3(i.ws * float3(11, 17, 11)), 1, leaf);
                float wall = smoothstep(0.35, 0.75, 1 - i.color.a);
                if (wall > 0) albedo = StoneWall(albedo, i.ws, n, wall);
                float3 c = albedo * light;
                float3 h = normalize(sun.direction + view);
                c += sun.color * pow(saturate(dot(n, h)), 28) * 0.10 * sun.shadowAttenuation * (1 - leaf);
                c += i.color.rgb * i.uvFog.y * lerp(0.12, 3.6, _QaryaNight);
                return half4(MixFog(c, i.uvFog.z), 1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ColorMask 0
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            struct A { float4 pos : POSITION; float3 n : NORMAL; float2 uv : TEXCOORD0; };
            float4 vert(A i) : SV_POSITION
            {
                float3 ws = WorldWithWind(i.pos.xyz, i.uv.x);
                float4 cs = TransformWorldToHClip(ApplyShadowBias(ws, TransformObjectToWorldNormal(i.n), _LightDirection));
                return ApplyShadowClamping(cs);
            }
            half4 frag() : SV_Target { return 0; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ColorMask R
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            struct A { float4 pos : POSITION; float2 uv : TEXCOORD0; };
            float4 vert(A i) : SV_POSITION { return TransformWorldToHClip(WorldWithWind(i.pos.xyz, i.uv.x)); }
            half4 frag(float4 p : SV_POSITION) : SV_Target { return p.z; }
            ENDHLSL
        }
    }
}
