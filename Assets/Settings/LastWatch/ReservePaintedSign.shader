Shader "The Last Watch/Painted Sign"
{
    Properties
    {
        [MainTexture] _MainTex ("Font atlas", 2D) = "white" {}
        _Proximity ("Proximity", Range(0,1)) = 0
    }

    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent" }
        Pass
        {
            Tags { "LightMode"="UniversalForwardOnly" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Back
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                half _Proximity;
            CBUFFER_END

            struct Attributes
            {
                float4 position : POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };

            struct Varyings
            {
                float4 position : SV_POSITION;
                float3 world : TEXCOORD0;
                half3 normal : TEXCOORD1;
                float2 uv : TEXCOORD2;
                half4 color : TEXCOORD3;
                half fog : TEXCOORD4;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.world = TransformObjectToWorld(input.position.xyz);
                output.position = TransformWorldToHClip(output.world);
                output.normal = TransformObjectToWorldNormal(float3(0, 0, -1));
                output.uv = input.uv;
                output.color = input.color;
                output.fog = ComputeFogFactor(output.position.z);
                return output;
            }

            half3 DiffuseInk(Light light, half3 normal)
            {
                return light.color * (saturate(dot(normal, light.direction)) *
                    light.distanceAttenuation * light.shadowAttenuation);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half alpha = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv).a * input.color.a * _Proximity;
                clip(alpha - .002h);
                half3 normal = NormalizeNormalPerPixel(input.normal);
                half3 illumination = max(SampleSH(normal), 0);
                illumination += DiffuseInk(GetMainLight(TransformWorldToShadowCoord(input.world), input.world, half4(1, 1, 1, 1)), normal);
                InputData inputData = (InputData)0;
                inputData.positionWS = input.world;
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.position);
                uint pixelLightCount = GetAdditionalLightsCount();
                LIGHT_LOOP_BEGIN(pixelLightCount)
                    Light lamp = GetAdditionalLight(lightIndex, input.world, half4(1, 1, 1, 1));
                    illumination += DiffuseInk(lamp, normal);
                LIGHT_LOOP_END
                half3 pigment = input.color.rgb * .64h;
                return half4(MixFog(pigment * illumination, input.fog), alpha);
            }
            ENDHLSL
        }
    }
}
