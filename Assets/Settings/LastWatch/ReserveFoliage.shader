Shader "The Last Watch/Reserve Foliage"
{
    Properties
    {
        _BaseColor ("Needles", Color) = (0.18, 0.29, 0.24, 1)
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" }

        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
            half4 _BaseColor;
            CBUFFER_END

            struct Varyings
            {
                float4 position : SV_POSITION;
                float3 worldPosition : TEXCOORD0;
                half3 worldNormal : TEXCOORD1;
                half fog : TEXCOORD2;
            };

            Varyings Vert(float4 position : POSITION, float3 normal : NORMAL)
            {
                Varyings output;
                VertexPositionInputs space = GetVertexPositionInputs(position.xyz);
                output.position = space.positionCS;
                output.worldPosition = space.positionWS;
                output.worldNormal = TransformObjectToWorldNormal(normal);
                output.fog = ComputeFogFactor(space.positionCS.z);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half3 normal = normalize(input.worldNormal);
                return half4(
                    MixFog(
                        _BaseColor.rgb * (0.48h + 0.38h * saturate(dot(normal, half3(-0.34, 0.81, 0.48))) +
                        0.14h * sin(dot(input.worldPosition, float3(20.2, 41.7, 25.3))) *
                        sin(dot(input.worldPosition, float3(-8.1, 24.2, 42.1)))),
                        input.fog),
                    1.0h);
            }
            ENDHLSL
        }
    }
}
