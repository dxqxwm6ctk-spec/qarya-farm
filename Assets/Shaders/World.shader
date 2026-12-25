// One shader for the whole world: vertex colour, wrapped light, leaf translucency, wind (UV.x) and night glow (UV.y).
// UV2 and UV3 say what a part is made of and which way its grain runs (Art/build_models.py), so wood, stone, cloth,
// fur, skin and metal each get their own surface without any texture.
Shader "Qarya/World"
{
    Properties { _WindStrength("Wind strength", Float) = 0.35 _Season("Follows the seasons", Range(0,1)) = 1
        [NoScaleOffset] _Meadow("Meadow", 2D) = "gray" {} [NoScaleOffset][Normal] _MeadowNormal("Meadow surface", 2D) = "bump" {} [NoScaleOffset] _MeadowMask("Meadow mask", 2D) = "white" {}
        [NoScaleOffset] _Soil("Soil", 2D) = "gray" {} [NoScaleOffset][Normal] _SoilNormal("Soil surface", 2D) = "bump" {} [NoScaleOffset] _SoilMask("Soil mask", 2D) = "white" {}
        [NoScaleOffset] _Blades("Grass blades", 2D) = "white" {}
        _MeadowMean("Mean of meadow", Vector) = (0.2,0.2,0.2,1) _SoilMean("Mean of soil", Vector) = (0.2,0.2,0.2,1)
        _Soft("Soft edges of cut out pictures", Float) = 0 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Cull Off
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float _WindStrength;
            float _Season;
            float4 _MeadowMean, _SoilMean;
            float _Soft;
        CBUFFER_END
        float _QaryaNight, _QaryaSnow, _QaryaWind, _QaryaWet;
        float4 _QaryaSkyTop, _QaryaSkyHorizon;
        float4 _QaryaTint; // colour of dry leaves, w how much
        float4 _QaryaLamps[16]; // xyz position, w reach
        float3 _LightDirection;

        float3 WorldWithWind(float3 os, float weight)
        {
            float3 ws = TransformObjectToWorld(os);
            float phase = dot(ws.xz, float2(0.30, 0.22));
            float gust = 0.55 + 0.45 * sin(_Time.y * 0.6 - phase * 0.6);
            float sway = sin(_Time.y * 1.7 - phase) + (0.35 + 0.3 * _QaryaWind) * sin(_Time.y * 4.3 + phase * 3.1 + ws.y * 2.0);
            ws.xz += float2(0.8, 0.6) * (0.3 + sway * 0.5) * gust * weight * _WindStrength * (1 + _QaryaWind);
            return ws;
        }
        ENDHLSL

        Pass
        {
            Name "Forward"
            Tags { "LightMode"="UniversalForward" }
            AlphaToMask [_Soft]
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fog
            // _GROUND: the terrain, with photographed meadow and soil (Art/build_real_ground.py). _BLADES: clumps of grass cut out of a picture.
            #pragma shader_feature_local_fragment _ _GROUND _BLADES
            TEXTURE2D(_Meadow); TEXTURE2D(_MeadowNormal); TEXTURE2D(_MeadowMask); TEXTURE2D(_Soil); TEXTURE2D(_SoilNormal); TEXTURE2D(_SoilMask); TEXTURE2D(_Blades); SAMPLER(sampler_Blades); SAMPLER(sampler_Meadow);
            struct A { float4 pos : POSITION; float3 n : NORMAL; half4 color : COLOR; float2 uv : TEXCOORD0; float2 grain : TEXCOORD1; float2 kind : TEXCOORD2; };
            struct V { float4 pos : SV_POSITION; float3 ws : TEXCOORD0; float3 n : TEXCOORD1; half4 color : COLOR; float3 uvFog : TEXCOORD2; float2 grain : TEXCOORD3; nointerpolation float2 kind : TEXCOORD4; float3 own : TEXCOORD5; };
            V vert(A i)
            {
                V o;
                o.ws = WorldWithWind(i.pos.xyz, i.uv.x);
                o.pos = TransformWorldToHClip(o.ws);
                o.n = TransformObjectToWorldNormal(i.n);
                o.color = half4(SRGBToLinear(i.color.rgb), i.color.a);
                o.uvFog = float3(i.uv, ComputeFogFactor(o.pos.z));
                o.grain = i.grain; o.kind = i.kind; o.own = i.pos.xyz;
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
            float Noise2(float2 p)
            {
                float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f);
                return lerp(lerp(Rand(i), Rand(i + float2(1, 0)), f.x), lerp(Rand(i + float2(0, 1)), Rand(i + 1), f.x), f.y);
            }
            struct Surface { float3 tint; float height; float gloss, power, sheen, soft, mirror, foam; };
            // What the surface of a material looks like up close. Patterns fade out before they get finer than a pixel.
            Surface Made(int kind, float2 g, float seed, float3 own, float3 ws)
            {
                Surface s; s.tint = 1; s.height = 0; s.gloss = 0.10; s.power = 28; s.sheen = 0; s.soft = 0; s.mirror = 0; s.foam = 0;
                float px = max(length(fwidth(own)), 1e-4);
                #define FINE(size) saturate(1.6 - 2.2 * px / (size))
                if (kind == 1) // wood: long fibres, darker rings, a knot here and there
                {
                    float bend = Noise2(g * float2(1.3, 5)) * 1.6;
                    float ring = Noise2(float2(g.x * 0.9 + seed * 20, g.y * 16 + bend * 2));
                    float fibre = lerp(0.5, Noise2(float2(g.x * 5, g.y * 85)), FINE(0.02));
                    float knot = smoothstep(0.80, 0.95, Noise2(g * float2(2.2, 7) + seed * 31));
                    s.tint = lerp(float3(0.70, 0.64, 0.58), float3(1.14, 1.12, 1.06), ring * 0.62 + fibre * 0.38) * (1 - 0.35 * knot);
                    s.height = ring * 0.007 + fibre * 0.003; s.gloss = 0.14; s.power = 22;
                }
                else if (kind == 2) // cut stone: pits, chips and pale edges
                {
                    float broad = Noise3(own * 5 + seed * 9), pits = lerp(0.5, Noise3(own * 34), FINE(0.05));
                    s.tint = lerp(float3(0.80, 0.78, 0.76), float3(1.12, 1.10, 1.05), broad * 0.6 + pits * 0.4);
                    s.height = broad * 0.02 + pits * 0.008; s.gloss = 0.05;
                }
                else if (kind == 3) // clay, plaster, earth: brushed by hand
                {
                    float broad = Noise3(own * float3(4, 9, 4)), fine = lerp(0.5, Noise3(own * float3(20, 46, 20)), FINE(0.04));
                    s.tint = 0.84 + 0.22 * broad + 0.12 * fine;
                    s.height = broad * 0.012 + fine * 0.005; s.gloss = 0.05;
                }
                else if (kind == 4) // cloth: soft creases, threads, light caught by the fuzz
                {
                    float crease = Noise3(own * float3(9, 5, 9));
                    float2 t = own.xy * 230 + own.z * 230;
                    float thread = lerp(0.5, 0.5 + 0.25 * (sin(t.x) + sin(t.y)), FINE(0.027));
                    s.tint = 0.90 + 0.13 * crease + 0.10 * (thread - 0.5) * 2;
                    s.height = crease * 0.016 + thread * 0.0016; s.gloss = 0.02; s.power = 12; s.sheen = 0.30; s.soft = 0.10;
                }
                else if (kind == 5) { s.tint = 0.88 + 0.2 * Noise3(own * 24); s.gloss = 0.85; s.power = 46; s.mirror = 0.35; } // metal
                else if (kind == 6) { s.tint = 0.96 + 0.07 * Noise3(own * 16); s.gloss = 0.10; s.power = 18; s.sheen = 0.10; s.soft = 0.30; } // skin
                else if (kind == 7) // fur, wool and hair
                {
                    float hair = lerp(0.5, Noise3(own * float3(75, 26, 75) + Noise3(own * 9) * 3), FINE(0.035)), clump = Noise3(own * 13);
                    s.tint = 0.80 + 0.24 * hair + 0.16 * clump;
                    s.height = hair * 0.006 + clump * 0.010; s.gloss = 0.03; s.sheen = 0.42; s.soft = 0.14;
                }
                else if (kind == 8) { s.tint = 0.92 + 0.12 * Noise3(own * 14); s.gloss = 0.55; s.power = 70; s.mirror = 0.07; } // glazed, ripe, wet
                else if (kind == 9) // water
                {
                    float2 w = ws.xz * 3.2;
                    float wave = Noise2(w + _Time.y * float2(0.5, 0.35)) + 0.5 * Noise2(w * 2.3 - _Time.y * float2(0.6, 0.45));
                    s.tint = 0.80 + 0.30 * wave; s.height = wave * 0.05; s.gloss = 1.4; s.power = 120; s.mirror = 0.55;
                    // Where it falls it breaks into white threads.
                    float3 up = cross(ddy(ws), ddx(ws));
                    float falls = smoothstep(0.35, 0.75, 1 - abs(up.y) / max(length(up), 1e-9));
                    float2 f = float2((ws.x - ws.z) * 11, ws.y * 1.7 + _Time.y * 2.7);
                    float thread = 0.6 * Noise2(f) + 0.4 * Noise2(f * float2(2.3, 1.7) + 7);
                    s.foam = falls * (0.15 + 0.8 * smoothstep(0.42, 0.72, thread)); s.mirror *= 1 - falls;
                }
                else if (kind == 10) // masonry: courses of hand cut limestone
                {
                    float2 p = float2(g.x / 0.47, g.y / 0.27); float row = floor(p.y);
                    p.x += Rand(float2(row, 5)) * 5 + 0.12 * sin(p.x * 2.1 + row * 1.7);
                    float2 id = float2(floor(p.x), row), f = abs(frac(p) - 0.5);
                    float wobble = (Noise2(g * 13) - 0.5) * 0.05;
                    float gap = smoothstep(0.425, 0.485, max(f.x + wobble * 0.6, f.y + wobble - 0.012));
                    float block = Rand(id), rough = Noise2(g * 17 + block * 9), broad = Noise2(g * 5 + block * 40);
                    float3 tone = lerp(float3(0.83, 0.79, 0.74), float3(1.10, 1.07, 1.0), block);
                    tone = lerp(tone, float3(1.06, 0.90, 0.78), step(0.86, Rand(id + 7)) * 0.7);
                    s.tint = tone * (0.86 + 0.14 * rough + 0.12 * broad) * lerp(1, float3(0.62, 0.55, 0.48), gap);
                    s.height = (1 - gap) * 0.022 + rough * 0.007 + broad * 0.012; s.gloss = 0.05;
                }
                return s;
            }
            float3 Bumped(float3 n, float3 ws, float h)
            {
                float3 dx = ddx(ws), dy = ddy(ws), a = cross(dy, n), b = cross(n, dx);
                float det = dot(dx, a);
                float3 bent = abs(det) * n - sign(det) * (ddx(h) * a + ddy(h) * b);
                return normalize(lerp(n, bent / max(length(bent), 1e-9), 0.8));
            }
            // Two sizes of the same picture, turned against each other, so that the eye finds no repeat.
            #define TWICE(tex) lerp(SAMPLE_TEXTURE2D(tex, sampler_Meadow, near), SAMPLE_TEXTURE2D(tex, sampler_Meadow, wide), mixing)
            void Earth(float3 ws, float dirt, inout float3 albedo, inout float3 n, out float open)
            {
                float2 near = ws.xz / 2.4, wide = float2(ws.x * 0.8 - ws.z * 0.6, ws.x * 0.6 + ws.z * 0.8) / 4.1;
                float mixing = smoothstep(0.35, 0.65, Noise2(ws.xz * 0.45));
                float3 a = TWICE(_MeadowMask).rgb, b = TWICE(_SoilMask).rgb;
                // Pebbles and blades reach over the edge, as they do on a real path.
                float k = saturate((dirt - 0.5) * 1.5 + 0.5 + (b.b - a.b) * 0.6 + (Noise2(ws.xz * 2.7) + Noise2(ws.xz * 8.3) * 0.6 - 0.8) * 0.9 * saturate(dirt * (1 - dirt) * 5));
                float3 grass = TWICE(_Meadow).rgb, soil = TWICE(_Soil).rgb;
                float3 tone = lerp(albedo * 0.80, lerp(_MeadowMean.rgb, _SoilMean.rgb, k), 0.45);
                albedo = tone * lerp(grass / _MeadowMean.rgb, soil / _SoilMean.rgb, k);
                float3 up = lerp(UnpackNormalScale(TWICE(_MeadowNormal), 0.8), UnpackNormalScale(TWICE(_SoilNormal), 1.1), k);
                n = normalize(n + float3(up.x, 0, up.y)); open = lerp(lerp(1, a.r, 0.8), b.r, k);
            }
            half4 frag(V i, bool front : SV_IsFrontFace) : SV_Target
            {
                float open = 1;
                float3 n = normalize(i.n);
                #if defined(_BLADES)
                half4 blade = SAMPLE_TEXTURE2D(_Blades, sampler_Blades, i.grain);
                // Edges of blades cover part of a pixel instead of all or nothing.
                float cover = saturate((blade.a - 0.42) / max(fwidth(blade.a), 0.02) + 0.5);
                clip(cover - 0.01);
                #endif
                float3 view = GetWorldSpaceNormalizeViewDir(i.ws);
                // Plants and hanging cloth both move (UV.x); only plants are shaded as leaves, but the sun shines through both.
                float moves = saturate(i.uvFog.x * 6);
                bool cloth = i.kind.x > 3.5 && i.kind.x < 4.5;
                float leaf = cloth ? 0 : moves, thin = cloth ? moves * 0.7 : moves;
                // Leaves keep their soft crown normals, solid surfaces face the viewer.
                if (leaf < 0.01 && dot(n, view) < 0 && !front) n = -n;
                int kind = (int)(i.kind.x + 0.5);
                float3 painted = i.color.rgb;
                #if defined(_GROUND)
                if (i.color.a > 0.3) Earth(i.ws, i.grain.x, painted, n, open);
                #elif defined(_BLADES)
                painted = lerp(painted * 0.8, dot(painted, 0.4), 0.18) * blade.rgb / 0.19;
                #endif
                Surface s = Made(kind, i.grain, i.kind.y, i.own, i.ws);
                if (kind > 0) n = Bumped(n, i.ws, s.height);
                Light sun = GetMainLight(TransformWorldToShadowCoord(i.ws));
                float cloud = Noise3(float3(i.ws.xz * 0.055 + _Time.y * float2(0.035, 0.02), _Time.y * 0.015));
                sun.shadowAttenuation *= lerp(1, 0.45, smoothstep(0.52, 0.72, cloud) * (1 - _QaryaNight));
                float ndl = dot(n, sun.direction);
                float lit = saturate(lerp(ndl, ndl * 0.6 + 0.4, 0.35 + 0.4 * leaf)) * sun.shadowAttenuation;
                float back = pow(saturate(dot(-view, sun.direction) * 0.5 + 0.5), 3) * thin * sun.shadowAttenuation;
                float edge = 1 - saturate(dot(n, view));
                float rim = pow(edge, 4) * saturate(n.y + 0.3);
                float3 light = SampleSH(n) + sun.color * (lit + back * 0.5 + rim * 0.22 * sun.shadowAttenuation);
                // Light creeps round skin, wool and thin cloth, warmer as it goes.
                light += sun.color * float3(1.0, 0.46, 0.30) * s.soft * saturate(ndl * 0.5 + 0.5) * (1 - saturate(ndl)) * (0.35 + 0.65 * sun.shadowAttenuation);
                UNITY_LOOP for (int k = 0; k < 16; k++)
                {
                    float3 to = _QaryaLamps[k].xyz - i.ws;
                    float fall = saturate(1 - dot(to, to) / max(_QaryaLamps[k].w * _QaryaLamps[k].w, 0.01));
                    light += float3(1.0, 0.56, 0.20) * fall * fall * (0.35 + 0.65 * saturate(dot(n, normalize(to)))) * 1.9 * _QaryaNight;
                }
                light *= lerp(open, 1, 0.25);
                float3 albedo = painted;
                // Hand-painted looking variation, broad strokes plus grain.
                if (kind > 0) albedo *= s.tint * (0.94 + 0.12 * Noise3(i.own * 2.3 + i.kind.y * 5));
                else albedo *= lerp(0.86 + 0.18 * Noise3(i.ws * 2.3) + 0.12 * Noise3(i.ws * float3(11, 17, 11)), 1, leaf);
                // Seasons change what is green; snow lies on what faces up.
                float green = saturate((albedo.g - max(albedo.r, albedo.b)) * 7) * _Season * (cloth ? 0 : 1);
                albedo = lerp(albedo, dot(albedo, float3(0.3, 0.6, 0.1)) * _QaryaTint.rgb, green * _QaryaTint.w);
                albedo = lerp(albedo, float3(0.86, 0.95, 0.98), s.foam);
                albedo *= 1 - 0.16 * _QaryaWet * saturate(n.y);
                float snow = _QaryaSnow * _Season * smoothstep(0.35, 0.8, n.y) * (1 - saturate(i.uvFog.y));
                snow *= smoothstep(0.72 - 0.75 * _QaryaSnow, 1.0 - 0.6 * _QaryaSnow, Noise3(i.ws * float3(0.8, 0.8, 0.8)) * 0.7 + Noise3(i.ws * 3.1) * 0.3);
                float wall = smoothstep(0.35, 0.75, 1 - i.color.a);
                if (wall > 0) albedo = StoneWall(albedo, i.ws, n, wall);
                albedo = lerp(albedo, float3(0.80, 0.86, 0.95), snow * 0.9);
                float3 c = albedo * light;
                float3 h = normalize(sun.direction + view);
                float3 shine = kind == 5 ? albedo * 2.2 : 1;
                c += sun.color * shine * pow(saturate(dot(n, h)), s.power) * (s.gloss + 0.25 * _QaryaWet * saturate(n.y)) * sun.shadowAttenuation * (1 - leaf) * (1 - snow);
                c += albedo * light * s.sheen * pow(edge, 2.5) * 1.6;
                float3 r = reflect(-view, n);
                float3 sky = lerp(_QaryaSkyHorizon.rgb, _QaryaSkyTop.rgb, saturate(r.y * 1.3));
                c = lerp(c, sky * (kind == 5 ? albedo * 1.5 : 1), s.mirror * lerp(kind == 5 ? 0.6 : 0.25, 1, pow(edge, 3)) * (1 - snow));
                c += i.color.rgb * i.uvFog.y * lerp(0.12, 3.6, _QaryaNight);
                c = max(c, 0);
                #if defined(_BLADES)
                return half4(MixFog(c, i.uvFog.z), cover);
                #endif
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
            #pragma shader_feature_local_fragment _ _GROUND _BLADES
            TEXTURE2D(_Blades); SAMPLER(sampler_Blades);
            struct A { float4 pos : POSITION; float2 uv : TEXCOORD0; float2 grain : TEXCOORD1; };
            struct V { float4 pos : SV_POSITION; float2 grain : TEXCOORD0; };
            V vert(A i) { V o; o.pos = TransformWorldToHClip(WorldWithWind(i.pos.xyz, i.uv.x)); o.grain = i.grain; return o; }
            half4 frag(V i) : SV_Target
            {
                #if defined(_BLADES)
                clip(SAMPLE_TEXTURE2D(_Blades, sampler_Blades, i.grain).a - 0.42);
                #endif
                return i.pos.z;
            }
            ENDHLSL
        }
    }
}
