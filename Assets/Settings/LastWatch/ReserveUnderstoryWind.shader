Shader "The Last Watch/Understory Wind"
{
    Properties
    {
        [MainColor] _BaseColor ("Foliage", Color) = (.34,.43,.22,1)
        _WindStrength ("Bend at the tip (metres)", Range(0,.3)) = .10
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Cull Off

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        CBUFFER_START(UnityPerMaterial)
        half4 _BaseColor;
        half _WindStrength;
        CBUFFER_END

        struct Attributes
        {
            float3 position : POSITION;
            float3 normal : NORMAL;
            UNITY_VERTEX_INPUT_INSTANCE_ID
        };

        float3 Bend(float3 vertex)
        {
            float3 position = TransformObjectToWorld(vertex);
            float3 root = TransformObjectToWorld(float3(0, 0, 0));
            float tip = saturate(vertex.y * 1.5);
            float phase = dot(root.xz, float2(.36,.24)) - _Time.y * 1.53;
            float gust = .53 * sin(phase) + .22 * sin(2.61 * phase + vertex.y * 4.12) + .25;
            float cameraDistance = distance(root, GetCameraPositionWS());
            float windFade = 1 - saturate((cameraDistance - 28) / 30);
            float cover = 1 - smoothstep(35, 53, cameraDistance);
            position = lerp(root, position, cover);
            position.xz += gust * tip * tip * _WindStrength * windFade * cover * float2(.93,.36);
            return position;
        }
        ENDHLSL

        Pass
        {
            Name "Lit blades"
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
                half2 colorAndFog : TEXCOORD2;
            };

            Varyings Vert(Attributes input)
            {
                UNITY_SETUP_INSTANCE_ID(input);
                Varyings output;
                output.world = Bend(input.position);
                output.position = TransformWorldToHClip(output.world);
                output.normal = TransformObjectToWorldNormal(input.normal);
                output.colorAndFog.x = saturate(input.position.y * 1.55);
                output.colorAndFog.y = ComputeFogFactor(output.position.z);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half3 normal = normalize(input.normal);
                Light sun = GetMainLight(TransformWorldToShadowCoord(input.world), input.world, half4(1, 1, 1, 1));
                // A little transmitted light keeps backlit grass readable under the canopy.
                half ndl = dot(sun.direction, normal);
                half direct = saturate(ndl * .72h + .25h) + .17h * saturate(-ndl);
                half3 ambient = max(SampleSH(normal), SampleSH(half3(0, 1, 0)) * .64h);
                half rootVariation = .85h + .15h * sin(input.world.x * .71 + sin(input.world.z * .47));
                // Warmer tips and cool shaded roots, independent of camera distance.
                half3 pigment = lerp(half3(.43h,.46h,.49h), half3(1.10h,1.04h,.95h), input.colorAndFog.x);
                half3 blade = _BaseColor.rgb * pigment * rootVariation;
                return half4(MixFog(blade * (ambient + direct * sun.color * sun.shadowAttenuation), input.colorAndFog.y), 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "Depth"
            Tags { "LightMode"="DepthOnly" }
            ColorMask R
            HLSLPROGRAM
            #pragma vertex DepthVert
            #pragma fragment DepthFrag
            #pragma multi_compile_instancing
            float4 DepthVert(Attributes input) : SV_POSITION
            {
                UNITY_SETUP_INSTANCE_ID(input);
                return TransformWorldToHClip(Bend(input.position));
            }
            half DepthFrag(float4 position : SV_POSITION) : SV_Target { return position.z; }
            ENDHLSL
        }
    }
}
