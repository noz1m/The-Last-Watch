Shader "The Last Watch/Painted Needles"
{
    Properties
    {
        [MainTexture] _BaseMap ("Needle atlas", 2D) = "white" {}
        [MainColor] _BaseColor ("Tint", Color) = (1,1,1,1)
        _Cutoff ("Alpha cutoff", Range(0,1)) = .37
        _VertexShading ("Sprig shading", Range(0,1)) = 0
        _WindStrength ("Wind strength", Range(0,1)) = 0
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull mode", Float) = 0
        [Toggle(_ALPHATEST_ON)] _AlphaClip ("Alpha clip", Float) = 1
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="TransparentCutout" "Queue"="AlphaTest" }
        Cull [_Cull]

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

        #include "CanopyLighting.hlsl"
        TEXTURE2D(_BaseMap);
        SAMPLER(sampler_BaseMap);
        CBUFFER_START(UnityPerMaterial)
        float4 _BaseMap_ST;
        half4 _BaseColor;
        half _Cutoff;
        half _VertexShading;
        half _WindStrength;
        CBUFFER_END

        struct Attributes
        {
            float4 position : POSITION;
            half3 normal : NORMAL;
            float2 uv : TEXCOORD0;
            UNITY_VERTEX_INPUT_INSTANCE_ID
        };

        float3 SwayingPosition(float3 local, float2 uv)
        {
            float3 world = TransformObjectToWorld(local);
            if (_WindStrength > 0)
            {
                float3 root = TransformObjectToWorld(float3(0, 0, 0));
                float height = saturate(local.y * .085);
                float tip = saturate(uv.y * 1.35);
                float amplitude = _WindStrength * height * (.35 + .65 * tip);
                float phase = dot(root.xz, float2(.071, .043)) + _Time.y * 1.20;
                float gust = sin(phase) + .28 * sin(phase * 2.35 + local.y * .84);
                world.xz += amplitude * gust * float2(.82, .57);
            }
            return world;
        }

        half4 SampleNeedles(float2 uv)
        {
            half4 needles = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv);
            needles.a *= _BaseColor.a;
            clip(needles.a - _Cutoff);
            return needles;
        }

        struct MaskVaryings
        {
            float4 position : SV_POSITION;
            float2 uv : TEXCOORD0;
        };

        half4 MaskFragment(MaskVaryings input) : SV_Target
        {
            SampleNeedles(input.uv);
            return 0;
        }
        ENDHLSL

        Pass
        {
            Name "Painted forward"
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH

            struct Varyings
            {
                float4 position : SV_POSITION;
                float3 world : TEXCOORD0;
                half3 normal : TEXCOORD1;
                float2 uv : TEXCOORD2;
                half fog : TEXCOORD3;
                half shade : TEXCOORD4;
                half4 canopy : TEXCOORD5;
            };

            Varyings Vert(Attributes input)
            {
                UNITY_SETUP_INSTANCE_ID(input);
                Varyings output;
                output.world = SwayingPosition(input.position.xyz, input.uv);
                output.position = TransformWorldToHClip(output.world);
                output.normal = TransformObjectToWorldNormal(input.normal);
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                // The atlas position gives each sprig the same shading on a curved branch
                // or a distant card, even when the simpler mesh has fewer vertices.
                half branch = saturate((input.uv.y - .024) / .723);
                half sides = abs(input.uv.x * 2 - 1);
                half sprigShade = lerp(.72, .99, branch) * lerp(1, .885, sides);
                output.shade = lerp(1, sprigShade, _VertexShading);
                float range = distance(output.world, _WorldSpaceCameraPos);
                output.canopy = half4(CanopyRadiance(), .14h + .66h * smoothstep(95, 330, range));
                output.fog = ComputeFogFactor(output.position.z);
                return output;
            }

            half4 Frag(Varyings input, FRONT_FACE_TYPE face : FRONT_FACE_SEMANTIC) : SV_Target
            {
                half4 needles = SampleNeedles(input.uv);
                half3 normal = normalize(input.normal) * IS_FRONT_VFACE(face, 1, -1);
                Light sun = GetMainLight(TransformWorldToShadowCoord(input.world), input.world, half4(1, 1, 1, 1));
                half direct = saturate(dot(normal, sun.direction) * .79 + .21);
                half transmission = saturate(dot(-normal, sun.direction)) * .24;
                half3 ambient = max(SampleSH(normal), SampleSH(half3(0, 1, 0)) * .46);
                half3 daylight = sun.color * (direct + transmission) * sun.shadowAttenuation;
                half3 painted = needles.rgb * _BaseColor.rgb * (ambient * .91 + daylight);
                half3 crown = lerp(painted, input.canopy.rgb, input.canopy.a);
                return half4(MixFog(input.shade * crown, input.fog), 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ZWrite On
            ColorMask 0
            HLSLPROGRAM
            #pragma vertex ShadowVertex
            #pragma fragment MaskFragment
            #pragma multi_compile_instancing
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW

            float3 _LightDirection;
            float3 _LightPosition;

            MaskVaryings ShadowVertex(Attributes input)
            {
                UNITY_SETUP_INSTANCE_ID(input);
                float3 world = SwayingPosition(input.position.xyz, input.uv);
                float3 direction = _LightDirection;
                #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                    direction = normalize(_LightPosition - world);
                #endif
                float3 normal = TransformObjectToWorldNormal(input.normal);
                MaskVaryings output;
                output.position = ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(world, normal, direction)));
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                return output;
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ZWrite On
            ColorMask R
            HLSLPROGRAM
            #pragma vertex DepthVertex
            #pragma fragment MaskFragment
            #pragma multi_compile_instancing

            MaskVaryings DepthVertex(Attributes input)
            {
                UNITY_SETUP_INSTANCE_ID(input);
                MaskVaryings output;
                output.position = TransformWorldToHClip(SwayingPosition(input.position.xyz, input.uv));
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                return output;
            }
            ENDHLSL
        }
    }
}
