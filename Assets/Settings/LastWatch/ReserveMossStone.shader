Shader "The Last Watch/Moss Stone"
{
    Properties
    {
        _BaseColor ("Stone", Color) = (.38,.36,.30,1)
        _MossColor ("Moss", Color) = (.36,.47,.16,1)
        _SurfaceMap ("Rock grain", 2D) = "white" {}
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        HLSLINCLUDE
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D(_SurfaceMap);
            SAMPLER(sampler_SurfaceMap);
            CBUFFER_START(UnityPerMaterial)
            half4 _BaseColor;
            half4 _MossColor;
            CBUFFER_END
            struct Attributes { float3 position : POSITION; half3 normal : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };

            half4 MaskFragment() : SV_Target { return 0; }
        ENDHLSL

        Pass
        {
            Name "Forward"
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            struct Varyings { float4 position : SV_POSITION; float3 world : TEXCOORD0; half3 normal : TEXCOORD1; half fog : TEXCOORD2; half strata : TEXCOORD3; half3 localLight : TEXCOORD4; };
            Varyings Vert(Attributes input)
            {
                UNITY_SETUP_INSTANCE_ID(input);
                Varyings output;
                output.world = TransformObjectToWorld(input.position);
                output.position = TransformWorldToHClip(output.world);
                output.normal = TransformObjectToWorldNormal(input.normal);
                output.localLight = VertexLighting(output.world, output.normal);
                output.fog = ComputeFogFactor(output.position.z);
                // Broad variation follows world-space rock strata rather than repeated UV islands.
                float3 ground = output.world;
                output.strata = sin(dot(ground, float3(.21,.36,.13))) *
                    sin(dot(ground, float3(-.11,.18,.28)));
                return output;
            }
            half4 Frag(Varyings input) : SV_Target
            {
                half3 normal = normalize(input.normal);
                float3 position = input.world * .78;
                half3 blend = abs(normal);
                blend *= blend;
                blend /= dot(blend, 1.0h);
                half3 grain =
                    SAMPLE_TEXTURE2D(_SurfaceMap, sampler_SurfaceMap, position.yz).rgb * blend.x +
                    SAMPLE_TEXTURE2D(_SurfaceMap, sampler_SurfaceMap, position.xz).rgb * blend.y +
                    SAMPLE_TEXTURE2D(_SurfaceMap, sampler_SurfaceMap, position.xy).rgb * blend.z;
                half mineral = dot(grain, half3(.26,.55,.19));
                half moss = smoothstep(.31h, .78h, normal.y + .32h * input.strata + (mineral - .36h) * 1.18h);
                Light sun = GetMainLight(TransformWorldToShadowCoord(input.world), input.world, half4(1, 1, 1, 1));
                half direct = saturate(dot(sun.direction, normal));
                half3 stone = _BaseColor.rgb * (.46h + .98h * sqrt(saturate(mineral)) + .08h * input.strata);
                half3 vegetation = _MossColor.rgb * (.46 + 1.15 * mineral);
                half3 light = SampleSH(normal) * .73h + input.localLight;
                #if defined(_ADDITIONAL_LIGHTS)
                    InputData inputData = (InputData)0;
                    inputData.positionWS = input.world;
                    inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.position);
                    uint count = GetAdditionalLightsCount();
                    LIGHT_LOOP_BEGIN(count)
                        Light lamp = GetAdditionalLight(lightIndex, input.world, half4(1, 1, 1, 1));
                        light += lamp.color * (saturate(dot(normal, lamp.direction)) *
                            lamp.distanceAttenuation * lamp.shadowAttenuation);
                    LIGHT_LOOP_END
                #endif
                // A broad mineral highlight, suppressed on the porous moss.
                half3 view = GetWorldSpaceNormalizeViewDir(input.world);
                half nh = saturate(dot(normal, SafeNormalize(view + sun.direction)));
                half sheen = Pow4(Pow4(nh)) * (.02h + .06h * mineral) * (1 - moss);
                half3 albedo = lerp(stone, vegetation, moss);
                half3 color = albedo * light + (albedo + sheen) * sun.color * (direct * sun.shadowAttenuation);
                return half4(MixFog(color, input.fog), 1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ColorMask 0
            HLSLPROGRAM
            #pragma vertex DepthVertex
            #pragma fragment MaskFragment
            #pragma multi_compile_instancing
            float4 DepthVertex(Attributes input) : SV_POSITION
            {
                UNITY_SETUP_INSTANCE_ID(input);
                return TransformObjectToHClip(input.position);
            }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ColorMask 0
            HLSLPROGRAM
            #pragma vertex ShadowVertex
            #pragma fragment MaskFragment
            #pragma multi_compile_instancing
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            float3 _LightDirection;
            float3 _LightPosition;
            float4 ShadowVertex(Attributes input) : SV_POSITION
            {
                UNITY_SETUP_INSTANCE_ID(input);
                float3 world = TransformObjectToWorld(input.position);
                float3 normal = TransformObjectToWorldNormal(input.normal);
                float3 direction = _LightDirection;
                #if defined(_CASTING_PUNCTUAL_LIGHT_SHADOW)
                    direction = normalize(_LightPosition - world);
                #endif
                return ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(world, normal, direction)));
            }
            ENDHLSL
        }
    }
}
