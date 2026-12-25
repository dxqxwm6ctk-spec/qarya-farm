// Realistic pieces with baked pictures (Art/real.py): colour, surface, and a mask with occlusion, roughness and metal.
// Sun, clouds, lamps, rain and snow are the same as in Qarya/World, so both kinds stand in one light.
Shader "Qarya/Real"
{
    Properties
    {
        [NoScaleOffset] _Color("Colour", 2D) = "white" {}
        [NoScaleOffset][Normal] _Normal("Surface", 2D) = "bump" {}
        [NoScaleOffset] _Mask("Occlusion, roughness, metal", 2D) = "white" {}
        _Bump("Surface strength", Range(0, 2)) = 1.25
        _Fuzz("Light caught in short hair", Range(0, 1)) = 0
        [Enum(Both, 0, Front, 2)] _Cull("Sides", Float) = 2
        [Toggle] _Flip("Cloth: the back faces the other way", Float) = 0
        [KeywordEnum(Plain, Skin, Hair, Leaf)] _Kind("What it is", Float) = 0
        [Toggle] _Fine("Hair: edges by coverage", Float) = 0
        _Tint("Colour of what is painted (grey in the picture)", Color) = (1, 1, 1, 0)
        [Toggle(_SLICE)] _Sliced("Can be cut off above a height", Float) = 0
        _Slice("That height", Float) = 1000
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Cull [_Cull]
        AlphaToMask [_Fine]
        HLSLINCLUDE
        // Skin lets light in and gives it back a little further on, redder. Hair is cut out of its cards and shines across the strands.
        // A leaf lets the sun through.
        #pragma shader_feature_local _ _KIND_SKIN _KIND_HAIR _KIND_LEAF
        #pragma shader_feature_local _ _SLICE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float _Bump, _Fuzz, _Cull, _Fine, _Flip, _Slice;
            float4 _Tint;
        CBUFFER_END
        float3 _LightDirection;
        TEXTURE2D(_Color); SAMPLER(sampler_Color);
        // How much of the pixel the strands cover. Far away they get thinner than a pixel, but the beard must not.
        float Strands(float a) { return saturate((a - 0.38) / max(fwidth(a), 0.06) + 0.5); }
        void Slice(float high)
        {
            #if _SLICE
            clip(_Slice - high);
            #endif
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
            TEXTURE2D(_Normal); SAMPLER(sampler_Normal); TEXTURE2D(_Mask); SAMPLER(sampler_Mask);
            float _QaryaNight, _QaryaSnow, _QaryaWet;
            float4 _QaryaSkyTop, _QaryaSkyHorizon;
            float4 _QaryaLamps[16];
            struct A { float4 pos : POSITION; float3 n : NORMAL; float4 t : TANGENT; half4 color : COLOR; float2 uv : TEXCOORD0; };
            struct V { float4 pos : SV_POSITION; float3 ws : TEXCOORD0; float3 n : TEXCOORD1; float4 t : TEXCOORD2; float3 uvFog : TEXCOORD3; half3 color : COLOR; };
            V vert(A i)
            {
                V o;
                o.ws = TransformObjectToWorld(i.pos.xyz); o.pos = TransformWorldToHClip(o.ws);
                o.n = TransformObjectToWorldNormal(i.n); o.t = float4(TransformObjectToWorldDir(i.t.xyz), i.t.w * GetOddNegativeScale());
                o.uvFog = float3(i.uv, ComputeFogFactor(o.pos.z)); o.color = SRGBToLinear(i.color.rgb);
                return o;
            }
            float Hash3(float3 p) { p = frac(p * 0.3183 + 0.1); p *= 17; return frac(p.x * p.y * p.z * (p.x + p.y + p.z)); }
            float Noise3(float3 p)
            {
                float3 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f);
                return lerp(lerp(lerp(Hash3(i), Hash3(i + float3(1,0,0)), f.x), lerp(Hash3(i + float3(0,1,0)), Hash3(i + float3(1,1,0)), f.x), f.y),
                            lerp(lerp(Hash3(i + float3(0,0,1)), Hash3(i + float3(1,0,1)), f.x), lerp(Hash3(i + float3(0,1,1)), Hash3(i + 1), f.x), f.y), f.z);
            }
            // What one light gives back to the eye: rough things spread it, smooth things flash.
            float3 Shine(float3 n, float3 v, float3 l, float a2, float k, float3 f0)
            {
                float3 h = normalize(l + v); float nh = saturate(dot(n, h)), nl = saturate(dot(n, l)), nv = saturate(dot(n, v)) + 1e-3;
                float d = nh * nh * (a2 - 1) + 1.00001;
                float3 f = f0 + (1 - f0) * pow(1 - saturate(dot(l, h)), 5);
                return f * a2 / (d * d) * 0.25 / ((nl * (1 - k) + k) * (nv * (1 - k) + k)) * nl;
            }
            half4 frag(V i, bool front : SV_IsFrontFace) : SV_Target
            {
                Slice(i.ws.y);
                float3 view = GetWorldSpaceNormalizeViewDir(i.ws), flat = normalize(i.n) * (front || _Flip < 0.5 ? 1 : -1);
                float4 paint = SAMPLE_TEXTURE2D(_Color, sampler_Color, i.uvFog.xy);
                float3 albedo = paint.rgb * i.color;
                // Old paint is grey in the picture and gets its colour here; the wood under it is brown and keeps its own.
                float most = max(paint.r, max(paint.g, paint.b)), least = min(paint.r, min(paint.g, paint.b));
                albedo *= lerp(1, _Tint.rgb * 1.25, _Tint.a * (1 - smoothstep(0.12, 0.38, (most - least) / max(most, 0.01))));
                #if _KIND_HAIR || _KIND_LEAF
                float cover = Strands(paint.a);
                clip(cover - 0.05);
                #else
                float cover = 1;
                #endif
                float3 mask = SAMPLE_TEXTURE2D(_Mask, sampler_Mask, i.uvFog.xy).rgb;
                float3 bump = UnpackNormalScale(SAMPLE_TEXTURE2D(_Normal, sampler_Normal, i.uvFog.xy), _Bump);
                float3 t = normalize(i.t.xyz), n = normalize(bump.x * t + bump.y * cross(flat, t) * i.t.w + bump.z * flat);
                float open = mask.r, rough = max(mask.g, 0.12), metal = saturate((mask.b - 0.08) * 1.1);

                // Rain darkens stone and makes it glisten, first of all on what faces up.
                float wet = _QaryaWet * saturate(flat.y * 0.7 + 0.35) * lerp(0.6, 1, Noise3(i.ws * 2.1));
                albedo *= 1 - 0.38 * wet * (1 - metal); rough = lerp(rough, 0.16, wet * 0.75);
                float snow = _QaryaSnow * smoothstep(0.35, 0.8, n.y) * smoothstep(0.72 - 0.75 * _QaryaSnow, 1.0 - 0.6 * _QaryaSnow, Noise3(i.ws * 0.8) * 0.7 + Noise3(i.ws * 3.1) * 0.3) * smoothstep(0.3, 0.7, open);
                albedo = lerp(albedo, float3(0.80, 0.86, 0.95), snow * 0.9); rough = lerp(rough, 0.8, snow); metal *= 1 - snow;

                Light sun = GetMainLight(TransformWorldToShadowCoord(i.ws));
                float cloud = Noise3(float3(i.ws.xz * 0.055 + _Time.y * float2(0.035, 0.02), _Time.y * 0.015));
                float shadow = sun.shadowAttenuation * lerp(1, 0.45, smoothstep(0.52, 0.72, cloud) * (1 - _QaryaNight));
                float a = rough * rough, a2 = max(a * a, 0.0004), k = (rough + 1) * (rough + 1) * 0.125, nv = saturate(dot(n, view));
                float3 f0 = lerp(0.04, albedo, metal), body = albedo * (1 - metal);
                // Small hollows keep the low sun out as well.
                float3 rays = sun.color * shadow * saturate(open * 1.6 + 0.1);
                float nl = dot(n, sun.direction);
                #if _KIND_SKIN
                float3 in_ = float3(0.40, 0.15, 0.08), bent = lerp(nl, dot(flat, sun.direction), float3(0.55, 0.25, 0.1));
                float3 lit = saturate((bent + in_) / ((1 + in_) * (1 + in_)));
                float3 c = (body * lit + (Shine(n, view, sun.direction, a2, k, f0) * 0.8 + Shine(n, view, sun.direction, a2 * 5, k, f0) * 0.6) * open) * rays;
                #elif _KIND_HAIR
                float3 strand = normalize(cross(n, t)), half_ = normalize(sun.direction + view);
                float th = dot(strand, half_), across = sqrt(saturate(1 - th * th));
                float3 c = (body * (saturate(nl * 0.65 + 0.35) + 0.35 * pow(saturate(dot(-view, sun.direction)), 4)) + (0.10 * pow(across, 60) + albedo * 0.22 * pow(across, 14)) * saturate(nl + 0.3)) * rays;
                #elif _KIND_LEAF
                float3 c = (body * (saturate(nl * 0.75 + 0.25) + 0.55 * pow(saturate(dot(-view, sun.direction)), 2)) + Shine(n, view, sun.direction, a2, k, f0) * 0.6) * rays;
                #else
                float3 c = (body * saturate(nl) + Shine(n, view, sun.direction, a2, k, f0) * 1.4) * rays;
                #endif

                // Light from the sky, and warm light thrown back from the sunlit ground. Occlusion keeps the colour of what it hides.
                float3 closed = lerp(open, 1, albedo * 0.45) * open;
                #if _KIND_SKIN
                closed = lerp(closed, 1, 0.45);   // light wanders through skin into its hollows
                #endif
                float3 around = SampleSH(n) + sun.color * float3(0.34, 0.26, 0.15) * 0.42 * saturate(0.45 - n.y * 0.55) * (1 - _QaryaNight);
                c += body * around * closed;
                c += body * (rays * (0.35 + 0.65 * saturate(dot(-view, sun.direction))) * 0.9 + around * open * 0.5) * _Fuzz * pow(1 - nv, 3) * (1 - snow);
                float3 r = reflect(-view, n);
                float3 sky = lerp(_QaryaSkyHorizon.rgb, _QaryaSkyTop.rgb, saturate(r.y * 1.3)); sky = lerp(SampleSH(float3(0, -1, 0)), sky, smoothstep(-0.25 - rough, 0.15 + rough, r.y));
                float3 fresnel = f0 + (max(1 - rough, f0) - f0) * pow(1 - nv, 5);
                c += lerp(sky, SampleSH(r), rough) * fresnel * saturate(open * open * 1.2) * lerp(0.75, 0.4, a);

                UNITY_LOOP for (int q = 0; q < 16; q++)
                {
                    float3 to = _QaryaLamps[q].xyz - i.ws;
                    float fall = saturate(1 - dot(to, to) / max(_QaryaLamps[q].w * _QaryaLamps[q].w, 0.01));
                    if (fall <= 0) continue;
                    float3 l = normalize(to), warm = float3(1.0, 0.56, 0.20) * fall * fall * 1.9 * _QaryaNight * open;
                    c += (body * (0.3 + 0.7 * saturate(dot(n, l))) + Shine(n, view, l, a2, k, f0)) * warm;
                }
                return half4(MixFog(c, i.uvFog.z), cover);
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
            struct V { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float high : TEXCOORD1; };
            V vert(A i) { V o; o.high = TransformObjectToWorld(i.pos.xyz).y; o.pos = ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(TransformObjectToWorld(i.pos.xyz), TransformObjectToWorldNormal(i.n), _LightDirection))); o.uv = i.uv; return o; }
            half4 frag(V i) : SV_Target
            {
                Slice(i.high);
                #if _KIND_HAIR || _KIND_LEAF
                clip(SAMPLE_TEXTURE2D(_Color, sampler_Color, i.uv).a - 0.42);
                #endif
                return 0;
            }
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
            struct V { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float high : TEXCOORD1; };
            V vert(float4 p : POSITION, float2 uv : TEXCOORD0) { V o; o.high = TransformObjectToWorld(p.xyz).y; o.pos = TransformObjectToHClip(p.xyz); o.uv = uv; return o; }
            half4 frag(V i) : SV_Target
            {
                Slice(i.high);
                #if _KIND_HAIR || _KIND_LEAF
                clip(Strands(SAMPLE_TEXTURE2D(_Color, sampler_Color, i.uv).a) - 0.05);
                #endif
                return i.pos.z;
            }
            ENDHLSL
        }
    }
}
