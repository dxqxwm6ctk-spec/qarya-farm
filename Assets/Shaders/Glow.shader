// Soft round particle. _Additive 1 = light (fireflies, pollen), 0 = smoke.
Shader "Qarya/Glow"
{
    Properties { _Additive("Additive", Range(0,1)) = 1 _Boost("Boost", Float) = 1 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend One OneMinusSrcAlpha
        ZWrite Off Cull Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float _Additive; float _Boost;
            CBUFFER_END
            struct A { float4 pos : POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; };
            struct V { float4 pos : SV_POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; };
            V vert(A i) { V o; o.pos = TransformObjectToHClip(i.pos.xyz); o.color = i.color; o.uv = i.uv; return o; }
            half4 frag(V i) : SV_Target
            {
                float r = saturate(1 - length(i.uv * 2 - 1));
                float a = r * r * (3 - 2 * r) * i.color.a;
                return half4(i.color.rgb * a * _Boost, a * (1 - _Additive));
            }
            ENDHLSL
        }
    }
}
