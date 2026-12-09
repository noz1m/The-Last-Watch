Shader "The Last Watch/Reserve Water"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Varyings
            {
                float4 position : SV_POSITION;
                float3 worldPosition : TEXCOORD0;
                half fog : TEXCOORD1;
            };

            Varyings Vert(float4 position : POSITION)
            {
                Varyings output;
                VertexPositionInputs space = GetVertexPositionInputs(position.xyz);
                output.position = space.positionCS;
                output.worldPosition = space.positionWS;
                output.fog = ComputeFogFactor(space.positionCS.z);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 p = input.worldPosition.xz;
                float t = _Time.y;
                float a = dot(p, float2(3.3, 5.4)) - t * 1.64 + sin(p.y * 0.72);
                float b = dot(p, float2(-4.9, 10.6)) + t * 1.18;
                float c = dot(p, float2(9.4, 24.8)) - t * 2.14;
                float2 slope = float2(3.3, 5.4) * (0.010 * cos(a)) +
                               float2(-4.9, 10.6) * (0.005 * cos(b)) +
                               float2(9.4, 24.8) * (0.0014 * cos(c));
                float3 normal = normalize(float3(-slope.x, 1, -slope.y));
                float3 view = GetWorldSpaceNormalizeViewDir(input.worldPosition);
                float reflection = pow(1.0 - saturate(dot(normal, view)), 3.6);
                float cloud = 0.5 + 0.5 * sin(dot(p, float2(0.12, 0.24)) + slope.y * 2.7);
                half3 sky = lerp(half3(0.054, 0.088, 0.112), half3(0.086, 0.12, 0.139), cloud);
                half3 water = lerp(half3(0.015, 0.039, 0.048), sky, 0.20 + reflection * 0.78);
                return half4(MixFog(water, input.fog), 1);
            }
            ENDHLSL
        }
    }
}
