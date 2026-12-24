// A beam of sunlight in the air: soft at its edges, its ends and where it meets something.
Shader "Qarya/Shaft"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+20" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend One One
        ZWrite Off Cull Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            float4 _QaryaShaft; // colour times strength
            struct A { float4 pos : POSITION; float2 uv : TEXCOORD0; };
            struct V { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float3 ws : TEXCOORD1; float eye : TEXCOORD2; float seed : TEXCOORD3; };
            V vert(A i)
            {
                V o; o.ws = TransformObjectToWorld(i.pos.xyz); o.pos = TransformWorldToHClip(o.ws); o.uv = i.uv;
                o.eye = -TransformWorldToView(o.ws).z; o.seed = dot(GetObjectToWorldMatrix()._m03_m23, float2(1.7, 2.9)); return o;
            }
            half4 frag(V i) : SV_Target
            {
                float x = i.uv.x * 2 - 1;
                float streaks = 0.65 + 0.35 * sin(i.uv.x * 23 + i.seed) * sin(i.uv.x * 9 - i.seed * 2 + _Time.y * 0.22);
                float a = pow(saturate(1 - x * x), 2) * smoothstep(0, 0.45, i.uv.y) * smoothstep(1, 0.6, i.uv.y) * streaks;
                a *= 0.75 + 0.25 * sin(_Time.y * 0.35 + i.seed);
                float behind = LinearEyeDepth(SampleSceneDepth(i.pos.xy / _ScaledScreenParams.xy), _ZBufferParams);
                a *= saturate((behind - i.eye) / 2.5);
                return half4(_QaryaShaft.rgb * a, 0);
            }
            ENDHLSL
        }
    }
}
