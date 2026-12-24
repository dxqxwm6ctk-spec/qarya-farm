// Clear plastic of the greenhouse: brighter where it is seen from the side.
Shader "Qarya/Film"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-10" "RenderType"="Transparent" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off Cull Off
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            struct A { float4 pos : POSITION; float3 n : NORMAL; };
            struct V { float4 pos : SV_POSITION; float3 ws : TEXCOORD0; float3 n : TEXCOORD1; };
            V vert(A i) { V o; o.ws = TransformObjectToWorld(i.pos.xyz); o.pos = TransformWorldToHClip(o.ws); o.n = TransformObjectToWorldNormal(i.n); return o; }
            half4 frag(V i) : SV_Target
            {
                float3 n = normalize(i.n), view = GetWorldSpaceNormalizeViewDir(i.ws);
                if (dot(n, view) < 0) n = -n;
                Light sun = GetMainLight();
                float edge = pow(1 - saturate(dot(n, view)), 2);
                float shine = pow(saturate(dot(n, normalize(sun.direction + view))), 40);
                float3 c = float3(0.80, 0.93, 0.93) * (SampleSH(n) + sun.color * (0.25 + shine));
                return half4(c, saturate(0.10 + 0.32 * edge + 0.5 * shine));
            }
            ENDHLSL
        }
    }
}
